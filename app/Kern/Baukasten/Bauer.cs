using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Dateien = Ancaria.Kern.Startzentrale.Dateien;

namespace Ancaria.Kern.Baukasten
{
    public sealed class Hinweis
    {
        public string Feld,
            Text;
        public string Satz;

        public override string ToString() => Text;
    }

    public sealed class Fertig
    {
        public string Id,
            Name;
        public SortedDictionary<string, string> Dateien;
        public Dictionary<string, byte[]> Binaer = new Dictionary<string, byte[]>();
    }

    public static class Bauer
    {
        public const string Merkzettel = "baukasten.json";
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public static Vorlage Vorlage(string id) =>
            Vorlagen.Alle().FirstOrDefault(v => v.Id == id)
            ?? throw new InvalidOperationException(T.X("Diese Vorlage gibt es nicht: ", "There is no such template: ") + id);

        public static Werte Vorgaben(Vorlage v)
        {
            var w = new Werte();
            foreach (var f in v.AlleFelder())
                if (f.Art == Feldart.Liste)
                    w.Liste(f.Id);
                else
                    w[f.Id] = f.Vorgabe;
            return w;
        }

        public static Dictionary<string, string> NeueZeile(Feld liste) => liste.Unterfelder.ToDictionary(u => u.Id, u => u.Vorgabe);

        public static bool Sichtbar(Feld f, Werte w) =>
            string.IsNullOrEmpty(f.Nur)
            || f.Nur.Split('|')
                .Any(o =>
                    o.Split('&')
                        .All(u =>
                        {
                            var p = u.Split('=', '>');
                            return p.Length == 1 ? w[p[0]] != "" || w.Listen.TryGetValue(p[0], out var l) && l.Count > 0
                                : u.Contains(">") ? w.Zahl(p[0]) > double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture)
                                : w[p[0]] == p[1];
                        })
                );

        public static string Modname(Vorlage v, Werte w)
        {
            foreach (var f in new[] { "modname", "name", T.Deutsch ? "titel" : "titel_en", T.Deutsch ? "titel_en" : "titel" })
                if (w[f].Trim() != "")
                    return w[f].Trim();
            if (v.Id == "gegenstand")
            {
                var n = w.An("set")
                    ? (
                        T.Deutsch && w["setname"].Trim() != "" ? w["setname"]
                        : w["setname_en"].Trim() != "" ? w["setname_en"]
                        : w["setname"]
                    ).Trim()
                    : "";
                if (n == "" && w.Liste("teile").Count > 0)
                    n = Eigenstueck.Name(w.Liste("teile")[0], T.Deutsch);
                if (n != "")
                    return n;
            }
            return v.Titel;
        }

        public static string Kennung(string name)
        {
            string s = (name ?? "").ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
            s = Regex.Replace(Spieldaten.Glatt(s), @"[^a-z0-9]+", "-").Trim('-');
            if (s.Length > 40)
                s = s.Substring(0, 40).Trim('-');
            if (Regex.IsMatch(s, @"^(con|prn|aux|nul|com\d|lpt\d|gear-.*)$"))
                s += "-mod";
            return s.Length == 0 ? "mein-mod" : s;
        }

        public static List<Hinweis> Pruefe(Vorlage v, Werte w, Spieldaten d)
        {
            var h = new List<Hinweis>();
            foreach (var f in v.AlleFelder())
            {
                if (!Sichtbar(f, w))
                    continue;
                if (f.Art != Feldart.Liste)
                {
                    Eins(f, w[f.Id], f.Id, d, h);
                    continue;
                }
                int n = 0;
                foreach (var z in w.Liste(f.Id))
                {
                    n++;
                    if (Uebergehen(v, f, z))
                        continue;
                    foreach (var u in f.Unterfelder)
                        if (u.Gilt(z))
                            Eins(u, z.TryGetValue(u.Id, out var s) ? s : "", f.Id + "#" + n + "." + u.Id, d, h);
                }
            }
            if (v.Id == "quest")
                Questvorlage.Pruefe(w, h);
            if (v.Id == "gegenstand")
                Stueckvorlage.Pruefe(w, d, h);
            void Leer(string feld, string text)
            {
                var f = v.Felder.First(x => x.Id == feld);
                if (w.Liste(feld).All(z => Uebergehen(v, f, z)))
                    h.Add(
                        new Hinweis
                        {
                            Feld = feld,
                            Text = text,
                            Satz = text,
                        }
                    );
            }
            if (v.Id == "text")
                Leer("texte", T.X("Such dir mindestens einen Text aus.", "Pick at least one text."));
            if (v.Id == "reisepunkt")
                Leer("orte", T.X("Klick auf die Karte, wohin man reisen soll.", "Click the map where people should travel to."));
            if (v.Id == "aufstellen")
                Leer("figuren", T.X("Klick auf die Karte und stell jemanden hin.", "Click the map and place someone."));
            if (v.Id == "beute" && w["wer"] == "bestimmte")
                Leer("gegner", T.X("Sag, welche Gegner gemeint sind.", "Say which enemies you mean."));
            if (v.Id == "beute" && w["ding"] == "" && w.Zahl("menge", 1) == 1 && w.Zahl("selten", 1) == 1)
                h.Add(
                    new Hinweis
                    {
                        Feld = "ding",
                        Text = T.X(
                            "So ändert sich nichts: Wähle einen Gegenstand oder ändere die Mengen.",
                            "Nothing would change: pick an item or change the amounts."
                        ),
                        Satz = T.X("Noch ändert sich nichts. Was soll fallen?", "Nothing changes yet. What should drop?"),
                    }
                );
            if (
                v.Id == "gegnerwerte"
                && w.Liste("gegner").All(z => Uebergehen(v, v.Felder[0], z))
                && w.Zahl("alle_leben", 1) == 1
                && w.Zahl("alle_schaden", 1) == 1
            )
                h.Add(
                    new Hinweis
                    {
                        Feld = "gegner",
                        Text = T.X(
                            "So ändert sich nichts: Wähle einen Gegner oder ändere die Werte für alle.",
                            "Nothing would change: pick an enemy or change the values for all."
                        ),
                        Satz = T.X(
                            "Noch ändert sich nichts. Welcher Gegner soll es sein?",
                            "Nothing changes yet. Which enemy should it be?"
                        ),
                    }
                );
            if (v.Id == "gespraech")
            {
                int knoepfe = w.Liste("fragen").Count + (w.Zahl("gold") > 0 || w["ding"] != "" ? 1 : 0) + 1,
                    n = 0;
                double platz =
                    knoepfe >= 5 ? 16
                    : knoepfe == 4 ? 20
                    : 99;
                foreach (var z in w.Liste("fragen"))
                {
                    n++;
                    double zuviel = (z.TryGetValue("frage", out var q) ? Breite(q.Trim()) : 0) - platz;
                    if (zuviel > 0)
                        h.Add(
                            new Hinweis
                            {
                                Feld = "fragen#" + n + ".frage",
                                Text = T.X(
                                    "Bei "
                                        + knoepfe
                                        + " Knöpfen in einer Reihe ist die Frage zu lang. Kürze sie um etwa "
                                        + Math.Ceiling(zuviel)
                                        + " Zeichen.",
                                    "With "
                                        + knoepfe
                                        + " buttons in a row the question is too long. Shorten it by about "
                                        + Math.Ceiling(zuviel)
                                        + " characters."
                                ),
                            }
                        );
                }
            }
            if (v.Id == "fenster")
            {
                int n = 0;
                foreach (var z in w.Liste("knoepfe"))
                {
                    n++;
                    z.TryGetValue("was", out var was);
                    z.TryGetValue("wert", out var t);
                    t = (t ?? "").Trim();
                    int hoch =
                        was == "gold" ? 1000000
                        : was == "tempo" ? 3600
                        : 0;
                    string text = null;
                    if (was == "meldung" && t == "")
                        text = T.X("Der Text der Meldung fehlt.", "The text of the message is missing.");
                    else if (hoch > 0 && t != "" && (!int.TryParse(t, out int zahl) || zahl < 1 || zahl > hoch))
                        text = T.X("Hier gehört eine ganze Zahl hin, 1 bis " + hoch + ".", "This needs a whole number, 1 to " + hoch + ".");
                    if (text != null)
                        h.Add(new Hinweis { Feld = "knoepfe#" + n + ".wert", Text = text });
                }
            }
            return h;
        }

        static bool Uebergehen(Vorlage v, Feld liste, Dictionary<string, string> z) =>
            (v.Id == "gegnerwerte" || v.Id == "beute" || v.Id == "haendler")
            && !(z.TryGetValue(liste.Unterfelder[0].Id, out var s) && !string.IsNullOrWhiteSpace(s));

        internal static double Breite(string s) =>
            s.Sum(c =>
                "mwMW".IndexOf(c) >= 0 ? 1.5
                : "iljtfrI.,!':; ".IndexOf(c) >= 0 ? 0.6
                : 1
            );

        static void Eins(Feld f, string s, string wo, Spieldaten d, List<Hinweis> h)
        {
            s = (s ?? "").Trim();
            void M(string de, string en) =>
                h.Add(new Hinweis { Feld = wo, Text = T.X("„" + f.Name + "“: " + de, "“" + f.Name + "”: " + en) });
            if (s == "")
            {
                if (f.Pflicht)
                    M("Hier fehlt noch etwas.", "Something is missing here.");
                else if (f.Art == Feldart.Zahl)
                    M("Hier fehlt eine Zahl.", "A number is missing here.");
                return;
            }
            switch (f.Art)
            {
                case Feldart.Text:
                case Feldart.Mehrzeilig:
                    if (s.Length > f.Laenge)
                        M("Zu lang, höchstens " + f.Laenge + " Zeichen.", "Too long, at most " + f.Laenge + " characters.");
                    break;
                case Feldart.Zahl:
                    if (
                        !double.TryParse(
                            s.Replace(',', '.'),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out double z
                        )
                    )
                        M("Bitte eine Zahl.", "A number, please.");
                    else if (!(z >= f.Min && z <= f.Max))
                        M("Erlaubt ist " + f.Min + " bis " + f.Max + ".", "Allowed: " + f.Min + " to " + f.Max + ".");
                    else if (f.Ganz && z != Math.Floor(z))
                        M("Bitte eine ganze Zahl.", "A whole number, please.");
                    break;
                case Feldart.Ort:
                    if (Ort.Lies(s) == null)
                        M(
                            "Das kann ich nicht als Ort lesen. Kopiere ihn mit der Modder-Lupe oder schreib: 163749, 152336, 0",
                            "I cannot read this as a place. Copy it with the modder's magnifier, or write: 163749, 152336, 0"
                        );
                    else if (d != null && Ort.Lies(s) is Ort o && o.Ebene == 0 && !d.Welt(o.X, o.Y))
                        M(
                            "Dort ist die Welt zu Ende. Such dir auf der Karte einen anderen Ort aus.",
                            "The world ends there. Pick another place on the map."
                        );
                    break;
                case Feldart.Kreatur:
                    if (!int.TryParse(s, out int k) || d != null && d.Kreatur(k) == null)
                        M("Diese Kreatur gibt es nicht.", "There is no such creature.");
                    break;
                case Feldart.Gegenstand:
                    if (!int.TryParse(s, out int g) || d != null && d.Gegenstand(g) == null)
                        M("Diesen Gegenstand gibt es nicht.", "There is no such item.");
                    break;
                case Feldart.Auswahl:
                    if (!f.Auswahl.Any(a => a.Key == s))
                        M("Unbekannte Auswahl: " + s, "Unknown choice: " + s);
                    break;
                case Feldart.Spieltext:
                    if (!Regex.IsMatch(s, @"^(n:\d+|k:[0-9a-fA-F]+)$"))
                        M("Bitte einen Text aus der Liste wählen.", "Please pick a text from the list.");
                    break;
            }
        }

        public static Fertig Erzeuge(Vorlage v, Werte w, Spieldaten d, bool deutsch, string kennung = null)
        {
            var h = Pruefe(v, w, d);
            if (h.Count > 0)
                throw new InvalidOperationException(string.Join("\n", h.Select(x => x.Text)));
            return ErzeugeRoh(v, w, d, deutsch, kennung);
        }

        static Fertig ErzeugeRoh(Vorlage v, Werte w, Spieldaten d, bool deutsch, string kennung)
        {
            string name = Modname(v, w),
                id = kennung ?? Kennung(name);
            var b = new Bau
            {
                W = w,
                D = d,
                De = deutsch,
                Id = id,
            };
            v.Fuellen(b);
            b.Dateien["main.lua"] = Lua.Baue(v.Lua, b.E, VorlagenLua.Teile, deutsch);
            if (b.Dateien["main.lua"].Contains("\nrequire 'schnellladen'"))
                b.Dateien["schnellladen.lua"] = Platzvorlage.Schnellladen();
            var m = new StringBuilder();
            string X(string de, string en) => deutsch ? de : en;
            m.Append(
                    X(
                        "-- Der Steckbrief des Mods. Das Spiel liest ihn zuerst und zeigt ihn mit F11.\n",
                        "-- The ID card of the mod. The game reads it first and shows it with F11.\n"
                    )
                )
                .Append("return {\n");
            m.Append("    id = ")
                .Append(Lua.Str(id))
                .Append(
                    X(
                        ",            -- Kennung, muss einmalig sein und bleibt immer gleich\n",
                        ",            -- must be unique and never changes\n"
                    )
                );
            m.Append("    name = ")
                .Append(Lua.Str(name))
                .Append(",\n    version = '0.1.0',\n    author = ")
                .Append(Lua.Str(Herkunft.Autorzeile(w, deutsch)))
                .Append(",\n    description = ")
                .Append(Lua.Str(b.Beschreibung ?? X(Beschreibung(v, true), Beschreibung(v, false))))
                .Append(",\n");
            var braucht = v.AlleFelder()
                .Where(f => f.Art == Feldart.Gegenstand)
                .SelectMany(f => w.Einzeln.TryGetValue(f.Id, out var e) ? new[] { e } : new string[0])
                .Concat(
                    v.Felder.Where(f => f.Art == Feldart.Liste)
                        .SelectMany(l =>
                            l.Unterfelder.Where(u => u.Art == Feldart.Gegenstand)
                                .SelectMany(u => w.Liste(l.Id).Select(z => z.TryGetValue(u.Id, out var e) ? e : ""))
                        )
                )
                .Select(s => int.TryParse(s, out int n) && Eigenstueck.Eigen(n) ? d?.Gegenstand(n)?.Mod : null)
                .Where(x => x != null && x != id)
                .Distinct()
                .ToList();
            if (braucht.Count > 0)
                m.Append("    requires = {")
                    .Append(string.Join(", ", braucht.Select(Lua.Str)))
                    .Append(
                        X("},      -- aus diesem Mod kommen deine eigenen Gegenstände\n", "},      -- your own items come from this mod\n")
                    );
            if (b.Einstellungen != null)
                m.Append(b.Einstellungen);
            if (v.Fenster)
                m.Append(
                    X(
                        "    recommended = {'sacred-theme'},      -- damit sieht das Fenster aus wie im Spiel, es geht aber auch ohne\n",
                        "    recommended = {'sacred-theme'},      -- makes the window look like the game; works without it, too\n"
                    )
                );
            if (b.TasteName != null)
                m.Append("    keys = {\n        {id = 'open', label = ")
                    .Append(Lua.Str(b.TasteName))
                    .Append(", default = ")
                    .Append(Lua.Str(w["taste"]))
                    .Append("},\n    },\n");
            m.Append("}\n");
            b.Dateien["mod.lua"] = m.ToString();
            return new Fertig
            {
                Id = id,
                Name = name,
                Dateien = b.Dateien,
                Binaer = b.Binaer,
            };
        }

        static string Beschreibung(Vorlage v, bool de) => T.In(de, () => Vorlage(v.Id).Satz);

        public static string Schreibe(string ziel, Vorlage v, Werte w, Fertig f, bool deutsch)
        {
            string o = Path.Combine(ziel, f.Id);
            Directory.CreateDirectory(o);
            var alt = Lies(o);
            var alles = f.Dateien.ToDictionary(p => p.Key, p => Utf8.GetBytes(p.Value));
            foreach (var p in f.Binaer)
                alles[p.Key] = p.Value;
            foreach (var p in alles)
            {
                string pfad = Path.Combine(o, p.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(pfad));
                if (File.Exists(pfad))
                {
                    var da = File.ReadAllBytes(pfad);
                    if (da.SequenceEqual(p.Value))
                        continue;
                    if (!f.Binaer.ContainsKey(p.Key) && (alt == null || !alt.Summen.TryGetValue(p.Key, out var s) || s != Summe(da)))
                        File.Copy(pfad, pfad + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".alt", true);
                }
                File.WriteAllBytes(pfad, p.Value);
            }

            if (alt != null)
                foreach (var s in alt.Summen.Keys.Where(k => !alles.ContainsKey(k) && Drin(k)))
                {
                    string pfad = Path.Combine(o, s);
                    if (File.Exists(pfad) && Summe(File.ReadAllBytes(pfad)) == alt.Summen[s])
                        File.Delete(pfad);
                }
            var j = new Dictionary<string, object>
            {
                ["hinweis"] = deutsch
                    ? "Merkzettel des Mod-Baukastens. Das Spiel braucht diese Datei nicht."
                    : "Notes of the mod builder. The game does not need this file.",
                ["vorlage"] = v.Id,
                ["sprache"] = deutsch ? "de" : "en",
                ["werte"] = w.Einzeln,
                ["listen"] = w.Listen,
                ["summen"] = alles.ToDictionary(p => p.Key, p => Summe(p.Value)),
            };
            Dateien.Schreiben(Path.Combine(o, Merkzettel), Huebsch(new JavaScriptSerializer().Serialize(j)));
            return o;
        }

        internal static bool Drin(string k) => !string.IsNullOrEmpty(k) && !Path.IsPathRooted(k) && !k.Contains("..") && k.IndexOf(':') < 0;

        static string Summe(byte[] s)
        {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").Substring(0, 16).ToLowerInvariant();
        }

        public sealed class Projekt
        {
            public string Ordner,
                Id,
                Vorlage,
                Name;
            public bool Deutsch;
            public Werte Werte;
            public Dictionary<string, string> Summen;
            public DateTime Zeit;
        }

        public static Projekt Lies(string ordner) => Lies(ordner, out _);

        public static Projekt Lies(string ordner, out bool kaputt)
        {
            kaputt = false;
            string f = Path.Combine(ordner, Merkzettel);
            if (!File.Exists(f))
                return null;
            try
            {
                var j = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(f, Utf8))
                    ?? throw new FormatException();
                var w = new Werte();
                Dictionary<string, object> D(string n) => j[n] as Dictionary<string, object> ?? throw new FormatException();
                foreach (var p in D("werte"))
                    w[p.Key] = Convert.ToString(p.Value);
                foreach (var p in D("listen"))
                foreach (Dictionary<string, object> z in ((System.Collections.IEnumerable)p.Value).Cast<Dictionary<string, object>>())
                    w.Liste(p.Key).Add(z.ToDictionary(x => x.Key, x => Convert.ToString(x.Value)));
                var pr = new Projekt
                {
                    Ordner = ordner,
                    Id = Path.GetFileName(ordner),
                    Vorlage = (string)j["vorlage"],
                    Deutsch = (string)j["sprache"] == "de",
                    Werte = w,
                    Zeit = File.GetLastWriteTime(f),
                    Summen = D("summen").ToDictionary(x => x.Key, x => Convert.ToString(x.Value)),
                };
                if (pr.Vorlage == null)
                    throw new FormatException();
                var v = Vorlagen.Alle().FirstOrDefault(x => x.Id == pr.Vorlage);
                if (v == null)
                    return null;
                pr.Name = Modname(v, w);
                if (v.Id == "quest")
                    Questvorlage.AusAlt(pr);
                if (v.Id == Platzvorlage.Id)
                    Platzvorlage.AusAlt(w);
                Ergaenzen(v, pr.Werte);
                if (v.Id == "quest")
                    Questvorlage.Kennungen(pr.Werte);
                return pr;
            }
            catch (Exception e)
            {
                kaputt = !(e is IOException || e is UnauthorizedAccessException);
                return null;
            }
        }

        static void Ergaenzen(Vorlage v, Werte w)
        {
            string Gut(Feld f, string x) =>
                f.Art == Feldart.Zahl
                    ? double.TryParse(
                        (x ?? "").Trim().Replace(',', '.'),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out _
                    )
                        ? x
                        : f.Vorgabe
                    : x ?? (f.Art == Feldart.Schalter || f.Art == Feldart.Auswahl ? f.Vorgabe : "");
            foreach (var f in v.AlleFelder())
                if (f.Art != Feldart.Liste)
                    w[f.Id] = Gut(f, w.Einzeln.TryGetValue(f.Id, out var x) ? x : null);
                else
                    foreach (var z in w.Liste(f.Id))
                    foreach (var u in f.Unterfelder)
                        z[u.Id] = Gut(u, z.TryGetValue(u.Id, out var y) ? y : null);
        }

        public static List<string> Kaputte(string ziel) =>
            !Directory.Exists(ziel)
                ? new List<string>()
                : Directory
                    .GetDirectories(ziel)
                    .Where(o =>
                    {
                        Lies(o, out bool k);
                        return k;
                    })
                    .ToList();

        public static bool Heile(string ordner, string zwilling)
        {
            Lies(ordner, out bool kaputt);
            if (!kaputt)
                return true;
            string f = Path.Combine(ordner, Merkzettel),
                weg = f + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".alt",
                tmp = Path.Combine(Path.GetTempPath(), "ancaria-" + Guid.NewGuid().ToString("N"));
            var gut = Directory
                .GetFiles(ordner, Merkzettel + ".*.alt")
                .OrderByDescending(x => x, StringComparer.Ordinal)
                .Concat(zwilling == null ? new string[0] : new[] { Path.Combine(zwilling, Merkzettel) })
                .Where(File.Exists)
                .Select(File.ReadAllBytes)
                .FirstOrDefault(b =>
                {
                    Directory.CreateDirectory(tmp);
                    try
                    {
                        File.WriteAllBytes(Path.Combine(tmp, Merkzettel), b);
                        return Lies(tmp) != null;
                    }
                    finally
                    {
                        Directory.Delete(tmp, true);
                    }
                });
            File.Copy(f, weg, true);
            if (gut != null)
                Dateien.Schreiben(f, gut);
            else
                File.Delete(f);
            return gut != null;
        }

        public static List<Projekt> Projekte(string ziel) =>
            !Directory.Exists(ziel)
                ? new List<Projekt>()
                : Directory.GetDirectories(ziel).Select(o => Lies(o)).Where(p => p != null).OrderByDescending(p => p.Zeit).ToList();

        public static bool VonHandGeaendert(Projekt p) =>
            p.Summen.Any(s =>
            {
                if (!Drin(s.Key))
                    return false;
                string f = Path.Combine(p.Ordner, s.Key);
                return File.Exists(f) && Summe(File.ReadAllBytes(f)) != s.Value;
            });

        public static string Ziel = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Ancaria-Werkstatt",
            "Mods"
        );

        public static string Rueckweg(string ziel) =>
            Path.Combine(Path.GetDirectoryName(Path.GetFullPath(ziel).TrimEnd('\\')), "Ancaria-Rueckweg");

        public static string FreieKennung(
            string ziel,
            string name,
            string spiel = null,
            bool quest = false,
            bool erhalten = false,
            string teilid = null
        )
        {
            var nummern = new List<KeyValuePair<string, int>>();
            if (quest)
                foreach (var o in new[] { ziel, string.IsNullOrEmpty(spiel) ? null : Path.Combine(spiel, "mods") })
                    if (o != null && Directory.Exists(o))
                        foreach (var d in Directory.GetDirectories(o))
                        {
                            var h = Path.Combine(d, "main.lua");
                            if (!File.Exists(h) || !Directory.Exists(Path.Combine(d, "scripts")))
                                continue;
                            try
                            {
                                var m = Regex.Match(File.ReadAllText(h), @"^\s*number = (\d{4}),", RegexOptions.Multiline);
                                if (m.Success)
                                    nummern.Add(new KeyValuePair<string, int>(Path.GetFileName(d), int.Parse(m.Groups[1].Value)));
                            }
                            catch (IOException) { }
                        }
            bool Belegt(string r)
            {
                if (nummern.Any(x => x.Value == Skriptsatz.Nummer(r) && !x.Key.Equals(r, StringComparison.OrdinalIgnoreCase)))
                    return true;
                if (Directory.Exists(Path.Combine(ziel, r)))
                    return true;
                var fort = Path.Combine(Rueckweg(ziel), r);
                if (Directory.Exists(fort) && (string.IsNullOrEmpty(teilid) || Lies(fort)?.Werte[Herkunft.Id] != teilid))
                    return true;
                if (string.IsNullOrEmpty(spiel))
                    return false;
                string m = Path.Combine(spiel, "mods", r);
                return Directory.Exists(m) && (erhalten || !File.Exists(Path.Combine(m, Merkzettel)));
            }
            string k = Kennung(name),
                e = k;
            for (int i = 2; Belegt(e); i++)
                e = k + "-" + i;
            return e;
        }

        public static string FreieTaste(string vorgabe, string ziel, string spiel)
        {
            var belegt = new HashSet<string>(Projekte(ziel).Select(p => p.Werte["taste"]), StringComparer.OrdinalIgnoreCase);
            string mods = string.IsNullOrEmpty(spiel) ? null : Path.Combine(spiel, "mods");
            if (mods != null && Directory.Exists(mods))
                foreach (var o in Directory.GetDirectories(mods))
                    try
                    {
                        string f = Path.Combine(o, "mod.lua");
                        if (File.Exists(f))
                            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"default\s*=\s*['""]([a-z0-9]+)['""]"))
                                belegt.Add(m.Groups[1].Value);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return belegt.Contains(vorgabe)
                ? Vorlagen.Tasten().Select(t => t.Key).FirstOrDefault(t => !belegt.Contains(t)) ?? vorgabe
                : vorgabe;
        }

        public static Fertig Vorschau(Vorlage v, Werte w, Spieldaten d, bool deutsch, string kennung, out List<Hinweis> fehlt)
        {
            fehlt = Pruefe(v, w, d);
            if (fehlt.Count == 0)
                return Erzeuge(v, w, d, deutsch, kennung);
            var k = w.Kopie();
            string Ersatz(Feld f)
            {
                switch (f.Art)
                {
                    case Feldart.Ort:
                        return "163749, 152336, 0";
                    case Feldart.Kreatur:
                        return "38";
                    case Feldart.Gegenstand:
                        return f.Pflicht ? "5145" : "";
                    case Feldart.Spieltext:
                        return "n:568";
                    case Feldart.Auswahl:
                        return f.Vorgabe;
                    case Feldart.Zahl:
                        return f.Vorgabe;
                    default:
                        return "...";
                }
            }
            foreach (var h in fehlt)
            {
                var m = Regex.Match(h.Feld, @"^(\w+)#(\d+)\.(\w+)$");
                if (m.Success && v.Id != "quest")
                {
                    var u = v.AlleFelder().First(f => f.Id == m.Groups[1].Value).Unterfelder.First(f => f.Id == m.Groups[3].Value);
                    var z = k.Liste(m.Groups[1].Value)[int.Parse(m.Groups[2].Value) - 1];
                    z[u.Id] = u.Id == "wert" && z["was"] != "meldung" ? "" : Ersatz(u);
                    continue;
                }
                if (v.Id == "quest")
                {
                    Questvorlage.Ersatz(k, h, m);
                    continue;
                }
                var e = v.AlleFelder().First(f => f.Id == h.Feld);
                if (e.Art == Feldart.Liste)
                {
                    if (k.Liste(e.Id).Count == 0)
                    {
                        var z = NeueZeile(e);
                        foreach (var u in e.Unterfelder)
                            if (u.Pflicht && z[u.Id] == "")
                                z[u.Id] = Ersatz(u);
                        k.Liste(e.Id).Add(z);
                    }
                }
                else if (Regex.IsMatch(h.Text, "^[„“]" + Regex.Escape(e.Name) + "[“”]: "))
                    k[e.Id] = Ersatz(e);
            }
            if (Pruefe(v, k, d).Any())
                return ErzeugeRoh(v, k, d, deutsch, kennung);
            return Erzeuge(v, k, d, deutsch, kennung);
        }

        static string Huebsch(string j)
        {
            var b = new StringBuilder();
            int t = 0;
            bool s = false;
            for (int i = 0; i < j.Length; i++)
            {
                char c = j[i];
                if (s && c == '\\')
                {
                    b.Append(c).Append(j[++i]);
                    continue;
                }
                if (c == '"')
                    s = !s;
                if (s)
                {
                    b.Append(c);
                    continue;
                }
                if (c == '{' || c == '[')
                {
                    b.Append(c);
                    if (i + 1 < j.Length && (j[i + 1] == '}' || j[i + 1] == ']'))
                    {
                        b.Append(j[++i]);
                        continue;
                    }
                    t++;
                    b.Append('\n').Append(' ', 2 * t);
                }
                else if (c == '}' || c == ']')
                {
                    t--;
                    b.Append('\n').Append(' ', 2 * t).Append(c);
                }
                else if (c == ',')
                    b.Append(c).Append('\n').Append(' ', 2 * t);
                else if (c == ':')
                    b.Append(": ");
                else
                    b.Append(c);
            }
            return b.Append('\n').ToString();
        }
    }
}
