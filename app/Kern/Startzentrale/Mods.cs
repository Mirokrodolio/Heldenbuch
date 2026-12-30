using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class ModWert
    {
        public string Name;
        public double? Min,
            Max;
        public List<object> Wahl;
    }

    public sealed class ModInfo
    {
        public string Id,
            Name,
            Version = "",
            Autor = "",
            Text = "",
            Ordner,
            Pfad,
            Fehler;
        public bool VonSichAusAn = true,
            Automatik;
        public bool EinstellungenUnklar;
        public double Vorrang;
        public List<string> Braucht = new List<string>(),
            VertraegtNicht = new List<string>();
        public Dictionary<string, string> Einstellungsarten = new Dictionary<string, string>();
        public Dictionary<string, object> Vorgaben = new Dictionary<string, object>();
        public Dictionary<string, ModWert> Werte = new Dictionary<string, ModWert>();

        public string Wertname(string id) =>
            Werte.TryGetValue(id, out var w) ? Werkbank.Veroeffentlicher.Haelfte(w.Name, T.Deutsch) ?? id : null;

        public bool Kaputt => Fehler != null;

        public string Kurz => ModTexte.Kurz(Id) ?? Halb(Text);
        public string Anzeigename => ModTexte.Name(Id) ?? Halb(Name);

        string Halb(string s)
        {
            int i = Id.StartsWith("ancaria-") ? s.IndexOf(" / ", StringComparison.Ordinal) : -1;
            return i < 0 ? s : T.X(s.Substring(0, i), s.Substring(i + 3)).Trim();
        }

        public bool Test => Quellen.PaketPruefung.IstTest(Id);

        public string Speicher => SpeicherVon(Pfad);

        public static string SpeicherVon(string ordner)
        {
            if (ordner == null || Path.GetFileName(ordner.TrimEnd('\\', '/')).Equals("ancaria-start", StringComparison.OrdinalIgnoreCase))
                return null;
            var p = Path.Combine(ordner, "overlay.txt");
            try
            {
                if (File.Exists(p) && new FileInfo(p).Length < 1 << 20)
                    foreach (var z in Dateien.TextLesen(p).Split('\n'))
                    {
                        var m = Regex.Match(z, @"\A\s*saves\s*=\s*([^#]+)", RegexOptions.IgnoreCase);
                        if (!m.Success)
                            continue;
                        var o = m.Groups[1].Value.Trim().Trim('"').Replace('/', '\\').Trim('\\').Trim();
                        if (o != "" && !o.Contains("..") && o.IndexOfAny(Path.GetInvalidPathChars().Concat(":*?").ToArray()) < 0)
                            return o;
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }

        public static bool IdGut(string s) => s != null && s.Length <= 64 && Regex.IsMatch(s, @"\A[A-Za-z0-9_-]+\z");
    }

    public static class ModListe
    {
        public static List<ModInfo> Lesen(string modsOrdner)
        {
            var l = new List<ModInfo>();
            if (!Directory.Exists(modsOrdner))
                return l;
            foreach (var o in Directory.GetDirectories(modsOrdner).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(Path.Combine(o, "mod.lua")))
                    continue;
                var m = Einer(o);
                if (l.All(x => x.Id != m.Id))
                    l.Add(m);
            }
            return l.OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
        }

        public static List<ModInfo> VomSpiel(string spiel) => spiel == null ? new List<ModInfo>() : Lesen(Path.Combine(spiel, "mods"));

        public static ModInfo Einer(string ordner)
        {
            var name = Path.GetFileName(ordner.TrimEnd('\\', '/'));
            var m = new ModInfo
            {
                Id = name,
                Name = name,
                Ordner = name,
                Pfad = ordner,
            };
            try
            {
                var t = LuaTafel.Lesen(Dateien.TextLesen(Path.Combine(ordner, "mod.lua")));
                var id = t.Text("id");
                if (!ModInfo.IdGut(id))
                {
                    m.Fehler = T.X("mod.lua ohne gültige Kennung", "mod.lua without a valid id");
                    return m;
                }
                m.Id = id;
                m.Name = Einzeilig(t.Text("name") ?? id, 80);
                m.Version = Einzeilig(t.Text("version") ?? "0", 40);
                m.Autor = Einzeilig(t.Text("author") ?? "", 80);
                m.Text = Einzeilig(t.Text("description") ?? "", 1200);
                m.VonSichAusAn = t.Ja("enabled") != false;
                m.Automatik = t.Ja("automation") == true;
                m.Braucht = t.Texte("requires");
                m.VertraegtNicht = t.Texte("incompatible");
                if (Reborn.Streit.Contains(m.Id) && !m.VertraegtNicht.Contains(Reborn.Id))
                    m.VertraegtNicht.Add(Reborn.Id);
                if (t.Felder.TryGetValue("priority", out var v) && v is double d)
                    m.Vorrang = d;
                if (t.Felder.TryGetValue("settings", out var s) && s is LuaTafel st)
                    foreach (var x in st.Liste.OfType<LuaTafel>().Take(LuaTafel.Hoechstens))
                        if (x.Text("id") != null)
                        {
                            m.Einstellungsarten[x.Text("id")] = x.Text("type") ?? "bool";
                            if (x.Felder.TryGetValue("default", out var vg) && !(vg is LuaTafel))
                                m.Vorgaben[x.Text("id")] = vg;
                            object F(string n) => x.Felder.TryGetValue(n, out var fv) ? fv : null;
                            m.Werte[x.Text("id")] = new ModWert
                            {
                                Name = Einzeilig(x.Text("label") ?? "", 80),
                                Min = F("min") as double?,
                                Max = F("max") as double?,
                                Wahl = F("choices") is LuaTafel c
                                    ? c
                                        .Liste.Take(LuaTafel.Hoechstens)
                                        .Select(q =>
                                            q is LuaTafel p
                                                ? p.Felder.TryGetValue("value", out var pv)
                                                    ? pv
                                                    : null
                                                : q
                                        )
                                        .Where(q => q != null)
                                        .ToList()
                                    : null,
                            };
                        }
                m.EinstellungenUnklar =
                    t.Felder.TryGetValue("settings", out var su)
                    && (!(su is LuaTafel sl) || sl.Unklar || sl.Liste.Any(x => (x as LuaTafel)?.Text("id") == null));
            }
            catch (Exception e)
            {
                m.Fehler = T.X("mod.lua nicht lesbar: ", "mod.lua cannot be read: ") + e.Message;
            }
            return m;
        }

        static string Einzeilig(string s, int max)
        {
            if (s.Length > 8 * max)
                s = s.Substring(0, 8 * max);
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s.Length <= max ? s : s.Substring(0, max) + "…";
        }

        public static int Vergleiche(string a, string b)
        {
            string[] T1(string s) =>
                Regex.Replace(s ?? "", @"\A[vV](?=\d)", "").Split(new[] { '.', '-', '_', '+', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var x = T1(a);
            var y = T1(b);
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                var p = i < x.Length ? x[i] : "0";
                var q = i < y.Length ? y[i] : "0";
                bool pz = ulong.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var pn),
                    qz = ulong.TryParse(q, NumberStyles.None, CultureInfo.InvariantCulture, out var qn);
                int c =
                    pz && qz ? pn.CompareTo(qn)
                    : pz ? 1
                    : qz ? -1
                    : string.CompareOrdinal(p, q);
                if (c != 0)
                    return Math.Sign(c);
            }
            return 0;
        }

        public static HashSet<string> MitBedarf(IEnumerable<string> ids, IEnumerable<ModInfo> da, List<string> fehlt = null)
        {
            var nach = da.ToDictionary(m => m.Id);
            var an = new HashSet<string>();
            var offen = new Stack<string>(ids);
            while (offen.Count > 0)
            {
                var i = offen.Pop();
                if (an.Contains(i))
                    continue;
                if (!nach.TryGetValue(i, out var m))
                {
                    if (fehlt != null && !fehlt.Contains(i))
                        fehlt.Add(i);
                    continue;
                }
                an.Add(i);
                foreach (var b in m.Braucht)
                    offen.Push(b);
            }
            return an;
        }

        public static List<ModInfo> Abhaengige(string id, IEnumerable<ModInfo> da, ICollection<string> an)
        {
            var raus = new List<ModInfo>();
            var weg = new HashSet<string> { id };
            bool mehr = true;
            while (mehr)
            {
                mehr = false;
                foreach (var m in da)
                    if (an.Contains(m.Id) && !weg.Contains(m.Id) && m.Braucht.Any(weg.Contains))
                    {
                        weg.Add(m.Id);
                        raus.Add(m);
                        mehr = true;
                    }
            }
            return raus;
        }

        public static bool Vertragen(ModInfo a, ModInfo b) => !a.VertraegtNicht.Contains(b.Id) && !b.VertraegtNicht.Contains(a.Id);
    }

    public sealed class GearZustand
    {
        public readonly Dictionary<string, object> Alles;
        public readonly bool GabEs;

        GearZustand(Dictionary<string, object> a, bool da)
        {
            Alles = a;
            GabEs = da;
            if (Alles.Tafel("mods") == null)
                Alles["mods"] = new Dictionary<string, object>();
            if (!Alles.ContainsKey("version"))
                Alles["version"] = 1;
        }

        public static string Pfad(string spiel) => Path.Combine(spiel, "mods", "gear_mods.json");

        public static GearZustand Lesen(string spiel)
        {
            var p = Pfad(spiel);
            if (!File.Exists(p))
                return new GearZustand(new Dictionary<string, object>(), false);
            try
            {
                return AusText(Dateien.TextLesen(p));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new GesperrtFehler(
                    T.X(
                        "Die Mod-Liste des Spiels (mods\\gear_mods.json) lässt sich gerade nicht lesen. Vielleicht benutzt sie ein anderes Programm.",
                        "The game's mod list (mods\\gear_mods.json) cannot be read right now. Another program may be using it."
                    ),
                    e
                );
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                throw new HinweisFehler(
                    T.X(
                        "Die Mod-Liste des Spiels (mods\\gear_mods.json) ist beschädigt. Die Zentrale fasst sie so nicht an.",
                        "The game's mod list (mods\\gear_mods.json) is damaged. This program will not touch it as it is."
                    ),
                    e
                );
            }
        }

        public static GearZustand AusText(string t) =>
            string.IsNullOrWhiteSpace(t) ? new GearZustand(new Dictionary<string, object>(), false) : new GearZustand(Js.Lesen(t), true);

        Dictionary<string, object> Mods => Alles.Tafel("mods");

        Dictionary<string, object> Eintrag(string id)
        {
            var e = Mods.Tafel(id);
            if (e == null)
                Mods[id] = e = new Dictionary<string, object>();
            return e;
        }

        public bool An(ModInfo m)
        {
            if (Mods.Tafel(m.Id) is Dictionary<string, object> e && e.TryGetValue("enabled", out var v) && v is bool b)
                return b;
            return GabEs ? m.VonSichAusAn : m.Id == "sacred-theme" || m.Id == "key-bindings" || m.Id == "better-saveload";
        }

        public HashSet<string> Angeschaltet(IEnumerable<ModInfo> da) =>
            new HashSet<string>(da.Where(m => !m.Kaputt && An(m)).Select(m => m.Id));

        public void Setzen(IEnumerable<ModInfo> da, ICollection<string> an)
        {
            foreach (var m in da.Where(m => !m.Kaputt))
                Eintrag(m.Id)["enabled"] = an.Contains(m.Id);
        }

        public Dictionary<string, object> Einstellungen(string id) => Mods.Tafel(id).Tafel("settings") ?? new Dictionary<string, object>();

        public void EinstellungenSetzen(string id, Dictionary<string, object> s)
        {
            var e = Eintrag(id);
            if (s == null || s.Count == 0)
                e.Remove("settings");
            else
                e["settings"] = s;
        }

        public List<string> Reihenfolge
        {
            get => Alles.Liste("order").OfType<string>().Distinct().ToList();
            set
            {
                if (value == null || value.Count == 0)
                    Alles.Remove("order");
                else
                    Alles["order"] = value.ToArray();
            }
        }

        public void Schreiben(string spiel)
        {
            Spiel.MussAusSein(spiel);
            Aufheben(spiel);
            Dateien.Schreiben(Pfad(spiel), Js.Schreiben(Alles));
            try
            {
                Aufheben(spiel);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            Grafikwahl.Modlader.Abgleichen(spiel);
        }

        static string Lager => Path.Combine(Ablage.Einstellungen, "Modlisten");

        static List<string> Aufgehoben(string spiel) =>
            !Directory.Exists(Lager)
                ? new List<string>()
                : Directory
                    .GetFiles(Lager, "gear_mods-*_" + Ablage.Kennung(spiel) + ".json")
                    .OrderByDescending(x => x, StringComparer.Ordinal)
                    .ToList();

        public static void Aufheben(string spiel)
        {
            var p = Pfad(spiel);
            if (!File.Exists(p))
                return;
            var jetzt = Dateien.Lesen(p);
            try
            {
                if (!AusText(Dateien.Klartext(jetzt)).GabEs)
                    return;
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                return;
            }
            var alte = Aufgehoben(spiel);
            if (alte.Count > 0 && File.ReadAllBytes(alte[0]).SequenceEqual(jetzt))
                return;
            Dateien.Schreiben(
                Path.Combine(
                    Lager,
                    "gear_mods-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + "_" + Ablage.Kennung(spiel) + ".json"
                ),
                jetzt
            );
            foreach (var x in alte.Skip(39))
                try
                {
                    File.Delete(x);
                }
                catch (IOException) { }
        }

        public static Tuple<string, DateTime> LetzteGute(string spiel)
        {
            bool Gut(string t)
            {
                try
                {
                    return AusText(t).GabEs;
                }
                catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
                {
                    return false;
                }
            }
            foreach (var x in Aufgehoben(spiel))
                try
                {
                    var t = Dateien.TextLesen(x);
                    if (Gut(t))
                        return Tuple.Create(
                            t,
                            DateTime.ParseExact(Path.GetFileName(x).Substring(10, 19), "yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)
                        );
                }
                catch (Exception e)
                    when (e is IOException || e is FormatException || e is ArgumentException || e is UnauthorizedAccessException) { }
            foreach (var s in Sicherungen.Alle().Where(s => s.Info != null && Dateien.Gleich(s.Info.Spielordner, spiel)))
            {
                var d = Sicherungen.Inhalt(s, "mods/gear_mods.json");
                if (d != null && Gut(Dateien.Klartext(d)))
                    return Tuple.Create(Dateien.Klartext(d), s.Info.Zeit);
            }
            return null;
        }

        public static void Retten(string spiel, string ersatz)
        {
            Beiseite(spiel);
            if (ersatz != null)
                Dateien.Schreiben(Pfad(spiel), ersatz);
        }

        public static string Beiseite(string spiel)
        {
            Spiel.MussAusSein(spiel);
            var p = Pfad(spiel);
            var z = p + ".kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Move(p, z);
            return z;
        }
    }
}
