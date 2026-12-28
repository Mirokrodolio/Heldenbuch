using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public sealed class Quelle : IDisposable
    {
        sealed class Datei
        {
            public string Pfad;
            public ZipArchiveEntry Zip;
            public long Laenge;
            public string Anzeige;
        }

        readonly Dictionary<string, Datei> dateien = new Dictionary<string, Datei>(StringComparer.OrdinalIgnoreCase);
        readonly List<IDisposable> offen = new List<IDisposable>();
        readonly List<string> temp = new List<string>();
        public string Ort { get; private set; }
        public bool IstW77Export { get; private set; }

        public readonly List<string> Uebrig = new List<string>();

        public int AusBak { get; private set; }
        public IEnumerable<string> Dateien => dateien.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
        public int Anzahl => dateien.Count;
        static readonly Regex spielpfad = new Regex(
            @"^(pak\\[^\\]+\.pak|world\\[^\\]+\.(pak|keyx|wldx)|bin\\[^\\]+\.bin|bin\\([^\\]+\\){1,2}[^\\]+\.bin|scripts\\[^\\]+\\global\.res|scripts\\custommotion\.txt|sacred\.exe|(font|mp3|movie)\\[^\\]+|credits2?\.txt|global\.txt)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        public static Quelle Oeffnen(params string[] pfade) => Oeffnen(false, pfade);

        public static Quelle Oeffnen(bool bakVorziehen, params string[] pfade)
        {
            var q = new Quelle { Ort = string.Join("; ", pfade) };
            var einzeln = new List<string>();
            foreach (var p in pfade)
            {
                if (Directory.Exists(p))
                    q.Ordner(p, bakVorziehen);
                else if (File.Exists(p) && p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    q.Zip(p);
                else if (File.Exists(p))
                    einzeln.Add(p);
                else
                    throw new FileNotFoundException(T.X("Nicht gefunden: ", "Not found: ") + p);
            }
            foreach (var p in einzeln)
                q.Einzeldatei(p);
            return q;
        }

        public Quelle Darueber(string ordner)
        {
            var q = new Quelle { Ort = Ort + " + " + ordner };
            foreach (var d in dateien)
                q.dateien[d.Key] = d.Value;
            q.Uebrig.AddRange(Uebrig);
            if (Directory.Exists(ordner))
                using (var o = Oeffnen(ordner))
                    foreach (var d in o.dateien)
                        q.dateien[d.Key] = d.Value;
            return q;
        }

        void Ordner(string wurzel, bool bak)
        {
            wurzel = Path.GetFullPath(wurzel).TrimEnd('\\', '/');
            var liste = new List<string>();
            if (IstSpielordner(wurzel))
            {
                SammleSpielordner(wurzel, "", liste);
            }
            else
                Sammle(wurzel, 0, liste);
            var rel = liste.Select(f => f.Substring(wurzel.Length + 1)).ToList();
            var vor = Vorspann(rel);
            foreach (var r in rel)
            {
                if (bak && r.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                    continue;
                var s = Spielname(r, vor, wurzel);
                if (s == null)
                {
                    if (!r.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                        Uebrig.Add(r);
                    continue;
                }
                var voll = wurzel + "\\" + r;
                if (bak && File.Exists(voll + ".bak"))
                {
                    voll += ".bak";
                    AusBak++;
                }
                dateien[s] = new Datei
                {
                    Pfad = voll,
                    Laenge = new FileInfo(voll).Length,
                    Anzeige = r,
                };
            }
            if (File.Exists(Path.Combine(wurzel, "manifest.json")) && vor.EndsWith("GameFiles\\", StringComparison.OrdinalIgnoreCase))
                IstW77Export = true;
            if (
                rel.Any(r =>
                    Path.GetFileName(r).StartsWith("editor-", StringComparison.OrdinalIgnoreCase)
                    && r.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                )
            )
                IstW77Export = true;
        }

        static bool IstSpielordner(string w) =>
            File.Exists(w + "\\sacred.exe") && Directory.Exists(w + "\\PAK") && Directory.Exists(w + "\\World");

        static void SammleSpielordner(string w, string u, List<string> l)
        {
            foreach (var d in new[] { "PAK", "World", "bin", "scripts", "font", "mp3", "movie" })
                if (Directory.Exists(w + "\\" + d))
                    l.AddRange(Directory.GetFiles(w + "\\" + d, "*", SearchOption.AllDirectories));
            foreach (var n in new[] { "sacred.exe", "credits.txt", "credits2.txt", "global.txt" })
                if (File.Exists(w + "\\" + n))
                    l.Add(w + "\\" + n);
        }

        static void Sammle(string d, int tiefe, List<string> l)
        {
            if (tiefe > 7 || l.Count > 60000)
                return;
            l.AddRange(Directory.GetFiles(d));
            foreach (var u in Directory.GetDirectories(d))
            {
                if ((new DirectoryInfo(u).Attributes & FileAttributes.ReparsePoint) == 0)
                    Sammle(u, tiefe + 1, l);
            }
        }

        static string Vorspann(List<string> rel)
        {
            var z = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rel)
            {
                var o = 0;
                while (true)
                {
                    if (spielpfad.IsMatch(r.Substring(o)))
                    {
                        var v = r.Substring(0, o);
                        z[v] = (z.TryGetValue(v, out var n) ? n : 0) + 1;
                    }
                    int k = r.IndexOf('\\', o);
                    if (k < 0)
                        break;
                    o = k + 1;
                }
            }
            return z.Count == 0 ? "" : z.OrderByDescending(x => x.Value).ThenBy(x => x.Key.Length).First().Key;
        }

        static string Spielname(string r, string vor, string wurzel)
        {
            if (r.StartsWith(vor, StringComparison.OrdinalIgnoreCase))
            {
                var s = r.Substring(vor.Length);
                if (spielpfad.IsMatch(s))
                    return s;
            }
            return null;
        }

        void Zip(string p)
        {
            ZipArchive z;
            try
            {
                z = ZipFile.OpenRead(p);
            }
            catch (InvalidDataException)
            {
                throw new InvalidDataException(
                    T.X("Diese ZIP-Datei ist beschädigt oder keine echte ZIP-Datei: ", "This ZIP file is damaged or not a real ZIP file: ")
                        + p
                );
            }
            offen.Add(z);
            var e = z.Entries.Where(x => !x.FullName.EndsWith("/") && !x.FullName.EndsWith("\\")).ToList();
            var rel = e.Select(x => x.FullName.Replace('/', '\\')).ToList();
            var vor = Vorspann(rel);
            for (int i = 0; i < e.Count; i++)
            {
                var s = Spielname(rel[i], vor, p);
                if (s == null)
                {
                    Uebrig.Add(rel[i]);
                    continue;
                }
                dateien[s] = new Datei
                {
                    Zip = e[i],
                    Laenge = e[i].Length,
                    Anzeige = rel[i],
                };
            }
            if (rel.Any(r => Path.GetFileName(r).StartsWith("editor-", StringComparison.OrdinalIgnoreCase)))
                IstW77Export = true;
        }

        void Einzeldatei(string p)
        {
            var n = Path.GetFileName(p);
            var k = n.ToLowerInvariant();
            string s = null;
            var eltern = Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(p))) ?? "";
            if (
                Regex.IsMatch(
                    k,
                    @"^(weapon|creature|mixed|sndprofiles|sound|tiles|items|models|texture|motions|(items|models|texture)\d\d)\.pak$"
                )
            )
                s = "PAK\\" + n;
            else if (Regex.IsMatch(k, @"^(static|floor|triggers)\.pak$|^sectors\.(keyx|wldx)$"))
                s = "World\\" + n;
            else if (k == "global.res")
                s = "scripts\\" + (eltern.Length > 0 && eltern.Length <= 4 ? eltern : "us") + "\\global.res";
            else if (Regex.IsMatch(k, @"^(sacred\.exe|credits2?\.txt|global\.txt)$"))
                s = n;
            else if (Regex.IsMatch(k, @"^(startcode|funkcode|vectoren|questcode|questpoolcode)\.bin$"))
            {
                if (Regex.IsMatch(eltern, @"^(type_npc_\w+|netscript(camp)?)$", RegexOptions.IgnoreCase))
                {
                    var g = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(p)))) ?? "";
                    s = "bin\\" + (g.Equals("addon", StringComparison.OrdinalIgnoreCase) ? "Addon\\" : "") + eltern + "\\" + n;
                }
            }
            else if (k.EndsWith(".bin"))
                s = "bin\\" + n;
            if (s == null)
                Uebrig.Add(n);
            else
                dateien[s] = new Datei
                {
                    Pfad = p,
                    Laenge = new FileInfo(p).Length,
                    Anzeige = n,
                };
        }

        public bool Hat(string rel) => dateien.ContainsKey(rel);

        public long Laenge(string rel) => dateien.TryGetValue(rel, out var d) ? d.Laenge : -1;

        public string Pfad(string rel) => dateien.TryGetValue(rel, out var d) ? d.Pfad : null;

        public byte[] Lies(string rel)
        {
            if (!dateien.TryGetValue(rel, out var d))
                return null;
            using (var s = Strom(rel))
            {
                var b = new byte[d.Laenge];
                Bin.GenauLesen(s, b, 0, b.Length);
                return b;
            }
        }

        public Stream Strom(string rel)
        {
            var d = dateien[rel];
            if (d.Pfad != null)
                return new FileStream(d.Pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
            if (d.Laenge < 64 << 20)
                using (var z = d.Zip.Open())
                    return new MemoryStream(Bin.AllesLesen(z), false);
            var t = Path.GetTempFileName();
            temp.Add(t);
            using (var z = d.Zip.Open())
            using (var f = File.Create(t))
                z.CopyTo(f, 1 << 20);
            d.Pfad = t;
            return new FileStream(t, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
        }

        public static bool Gleich(Quelle a, Quelle b, string rel)
        {
            if (a.Laenge(rel) != b.Laenge(rel))
                return false;
            if (a.Pfad(rel) != null && string.Equals(a.Pfad(rel), b.Pfad(rel), StringComparison.OrdinalIgnoreCase))
                return true;
            using (var x = a.Strom(rel))
            using (var y = b.Strom(rel))
            {
                var p = new byte[1 << 20];
                var r = new byte[1 << 20];
                long n = a.Laenge(rel);
                while (n > 0)
                {
                    int k = (int)Math.Min(n, p.Length);
                    Bin.GenauLesen(x, p, 0, k);
                    Bin.GenauLesen(y, r, 0, k);
                    if (!Bin.Gleich(p, 0, r, 0, k))
                        return false;
                    n -= k;
                }
            }
            return true;
        }

        public void Dispose()
        {
            foreach (var o in offen)
                o.Dispose();
            foreach (var t in temp)
                try
                {
                    File.Delete(t);
                }
                catch (IOException) { }
        }
    }
}
