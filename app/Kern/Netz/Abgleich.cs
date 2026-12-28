using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Netz
{
    public enum Ampel
    {
        Gruen,
        Gelb,
        Rot,
    }

    public sealed class Steckbrief
    {
        public sealed class Mod
        {
            public string Id = "",
                Name = "",
                Version = "",
                Inhalt = "",
                Einstellungen = "";
            public bool NurAnzeige;
        }

        public bool Spiel;
        public string Exe = "",
            ExeSumme = "",
            Daten = "",
            Bild = "",
            Gear = "",
            Paket = "";
        public bool Melder = true,
            Schnell;
        public int Liste = 2005,
            Meldeport = 2105;
        public List<Mod> Mods = new List<Mod>();

        public static Func<string, string> PaketCode;

        public static Steckbrief Lesen(string ordner)
        {
            var s = new Steckbrief();
            if (ordner == null || !File.Exists(Path.Combine(ordner, "sacred.exe")))
                return s;
            s.Spiel = true;
            var exe = File.ReadAllBytes(Path.Combine(ordner, "sacred.exe"));
            s.Exe = Stempel(exe);
            s.ExeSumme = Kurz(Sha(OhneSpeicher(exe)));
            s.Daten = DatenSumme(ordner);
            s.Bild = BildVersion(ordner);
            s.Gear =
                File.Exists(Path.Combine(ordner, "SacredGear.dll")) && (s.Bild != "" || Grafikwahl.Modlader.Drin(ordner))
                    ? Version(ordner, "SacredGear")
                    : "";
            var ini = Path.Combine(ordner, "SacredBild.ini");
            s.Melder = IniWert(ini, "Net", "Relay", "1") != "0";
            s.Schnell = IniWert(ini, "Net", "Udp", "0") == "1";
            if (int.TryParse(IniWert(ini, "Net", "Port", "2105"), out int p) && p > 0 && p < 65536)
                s.Meldeport = p;
            s.Liste = ListenPort(ordner);
            if (s.Gear != "")
                s.Mods = ModsLesen(Path.Combine(ordner, "mods"));
            try
            {
                s.Paket = PaketCode?.Invoke(ordner) ?? "";
            }
            catch (Exception)
            {
                s.Paket = "";
            }
            return s;
        }

        static byte[] OhneSpeicher(byte[] b)
        {
            if (b.Length < 0x40)
                return b;
            int pe = BitConverter.ToInt32(b, 0x3C);
            if (pe <= 0 || pe + 0x5C > b.Length || b[pe] != 'P')
                return b;
            var c = (byte[])b.Clone();
            c[pe + 0x16] &= 0xDF;
            for (int i = 0; i < 4; i++)
                c[pe + 0x58 + i] = 0;
            return c;
        }

        static string Stempel(byte[] b)
        {
            if (b.Length < 0x40)
                return "";
            int pe = BitConverter.ToInt32(b, 0x3C);
            return pe > 0 && pe + 12 <= b.Length && b[pe] == 'P' ? BitConverter.ToUInt32(b, pe + 8).ToString("X8") : "";
        }

        internal static byte[] Sha(byte[] b)
        {
            using (var h = SHA256.Create())
                return h.ComputeHash(b);
        }

        static string Kurz(byte[] h) => string.Concat(h.Take(8).Select(x => x.ToString("x2")));

        static string DatenSumme(string ordner)
        {
            var dateien = new List<string>();
            foreach (var d in new[] { "bin\\NetScriptCamp", "bin\\Addon\\NetScriptCamp" })
            {
                var p = Path.Combine(ordner, d);
                if (Directory.Exists(p))
                    dateien.AddRange(Directory.GetFiles(p, "*", SearchOption.AllDirectories));
            }
            dateien.AddRange(
                new[]
                {
                    "bin\\Balance.bin",
                    "bin\\World.bin",
                    "bin\\World2.bin",
                    "bin\\sets.bin",
                    "bin\\wpmod.bin",
                    "PAK\\Weapon.pak",
                    "PAK\\Creature.pak",
                }
                    .Select(x => Path.Combine(ordner, x))
                    .Where(File.Exists)
            );
            using (var h = SHA256.Create())
            {
                foreach (var f in dateien.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    var n = Encoding.UTF8.GetBytes(f.Substring(ordner.Length).TrimStart('\\', '/').ToLowerInvariant() + "\n");
                    h.TransformBlock(n, 0, n.Length, null, 0);
                    try
                    {
                        var b = Lies(f);
                        b = Sha(b);
                        h.TransformBlock(b, 0, b.Length, null, 0);
                    }
                    catch (IOException) { }
                }
                h.TransformFinalBlock(new byte[0], 0, 0);
                return Kurz(h.Hash);
            }
        }

        static byte[] Lies(string f)
        {
            using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var b = new byte[s.Length];
                int n = 0,
                    k;
                while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0)
                    n += k;
                return b;
            }
        }

        static string BildVersion(string ordner)
        {
            var d = Path.Combine(ordner, "ddraw.dll");
            if (!File.Exists(d) || Grafikwahl.Modlader.Ist(d))
                return "";
            var v = FileVersionInfo.GetVersionInfo(d);
            bool echt = ((v.ProductName ?? "") + (v.FileDescription ?? "")).IndexOf("SacredBild", StringComparison.OrdinalIgnoreCase) >= 0;
            return echt || File.Exists(Path.Combine(ordner, "SacredBild_version.txt")) ? Version(ordner, "SacredBild") : "";
        }

        static string Version(string ordner, string was)
        {
            var t = Path.Combine(ordner, was + "_version.txt");
            if (File.Exists(t))
            {
                var z = File.ReadAllText(t).Trim();
                if (z.Length > 0 && z.Length < 20)
                    return z;
            }
            return "?";
        }

        static int ListenPort(string ordner)
        {
            try
            {
                foreach (var z in File.ReadLines(Path.Combine(ordner, "settings.cfg"), Encoding.GetEncoding(28591)))
                    if (z.StartsWith("NETWORK_PORT_LISTEN", StringComparison.OrdinalIgnoreCase))
                    {
                        var m = Regex.Match(z, ":\\s*([0-9]{1,5})\\s*$");
                        if (m.Success && int.TryParse(m.Groups[1].Value, out int p) && p > 0 && p < 65536)
                            return p;
                    }
            }
            catch (IOException) { }
            return 2005;
        }

        internal static string IniWert(string datei, string abschnitt, string name, string sonst)
        {
            if (!File.Exists(datei))
                return sonst;
            string jetzt = "";
            foreach (var r in File.ReadAllLines(datei))
            {
                var z = r.Trim();
                if (z.StartsWith("["))
                {
                    if (jetzt.Equals(abschnitt, StringComparison.OrdinalIgnoreCase))
                        break;
                    jetzt = z.Trim('[', ']').Trim();
                }
                int g = z.IndexOf('=');
                if (
                    g > 0
                    && z[0] != ';'
                    && jetzt.Equals(abschnitt, StringComparison.OrdinalIgnoreCase)
                    && z.Substring(0, g).Trim().Equals(name, StringComparison.OrdinalIgnoreCase)
                )
                    return z.Substring(g + 1).Trim();
            }
            return sonst;
        }

        static readonly HashSet<string> nurAnzeige = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "achievements",
            "art-bars",
            "autosave",
            "better-saveload",
            "buffwatch",
            "buildsharer",
            "damagemeter",
            "enhanced-chat",
            "hello",
            "item-compare",
            "key-bindings",
            "layout",
            "lootfilter",
            "lootlog",
            "minimap",
            "name-editor",
            "questhelper",
            "realms",
            "sacred-theme",
            "serverfeed",
            "sessiontracker",
            "sprite-browser",
            "ancaria-menue",
            "ancaria-deutsch",
            "ancaria-lupe",
            "ancaria-platzieren",
            "ancaria-album",
            "ancaria-chronik",
            "ancaria-handykarte",
        };

        static readonly HashSet<string> ersterStart = new HashSet<string>(StringComparer.Ordinal)
        {
            "sacred-theme",
            "key-bindings",
            "better-saveload",
        };

        static List<Mod> ModsLesen(string ordner)
        {
            var l = new List<Mod>();
            if (!Directory.Exists(ordner))
                return l;
            bool neu = !File.Exists(Path.Combine(ordner, "gear_mods.json"));
            var braucht = new Dictionary<string, List<string>>();
            var js = new JavaScriptSerializer { MaxJsonLength = 1 << 24 };
            IDictionary<string, object> schalter = null;
            try
            {
                var alles = js.DeserializeObject(File.ReadAllText(Path.Combine(ordner, "gear_mods.json"))) as IDictionary<string, object>;
                if (alles != null && alles.TryGetValue("mods", out var m))
                    schalter = m as IDictionary<string, object>;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is InvalidOperationException) { }
            foreach (var d in Directory.GetDirectories(ordner).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var f = Path.Combine(d, "mod.lua");
                if (!File.Exists(f))
                    continue;
                var t = Regex.Replace(File.ReadAllText(f), "(?m)--(?!\\[\\[).*$", "");
                var kopf = Regex.Match(t, "(?m)^return\\s*\\{");
                if (kopf.Success)
                    t = t.Substring(kopf.Index);
                Func<string, string> feld = n => Regex.Match(t, "(?m)(?:^|[{,\\s])" + n + "\\s*=\\s*(['\"])(.*?)\\1").Groups[2].Value;
                var id = feld("id");
                if (!Regex.IsMatch(id, "^[A-Za-z0-9_-]{1,64}$"))
                    continue;
                if (id == "ancaria-start")
                    continue;
                bool an = neu ? ersterStart.Contains(id) : !Regex.IsMatch(t, "(?m)^\\s*enabled\\s*=\\s*false");
                string e = "";
                if (schalter != null && schalter.TryGetValue(id, out var o) && o is IDictionary<string, object> z)
                {
                    if (z.TryGetValue("enabled", out var x) && x is bool y)
                        an = y;
                    if (z.TryGetValue("settings", out var w) && w is IDictionary<string, object> q && q.Count > 0)
                        e = Kurz(Sha(Encoding.UTF8.GetBytes(js.Serialize(new SortedDictionary<string, object>(q, StringComparer.Ordinal)))))
                            .Substring(0, 8);
                }
                if (!an)
                    continue;
                braucht[id] = Regex
                    .Matches(
                        Regex.Match(t, "(?m)(?:^|[{,\\s])requires\\s*=\\s*\\{([^}]*)\\}").Groups[1].Value,
                        "['\"]([A-Za-z0-9_-]+)['\"]"
                    )
                    .Cast<Match>()
                    .Select(x => x.Groups[1].Value)
                    .ToList();
                l.Add(
                    new Mod
                    {
                        Id = id,
                        Name = feld("name"),
                        Version = feld("version"),
                        Inhalt = ModSumme(d),
                        Einstellungen = e,
                        NurAnzeige = nurAnzeige.Contains(id),
                    }
                );
            }
            while (l.RemoveAll(m => braucht[m.Id].Any(b => l.All(x => x.Id != b))) > 0) { }
            return l;
        }

        static string Vorher(string f)
        {
            var v = Path.Combine(Path.GetDirectoryName(f), "overlay.vorher.txt");
            return Path.GetFileName(f).Equals("overlay.txt", StringComparison.OrdinalIgnoreCase) && File.Exists(v) ? v : f;
        }

        static string ModSumme(string d)
        {
            var b = new StringBuilder();
            foreach (
                var f in Directory
                    .GetFiles(d, "*.lua", SearchOption.AllDirectories)
                    .Where(x => !Path.GetFileName(x).Equals("config.lua", StringComparison.OrdinalIgnoreCase))
                    .Concat(Directory.GetFiles(d, "overlay.txt", SearchOption.AllDirectories))
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            )
                b.Append(f.Substring(d.Length).Replace('\\', '/').ToLowerInvariant())
                    .Append('\n')
                    .Append(Kurz(Sha(Encoding.UTF8.GetBytes(File.ReadAllText(Vorher(f)).Replace("\r\n", "\n")))))
                    .Append('\n');
            return Kurz(Sha(Encoding.UTF8.GetBytes(b.ToString()))).Substring(0, 8);
        }

        internal byte[] Packen()
        {
            var d = new Dictionary<string, object>
            {
                ["spiel"] = Spiel,
                ["exe"] = Exe,
                ["exesumme"] = ExeSumme,
                ["daten"] = Daten,
                ["bild"] = Bild,
                ["gear"] = Gear,
                ["melder"] = Melder,
                ["paket"] = Paket,
                ["mods"] = Mods.Select(m => new object[] { m.Id, m.Version, m.Inhalt, m.Einstellungen, m.NurAnzeige, m.Name }).ToArray(),
            };
            return Encoding.UTF8.GetBytes(new JavaScriptSerializer { MaxJsonLength = 1 << 20 }.Serialize(d));
        }

        internal static Steckbrief Auspacken(byte[] b)
        {
            try
            {
                if (b.Length > 1 << 17)
                    return null;
                if (
                    !(
                        new JavaScriptSerializer { MaxJsonLength = 1 << 18, RecursionLimit = 8 }.DeserializeObject(
                            new UTF8Encoding(false, true).GetString(b)
                        )
                        is IDictionary<string, object> d
                    )
                )
                    return null;
                Func<string, int, string> s = (n, l) => d.TryGetValue(n, out var v) ? Ansage.Sauber(v as string, l) : "";
                Func<string, bool> j = n => d.TryGetValue(n, out var v) && v is bool x && x;
                var r = new Steckbrief
                {
                    Spiel = j("spiel"),
                    Exe = s("exe", 8),
                    ExeSumme = s("exesumme", 16),
                    Daten = s("daten", 16),
                    Bild = s("bild", 20),
                    Gear = s("gear", 20),
                    Melder = j("melder"),
                    Paket = s("paket", 60000),
                };
                if (!Regex.IsMatch(r.Paket, "^ANC1-[A-Za-z0-9+-]*$"))
                    r.Paket = "";
                if (d.TryGetValue("mods", out var m) && m is object[] a)
                    foreach (var e in a.OfType<object[]>().Where(x => x.Length >= 6).Take(300))
                    {
                        var id = e[0] as string;
                        if (id == null || !Regex.IsMatch(id, "^[A-Za-z0-9_-]{1,64}$") || r.Mods.Any(x => x.Id == id))
                            continue;
                        r.Mods.Add(
                            new Mod
                            {
                                Id = id,
                                Version = Ansage.Sauber(e[1] as string, 20),
                                Inhalt = Ansage.Sauber(e[2] as string, 16),
                                Einstellungen = Ansage.Sauber(e[3] as string, 16),
                                NurAnzeige = nurAnzeige.Contains(id),
                                Name = Ansage.Sauber(e[5] as string, 40),
                            }
                        );
                    }
                return r;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                return null;
            }
        }
    }

    public sealed class Abgleich
    {
        public sealed class Punkt
        {
            public Ampel Farbe;
            public string Titel,
                Text,
                Schritt = "";
            public List<Einzel> Einzeln = new List<Einzel>();
        }

        public sealed class Einzel
        {
            public Ampel Farbe;
            public string Name,
                Text,
                Schritt;
        }

        public readonly List<Punkt> Punkte = new List<Punkt>();
        public Ampel Farbe => Punkte.Count == 0 ? Ampel.Gruen : Punkte.Max(p => p.Farbe);

        const string Deutsch = "451BBE74",
            Englisch = "452F85C7";

        static string ExeName(string e) =>
            e == Deutsch ? T.X("deutsche 2.28", "German 2.28")
            : e == Englisch ? T.X("englische 2.28", "English 2.28")
            : T.X("andere Fassung", "another version");

        Punkt Dazu(Ampel f, string titel, string text, string schritt = "")
        {
            var p = new Punkt
            {
                Farbe = f,
                Titel = titel,
                Text = text,
                Schritt = schritt,
            };
            Punkte.Add(p);
            return p;
        }

        public static Abgleich Vergleichen(Steckbrief ich, Steckbrief er, bool ichGastgeber)
        {
            var a = new Abgleich();
            string er1 = ichGastgeber ? T.X("Dein Freund", "Your friend") : T.X("Der Gastgeber", "The host"),
                er2 = ichGastgeber ? T.X("dein Freund", "your friend") : T.X("der Gastgeber", "the host"),
                er3 = ichGastgeber ? T.X("deinem Freund", "your friend") : T.X("dem Gastgeber", "the host");
            string spiel = T.X("Spiel", "Game");
            if (!ich.Spiel || !er.Spiel)
            {
                a.Dazu(
                    Ampel.Rot,
                    spiel,
                    !ich.Spiel
                        ? T.X("Auf diesem PC ist kein Spielordner gewählt.", "No game folder is chosen on this PC.")
                        : er1 + T.X(" hat keinen Spielordner gewählt.", " has not chosen a game folder."),
                    !ich.Spiel
                        ? T.X(
                            "Klick links unten und wähl deinen Sacred-Ordner. Dann vergleiche ich von selbst neu.",
                            "Click at the bottom left and choose your Sacred folder. Then I compare again by myself."
                        )
                        : T.X(
                            "Er soll in seiner Zentrale links unten seinen Sacred-Ordner wählen. Dann vergleiche ich von selbst neu.",
                            "They should choose their Sacred folder at the bottom left of their program. Then I compare again by myself."
                        )
                );
                return a;
            }
            if (ich.Exe != er.Exe)
            {
                bool paar = new[] { ich.Exe, er.Exe }.All(x => x == Deutsch || x == Englisch);
                string t =
                    T.X("Du hast die ", "You have the ") + ExeName(ich.Exe) + ", " + er2 + T.X(" die ", " the ") + ExeName(er.Exe) + ".";
                a.Dazu(
                    paar ? Ampel.Gelb : Ampel.Rot,
                    spiel,
                    t,
                    paar
                        ? T.X(
                            "Gleiche Spielversion, andere Sprache. Ob das zusammen läuft, ist nicht getestet. Probiert es aus.",
                            "Same game version, other language. Whether this works together is untested. Give it a try."
                        )
                        : T.X("Beide brauchen Sacred Gold 2.28.", "Both need Sacred Gold 2.28.")
                );
            }
            else if (ich.Daten != er.Daten)
                a.Dazu(
                    Ampel.Gelb,
                    spiel,
                    T.X(
                        "Gleiche Version, aber andere Spieldaten (Werte, Gegenstände oder Quests).",
                        "Same version, but different game data (values, items or quests)."
                    ),
                    T.X(
                        "Hat einer von euch Spieldateien verändert? Dann sollten beide dieselben haben.",
                        "Did one of you change game files? Then both should have the same."
                    )
                );
            else if (ich.ExeSumme != er.ExeSumme)
                a.Dazu(
                    Ampel.Gelb,
                    spiel,
                    T.X(
                        "Gleiche Version, aber eine sacred.exe ist verändert, zum Beispiel für mehr Speicher.",
                        "Same version, but one sacred.exe has been changed, for example for more memory."
                    ),
                    T.X(
                        "Meist stört das nicht. Bei Problemen: beide die unveränderte Datei nehmen.",
                        "Usually no problem. If something goes wrong, both should use the original file."
                    )
                );
            else
                a.Dazu(Ampel.Gruen, spiel, T.X("Gleiche Version (", "Same version (") + ExeName(ich.Exe) + ").");

            var gast = ichGastgeber ? ich : er;
            bool ichSchuld = ichGastgeber;
            if (gast.Bild == "" || !gast.Melder)
                a.Dazu(
                    Ampel.Rot,
                    "SacredBild",
                    ichSchuld
                        ? (
                            gast.Bild == ""
                                ? T.X(
                                    "Dir fehlt SacredBild. Ohne es findet dieses Programm deine Partie nicht.",
                                    "You do not have SacredBild. Without it this program cannot find your game."
                                )
                                : T.X("In deiner SacredBild.ini steht Relay=0.", "Your SacredBild.ini says Relay=0.")
                        )
                        : (
                            gast.Bild == ""
                                ? T.X(
                                    "Dem Gastgeber fehlt SacredBild. Ohne es ist seine Partie nicht zu finden.",
                                    "The host does not have SacredBild. Without it their game cannot be found."
                                )
                                : T.X("In der SacredBild.ini des Gastgebers steht Relay=0.", "The host's SacredBild.ini says Relay=0.")
                        ),
                    gast.Bild == ""
                        ? T.X(
                            "Der Gastgeber installiert SacredBild und startet das Spiel neu.",
                            "The host installs SacredBild and restarts the game."
                        )
                        : T.X(
                            "Der Gastgeber setzt dort Relay=1 und startet das Spiel neu.",
                            "The host sets Relay=1 there and restarts the game."
                        )
                );
            else
                Fassung(a, "SacredBild", ich.Bild, er.Bild, er2, er3);
            if (ich.Gear != "" || er.Gear != "")
                Fassung(a, "Sacred Gear", ich.Gear, er.Gear, er2, er3);

            var anders = new List<Einzel>();
            int gleich = 0,
                anzeige = 0;
            foreach (
                var id in ich
                    .Mods.Concat(er.Mods)
                    .Select(m => m.Id)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            )
            {
                var m = ich.Mods.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                var o = er.Mods.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                string n = (m ?? o).Name != "" ? (m ?? o).Name : id;
                if (
                    m != null
                    && o != null
                    && m.Version == o.Version
                    && m.Inhalt == o.Inhalt
                    && (m.Einstellungen == o.Einstellungen || m.NurAnzeige)
                )
                {
                    gleich++;
                    continue;
                }
                if ((m ?? o).NurAnzeige)
                {
                    anzeige++;
                    continue;
                }
                Action<Ampel, string, string> neu = (f, t, z) =>
                    anders.Add(
                        new Einzel
                        {
                            Farbe = f,
                            Name = n,
                            Text = t,
                            Schritt = z,
                        }
                    );
                if (m == null)
                    neu(
                        Ampel.Rot,
                        (
                            ichGastgeber
                                ? T.X("läuft nur bei deinem Freund", "runs only for your friend")
                                : T.X("läuft nur beim Gastgeber", "runs only for the host")
                        )
                            + " ("
                            + o.Version
                            + ")",
                        T.X("Installier ihn oder schalte ihn ein. Oder ", "Install it or switch it on. Or ")
                            + er2
                            + T.X(" schaltet ihn aus.", " switches it off.")
                    );
                else if (o == null)
                    neu(
                        Ampel.Rot,
                        T.X("läuft nur bei dir", "runs only for you") + " (" + m.Version + ")",
                        T.X("Schalte ihn aus. Oder ", "Switch it off. Or ") + er2 + T.X(" installiert ihn.", " installs it.")
                    );
                else if (m.Version != o.Version)
                    neu(
                        Ampel.Rot,
                        T.X("du ", "you ") + m.Version + ", " + er2 + " " + o.Version,
                        T.X("Nehmt beide dieselbe Version.", "Both use the same version.")
                    );
                else if (m.Inhalt != o.Inhalt)
                    neu(
                        Ampel.Gelb,
                        T.X("gleiche Version, anderer Inhalt", "same version, different content"),
                        T.X("Installiert ihn beide neu.", "Both install it again.")
                    );
                else
                    neu(
                        Ampel.Gelb,
                        T.X("andere Einstellungen", "different settings"),
                        T.X("Stellt ihn im Mod-Menü gleich ein.", "Use the same settings in the mod menu.")
                    );
            }
            string dazu =
                anzeige > 0
                    ? " "
                        + T.X(
                            anzeige == 1
                                ? "Ein weiterer betrifft nur die Anzeige und stört nicht."
                                : anzeige + " weitere betreffen nur die Anzeige und stören nicht.",
                            anzeige == 1
                                ? "One more only affects the display and does no harm."
                                : anzeige + " more only affect the display and do no harm."
                        )
                    : "";
            if (anders.Count > 0)
            {
                var p = a.Dazu(
                    anders.Max(x => x.Farbe),
                    "Mods",
                    T.X(
                        anders.Count == 1 ? "Ein Mod passt nicht zusammen." : anders.Count + " Mods passen nicht zusammen.",
                        anders.Count == 1 ? "One mod does not match." : anders.Count + " mods do not match."
                    ) + dazu,
                    T.X(
                        "Bei Mods, die das Spiel verändern, brauchen alle dieselben.",
                        "With mods that change the game, everybody needs the same ones."
                    )
                );
                p.Einzeln = anders.OrderByDescending(x => x.Farbe).ToList();
            }
            else
                a.Dazu(
                    Ampel.Gruen,
                    "Mods",
                    (
                        gleich > 0
                            ? T.X(
                                gleich == 1 ? "Ein Mod, bei beiden gleich." : gleich + " Mods, bei beiden gleich.",
                                gleich == 1 ? "One mod, the same for both." : gleich + " mods, the same for both."
                            )
                        : anzeige > 0 ? T.X("Nichts, was das Spiel verändert.", "Nothing that changes the game.")
                        : T.X("Keine Mods eingeschaltet.", "No mods switched on.")
                    ) + dazu
                );
            return a;
        }

        static void Fassung(Abgleich a, string was, string ich, string er, string er2, string er3)
        {
            if (ich == er)
                a.Dazu(Ampel.Gruen, was, T.X("Gleiche Version (", "Same version (") + ich + ").");
            else if (ich == "" || er == "")
                a.Dazu(
                    Ampel.Gelb,
                    was,
                    ich == ""
                        ? T.X("Hast du nicht, " + er3 + " hat " + er + ".", "You do not have it, " + er3 + " has " + er + ".")
                        : T.X("Du hast " + ich + ", " + er3 + " fehlt es.", "You have " + ich + ", " + er3 + " does not have it."),
                    T.X("Am besten haben beide dieselbe Version.", "It is best if both have the same version.")
                );
            else
                a.Dazu(
                    Ampel.Gelb,
                    was,
                    T.X("Du hast ", "You have ") + ich + ", " + er2 + " " + er + ".",
                    T.X("Am besten bringen beide es auf den neuesten Stand.", "It is best if both update it.")
                );
        }
    }

    public static class HostsEintrag
    {
        public const string Adresse = "127.77.1.1",
            Sicherung = "SacredBild.ini.vor-einladung";
        static readonly Encoding treu = Encoding.GetEncoding(28591);

        static string Datei(string ordner) => Path.Combine(ordner, "SacredBild.ini");

        static List<string> Liste(string wert) => wert.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        public static bool Moeglich(string ordner) => ordner != null && File.Exists(Datei(ordner));

        public static bool Da(string ordner) =>
            Moeglich(ordner) && Liste(Steckbrief.IniWert(Datei(ordner), "Net", "Hosts", "")).Contains(Adresse);

        public static void Setzen(string ordner)
        {
            if (Da(ordner))
                return;
            var s = Path.Combine(ordner, Sicherung);
            File.WriteAllBytes(s, File.ReadAllBytes(Datei(ordner)));
            Aendern(ordner, l => l.Add(Adresse));
        }

        public static void Zurueck(string ordner)
        {
            if (Da(ordner))
                Aendern(ordner, l => l.RemoveAll(x => x == Adresse));
        }

        static void Aendern(string ordner, Action<List<string>> wie)
        {
            var d = Datei(ordner);
            var t = treu.GetString(File.ReadAllBytes(d));
            var um = t.Contains("\r\n") ? "\r\n" : "\n";
            var z = t.Split('\n').ToList();
            int net = -1,
                hosts = -1;
            string jetzt = "";
            for (int i = 0; i < z.Count; i++)
            {
                var x = z[i].Trim();
                if (x.StartsWith("["))
                {
                    if (net >= 0)
                        break;
                    jetzt = x.Trim('[', ']').Trim();
                    if (jetzt.Equals("Net", StringComparison.OrdinalIgnoreCase))
                        net = i;
                }
                else if (
                    net >= 0
                    && jetzt.Equals("Net", StringComparison.OrdinalIgnoreCase)
                    && hosts < 0
                    && Regex.IsMatch(x, "^Hosts\\s*=", RegexOptions.IgnoreCase)
                )
                    hosts = i;
            }
            var l = hosts >= 0 ? Liste(z[hosts].Substring(z[hosts].IndexOf('=') + 1).Trim()) : new List<string>();
            wie(l);
            var neu = "Hosts=" + string.Join(", ", l) + (um == "\r\n" ? "\r" : "");
            if (hosts >= 0)
                z[hosts] = hosts == z.Count - 1 && !z[hosts].EndsWith("\r") ? neu.TrimEnd('\r') : neu;
            else if (net >= 0)
                z.Insert(net + 1, neu);
            else
            {
                if (z[z.Count - 1] != "")
                    z[z.Count - 1] += um == "\r\n" ? "\r" : "";
                else
                    z.RemoveAt(z.Count - 1);
                z.Add("[Net]" + (um == "\r\n" ? "\r" : ""));
                z.Add(neu);
                z.Add("");
            }
            var fertig = treu.GetBytes(string.Join("\n", z));
            var neben = d + ".neu";
            File.WriteAllBytes(neben, fertig);
            try
            {
                File.Replace(neben, d, null);
            }
            catch
            {
                File.Delete(neben);
                throw;
            }
        }
    }
}
