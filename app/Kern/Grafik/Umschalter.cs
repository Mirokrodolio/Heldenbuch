using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public enum Bildart
    {
        Original,
        SacredBild,
        SacraAncaria,
    }

    public sealed class Bildlage
    {
        public Bildart? Aktiv;
        public string Fremd;
        public bool SacredBildDa;
        public string SacredBildVersion = "";
        public SacraStand Sacra;

        public bool SacraFehlt,
            NurLader;

        public bool Lader;

        public Bildart? Unterbrochen;
    }

    public static class Umschalter
    {
        public const string Ordner = "Ancaria-Grafik";
        const string Dll = "ddraw.dll",
            Ini = "SacredBild.ini";
        static readonly string[] Schalter = { Dll, "version.dll" };

        public sealed class Weggelegt
        {
            public string Sha { get; set; }
            public long Groesse { get; set; }
            public string Version { get; set; }
            public DateTime Zeit { get; set; }
        }

        sealed class Vorhaben
        {
            public string Ziel { get; set; }
        }

        static string G(string spiel, params string[] t) => Path.Combine(new[] { spiel, Ordner }.Concat(t).ToArray());

        static string Vermerk(string spiel) => G(spiel, "weggelegt.json");

        static string Wechsel(string spiel) => G(spiel, "wechsel.json");

        static string Lager(string spiel) => G(spiel, "SacredBild", Dll);

        static readonly Dictionary<string, Tuple<long, long, string>> gerechnet = new Dictionary<string, Tuple<long, long, string>>(
            StringComparer.OrdinalIgnoreCase
        );

        public static string Sha(string p, bool frisch = false)
        {
            var i = new FileInfo(p);
            if (!i.Exists)
                return null;
            lock (gerechnet)
                if (!frisch && gerechnet.TryGetValue(p, out var m) && m.Item1 == i.Length && m.Item2 == i.LastWriteTimeUtc.Ticks)
                    return m.Item3;
            string s;
            using (var h = SHA256.Create())
            using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20))
                s = string.Concat(h.ComputeHash(f).Select(b => b.ToString("x2")));
            lock (gerechnet)
                gerechnet[p] = Tuple.Create(i.Length, i.LastWriteTimeUtc.Ticks, s);
            return s;
        }

        static T Lies<T>(string p)
            where T : class
        {
            try
            {
                return File.Exists(p) ? Js.Als<T>(Dateien.TextLesen(p)) : null;
            }
            catch (Exception e)
                when (e is IOException
                    || e is UnauthorizedAccessException
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is FormatException
                )
            {
                return null;
            }
        }

        public static Weggelegt Beiseite(string spiel)
        {
            var p = Lager(spiel);
            if (!File.Exists(p))
                return null;
            var w = Lies<Weggelegt>(Vermerk(spiel));
            if (w != null)
                return w;
            var k = Ancaria.Kern.Grafik.Kennung(p);
            return k.Item3 ? new Weggelegt { Version = k.Item2, Groesse = new FileInfo(p).Length } : null;
        }

        public static Bildlage Lesen(string spiel)
        {
            var l = new Bildlage { Sacra = SacraStand.Lesen(spiel) };
            var p = Path.Combine(spiel, Dll);
            l.Lader = Modlader.Ist(p);
            bool da = !l.Lader && File.Exists(p);
            var k = da ? Ancaria.Kern.Grafik.Kennung(p) : null;
            var s = l.Sacra;
            var v = Lies<Vorhaben>(Wechsel(spiel));
            if (v?.Ziel != null && Enum.TryParse(v.Ziel, out Bildart z))
                l.Unterbrochen = z;
            var weg = Beiseite(spiel);
            if (weg != null)
            {
                l.SacredBildDa = true;
                l.SacredBildVersion = weg.Version ?? "";
            }
            if (s.Unlesbar)
                return l;
            if (s.VonHand)
            {
                l.Aktiv = da && k.Item3 ? Bildart.SacraAncaria : (Bildart?)null;
                return l;
            }
            if (s.Eingebaut)
            {
                var e = s.Schalter(Dll);
                bool wach = da && e?.Sha != null && Sha(p) == e.Sha;
                bool Weg1(string n) => !File.Exists(Path.Combine(spiel, n)) && !File.Exists(Path.Combine(spiel, n + SacraStand.Aus));
                l.SacraFehlt = !wach && !File.Exists(p + SacraStand.Aus);
                if (!l.SacraFehlt && s.Schalter(Schalter[1])?.Sha != null && Weg1(Schalter[1]))
                    l.SacraFehlt = l.NurLader = true;
                l.Aktiv =
                    wach ? Bildart.SacraAncaria
                    : !da ? Bildart.Original
                    : k.Item3 ? Bildart.SacredBild
                    : (Bildart?)null;
                if (da && !wach && !k.Item3)
                    l.Fremd = k.Item1;
                var a = SacraStand.Alt(spiel, Dll);
                if (l.Aktiv == Bildart.SacredBild)
                {
                    l.SacredBildDa = true;
                    l.SacredBildVersion = k.Item2;
                }
                else if (!l.SacredBildDa && e != null && e.GabEs && File.Exists(a))
                {
                    var ka = Ancaria.Kern.Grafik.Kennung(a);
                    if (ka.Item3)
                    {
                        l.SacredBildDa = true;
                        l.SacredBildVersion = ka.Item2;
                    }
                }
                return l;
            }
            if (!da)
                l.Aktiv = Bildart.Original;
            else if (k.Item3)
            {
                l.Aktiv = Bildart.SacredBild;
                l.SacredBildDa = true;
                l.SacredBildVersion = k.Item2;
            }
            else
                l.Fremd = k.Item1;
            return l;
        }

        public static IDisposable Allein(string spiel, int ms = 3000)
        {
            var m = new Mutex(false, @"Local\Ancaria-Einbau-" + Ablage.Kennung(spiel));
            bool da;
            try
            {
                da = m.WaitOne(ms);
            }
            catch (AbandonedMutexException)
            {
                da = true;
            }
            if (!da)
            {
                m.Dispose();
                throw new HinweisFehler(
                    T.X("Es wird gerade schon etwas eingebaut. Warte einen Moment.", "Something is already being installed. Wait a moment.")
                );
            }
            return new Riegel { M = m };
        }

        sealed class Riegel : IDisposable
        {
            public Mutex M;

            public void Dispose()
            {
                var m = M;
                M = null;
                if (m == null)
                    return;
                try
                {
                    m.ReleaseMutex();
                }
                catch (ApplicationException) { }
                m.Dispose();
            }
        }

        public static void Wechseln(string spiel, Bildart ziel, bool fremdweg = false) => Wechseln(spiel, ziel, fremdweg, false);

        static void Wechseln(string spiel, Bildart ziel, bool fremdweg, bool einrichter)
        {
            spiel = Dateien.Normal(spiel);
            if (!Spiel.Ordner(spiel))
                throw new HinweisFehler(T.X("Kein Spielordner gewählt.", "No game folder selected."));
            Spiel.MussAusSein(spiel);
            using (Allein(spiel))
            {
                Bildlage l = null;
                string platz = null;
                bool los = false,
                    wach = false;
                try
                {
                    l = Lesen(spiel);
                    if (l.Sacra.Unlesbar)
                        throw new HinweisFehler(
                            T.X(
                                "Die Notizen von Sacra Ancaria im Spielordner sind beschädigt. Öffne das Fenster von Sacra Ancaria und wähl dort Hilfe.",
                                "The notes of Sacra Ancaria in the game folder are damaged. Open the window of Sacra Ancaria and choose Help there."
                            )
                        );
                    if (l.Sacra.VonHand)
                        throw new HinweisFehler(
                            T.X(
                                "Sacra Ancaria wurde hier von Hand eingebaut. Das fasst die Zentrale nicht an.",
                                "Sacra Ancaria was put in by hand here. This program does not touch that."
                            )
                        );
                    if (l.Sacra.Phase == "switching" || l.Sacra.Phase == "removing")
                        throw new HinweisFehler(
                            T.X(
                                "Sacra Ancaria war gerade dabei, Dateien zu tauschen. Bring das erst zu Ende.",
                                "Sacra Ancaria was in the middle of swapping files. Finish that first."
                            )
                        );
                    if (l.Fremd != null && !fremdweg)
                        throw new HinweisFehler(
                            T.X(
                                "Im Spielordner liegt eine ddraw.dll von einem anderen Programm: ",
                                "The game folder has a ddraw.dll from another program: "
                            )
                                + l.Fremd
                                + T.X(". Die Zentrale fasst sie nicht an.", ". This program does not touch it.")
                        );
                    if (l.Aktiv == ziel && l.Unterbrochen == null)
                    {
                        if (ziel == Bildart.Original)
                            Modlader.Abgleichen(spiel);
                        return;
                    }
                    Geht(l, ziel, einrichter);
                    wach =
                        l.Fremd != null
                        && l.Sacra.Eingebaut
                        && l.Sacra.Schalter(Schalter[1])?.Sha is string v
                        && Sha(Path.Combine(spiel, Schalter[1])) == v;
                    los = true;
                    if (l.Fremd != null)
                        platz = Ancaria.Kern.Startzentrale.Beiseite.Legen(
                            spiel,
                            Ancaria.Kern.Startzentrale.Beiseite.Fremde(spiel, l.Fremd),
                            true
                        );
                    Umstellen(spiel, l, ziel);
                    if (platz != null)
                        Ancaria.Kern.Startzentrale.Beiseite.Fertig(spiel, platz);
                }
                catch (Exception e) when (los || e is IOException || e is UnauthorizedAccessException)
                {
                    var nun = los ? " " + Zurueckdrehen(spiel, l, platz, wach) : "";
                    int c = e.HResult & 0xFFFF;
                    if (e is UnauthorizedAccessException)
                        throw new HinweisFehler(
                            T.X(
                                "Windows lässt mich diese Dateien nicht ändern. Ist der Spielordner geschützt oder die Datei gerade offen?",
                                "Windows does not let me change these files. Is the game folder protected or the file open right now?"
                            )
                                + nun
                                + "\n\n"
                                + e.Message,
                            e
                        );
                    if (e is IOException)
                        throw new HinweisFehler(
                            (
                                c == 112 || c == 39
                                    ? T.X(
                                        "Auf dem Laufwerk ist kein Platz mehr. Mach etwas frei und versuch es noch einmal.",
                                        "There is no space left on the drive. Free some space and try again."
                                    )
                                    : T.X(
                                        "Eine Datei lässt sich gerade nicht ändern. Schließ das Spiel und andere Programme und versuch es noch einmal.",
                                        "A file cannot be changed right now. Close the game and other programs and try again."
                                    )
                            )
                                + nun
                                + "\n\n"
                                + e.Message,
                            e
                        );
                    if (e is HinweisFehler && nun.Trim() != "")
                        throw new HinweisFehler(e.Message + nun, e);
                    throw;
                }
            }
        }

        static void Geht(Bildlage l, Bildart ziel, bool einrichter)
        {
            if (ziel == Bildart.SacraAncaria && !l.Sacra.Eingebaut)
                throw new HinweisFehler(T.X("Sacra Ancaria ist noch nicht eingebaut.", "Sacra Ancaria is not installed yet."));
            if (l.Sacra.Eingebaut && l.Sacra.Schalter(Dll)?.Sha == null)
                throw new HinweisFehler(
                    T.X("Die Notizen von Sacra Ancaria sind unvollständig.", "The notes of Sacra Ancaria are incomplete.")
                );
            if (ziel == Bildart.SacredBild && !l.SacredBildDa)
                throw Fehlt();
            if (ziel == Bildart.SacraAncaria && l.SacraFehlt && !(einrichter && l.NurLader))
                throw new HinweisFehler(
                    T.X(
                        "Von Sacra Ancaria fehlen Dateien. „Prüfen und reparieren“ holt sie zurück.",
                        "Files of Sacra Ancaria are missing. “Check and repair” brings them back."
                    )
                );
        }

        static void Umstellen(string spiel, Bildlage l, Bildart ziel, bool zurueck = false)
        {
            Modlader.Weg(spiel);
            if (l.Sacra.Eingebaut)
                MitSacra(spiel, l, ziel, zurueck);
            else
                OhneSacra(spiel, l, ziel);
            var d = Wechsel(spiel);
            if (File.Exists(d))
                File.Delete(d);
            if (ziel == Bildart.Original)
                Modlader.Abgleichen(spiel);
        }

        static string Zurueckdrehen(string spiel, Bildlage l, string platz, bool wach)
        {
            try
            {
                if (l.Aktiv is Bildart war)
                    Umstellen(spiel, Lesen(spiel), war, true);
                else if (platz != null)
                {
                    Umstellen(spiel, Lesen(spiel), Bildart.Original, true);
                    Ancaria.Kern.Startzentrale.Beiseite.Zurueck(spiel, platz);
                    if (wach)
                        Wecken(spiel, l.Sacra, Schalter[1]);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
            var jetzt = Lesen(spiel);
            return jetzt.Aktiv == l.Aktiv && jetzt.Fremd == l.Fremd
                    ? T.X("Es gilt wieder die Grafik von vorher.", "The graphics from before apply again.")
                : jetzt.Aktiv == Bildart.Original ? T.X("Gerade ist das Original an.", "Right now the original is on.")
                : "";
        }

        static void OhneSacra(string spiel, Bildlage l, Bildart ziel)
        {
            if (ziel == Bildart.Original)
            {
                if (File.Exists(Path.Combine(spiel, Dll)))
                    Weglegen(spiel);
            }
            else if (l.Aktiv != Bildart.SacredBild)
                Holen(spiel);
        }

        static HinweisFehler Fehlt() =>
            new HinweisFehler(
                T.X(
                    "SacredBild ist hier nicht eingebaut. Hol es dir zuerst auf der Seite Mods.",
                    "SacredBild is not installed here. Get it on the Mods page first."
                )
            );

        static void Weglegen(string spiel)
        {
            var p = Path.Combine(spiel, Dll);
            var ziel = Lager(spiel);
            var sha = Sha(p, true);
            Directory.CreateDirectory(Path.GetDirectoryName(ziel));
            var k = Ancaria.Kern.Grafik.Kennung(p);
            if (File.Exists(ziel))
            {
                if (Sha(ziel, true) == sha)
                    Weg(ziel);
                else
                {
                    var alt = Path.Combine(
                        Path.GetDirectoryName(ziel),
                        "ddraw_"
                            + new string((Beiseite(spiel)?.Version ?? "alt").Where(c => char.IsLetterOrDigit(c) || c == '.').ToArray())
                            + "_"
                            + DateTime.Now.ToString("yyyyMMdd-HHmmss")
                            + ".dll"
                    );
                    Schieben(ziel, alt);
                }
            }
            Dateien.Schreiben(
                Vermerk(spiel),
                Js.Schreiben(
                    new Dictionary<string, object>
                    {
                        ["Sha"] = sha,
                        ["Groesse"] = new FileInfo(p).Length,
                        ["Version"] = k.Item2,
                        ["Zeit"] = DateTime.Now.ToString("o"),
                    }
                )
            );
            Schieben(p, ziel);
        }

        static void Holen(string spiel)
        {
            var q = Lager(spiel);
            var w = Beiseite(spiel);
            if (w == null)
                throw Fehlt();
            if (w.Sha != null && Sha(q, true) != w.Sha)
                throw new HinweisFehler(
                    T.X(
                        "Das weggelegte SacredBild ist beschädigt. Bau SacredBild auf der Seite Mods neu ein.",
                        "The SacredBild that was put aside is damaged. Install SacredBild again on the Mods page."
                    )
                );
            Schieben(q, Path.Combine(spiel, Dll));
            try
            {
                File.Delete(Vermerk(spiel));
            }
            catch (IOException) { }
        }

        static void Schieben(string von, string nach)
        {
            Dateien.Schritt?.Invoke("schieben");
            Dateien.Schieben(von, nach);
        }

        static void Weg(string p)
        {
            if (!File.Exists(p))
                return;
            Dateien.Schritt?.Invoke("loeschen");
            var a = File.GetAttributes(p);
            if ((a & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(p, a & ~FileAttributes.ReadOnly);
            File.Delete(p);
        }

        static void MitSacra(string spiel, Bildlage l, Bildart ziel, bool zurueck)
        {
            var s = l.Sacra;
            if (!zurueck)
                Dateien.Schreiben(Wechsel(spiel), Js.Schreiben(new Dictionary<string, object> { ["Ziel"] = ziel.ToString() }));
            if (ziel != Bildart.SacraAncaria)
                Schlafen(spiel, s);
            var p = Path.Combine(spiel, Dll);
            bool bild = File.Exists(p) && Sha(p, true) != s.Schalter(Dll).Sha;
            if (ziel == Bildart.SacredBild)
            {
                IniZuBild(spiel, s);
                if (!bild)
                {
                    if (Beiseite(spiel) != null)
                        Holen(spiel);
                    else
                        Kopieren(spiel, s);
                }
                return;
            }
            if (bild)
            {
                if (Sha(p) == s.Schalter(Dll).AltSha && File.Exists(SacraStand.Alt(spiel, Dll)))
                    Weg(p);
                else
                    Weglegen(spiel);
            }
            if (ziel == Bildart.SacraAncaria)
            {
                IniZuSacra(spiel);
                Wecken(spiel, s);
            }
        }

        static void Schlafen(string spiel, SacraStand s)
        {
            foreach (var n in Schalter)
            {
                var e = s.Schalter(n);
                if (e?.Sha == null)
                    continue;
                var p = Path.Combine(spiel, n);
                var aus = p + SacraStand.Aus;
                if (File.Exists(p) && Sha(p, true) == e.Sha)
                {
                    Weg(aus);
                    Schieben(p, aus);
                }
                if (n != Dll && e.GabEs && !File.Exists(p) && File.Exists(SacraStand.Alt(spiel, n)))
                    AusSicherung(spiel, n, e);
            }
        }

        static void Wecken(string spiel, SacraStand s, string nur = null)
        {
            foreach (var n in Schalter.Reverse().Where(x => nur == null || x == nur))
            {
                var e = s.Schalter(n);
                if (e?.Sha == null)
                    continue;
                var p = Path.Combine(spiel, n);
                var aus = p + SacraStand.Aus;
                if (!File.Exists(aus))
                    continue;
                if (File.Exists(p))
                {
                    if (Sha(p, true) == e.Sha || Sha(p) == e.AltSha && File.Exists(SacraStand.Alt(spiel, n)))
                        Weg(p);
                    else
                        throw new IOException(n);
                }
                Schieben(aus, p);
            }
        }

        static void Kopieren(string spiel, SacraStand s) => AusSicherung(spiel, Dll, s.Schalter(Dll));

        static void AusSicherung(string spiel, string n, SacraStand.Eintrag e)
        {
            var d = File.ReadAllBytes(SacraStand.Alt(spiel, n));
            if (e.AltSha != null && Dateien.Sha(d) != e.AltSha)
                throw new HinweisFehler(
                    T.X("Die Sicherung von Sacra Ancaria ist beschädigt: ", "The backup of Sacra Ancaria is damaged: ") + n
                );
            Dateien.Schreiben(Path.Combine(spiel, n), d);
        }

        static string IniS(string spiel) => G(spiel, "SacraAncaria", Ini);

        static string IniB(string spiel) => G(spiel, "SacredBild", Ini);

        static byte[] Da(string p) => File.Exists(p) ? File.ReadAllBytes(p) : null;

        static bool Gleich(byte[] a, byte[] b) => a != null && b != null && a.SequenceEqual(b);

        static void IniZuBild(string spiel, SacraStand s)
        {
            var p = Path.Combine(spiel, Ini);
            var jetzt = Da(p);
            var ablage = Da(IniS(spiel));
            if (ablage != null && !Gleich(jetzt, ablage))
                return;
            if (jetzt == null)
                return;
            if (ablage == null)
                Dateien.Schreiben(IniS(spiel), jetzt);
            var b = Da(IniB(spiel))
                ?? (
                    s.Dateien.Any(e => e.Pfad.Equals(Ini, StringComparison.OrdinalIgnoreCase) && e.GabEs)
                        ? Da(SacraStand.Alt(spiel, Ini))
                        : null
                );
            if (b != null)
                Dateien.Schreiben(p, b);
            else
                Weg(p);
        }

        static void IniZuSacra(string spiel)
        {
            var p = Path.Combine(spiel, Ini);
            var jetzt = Da(p);
            var ablage = Da(IniS(spiel));
            if (ablage == null)
                return;
            if (!Gleich(jetzt, ablage))
            {
                if (jetzt != null)
                    Dateien.Schreiben(IniB(spiel), jetzt);
                Dateien.Schreiben(p, ablage);
            }
            Weg(IniS(spiel));
        }

        public static void VorEinrichter(string spiel)
        {
            Modlader.Weg(spiel);
            var l = Lesen(spiel);
            if (l.Sacra.Eingebaut && (!l.SacraFehlt || l.NurLader) && (l.Aktiv != Bildart.SacraAncaria || l.Unterbrochen != null))
                Wechseln(spiel, Bildart.SacraAncaria, false, true);
        }

        public static string BildZumProbieren(string spiel)
        {
            var p = Path.Combine(spiel, Dll);
            if (File.Exists(p) && !Modlader.Ist(p))
                return p;
            p = Lager(spiel);
            if (File.Exists(p) && Ancaria.Kern.Grafik.Kennung(p).Item3)
                return p;
            p = SacraStand.Alt(spiel, Dll);
            return File.Exists(p) && Ancaria.Kern.Grafik.Kennung(p).Item3 ? p : null;
        }

        public static void NachEntfernen(string spiel)
        {
            if (SacraStand.Lesen(spiel).Da)
                return;
            using (Allein(spiel))
            {
                var b = Da(IniB(spiel));
                if (b != null)
                {
                    Dateien.Schreiben(Path.Combine(spiel, Ini), b);
                    Weg(IniB(spiel));
                }
                Weg(IniS(spiel));
                Weg(Wechsel(spiel));
                foreach (var o in new[] { G(spiel, "SacraAncaria"), G(spiel, "SacredBild"), G(spiel) })
                    if (Directory.Exists(o) && !Directory.EnumerateFileSystemEntries(o).Any())
                        Directory.Delete(o);
            }
            Modlader.Abgleichen(spiel);
        }
    }
}
