using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Grafikwahl;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class Altlast
    {
        public string Datei,
            Wer;
        public bool Dll;
    }

    public static class Beiseite
    {
        public const string Ordner = "Ancaria-Beiseite";
        const string Zettel = "liste.json";
        static readonly string[] Dlls =
        {
            "ddraw.dll",
            "d3dimm.dll",
            "d3d8.dll",
            "d3d9.dll",
            "glide.dll",
            "glide2x.dll",
            "glide3x.dll",
            "dxwnd.dll",
            "dxwrapper.dll",
            "dinput.dll",
            "dsound.dll",
        };
        static readonly Regex Bekannt = new Regex(
                @"dgVoodoo|DDrawCompat|cnc-ddraw|DxWrapper|DxWnd|\bWine\b|WineD3D|dx7fix",
                RegexOptions.IgnoreCase
            ),
            Beiwerk = new Regex(
                @"^(dgVoodoo.*\.(conf|exe|ini)|DDrawCompat.*\.(ini|log)|dxwnd\.(ini|dxw|exe)|dxwrapper.*\.(ini|log)|cnc-ddraw.*\.exe)$",
                RegexOptions.IgnoreCase
            );

        public static string Wer(string p)
        {
            try
            {
                var v = FileVersionInfo.GetVersionInfo(p);
                var m = Bekannt.Match(
                    string.Join(" ", v.ProductName, v.FileDescription, v.CompanyName, v.InternalName, v.OriginalFilename)
                );
                return !m.Success ? null
                    : m.Value.IndexOf("voodoo", StringComparison.OrdinalIgnoreCase) >= 0 ? "dgVoodoo"
                    : m.Value.StartsWith("wine", StringComparison.OrdinalIgnoreCase) ? "WineD3D"
                    : m.Value;
            }
            catch (IOException)
            {
                return null;
            }
        }

        public static List<Altlast> Fremde(string spiel, string wer)
        {
            var l = Finden(spiel, true);
            if (!l.Any(x => x.Datei.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase)))
                l.Add(
                    new Altlast
                    {
                        Datei = "ddraw.dll",
                        Wer = wer,
                        Dll = true,
                    }
                );
            return l;
        }

        public static List<Altlast> Finden(string spiel, bool auchmitsacra = false)
        {
            var l = new List<Altlast>();
            if (!auchmitsacra && SacraStand.Lesen(spiel).Da)
                return l;
            foreach (
                var p in Directory.GetFiles(spiel, "*.dll").Where(x => Dlls.Contains(Path.GetFileName(x), StringComparer.OrdinalIgnoreCase))
            )
            {
                var n = Path.GetFileName(p);
                if (Wer(p) is string w)
                    l.Add(
                        new Altlast
                        {
                            Datei = n,
                            Wer = w,
                            Dll = true,
                        }
                    );
            }
            if (l.Count == 0)
                return l;
            foreach (
                var f in Directory
                    .GetFiles(spiel)
                    .Select(Path.GetFileName)
                    .Where(f =>
                        Beiwerk.IsMatch(f) || f.Equals("ddraw.ini", StringComparison.OrdinalIgnoreCase) && l.Any(x => x.Wer == "cnc-ddraw")
                    )
            )
                l.Add(new Altlast { Datei = f, Wer = l[0].Wer });
            return l;
        }

        public sealed class Eintrag
        {
            public string Datei { get; set; }
            public string Wer { get; set; }
        }

        public sealed class Stapel
        {
            public string Zeit { get; set; }
            public string Zustand { get; set; }
            public List<Eintrag> Dateien { get; set; } = new List<Eintrag>();
            public string Platz;
        }

        static void Zettelschreiben(string spiel, string platz, Stapel s) =>
            Dateien.Schreiben(
                Path.Combine(spiel, Ordner, platz, Zettel),
                Js.Schreiben(
                    new Dictionary<string, object>
                    {
                        ["Zeit"] = s.Zeit,
                        ["Zustand"] = s.Zustand,
                        ["Dateien"] = s.Dateien,
                    }
                )
            );

        static void Schieben(string von, string nach)
        {
            Dateien.Schritt?.Invoke("beiseite");
            Dateien.Schieben(von, nach);
        }

        public static string Legen(string spiel, IEnumerable<Altlast> was, bool wartet = false)
        {
            Spiel.MussAusSein(spiel);
            var l = was.ToList();
            if (l.Count == 0)
                return null;
            var platz = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
            for (int i = 2; Directory.Exists(Path.Combine(spiel, Ordner, platz)); i++)
                platz = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + " " + i;
            var o = Path.Combine(spiel, Ordner, platz);
            var s = new Stapel
            {
                Zeit = DateTime.Now.ToString("o"),
                Zustand = "schiebt",
                Dateien = l.Select(x => new Eintrag { Datei = x.Datei, Wer = x.Wer }).ToList(),
            };
            var fertig = new List<string>();
            try
            {
                Zettelschreiben(spiel, platz, s);
                foreach (var x in l)
                {
                    Schieben(Path.Combine(spiel, x.Datei), Path.Combine(o, x.Datei));
                    fertig.Add(x.Datei);
                }
                s.Zustand = wartet ? "wartet" : null;
                Zettelschreiben(spiel, platz, s);
            }
            catch
            {
                foreach (var f in fertig)
                    try
                    {
                        File.Move(Path.Combine(o, f), Path.Combine(spiel, f));
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                Aufraeumen(spiel, platz);
                throw;
            }
            return platz;
        }

        public static void Fertig(string spiel, string platz)
        {
            var s = Liste(spiel).FirstOrDefault(x => x.Platz == platz);
            if (s?.Zustand == null)
                return;
            s.Zustand = null;
            Zettelschreiben(spiel, platz, s);
        }

        public static void Erholen(string spiel)
        {
            var alles = Path.Combine(spiel, Ordner);
            if (!Directory.Exists(alles) || Spiel.Laeuft(spiel))
                return;
            IDisposable riegel;
            try
            {
                riegel = Umschalter.Allein(spiel);
            }
            catch (HinweisFehler)
            {
                return;
            }
            using (riegel)
                Erholen1(spiel, alles);
        }

        static void Erholen1(string spiel, string alles)
        {
            foreach (var s in Liste(spiel).Where(x => x.Zustand != null))
            {
                bool bild = Hilfe(spiel) != null;
                if (s.Zustand == "wartet" && bild)
                {
                    Fertig(spiel, s.Platz);
                    continue;
                }
                if (s.Zustand == "zurueck" && bild && s.Dateien.Any(x => Ddraw(x)))
                    Umschalter.Wechseln(spiel, Bildart.Original);
                if (s.Dateien.Any(Ddraw))
                    Modlader.Weg(spiel);
                var o = Path.Combine(spiel, Ordner, s.Platz);
                foreach (var x in s.Dateien)
                    if (!File.Exists(Path.Combine(spiel, x.Datei)))
                        Schieben(Path.Combine(o, x.Datei), Path.Combine(spiel, x.Datei));
                if (Liste(spiel).Any(x => x.Platz == s.Platz))
                    Fertig(spiel, s.Platz);
                else
                    Aufraeumen(spiel, s.Platz);
            }
            if (Directory.Exists(alles))
                foreach (var d in Directory.GetDirectories(alles))
                    Aufraeumen(spiel, Path.GetFileName(d));
        }

        static Bildart? Hilfe(string spiel)
        {
            var a = Umschalter.Lesen(spiel).Aktiv;
            return a == Bildart.Original ? null : a;
        }

        static bool Ddraw(Eintrag x) => x.Datei.Equals("ddraw.dll", StringComparison.OrdinalIgnoreCase);

        public static List<Stapel> Liste(string spiel)
        {
            var o = Path.Combine(spiel, Ordner);
            var r = new List<Stapel>();
            if (!Directory.Exists(o))
                return r;
            foreach (var d in Directory.GetDirectories(o).OrderByDescending(x => x, StringComparer.Ordinal))
                try
                {
                    var z = Path.Combine(d, Zettel);
                    var s = File.Exists(z) ? Js.Als<Stapel>(Dateien.TextLesen(z)) : null;
                    if (s?.Dateien == null)
                        continue;
                    s.Platz = Path.GetFileName(d);
                    s.Dateien = s
                        .Dateien.Where(x =>
                            x?.Datei != null && Path.GetFileName(x.Datei) == x.Datei && File.Exists(Path.Combine(d, x.Datei))
                        )
                        .ToList();
                    if (s.Dateien.Count > 0)
                        r.Add(s);
                }
                catch (Exception e)
                    when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
                { }
            return r;
        }

        public static void Zurueck(string spiel, string platz)
        {
            Spiel.MussAusSein(spiel);
            using (Umschalter.Allein(spiel))
            using (Modlader.Pause(spiel))
                Zurueck1(spiel, platz);
        }

        static void Zurueck1(string spiel, string platz)
        {
            var s = Liste(spiel).FirstOrDefault(x => x.Platz == platz)
                ?? throw new HinweisFehler(T.X("Das liegt nicht mehr beiseite.", "This is no longer set aside."));
            var o = Path.Combine(spiel, Ordner, platz);
            if (s.Dateien.Any(Ddraw))
                Modlader.Weg(spiel);
            var war = s.Dateien.Any(Ddraw) ? Hilfe(spiel) : null;
            bool bild = war != null;
            var voll = s.Dateien.FirstOrDefault(x => !(bild && Ddraw(x)) && File.Exists(Path.Combine(spiel, x.Datei)));
            if (voll != null)
                throw new HinweisFehler(
                    T.X(
                        "Im Spielordner liegt inzwischen eine andere Datei mit diesem Namen: ",
                        "Another file with this name is in the game folder now: "
                    ) + voll.Datei
                );
            var fertig = new List<string>();
            s.Zustand = "zurueck";
            Zettelschreiben(spiel, platz, s);
            try
            {
                if (bild)
                {
                    Umschalter.Wechseln(spiel, Bildart.Original);
                    Modlader.Weg(spiel);
                }
                foreach (var x in s.Dateien)
                {
                    Schieben(Path.Combine(o, x.Datei), Path.Combine(spiel, x.Datei));
                    fertig.Add(x.Datei);
                }
            }
            catch
            {
                try
                {
                    foreach (var f in fertig)
                        File.Move(Path.Combine(spiel, f), Path.Combine(o, f));
                    if (bild && Umschalter.Lesen(spiel).Aktiv == Bildart.Original)
                        Umschalter.Wechseln(spiel, war.Value);
                    s.Zustand = null;
                    Zettelschreiben(spiel, platz, s);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
                throw;
            }
            Aufraeumen(spiel, platz);
        }

        static void Aufraeumen(string spiel, string platz)
        {
            try
            {
                var o = Path.Combine(spiel, Ordner, platz);
                if (Directory.GetFiles(o).Any(f => Path.GetFileName(f) != Zettel && Path.GetFileName(f) != Zettel + Dateien.Neu))
                    return;
                File.Delete(Path.Combine(o, Zettel + Dateien.Neu));
                File.Delete(Path.Combine(o, Zettel));
                Directory.Delete(o, false);
                if (!Directory.EnumerateFileSystemEntries(Path.Combine(spiel, Ordner)).Any())
                    Directory.Delete(Path.Combine(spiel, Ordner), false);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
