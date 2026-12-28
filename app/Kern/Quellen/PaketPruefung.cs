using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public enum Grund
    {
        Programm,
        Geschuetzt,
        Behalten,
        Archiv,
        FalscheDll,
        Beiwerk,
        Unklar,
    }

    public sealed class Auslassung
    {
        public string Datei;
        public Grund Grund;
    }

    public sealed class PaketTeil
    {
        public PaketArt Art;
        public string Id,
            Name,
            Version = "",
            Autor = "",
            Beschreibung = "",
            PfadImPaket = "";
        public bool Test;
        public List<PaketDatei> Dateien = new List<PaketDatei>();
        public List<string> Ersetzt = new List<string>(),
            Braucht = new List<string>(),
            Unvertraeglich = new List<string>(),
            Warnungen = new List<string>();
        public long Groesse => Dateien.Sum(d => d.Groesse);

        public Angebot AlsAngebot() =>
            new Angebot
            {
                Id = Id,
                Name = Name,
                Version = Version,
                Autor = Autor,
                Beschreibung = Beschreibung,
                Art = Art,
                PfadImPaket = Art == PaketArt.GearMod ? PfadImPaket : "",
                Dateien = Art == PaketArt.GearMod ? null : Dateien,
                Braucht = Braucht.ToList(),
                Unvertraeglich = Unvertraeglich.ToList(),
            };
    }

    public sealed class Paketbefund
    {
        public string Titel,
            Hindernis;
        public List<PaketTeil> Teile = new List<PaketTeil>();
        public List<Auslassung> Ausgelassen = new List<Auslassung>();
        public List<string> Warnungen = new List<string>();

        public bool Auswahl;
        public PaketArt Art =>
            Teile.Count == 0 ? PaketArt.Unbekannt
            : Teile.Any(t => t.Art == PaketArt.Spieldateien) ? PaketArt.Spieldateien
            : Teile.Any(t => t.Art == PaketArt.Erweiterung) ? PaketArt.Erweiterung
            : PaketArt.GearMod;
    }

    public static class PaketPruefung
    {
        static HashSet<string> M(string s) => new HashSet<string>(s.Split(' '), StringComparer.OrdinalIgnoreCase);

        static readonly HashSet<string> Programme = M(
                ".exe .msi .msp .msix .appx .bat .cmd .com .scr .pif .ps1 .psm1 .psd1 .vbs .vbe .js .jse .wsf .wsh .hta .lnk .reg .inf .cpl .jar .sh .py .pyw .ahk .au3 .gadget .chm .application .sys .drv .ocx .iso .img .vhd .vhdx"
            ),
            Dlls = M(".dll .asi .m3d .flt"),
            Seiten = M(".mjs .cjs .css .config .manifest .local .xhtml .mht .mhtml"),
            Archive = M(".zip .7z .rar .tar .gz .tgz .xz .bz2 .zst .cab"),
            Einstellungen = M(".ini .cfg .conf .json .toml .xml .yaml .yml"),
            Nebenbei = M(
                ".txt .md .pdf .rtf .doc .docx .odt .htm .html .url .nfo .diz .png .jpg .jpeg .gif .webp .psd .pdb .lib .exp .def .obj .c .cpp .h .hpp .cs .csproj .sln .vcxproj .gitignore .gitattributes .sha256 .sig .asc"
            ),
            Tabu = M("settings.cfg settingsnl.cfg settingsphd.cfg gameserver.cfg gear_mods.json");
        static readonly Regex Stand = new Regex(@"(\A|/)save/|\.(pax|ams|amh)\z|(\A|/)GAME\d+\.PAK\z", RegexOptions.IgnoreCase),
            Muell = new Regex(@"(\A|/)(__MACOSX/|\.git/|\.DS_Store\z|Thumbs\.db\z|desktop\.ini\z|\._[^/]*\z)", RegexOptions.IgnoreCase);

        static string Endung(string n)
        {
            var d = n.Substring(n.LastIndexOf('/') + 1);
            int i = d.LastIndexOf('.');
            return i < 0 ? "" : d.Substring(i).ToLowerInvariant();
        }

        static string Oben(string n)
        {
            int i = n.LastIndexOf('/');
            return i < 0 ? "" : n.Substring(0, i);
        }

        static string Datei(string n) => n.Substring(n.LastIndexOf('/') + 1);

        static bool Unter(string n, string ordner) => ordner == "" || n.StartsWith(ordner + "/", StringComparison.OrdinalIgnoreCase);

        static string Rest(string n, string ordner) => ordner == "" ? n : n.Substring(ordner.Length + 1);

        public static string Liste(IEnumerable<string> l, int max = 4)
        {
            var x = l.ToList();
            return string.Join(", ", x.Take(max))
                + (x.Count > max ? T.X(" und " + (x.Count - max) + " weitere", " and " + (x.Count - max) + " more") : "");
        }

        public static Paketbefund Pruefen(string pfad, string spiel = null, CancellationToken ct = default(CancellationToken))
        {
            using (var p = PaketInhalt.Oeffnen(pfad, ct))
                return Pruefen(p, spiel, ct);
        }

        public static Paketbefund Pruefen(PaketInhalt p, string spiel = null, CancellationToken ct = default(CancellationToken))
        {
            var b = new Paketbefund { Titel = p.Titel };
            var s = new Spielordner(spiel);
            b.Warnungen.AddRange(p.Hinweise);
            var alle = p.Eintraege.Where(e => !Muell.IsMatch(e.Name)).ToList();
            var offen = new List<Eintrag>();
            var wurzeln = new List<string>();
            foreach (
                var e in alle.Where(e => Datei(e.Name).Equals("mod.lua", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(e => e.Name.Count(c => c == '/'))
                    .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            )
            {
                ct.ThrowIfCancellationRequested();
                var o = Oben(e.Name);
                if (wurzeln.Any(w => Unter(o, w) || w == o))
                    continue;
                var m = ModAus(p, e, o);
                if (m == null)
                {
                    b.Warnungen.Add(
                        T.X(
                            "Eine mod.lua ist nicht lesbar, dieser Mod wird nicht eingebaut: ",
                            "A mod.lua cannot be read, this mod will not be installed: "
                        ) + e.Name
                    );
                    continue;
                }
                wurzeln.Add(o);
                b.Teile.Add(m);
            }
            foreach (var e in alle)
            {
                var w = wurzeln.FindIndex(x => Unter(e.Name, x));
                if (w < 0)
                {
                    offen.Add(e);
                    continue;
                }
                var t = b.Teile[w];
                var x1 = Endung(e.Name);
                if (Programme.Contains(x1) || Dlls.Contains(x1))
                    Aus(b, e, Grund.Programm);
                else
                    t.Dateien.Add(
                        new PaketDatei
                        {
                            Von = e.Name,
                            Nach = "mods/" + t.Id + "/" + Rest(e.Name, wurzeln[w]),
                            Groesse = e.Groesse,
                        }
                    );
            }
            Rests(b, p, s, offen);
            Doppelte(b);
            foreach (var t in b.Teile)
                Warnen(b, p, s, t);
            Zusammenfassen(b, s);
            return b;
        }

        static void Aus(Paketbefund b, Eintrag e, Grund g) => b.Ausgelassen.Add(new Auslassung { Datei = e.Name, Grund = g });

        static PaketTeil ModAus(PaketInhalt p, Eintrag e, string ordner)
        {
            if (e.Groesse > 512 * 1024)
                return null;
            ModInfo m;
            try
            {
                m = Lesen(Dateien.Klartext(p.Lesen(e, 512 * 1024)), ordner == "" ? p.Titel : Datei(ordner));
            }
            catch (FormatException)
            {
                return null;
            }
            return m == null
                ? null
                : new PaketTeil
                {
                    Art = PaketArt.GearMod,
                    Id = m.Id,
                    Name = m.Anzeigename,
                    Version = m.Version,
                    Autor = m.Autor,
                    Beschreibung = m.Kurz,
                    PfadImPaket = ordner,
                    Test = IstTest(m.Id),
                    Braucht = m.Braucht,
                    Unvertraeglich = m.VertraegtNicht,
                };
        }

        public static bool IstTest(string id) => Regex.IsMatch(id ?? "", @"[-_][a-z]*test\z", RegexOptions.IgnoreCase);

        public static ModInfo Lesen(string lua, string ordner)
        {
            LuaTafel t;
            try
            {
                t = LuaTafel.Lesen(lua);
            }
            catch (Exception e)
                when (e is FormatException || e is ArgumentException || e is IndexOutOfRangeException || e is InvalidOperationException)
            {
                return null;
            }
            var id = t.Text("id");
            if (!ModInfo.IdGut(id))
                return null;
            try
            {
                if (PaketInhalt.Sauber(id) != id)
                    return null;
            }
            catch (HinweisFehler)
            {
                return null;
            }
            string E(string x, int max)
            {
                x = x ?? "";
                if (x.Length > 8 * max)
                    x = x.Substring(0, 8 * max);
                x = Regex.Replace(x, @"[\s\p{C}]+", " ").Trim();
                return x.Length <= max ? x : x.Substring(0, max) + "…";
            }
            return new ModInfo
            {
                Id = id,
                Ordner = ordner,
                Name = E(t.Text("name") ?? id, 80),
                Version = E(t.Text("version") ?? "0", 40),
                Autor = E(t.Text("author"), 80),
                Text = E(t.Text("description"), 1200),
                Automatik = t.Ja("automation") == true,
                VonSichAusAn = t.Ja("enabled") != false,
                Braucht = t.Texte("requires").Where(x => ModInfo.IdGut(Regex.Match(x, @"\A[^>\s]*").Value)).ToList(),
                VertraegtNicht = t.Texte("incompatible").Where(ModInfo.IdGut).ToList(),
            };
        }

        static void Rests(Paketbefund b, PaketInhalt p, Spielordner s, List<Eintrag> offen)
        {
            var gruppen = new SortedDictionary<string, PaketTeil>(StringComparer.OrdinalIgnoreCase);
            var lose = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var spaeter = new List<Eintrag>();
            var dllOrte = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Dazu(string wurzel, Eintrag e, string ziel)
            {
                if (!gruppen.TryGetValue(wurzel, out var t))
                    gruppen[wurzel] = t = new PaketTeil { Art = PaketArt.Spieldateien, PfadImPaket = wurzel };
                t.Dateien.Add(
                    new PaketDatei
                    {
                        Von = e.Name,
                        Nach = s.Schreibweise(ziel),
                        Groesse = e.Groesse,
                    }
                );
            }
            foreach (var e in offen)
            {
                var x = Endung(e.Name);
                var d = Datei(e.Name);
                var tr = Spielordner.Trennen(e.Name);
                if (Tabu.Contains(d) || Stand.IsMatch(e.Name))
                    Aus(b, e, Grund.Geschuetzt);
                else if (Programme.Contains(x))
                    Aus(b, e, Grund.Programm);
                else if (Dlls.Contains(x))
                {
                    if (!Dll32(p, e))
                        Aus(b, e, Grund.FalscheDll);
                    else if (Installer.Schutz.Gesperrt(s.Ordner, d))
                        Aus(b, e, Grund.Geschuetzt);
                    else
                    {
                        var o = Oben(e.Name);
                        dllOrte.Add(o);
                        Dazu(o, e, d);
                        gruppen[o].Art = PaketArt.Erweiterung;
                    }
                }
                else if (Archive.Contains(x))
                    Aus(b, e, Grund.Archiv);
                else if (tr != null && s.Plausibel(tr.Item2))
                    Dazu(tr.Item1, e, tr.Item2);
                else if (tr == null && s.Platz(d) != null)
                {
                    lose.Add(Oben(e.Name));
                    Dazu(Oben(e.Name), e, s.Platz(d));
                }
                else
                    spaeter.Add(e);
            }
            foreach (var e in spaeter)
            {
                var x = Endung(e.Name);
                var tr = Spielordner.Trennen(e.Name);
                var o = Oben(e.Name);
                var dll = dllOrte.Where(w => Unter(e.Name, w)).OrderByDescending(w => w.Length).FirstOrDefault();
                if (dll != null && o.Equals(dll, StringComparison.OrdinalIgnoreCase) && Einstellungen.Contains(x))
                {
                    if (s.Vorhanden(Datei(e.Name)))
                        Aus(b, e, Grund.Behalten);
                    else
                        Dazu(dll, e, Datei(e.Name));
                }
                else if (Seiten.Contains(x))
                    Aus(b, e, Grund.Programm);
                else if (
                    Nebenbei.Contains(x)
                    || x == ""
                    || Regex.IsMatch(Datei(e.Name), @"\A(readme|license|licence|copying|changelog|sha256sums)", RegexOptions.IgnoreCase)
                )
                    Aus(b, e, Grund.Beiwerk);
                else if (
                    dll != null
                    && Rest(e.Name, dll).Contains("/")
                    && !Rest(e.Name, dll).StartsWith("mods/", StringComparison.OrdinalIgnoreCase)
                )
                {
                    if (Installer.Schutz.Gesperrt(s.Ordner, Rest(e.Name, dll)))
                        Aus(b, e, Grund.Geschuetzt);
                    else
                        Dazu(dll, e, Rest(e.Name, dll));
                }
                else if (tr != null && gruppen.ContainsKey(tr.Item1))
                    Dazu(tr.Item1, e, tr.Item2);
                else
                    Aus(b, e, Grund.Unklar);
            }

            var l = gruppen.Values.Where(t => lose.Contains(t.PfadImPaket) && t.Art == PaketArt.Spieldateien).ToList();
            if (l.Count > 1 && l.SelectMany(t => t.Dateien).GroupBy(d => d.Nach, StringComparer.OrdinalIgnoreCase).All(g => g.Count() == 1))
            {
                foreach (var t in l.Skip(1))
                {
                    l[0].Dateien.AddRange(t.Dateien);
                    gruppen.Remove(t.PfadImPaket);
                }
                gruppen.Remove(l[0].PfadImPaket);
                l[0].PfadImPaket = "";
                if (gruppen.TryGetValue("", out var w))
                    w.Dateien.AddRange(l[0].Dateien);
                else
                    gruppen[""] = l[0];
            }
            foreach (var t in gruppen.Values)
            {
                var gleich = t.Dateien.GroupBy(d => d.Nach, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
                if (gleich != null)
                    throw PaketInhalt.Boese(T.X("Zwei Dateien wollen an dieselbe Stelle", "two files want the same place"), gleich.Key);
                t.Name =
                    t.PfadImPaket == "" || gruppen.Count == 1 && t.PfadImPaket.IndexOf("mods/", StringComparison.OrdinalIgnoreCase) < 0
                        ? Versionen.OhneVersion(p.Titel)
                        : Datei(t.PfadImPaket);
                t.Version = Versionen.AusText(p.Titel) ?? "";
                t.Id = QuellenWahl.Id(
                    "paket:" + Versionen.Muster(p.Titel ?? "paket") + (t.PfadImPaket == "" ? "" : "/" + t.PfadImPaket.ToLowerInvariant())
                );
                b.Teile.Add(t);
            }
        }

        static bool Dll32(PaketInhalt p, Eintrag e)
        {
            if (e.Groesse < 256)
                return false;
            var k = p.Anfang(e, 4096);
            if (k[0] != 'M' || k[1] != 'Z')
                return false;
            int o = BitConverter.ToInt32(k, 0x3C);
            return o > 0 && o < k.Length - 6 && k[o] == 'P' && k[o + 1] == 'E' && BitConverter.ToUInt16(k, o + 4) == 0x14C;
        }

        static void Doppelte(Paketbefund b)
        {
            foreach (
                var g in b
                    .Teile.Where(t => t.Art == PaketArt.GearMod)
                    .GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
            )
            {
                b.Auswahl = true;
                foreach (var t in g)
                    t.Name += " (" + (t.PfadImPaket == "" ? "/" : t.PfadImPaket) + ")";
            }
            var ziele = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in b.Teile.Where(t => t.Art != PaketArt.GearMod))
            foreach (var d in t.Dateien)
                if (!ziele.Add(d.Nach))
                    b.Auswahl = true;
        }

        public static string GearSatz =>
            T.X("Braucht Sacred Gear, das in diesem Spiel fehlt.", "Needs Sacred Gear, which this game does not have.");
        public static string ErsetztSatz => T.X("Ersetzt vorhandene Dateien: ", "Replaces existing files: ");

        public static bool IstDll(string name) => Dlls.Contains(Endung(name));

        public static bool IstProgramm(string name) => Programme.Contains(Endung(name));

        static void Warnen(Paketbefund b, PaketInhalt p, Spielordner s, PaketTeil t)
        {
            t.Dateien = t.Dateien.OrderBy(d => d.Nach, StringComparer.OrdinalIgnoreCase).ToList();
            if (t.Art == PaketArt.GearMod)
            {
                if (s.Ordner != null && !File.Exists(Path.Combine(s.Ordner, "SacredGear.dll")))
                    t.Warnungen.Add(GearSatz);
                if (t.Test)
                    t.Warnungen.Add(T.X("Das ist ein Testmod für Entwickler.", "This is a test mod for developers."));
                return;
            }
            t.Ersetzt = t.Dateien.Select(d => d.Nach).Where(s.Vorhanden).ToList();
            var dll = t.Dateien.Where(d => Dlls.Contains(Endung(d.Nach))).ToList();
            if (dll.Count > 0)
                t.Warnungen.Add(
                    T.X(
                        "Enthält ein fremdes Programm, das im Spiel mitläuft und alles darf, was du am PC darfst: ",
                        "Contains someone else's program that runs inside the game and may do anything you can do on this PC: "
                    )
                        + Liste(dll.Select(d => d.Nach))
                        + T.X(". Nur einbauen, wenn du dem Autor vertraust.", ". Only install it if you trust the author.")
                );
            var dd = dll.FirstOrDefault(d => d.Nach.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase));
            if (dd != null && s.Ordner != null && Spiel.Info(s.Ordner).Bild != null && !IstBild(p, dd))
                t.Warnungen.Add(
                    T.X(
                        "Ersetzt SacredBild. Danach laufen SacredBild und alle Gear-Mods nicht mehr.",
                        "Replaces SacredBild. After that SacredBild and all Gear mods stop working."
                    )
                );
            if (t.Ersetzt.Count > 0)
                t.Warnungen.Add(ErsetztSatz + Liste(t.Ersetzt, 6) + ".");
            if (t.Dateien.Any(d => d.Nach.EndsWith("/global.res", StringComparison.OrdinalIgnoreCase)))
                t.Warnungen.Add(
                    T.X(
                        "Tauscht alle Texte des Spiels aus. Die Sprache kann sich ändern.",
                        "Swaps all texts of the game. The language may change."
                    )
                );
        }

        static bool IstBild(PaketInhalt p, PaketDatei d)
        {
            if (d.Groesse > 32 << 20)
                return false;
            var roh = p.Lesen(p.Eintraege.First(e => e.Name == d.Von), 32 << 20);
            var such = Encoding.Unicode.GetBytes("SacredBild");
            for (int i = 0; i <= roh.Length - such.Length; i++)
            {
                if (roh[i] != such[0])
                    continue;
                int k = 1;
                while (k < such.Length && roh[i + k] == such[k])
                    k++;
                if (k == such.Length)
                    return true;
            }
            return false;
        }

        static void Zusammenfassen(Paketbefund b, Spielordner s)
        {
            List<string> Namen(Grund g) =>
                b.Ausgelassen.Where(a => a.Grund == g).Select(a => Datei(a.Datei)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            void Sag(Grund g, Func<string, string> satz)
            {
                var n = Namen(g);
                if (n.Count > 0)
                    b.Warnungen.Add(satz(Liste(n)));
            }
            Sag(Grund.Programm, n =>
                T.X(
                    "Nicht eingebaut, weil es Programme oder Skripte sind: "
                        + n
                        + ". Die Zentrale startet sie nie. Wenn du sie brauchst und dem Autor vertraust: Spielstände sichern, Paket selbst entpacken und nach der Anleitung des Autors vorgehen.",
                    "Not installed because they are programs or scripts: "
                        + n
                        + ". This program never runs them. If you need them and trust the author: back up your saves, unpack the package yourself and follow the author's instructions."
                )
            );
            Sag(Grund.Geschuetzt, n =>
                T.X(
                    "Bleibt unberührt: " + n + ". Deine Einstellungen, deine Spielstände und sich selbst überschreibt dieses Programm nie.",
                    "Left alone: " + n + ". This program never overwrites your settings, your saves or itself."
                )
            );
            Sag(Grund.Behalten, n => T.X("Deine vorhandene Fassung bleibt: " + n + ".", "Your existing version stays: " + n + "."));
            Sag(Grund.Archiv, n =>
                T.X(
                    "Im Paket steckt noch ein Paket: " + n + ". Entpacke es und zieh das innere Paket ins Fenster.",
                    "There is another package inside: " + n + ". Unpack it and drop the inner one here."
                )
            );
            Sag(Grund.FalscheDll, n =>
                T.X(
                    "Passt nicht zu Sacred (kein 32-Bit-Programmteil): " + n + ".",
                    "Does not fit Sacred (not a 32-bit library): " + n + "."
                )
            );
            Sag(Grund.Unklar, n =>
                T.X("Unbekannt und deshalb nicht eingebaut: " + n + ".", "Unknown and therefore not installed: " + n + ".")
            );
            if (b.Auswahl)
                b.Warnungen.Add(
                    T.X(
                        "Im Paket liegen mehrere Fassungen für dieselbe Stelle. Such dir eine aus.",
                        "The package holds several versions for the same place. Pick one."
                    )
                );
            if (b.Teile.Count == 0)
                b.Hindernis =
                    Namen(Grund.Programm).Count > 0
                        ? T.X(
                            "Hier gibt es nur Programme zum Selbststarten, nichts zum Einbauen.",
                            "There are only programs to run yourself, nothing to install."
                        )
                    : Namen(Grund.Archiv).Count > 0
                        ? T.X("Das eigentliche Paket steckt noch in diesem Paket.", "The real package is still inside this one.")
                    : Namen(Grund.Geschuetzt).Count > 0
                        ? T.X(
                            "Hier sind nur Spielstände oder Einstellungen. Die baut die Zentrale nicht ein.",
                            "There are only saves or settings. This program does not install those."
                        )
                    : T.X(
                        "Darin ist nichts, was die Zentrale für Sacred Gold erkennt.",
                        "There is nothing in it that this program recognises for Sacred Gold."
                    );
        }

        public static void Auspacken(
            string pfad,
            PaketTeil teil,
            string zielOrdner,
            Action<double> fortschritt = null,
            CancellationToken ct = default(CancellationToken)
        )
        {
            using (var p = PaketInhalt.Oeffnen(pfad, ct))
            {
                var nach = p.Eintraege.ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);
                long fertig = 0,
                    ganz = Math.Max(1, teil.Groesse);
                var wurzel = Path.GetFullPath(zielOrdner).TrimEnd('\\') + "\\";
                if (new DriveInfo(Path.GetPathRoot(wurzel)).AvailableFreeSpace < ganz + (64L << 20))
                    throw new HinweisFehler(T.X("Auf der Platte ist zu wenig Platz.", "There is not enough free disk space."));
                foreach (var d in teil.Dateien)
                {
                    ct.ThrowIfCancellationRequested();
                    if (!nach.TryGetValue(d.Von, out var e) || e.Groesse != d.Groesse)
                        throw new HinweisFehler(
                            T.X(
                                "Das Paket hat sich seit der Prüfung geändert. Bitte noch einmal prüfen.",
                                "The package has changed since it was checked. Please check it again."
                            )
                        );
                    var sauber = PaketInhalt.Sauber(d.Nach);
                    var z = Path.GetFullPath(Path.Combine(wurzel, sauber.Replace('/', '\\')));
                    if (sauber != d.Nach || !z.StartsWith(wurzel, StringComparison.OrdinalIgnoreCase))
                        throw PaketInhalt.Boese(
                            T.X("Ein Pfad führt aus dem Zielordner heraus", "a path leads out of the target folder"),
                            d.Nach
                        );
                    Directory.CreateDirectory(Path.GetDirectoryName(z));
                    using (var f = new FileStream(z, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        p.Kopieren(e, f, ct);
                    fertig += e.Groesse;
                    fortschritt?.Invoke((double)fertig / ganz);
                }
            }
        }

        public static List<PaketTeil> Passende(Paketbefund b, Angebot a)
        {
            if (a == null || a.Art != PaketArt.GearMod)
                return b.Teile;
            var l = b.Teile.Where(t => t.Id == a.Id).ToList();
            return l.Where(t => t.PfadImPaket == a.PfadImPaket).DefaultIfEmpty(l.FirstOrDefault()).Where(t => t != null).ToList();
        }

        public static List<PaketDatei> DateienFuer(string paket, string spiel)
        {
            var t = Pruefen(paket, spiel).Teile.Where(x => x.Art != PaketArt.GearMod).ToList();
            return t.Count == 1 ? t[0].Dateien : null;
        }

        public static string Kennung(PaketTeil t, Angebot herkunft, bool mehrere) =>
            t.Art == PaketArt.GearMod || herkunft == null ? t.Id
            : mehrere && t.PfadImPaket != "" ? QuellenWahl.Id("teil:" + herkunft.Id + "/" + Versionen.Muster(t.PfadImPaket))
            : QuellenWahl.Id(herkunft.Id);

        public static List<Angebot> InsLager(
            string pfad,
            IEnumerable<PaketTeil> teile,
            string lager,
            Angebot herkunft = null,
            Action<double> fortschritt = null,
            CancellationToken ct = default(CancellationToken)
        )
        {
            var l = teile.ToList();
            if (l.Count == 0)
                throw new HinweisFehler(T.X("Es ist nichts ausgewählt.", "Nothing is selected."));
            var ziele = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in l.SelectMany(t => t.Dateien))
                if (!ziele.Add(d.Nach))
                    throw new HinweisFehler(
                        T.X(
                            "Das passt nicht zusammen, beide wollen dieselbe Datei ersetzen: ",
                            "These do not go together, both want to replace the same file: "
                        ) + d.Nach
                    );
            long ganz = Math.Max(1, l.Sum(t => t.Groesse)),
                fertig = 0;
            Directory.CreateDirectory(lager);
            if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(lager))).AvailableFreeSpace < ganz + (64L << 20))
                throw new HinweisFehler(T.X("Auf der Platte ist zu wenig Platz.", "There is not enough free disk space."));
            var neu = Path.Combine(lager, Guid.NewGuid().ToString("N") + ".teil");
            try
            {
                using (var p = PaketInhalt.Oeffnen(pfad, ct))
                using (var f = new FileStream(neu, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var z = new System.IO.Compression.ZipArchive(f, System.IO.Compression.ZipArchiveMode.Create))
                {
                    var nach = p.Eintraege.ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);
                    foreach (var d in l.SelectMany(t => t.Dateien).OrderBy(d => d.Nach, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!nach.TryGetValue(d.Von, out var e) || e.Groesse != d.Groesse || PaketInhalt.Sauber(d.Nach) != d.Nach)
                            throw new HinweisFehler(
                                T.X(
                                    "Das Paket hat sich seit der Prüfung geändert. Bitte noch einmal prüfen.",
                                    "The package has changed since it was checked. Please check it again."
                                )
                            );

                        var x = z.CreateEntry(d.Nach, System.IO.Compression.CompressionLevel.Fastest);
                        x.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
                        using (var s = x.Open())
                            p.Kopieren(e, s, ct);
                        fertig += e.Groesse;
                        fortschritt?.Invoke((double)fertig / ganz);
                    }
                }
                var sha = Summen(neu).Item1;
                var ziel = Path.Combine(lager, sha + ".zip");
                if (File.Exists(ziel))
                    File.Delete(ziel);
                File.Move(neu, ziel);
                return l.Select(t =>
                    {
                        var a = t.AlsAngebot();
                        a.Sha256 = sha;
                        a.Lokal = ziel;
                        if (t.Art == PaketArt.GearMod)
                            a.PfadImPaket = "mods/" + t.Id;
                        else
                            a.Dateien = t
                                .Dateien.Select(d => new PaketDatei
                                {
                                    Von = d.Nach,
                                    Nach = d.Nach,
                                    Groesse = d.Groesse,
                                })
                                .ToList();
                        if (herkunft != null)
                        {
                            a.Seite = herkunft.Seite;
                            a.Datum = herkunft.Datum;
                            a.Aenderungen = herkunft.Aenderungen;
                            a.BildUrl = herkunft.BildUrl;
                            if (string.IsNullOrEmpty(a.Autor))
                                a.Autor = herkunft.Autor;
                            if (string.IsNullOrEmpty(a.Beschreibung))
                                a.Beschreibung = herkunft.Beschreibung;
                            if (t.Art != PaketArt.GearMod)
                            {
                                a.Id = Kennung(t, herkunft, l.Count > 1);
                                if (l.Count == 1 || t.PfadImPaket == "")
                                    a.Name = herkunft.Name ?? a.Name;
                                if (!string.IsNullOrEmpty(herkunft.Version))
                                    a.Version = herkunft.Version;
                            }
                        }
                        return a;
                    })
                    .ToList();
            }
            finally
            {
                try
                {
                    File.Delete(neu);
                }
                catch (IOException) { }
            }
        }

        public static Tuple<string, string> Summen(string pfad)
        {
            using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var s = SHA256.Create())
            using (var m = MD5.Create())
            {
                var b = new byte[1 << 17];
                int n;
                while ((n = f.Read(b, 0, b.Length)) > 0)
                {
                    s.TransformBlock(b, 0, n, null, 0);
                    m.TransformBlock(b, 0, n, null, 0);
                }
                s.TransformFinalBlock(b, 0, 0);
                m.TransformFinalBlock(b, 0, 0);
                string H(byte[] x) => string.Concat(x.Select(y => y.ToString("x2")));
                return Tuple.Create(H(s.Hash), H(m.Hash));
            }
        }
    }
}
