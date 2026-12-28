using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class Spielweise
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Text { get; set; } = "";
        public int Bild { get; set; } = -1;
        public List<ModEintrag> Mods { get; set; } = new List<ModEintrag>();
        public List<string> Reihenfolge { get; set; } = new List<string>();
        public DateTime Zeit { get; set; }

        public sealed class ModEintrag
        {
            public string Id { get; set; }
            public string Version { get; set; }
            public Dictionary<string, object> Einstellungen { get; set; }

            public bool AusCode { get; set; }
        }

        public bool Fest => Id.StartsWith("fest-");
        public IEnumerable<string> Ids => Mods.Select(m => m.Id);
    }

    public sealed class Gemerkt
    {
        public string Sprache { get; set; }
        public string Spielordner { get; set; }
        public List<Spielweise> Spielweisen { get; set; } = new List<Spielweise>();
        public Dictionary<string, string> Aktiv { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, object> Fenster { get; set; } = new Dictionary<string, object>();

        public List<string> Abgelehnt { get; set; } = new List<string>();

        public Dictionary<string, Spielweise> Grund { get; set; } = new Dictionary<string, Spielweise>();

        public List<string> Begonnen { get; set; } = new List<string>();

        public Dictionary<string, object> Programm { get; set; } = new Dictionary<string, object>();

        public bool Ja(string name, bool sonst) => Programm != null && Programm.TryGetValue(name, out var v) && v is bool b ? b : sonst;

        public string Wort(string name, string sonst) =>
            Programm != null && Programm.TryGetValue(name, out var v) && v is string s ? s : sonst;

        static string Pfad => Path.Combine(Ablage.Einstellungen, "zentrale.json");

        public static Gemerkt Lesen()
        {
            foreach (var p in new[] { Pfad, Pfad + ".vorher" })
                for (int i = 0; i < 5 && File.Exists(p); i++)
                    try
                    {
                        var g = Js.Als<Gemerkt>(Dateien.TextLesen(p));
                        if (g == null)
                            break;
                        g.Spielweisen = (g.Spielweisen ?? new List<Spielweise>()).Where(s => s?.Id != null && s.Name != null).ToList();
                        foreach (var s in g.Spielweisen)
                        {
                            s.Text = s.Text ?? "";
                            s.Mods = (s.Mods ?? new List<Spielweise.ModEintrag>()).Where(m => m?.Id != null).ToList();
                        }
                        g.Aktiv = g.Aktiv ?? new Dictionary<string, string>();
                        g.Fenster = g.Fenster ?? new Dictionary<string, object>();
                        g.Programm = g.Programm ?? new Dictionary<string, object>();
                        g.Abgelehnt = g.Abgelehnt ?? new List<string>();
                        g.Begonnen = g.Begonnen ?? new List<string>();
                        g.Grund = (g.Grund ?? new Dictionary<string, Spielweise>())
                            .Where(x => x.Value?.Mods != null)
                            .ToDictionary(x => x.Key, x => x.Value);
                        return g;
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        System.Threading.Thread.Sleep(120);
                    }
                    catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
                    {
                        break;
                    }
            return new Gemerkt();
        }

        public void Schreiben()
        {
            if (File.Exists(Pfad))
                try
                {
                    var alt = File.ReadAllBytes(Pfad);
                    bool heil;
                    try
                    {
                        heil = Js.Als<Gemerkt>(Dateien.Klartext(alt)) != null;
                    }
                    catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
                    {
                        heil = false;
                    }
                    Dateien.Schreiben(Pfad + (heil ? ".vorher" : ".kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")), alt);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            Dateien.Schreiben(Pfad, Js.Schreiben(this));
        }

        public static string Schluessel(string spiel) => Dateien.Normal(spiel).ToLowerInvariant();

        public string AktivIn(string spiel) => spiel != null && Aktiv.TryGetValue(Schluessel(spiel), out var a) ? a : null;

        public void AktivSetzen(string spiel, string id)
        {
            var k = Schluessel(spiel);
            if (id == null)
                Aktiv.Remove(k);
            else
                Aktiv[k] = id;
        }
    }

    public static class Spielweisen
    {
        static readonly string[] Klassisch = "sacred-theme ancaria-bugfix".Split(' ');
        static readonly string[] Bequem =
            "ancaria-menue ancaria-mods ancaria-album key-bindings better-saveload autosave item-compare improved-shops minimap town-portal buffwatch".Split(
                ' '
            );
        static readonly string[] Alles =
            "ancaria-arena ancaria-nachschub ancaria-schatten ancaria-questreihe ancaria-chronik art-bars beastmaster bounty lootfilter lootlog damagemeter sessiontracker shared-stash region-counter layout".Split(
                ' '
            );
        static readonly string[] Modder =
            "ancaria-menue ancaria-mods ancaria-lupe ancaria-platzieren key-bindings better-saveload layout sprite-browser".Split(' ');

        static readonly HashSet<string> NichtDabei = new HashSet<string>
        {
            "ancaria-lupe",
            "ancaria-platzieren",
            "ancaria-werkbank",
            "ancaria-start",
            "ancaria-zufall",
        };

        public static List<Spielweise> Feste(List<ModInfo> da)
        {
            Spielweise F(string id, string name, string text, int bild, IEnumerable<string> ids) =>
                new Spielweise
                {
                    Id = "fest-" + id,
                    Name = name,
                    Text = text,
                    Bild = bild,
                    Mods = ids.Distinct().Select(i => new Spielweise.ModEintrag { Id = i }).ToList(),
                };
            var werkstatt = da.Where(m => m.Id.StartsWith("ancaria-") && !m.Test && !NichtDabei.Contains(m.Id) && !m.Kaputt)
                .Select(m => m.Id);
            return new List<Spielweise>
            {
                F(
                    "klassisch",
                    T.X("Fast wie früher", "Like the old days"),
                    T.X(
                        "Nur bekannte Fehler sind behoben, sonst bleibt alles beim Alten.",
                        "Only known bugs are fixed, everything else stays as it was."
                    ),
                    0,
                    Klassisch
                ),
                F(
                    "bequem",
                    T.X("Bequem", "Comfortable"),
                    T.X(
                        "Automatisch speichern, Gegenstände vergleichen, Stadtportal und Minikarte.",
                        "Autosave, item comparison, town portal and a small map."
                    ),
                    1,
                    Klassisch.Concat(Bequem)
                ),
                F(
                    "alles",
                    T.X("Mit allem", "Everything"),
                    T.X(
                        "Dazu Arena, Kopfgelder, Tierbegleiter und mehr Kampfkunst-Leisten.",
                        "Adds the arena, bounties, animal companions and more combat art bars."
                    ),
                    2,
                    Klassisch.Concat(Bequem).Concat(Alles).Concat(werkstatt)
                ),
                F(
                    "modder",
                    T.X("Modder", "Modder"),
                    T.X(
                        "Lupe, Bilder-Katalog und Fenster-Editor. Wenig, was beim Testen stört.",
                        "Magnifier, picture catalog and layout editor for your own tests."
                    ),
                    3,
                    Klassisch.Concat(Modder)
                ),
            };
        }

        public static List<string> Fehlend(Spielweise w, List<ModInfo> da)
        {
            var l = new List<string>();
            ModListe.MitBedarf(w.Ids, da.Where(m => !m.Kaputt), l);
            return l;
        }

        public static HashSet<string> Ziel(Spielweise w, List<ModInfo> da) => ModListe.MitBedarf(w.Ids, da.Where(m => !m.Kaputt));

        public static int Abweichung(Spielweise w, List<ModInfo> da, GearZustand z)
        {
            var ziel = Ziel(w, da);
            var an = z.Angeschaltet(da);
            return ziel.Except(an).Count() + an.Except(ziel).Count();
        }

        public static Spielweise VomSpiel(string name, List<ModInfo> da, GearZustand z)
        {
            var an = z.Angeschaltet(da);
            return new Spielweise
            {
                Id = "eigen-" + Guid.NewGuid().ToString("N").Substring(0, 10),
                Name = name,
                Zeit = DateTime.Now,
                Reihenfolge = z.Reihenfolge,
                Mods = da.Where(m => an.Contains(m.Id))
                    .Select(m => new Spielweise.ModEintrag
                    {
                        Id = m.Id,
                        Version = m.Version,
                        Einstellungen = z.Einstellungen(m.Id),
                    })
                    .ToList(),
            };
        }

        public static Spielweise AusPaket(Paket p, string name) =>
            new Spielweise
            {
                Id = "eigen-" + Guid.NewGuid().ToString("N").Substring(0, 10),
                Name = name,
                Zeit = DateTime.Now,
                Reihenfolge = p.Reihenfolge,
                Mods = p
                    .Mods.Select(m => new Spielweise.ModEintrag
                    {
                        Id = m.Id,
                        Version = m.Version,
                        Einstellungen = m.Einstellungen,
                        AusCode = true,
                    })
                    .ToList(),
            };

        public static void Umstellen(Gemerkt g, Spielweise w, string spiel, List<ModInfo> da)
        {
            Spiel.MussAusSein(spiel);
            var k = Gemerkt.Schluessel(spiel);
            Aufheben(g, spiel, da);
            if (!w.Fest)
                GrundMerken(g, spiel, da);
            g.Schreiben();
            Anwenden(w, spiel, da, w.Fest && g.Grund.TryGetValue(k, out var grund) ? grund : null);
            if (w.Fest)
                g.Grund.Remove(k);
            if (!g.Begonnen.Contains(k))
                g.Begonnen.Add(k);
            g.AktivSetzen(spiel, w.Id);
            g.Schreiben();
        }

        public static Spielweise Speichern(Gemerkt g, string name, string spiel, List<ModInfo> da)
        {
            var w = VomSpiel(name, da, GearZustand.Lesen(spiel));
            GrundMerken(g, spiel, da);
            g.Spielweisen.Add(w);
            g.AktivSetzen(spiel, w.Id);
            g.Schreiben();
            return w;
        }

        static void GrundMerken(Gemerkt g, string spiel, List<ModInfo> da)
        {
            var k = Gemerkt.Schluessel(spiel);
            if (g.Grund.ContainsKey(k))
                return;
            var z = GearZustand.Lesen(spiel);
            g.Grund[k] = new Spielweise
            {
                Id = "grund",
                Name = "",
                Zeit = DateTime.Now,
                Reihenfolge = z.Reihenfolge,
                Mods = da.Where(m => !m.Kaputt)
                    .Select(m => new Spielweise.ModEintrag
                    {
                        Id = m.Id,
                        Version = m.Version,
                        Einstellungen = z.Einstellungen(m.Id),
                    })
                    .ToList(),
            };
        }

        public static void Anwenden(Spielweise w, string spiel, List<ModInfo> da, Spielweise grund = null)
        {
            Spiel.MussAusSein(spiel);
            var z = GearZustand.Lesen(spiel);
            z.Setzen(da, Ziel(w, da));
            var q = w.Fest ? grund : w;
            if (q != null)
            {
                foreach (var m in q.Mods)
                {
                    var i = da.FirstOrDefault(d => d.Id == m.Id && !d.Kaputt);
                    if (m.Einstellungen == null || i == null)
                        continue;
                    var neu = m.AusCode ? Paketcode.Angenommen(i, m.Einstellungen) : new Dictionary<string, object>(m.Einstellungen);
                    foreach (var e in z.Einstellungen(m.Id))
                        if (!neu.ContainsKey(e.Key) && (Paketcode.Privat(i, e.Key, e.Value) || m.Einstellungen.ContainsKey(e.Key)))
                            neu[e.Key] = e.Value;
                    z.EinstellungenSetzen(m.Id, neu);
                }
                z.Reihenfolge = q.Reihenfolge;
            }
            Directory.CreateDirectory(Path.Combine(spiel, "mods"));
            z.Schreiben(spiel);
            var nach = GearZustand.Lesen(spiel);
            if (!nach.Angeschaltet(da).SetEquals(Ziel(w, da)))
                throw new HinweisFehler(
                    T.X("Die Mod-Liste ließ sich nicht richtig schreiben.", "The mod list could not be written correctly.")
                );
        }

        public const string Vorige = "eigen-vorige",
            Anfang = "eigen-anfang";

        public static bool Automatisch(Spielweise w) => w.Id == Vorige || w.Id == Anfang;

        public static void Aufheben(Gemerkt g, string spiel, List<ModInfo> da)
        {
            var z = GearZustand.Lesen(spiel);
            if (!z.GabEs)
                return;
            var k = Gemerkt.Schluessel(spiel);
            var aktiv = g.Spielweisen.FirstOrDefault(s => s.Id == g.AktivIn(spiel));
            var jetzt = VomSpiel("", da, z);
            if (aktiv != null && !Automatisch(aktiv))
            {
                var weg = aktiv.Mods.Where(m => da.All(d => d.Id != m.Id)).ToList();
                aktiv.Mods = jetzt.Mods.Concat(weg).ToList();
                aktiv.Reihenfolge = jetzt.Reihenfolge;
                return;
            }
            if (jetzt.Mods.Count == 0 || aktiv != null && Abdruck(aktiv) == Abdruck(jetzt))
                return;
            if (
                aktiv == null
                && !g.Grund.ContainsKey(k)
                && Feste(da).Concat(g.Spielweisen.Where(s => s.Id != Vorige)).Any(s => Abweichung(s, da, z) == 0)
            )
                return;
            jetzt.Id = g.Begonnen.Contains(k) || g.Spielweisen.Any(s => s.Id == Anfang) ? Vorige : Anfang;
            g.Spielweisen.RemoveAll(s => s.Id == jetzt.Id);
            g.Spielweisen.Add(jetzt);
            Beschriften(g);
        }

        static string Abdruck(Spielweise w) =>
            string.Join(
                "\n",
                w.Mods.OrderBy(m => m.Id, StringComparer.Ordinal)
                    .Select(m =>
                        m.Id
                        + Js.Schreiben(
                            new SortedDictionary<string, object>(
                                m.Einstellungen ?? new Dictionary<string, object>(),
                                StringComparer.Ordinal
                            )
                        )
                    )
            )
            + "\n"
            + string.Join(" ", w.Reihenfolge ?? new List<string>());

        public static void Beschriften(Gemerkt g)
        {
            foreach (var w in g.Spielweisen.Where(Automatisch))
            {
                bool a = w.Id == Anfang;
                w.Name = a ? T.X("Wie am Anfang", "As it was at first") : T.X("Vorherige Auswahl", "Previous selection");
                w.Text = a
                    ? T.X(
                        "So war dein Spiel eingestellt, bevor du die Zentrale benutzt hast.",
                        "How your game was set up before you used this program."
                    )
                    : T.X("So war dein Spiel eingestellt, bevor du umgeschaltet hast.", "How your game was set up before you switched.");
            }
        }
    }

    public static class ModEinbau
    {
        public static string Quelle()
        {
            var o = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && o != null; i++)
            {
                var a = Path.Combine(o, "Ancaria-Mods");
                if (Directory.Exists(a))
                    return a;
                if (File.Exists(Path.Combine(o, "app", "Zentrale", "Zentrale.csproj")) && Directory.Exists(Path.Combine(o, "mods")))
                    return Path.Combine(o, "mods");
                o = Path.GetDirectoryName(o.TrimEnd('\\'));
            }
            return null;
        }

        static string Rueckweg(string spiel) => Path.Combine(spiel, "Ancaria-Rueckweg");

        public static void Einbauen(string spiel, ModInfo neu)
        {
            Spiel.MussAusSein(spiel);
            if (neu.Kaputt)
                throw new HinweisFehler(neu.Fehler);
            var mods = Path.Combine(spiel, "mods");
            Directory.CreateDirectory(mods);
            var alt = ModListe.Lesen(mods).FirstOrDefault(m => m.Id == neu.Id);
            var ziel = alt?.Pfad ?? Path.Combine(mods, neu.Id);
            var werk = Path.Combine(Rueckweg(spiel), "neu-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                Dateien.OrdnerKopieren(neu.Pfad, werk);
                if (alt != null)
                    DatenHolen(alt.Pfad, werk, false);
                else
                {
                    var fort = Entfernte(spiel, neu.Id).FirstOrDefault();
                    if (fort != null)
                        DatenHolen(fort, werk, false);
                }
                foreach (var d in Dateien.Alle(neu.Pfad))
                {
                    var a = new FileInfo(d.Value);
                    var b = new FileInfo(Path.Combine(werk, d.Key.Replace('/', '\\')));
                    if (!b.Exists || a.Length != b.Length)
                        throw new IOException(d.Key);
                }
                string weg = null;
                if (Directory.Exists(ziel))
                {
                    weg = Frei(Path.Combine(Rueckweg(spiel), neu.Id + " " + Rein(alt?.Version ?? "x") + " "));
                    Directory.Move(ziel, weg);
                }
                try
                {
                    Directory.Move(werk, ziel);
                }
                catch
                {
                    if (weg != null && !Directory.Exists(ziel))
                        Directory.Move(weg, ziel);
                    throw;
                }

                foreach (var x in Alte(spiel, neu.Id).Skip(3))
                    try
                    {
                        Directory.Delete(x, true);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new HinweisFehler(T.X("Der Mod ließ sich nicht einbauen: ", "The mod could not be installed: ") + e.Message, e);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(werk))
                        Directory.Delete(werk, true);
                }
                catch (Exception) { }
                Leeren(spiel);
            }
        }

        static string Frei(string vor)
        {
            for (var t = DateTime.Now; ; t = t.AddSeconds(1))
            {
                var p = vor + t.ToString("yyyy-MM-dd_HH-mm-ss");
                if (!Directory.Exists(p))
                    return p;
            }
        }

        static bool IstEigenes(string p) =>
            p.StartsWith("saves/")
            || p.StartsWith("save/")
            || p == "config.lua"
            || !p.Contains("/") && p.EndsWith(".json", StringComparison.OrdinalIgnoreCase);

        static void DatenHolen(string von, string nach, bool ersetzen)
        {
            foreach (var d in Dateien.Alle(von))
            {
                var z = Path.Combine(nach, d.Key.Replace('/', '\\'));
                if (!IstEigenes(d.Key) || !ersetzen && File.Exists(z))
                    continue;
                Directory.CreateDirectory(Path.GetDirectoryName(z));
                File.Copy(d.Value, z, true);
            }
        }

        static List<string> Entfernte(string spiel, string id) =>
            !Directory.Exists(Rueckweg(spiel))
                ? new List<string>()
                : Directory
                    .GetDirectories(Rueckweg(spiel), "entfernt " + id + " *")
                    .OrderByDescending(x => x, StringComparer.Ordinal)
                    .ToList();

        static string Rein(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_'));

        public static List<string> Alte(string spiel, string id) =>
            !Directory.Exists(Rueckweg(spiel)) || id.Equals("entfernt", StringComparison.OrdinalIgnoreCase)
                ? new List<string>()
                : Directory
                    .GetDirectories(Rueckweg(spiel), id + " *")
                    .Where(x => Regex.IsMatch(x, @" \d{4}-\d\d-\d\d_\d\d-\d\d-\d\d\z"))
                    .OrderByDescending(x => x.Substring(Math.Max(0, x.Length - 19)), StringComparer.Ordinal)
                    .ToList();

        public static string AlteVersion(string ordner)
        {
            var t = Path.GetFileName(ordner).Split(' ');
            return t.Length > 2 ? t[1] : "?";
        }

        public static string Zurueck(string spiel, ModInfo m)
        {
            Spiel.MussAusSein(spiel);
            var alte = Alte(spiel, m.Id).FirstOrDefault();
            Directory.CreateDirectory(Rueckweg(spiel));
            var weg = Frei(Path.Combine(Rueckweg(spiel), "entfernt " + m.Id + " "));
            try
            {
                Directory.Move(m.Pfad, weg);
                if (alte != null)
                    try
                    {
                        DatenHolen(weg, alte, true);
                        Directory.Move(alte, m.Pfad);
                    }
                    catch
                    {
                        Directory.Move(weg, m.Pfad);
                        throw;
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new HinweisFehler(T.X("Das hat nicht geklappt: ", "That did not work: ") + e.Message, e);
            }
            return alte == null ? null : AlteVersion(alte);
        }

        static void Leeren(string spiel)
        {
            try
            {
                var r = Rueckweg(spiel);
                if (Directory.Exists(r) && !Directory.EnumerateFileSystemEntries(r).Any())
                    Directory.Delete(r);
            }
            catch (IOException) { }
        }
    }
}
