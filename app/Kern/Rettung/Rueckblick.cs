using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public sealed class Merkzettel
    {
        public bool ProbelaufNachUpdate { get; set; } = true;
        public Dictionary<string, List<Spiellauf>> Laeufe { get; set; } = new Dictionary<string, List<Spiellauf>>();

        public List<string> Erledigt { get; set; } = new List<string>();
        static readonly object Schloss = new object();
        static string Pfad => Path.Combine(Ablage.Einstellungen, "rettung.json");

        public static Merkzettel Lesen()
        {
            lock (Schloss)
                try
                {
                    var m = File.Exists(Pfad) ? Js.Als<Merkzettel>(Dateien.TextLesen(Pfad)) : null;
                    if (m != null)
                    {
                        m.Laeufe = m.Laeufe ?? new Dictionary<string, List<Spiellauf>>();
                        m.Erledigt = m.Erledigt ?? new List<string>();
                        return m;
                    }
                }
                catch (Exception e)
                    when (e is IOException
                        || e is UnauthorizedAccessException
                        || e is ArgumentException
                        || e is FormatException
                        || e is InvalidOperationException
                    ) { }
            return new Merkzettel();
        }

        public static void Aendern(Action<Merkzettel> tu)
        {
            lock (Schloss)
                try
                {
                    var m = Lesen();
                    tu(m);
                    Dateien.Schreiben(Pfad, Js.Schreiben(m));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }

    public sealed class Spiellauf
    {
        DateTime start;
        DateTime? ende;

        static DateTime Ort(DateTime t) => t.Kind == DateTimeKind.Utc ? t.ToLocalTime() : t;

        public DateTime Start
        {
            get => start;
            set => start = Ort(value);
        }
        public DateTime? Ende
        {
            get => ende;
            set => ende = value is DateTime t ? Ort(t) : (DateTime?)null;
        }
        public long? Code { get; set; }
        public string Weise { get; set; }
        public bool? Gut { get; set; }
        public Dictionary<string, string> Mods { get; set; } = new Dictionary<string, string>();
    }

    public enum VorfallArt
    {
        Absturz,
        Haenger,
        ModFehler,
        Sofortweg,
    }

    public sealed class Vorfall
    {
        public VorfallArt Art;
        public DateTime Wann;
        public string Stelle,
            Abbild,
            Kennung;
        public TimeSpan Dauer;
        public bool OhneMods;
        public List<ModFehler> Fehler = new List<ModFehler>();
        public List<Aenderung> Geaendert = new List<Aenderung>();
        public Dictionary<string, string> Namen = new Dictionary<string, string>();

        public string Name(string id) => Namen.TryGetValue(id, out var n) ? n : id;

        string Nach =>
            Dauer.TotalSeconds < 5 ? ""
            : Dauer.TotalMinutes < 2
                ? T.X(" nach " + (int)Dauer.TotalSeconds + " Sekunden", " after " + (int)Dauer.TotalSeconds + " seconds")
            : T.X(" nach " + (int)Dauer.TotalMinutes + " Minuten", " after " + (int)Dauer.TotalMinutes + " minutes");
        public string Satz =>
            Art == VorfallArt.Sofortweg
                ? T.X(
                    "Dein letztes Spiel (" + Dateien.Wann(Wann) + ") war nach wenigen Sekunden wieder zu.",
                    "Your last game (" + Dateien.Wann(Wann) + ") closed again after a few seconds."
                )
            : Art == VorfallArt.Absturz
                ? T.X(
                    "Dein letztes Spiel (" + Dateien.Wann(Wann) + ") ist" + Nach + " abgestürzt.",
                    "Your last game (" + Dateien.Wann(Wann) + ") crashed" + Nach + "."
                )
            : Art == VorfallArt.Haenger
                ? T.X(
                    "Dein letztes Spiel (" + Dateien.Wann(Wann) + ") wurde nicht normal beendet. Vielleicht war es eingefroren.",
                    "Your last game (" + Dateien.Wann(Wann) + ") did not end normally. Maybe it was frozen."
                )
            : T.X("Beim letzten Spielen gab es Fehler: ", "There were errors when you last played: ") + Fehlersatz;
        string Fehlersatz =>
            string.Join(" ", Fehler.Take(2).Select(f => f.Satz(Name(f.Id))))
            + (
                Fehler.Count > 2
                    ? T.X(
                        " Und " + (Fehler.Count - 2) + (Fehler.Count == 3 ? " weiterer Mod." : " weitere Mods."),
                        " And " + (Fehler.Count - 2) + (Fehler.Count == 3 ? " more mod." : " more mods.")
                    )
                    : ""
            );

        public string Hinweis =>
            OhneMods ? T.X("Es war kein Mod an. An den Mods liegt es also nicht.", "No mod was on, so it is not the mods.")
            : Art != VorfallArt.ModFehler && Fehler.Count > 0
                ? T.X("Dabei fiel auf: ", "Also noticed: ") + Fehler[0].Satz(Name(Fehler[0].Id))
            : Art == VorfallArt.ModFehler || Geaendert.Count == 0 ? ""
            : Geaendert.Count == 1 ? Geaendert[0].Satz(Name(Geaendert[0].Id))
            : T.X(
                "Seit dem letzten Spiel ohne Absturz sind " + Geaendert.Count + " Mods neu oder anders.",
                Geaendert.Count + " mods are new or different since the last game without a crash."
            );
    }

    public enum AenderungArt
    {
        Neu,
        Aktualisiert,
        Einstellung,
    }

    public sealed class Aenderung
    {
        public string Id;
        public AenderungArt Art;

        public string Satz(string name) =>
            Art == AenderungArt.Neu ? T.X("Neu dabei war „" + name + "“.", "“" + name + "” was new.")
            : Art == AenderungArt.Aktualisiert ? T.X("Davor wurde „" + name + "“ aktualisiert.", "“" + name + "” was updated before that.")
            : T.X("Davor wurde bei „" + name + "“ etwas umgestellt.", "A setting of “" + name + "” was changed before that.");
    }

    public static class Rueckblick
    {
        static string Abdruck(ModInfo m, GearZustand z)
        {
            string s = m.Version;
            foreach (var n in new[] { "mod.lua", "main.lua" })
            {
                var f = new FileInfo(Path.Combine(m.Pfad, n));
                if (f.Exists)
                    s += "|" + f.Length + "." + f.LastWriteTimeUtc.Ticks;
            }
            return Dateien.Sha(System.Text.Encoding.UTF8.GetBytes(s)).Substring(0, 12)
                + "/"
                + Dateien
                    .Sha(
                        System.Text.Encoding.UTF8.GetBytes(
                            Js.Schreiben(new SortedDictionary<string, object>(z.Einstellungen(m.Id), StringComparer.Ordinal))
                        )
                    )
                    .Substring(0, 8);
        }

        static Dictionary<string, string> Abdruecke(string spiel)
        {
            try
            {
                var da = ModListe.VomSpiel(spiel);
                var z = GearZustand.Lesen(spiel);
                var an = z.Angeschaltet(da);
                return da.Where(m => an.Contains(m.Id)).ToDictionary(m => m.Id, m => Abdruck(m, z));
            }
            catch (HinweisFehler)
            {
                return new Dictionary<string, string>();
            }
        }

        public static void Gestartet(string spiel, string weise, Process p)
        {
            var start = DateTime.Now;
            var k = Gemerkt.Schluessel(spiel);
            var mods = Abdruecke(spiel);
            Merkzettel.Aendern(m =>
            {
                if (!m.Laeufe.TryGetValue(k, out var l))
                    m.Laeufe[k] = l = new List<Spiellauf>();
                Nachtragen(spiel, l);
                l.Add(
                    new Spiellauf
                    {
                        Start = start,
                        Weise = weise,
                        Mods = mods,
                    }
                );
                if (l.Count > 12)
                    l.RemoveRange(0, l.Count - 12);
            });
            if (p == null)
                return;
            new Thread(() =>
            {
                try
                {
                    void Fest(long? c) =>
                        Merkzettel.Aendern(m =>
                        {
                            var x = m.Laeufe.TryGetValue(k, out var l)
                                ? l.LastOrDefault(y => Math.Abs((y.Start - start).TotalSeconds) < 1.5)
                                : null;
                            if (x == null)
                                return;
                            x.Ende = c == null ? (DateTime?)null : DateTime.Now;
                            x.Code = c;
                            if (c == null)
                                x.Gut = null;
                            else if (x == l.Last())
                                Nachtragen(spiel, l);
                        });

                    for (Process neu = p; neu != null; )
                    {
                        p.WaitForExit();
                        Fest((uint)p.ExitCode);
                        neu = null;
                        if (p.ExitCode != 0 || (DateTime.Now - start).TotalSeconds > 20)
                            break;
                        for (int i = 0; i < 10 && neu == null; i++)
                        {
                            Thread.Sleep(500);
                            neu = Spiel.Prozess(spiel);
                        }
                        if (neu != null)
                        {
                            p.Dispose();
                            p = neu;
                            Fest(null);
                        }
                    }
                }
                catch (Exception e) when (e is Win32Exception || e is InvalidOperationException || e is NotSupportedException) { }
                finally
                {
                    p.Dispose();
                }
            })
            {
                IsBackground = true,
                Name = "Rueckblick",
            }.Start();
        }

        static void Nachtragen(string spiel, List<Spiellauf> l)
        {
            var x = l.LastOrDefault();
            if (x == null || x.Gut != null)
                return;
            var u = Urteil(spiel, x);
            if (u != null)
                x.Gut = u.Item1 == null;
        }

        sealed class Blatt
        {
            public DateTime Start,
                Ende;
            public string Text;
        }

        public static Func<string, string> Protokollordner = spiel => spiel;

        static Blatt Protokollblatt(string spiel, string name)
        {
            var p = Path.Combine(Protokollordner(spiel), name);
            if (!File.Exists(p))
                return null;
            var b = new Blatt { Text = Protokoll.Lesen(p), Ende = File.GetLastWriteTime(p) };
            var z = Regex.Matches(b.Text, @"(?m)^(\d\d:\d\d:\d\d)\.\d{3} \[");
            if (z.Count == 0)
                return null;
            var a = TimeSpan.Parse(z[0].Groups[1].Value, CultureInfo.InvariantCulture);
            var e = TimeSpan.Parse(z[z.Count - 1].Groups[1].Value, CultureInfo.InvariantCulture);
            var d = e - a;
            if (d < TimeSpan.Zero)
                d += TimeSpan.FromDays(1);
            b.Start = b.Ende - d;
            return b;
        }

        static Tuple<VorfallArt?, Blatt> Urteil(string spiel, Spiellauf x)
        {
            var b = new[] { "SacredBild.log", "SacredBild.prev.log", "SacredBild.old.log" }
                .Select(n => Protokollblatt(spiel, n))
                .FirstOrDefault(y => y != null && y.Start > x.Start.AddMinutes(-1) && y.Start < x.Start.AddMinutes(5));
            if (x.Code == null && b == null)
                return null;
            if (
                x.Code == 0
                && x.Ende is DateTime e
                && (e - x.Start).TotalSeconds < 8
                && (b == null || Protokoll.Absturz(b.Text) == null && b.Text.IndexOf("] Unloading", StringComparison.Ordinal) < 0)
            )
                return Tuple.Create((VorfallArt?)VorfallArt.Sofortweg, b);
            return Tuple.Create(Art(x.Code, b?.Text), b);
        }

        static VorfallArt? Art(long? code, string text) =>
            IstAbsturz(code) || Protokoll.Absturz(text) != null ? VorfallArt.Absturz
            : code == 0 || code == null && Regex.IsMatch(text ?? "", @"(?m)\] Unloading\s*$") ? (VorfallArt?)null
            : VorfallArt.Haenger;

        public static bool IstAbsturz(long? code) => code >= 0xC0000000 && code < 0xCFFFFFFF;

        public static Vorfall Letzter(string spiel)
        {
            if (spiel == null || Spiel.Laeuft(spiel))
                return null;
            var m = Merkzettel.Lesen();
            if (!m.Laeufe.TryGetValue(Gemerkt.Schluessel(spiel), out var l) || l.Count == 0)
                return null;
            var x = l.Last();
            var u = Urteil(spiel, x);
            if (u != null && x.Gut == null)
                Merkzettel.Aendern(n =>
                {
                    if (n.Laeufe.TryGetValue(Gemerkt.Schluessel(spiel), out var y) && y.Count > 0 && y.Last().Start == x.Start)
                        y.Last().Gut = u.Item1 == null;
                });

            var neuer = Protokollblatt(spiel, "SacredBild.log");
            if (neuer != null && neuer.Start > (x.Ende ?? x.Start.AddMinutes(5)).AddMinutes(1) && neuer.Text != u?.Item2?.Text)
                u = Tuple.Create(Art(null, neuer.Text), neuer);
            if (u == null)
                return null;
            var g = Protokollblatt(spiel, "SacredGear.log");
            var fehler = g != null && g.Start > x.Start.AddMinutes(-2) ? Protokoll.Fehler(g.Text) : new List<ModFehler>();
            var da = ModListe.VomSpiel(spiel);
            var v = new Vorfall
            {
                Wann = u.Item2?.Ende ?? x.Ende ?? x.Start,
                Fehler = fehler,
                Namen = da.ToDictionary(d => d.Id, d => d.Anzeigename),
            };
            if (u.Item2 != null)
                v.Dauer = u.Item2.Ende - u.Item2.Start;
            else if (x.Ende != null)
                v.Dauer = x.Ende.Value - x.Start;
            if (u.Item1 is VorfallArt art)
                v.Art = art;
            else
            {
                v.Art = VorfallArt.ModFehler;
                v.Fehler = fehler.Where(f => f.Schwer || f.Zahl >= 3).ToList();
                if (v.Fehler.Count == 0)
                    return null;
            }
            if (u.Item2 != null)
                v.Stelle = Protokoll.Absturz(u.Item2.Text);
            try
            {
                v.Abbild = Directory
                    .GetFiles(spiel, "SacredBild-crash-*.dmp")
                    .Where(d => File.GetLastWriteTime(d) > x.Start)
                    .OrderByDescending(File.GetLastWriteTime)
                    .FirstOrDefault();
            }
            catch (IOException) { }

            v.Kennung =
                v.Art == VorfallArt.ModFehler
                    ? "mod:"
                        + string.Join(",", v.Fehler.Select(f => f.Id + "@" + da.FirstOrDefault(d => d.Id == f.Id)?.Version + ":" + f.Art))
                    : "spiel:" + x.Start.ToString("s");
            if (m.Erledigt.Contains(v.Kennung))
                return null;
            v.Geaendert = Geaendert(l, x);
            v.OhneMods = x.Mods.Count == 0 && (g != null ? Protokoll.Geladen(g.Text).Count == 0 : Spiel.Info(spiel).Gear == null);
            return v;
        }

        public static void Erledigen(Vorfall v) =>
            Merkzettel.Aendern(m =>
            {
                if (!m.Erledigt.Contains(v.Kennung))
                    m.Erledigt.Add(v.Kennung);
                if (m.Erledigt.Count > 40)
                    m.Erledigt.RemoveRange(0, m.Erledigt.Count - 40);
            });

        const string Eigener = "ancaria-start";

        static List<Aenderung> Geaendert(List<Spiellauf> l, Spiellauf x)
        {
            var gut = l.Take(l.Count - 1).LastOrDefault(y => y.Gut == true && y.Mods.Count > 0);
            var r = new List<Aenderung>();
            if (gut == null || x.Mods.Count == 0)
                return r;
            foreach (var m in x.Mods.Where(y => y.Key != Eigener))
            {
                if (!gut.Mods.TryGetValue(m.Key, out var alt))
                    r.Add(new Aenderung { Id = m.Key, Art = AenderungArt.Neu });
                else if (alt.Split('/')[0] != m.Value.Split('/')[0])
                    r.Add(new Aenderung { Id = m.Key, Art = AenderungArt.Aktualisiert });
                else if (alt != m.Value)
                    r.Add(new Aenderung { Id = m.Key, Art = AenderungArt.Einstellung });
            }
            return r;
        }

        public static List<string> ZuletztGeaendert(string spiel, List<ModInfo> da, ICollection<string> an)
        {
            var m = Merkzettel.Lesen();
            if (m.Laeufe.TryGetValue(Gemerkt.Schluessel(spiel), out var l) && l.Count > 0)
            {
                var g = Geaendert(l, l.Last()).Where(a => an.Contains(a.Id)).ToList();
                if (g.Count > 0)
                    return g.Where(a => a.Art != AenderungArt.Einstellung || g.All(b => b.Art == AenderungArt.Einstellung))
                        .Select(a => a.Id)
                        .ToList();
            }
            var z = da.Where(d => d.Id != Eigener && an.Contains(d.Id) && !d.Kaputt)
                .Select(d => new
                {
                    d.Id,
                    t = new[] { "mod.lua", "main.lua" }
                        .Select(n => new FileInfo(Path.Combine(d.Pfad, n)))
                        .Where(f => f.Exists)
                        .Select(f => f.CreationTimeUtc > f.LastWriteTimeUtc ? f.CreationTimeUtc : f.LastWriteTimeUtc)
                        .DefaultIfEmpty()
                        .Max(),
                })
                .OrderByDescending(d => d.t)
                .ToList();
            return z.Count > 1 && (z[0].t - z[1].t).TotalMinutes > 10 && (DateTime.UtcNow - z[0].t).TotalDays < 30
                ? new List<string> { z[0].Id }
                : new List<string>();
        }
    }
}
