using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;
using Microsoft.Win32.SafeHandles;

namespace Ancaria.Kern.Grafikwahl
{
    public sealed class SacraAusgabe
    {
        public string Version,
            Name,
            Sha,
            Marke;
        public long Groesse;
        internal byte[] Zettel,
            Unterschrift;
    }

    public sealed class SacraListe
    {
        public sealed class Teil
        {
            public string Pfad,
                Art,
                Wahl,
                Sprache,
                Sha;
            public long Groesse;
            public byte[] Bloecke;
        }

        public string Version;
        public long Block;
        public List<Teil> Teile = new List<Teil>();
        public Dictionary<long, Tuple<string, bool>> Fassungen = new Dictionary<long, Tuple<string, bool>>();

        public IEnumerable<Teil> Fuer(string sprache) =>
            Teile.Where(t => string.IsNullOrEmpty(t.Wahl) && (string.IsNullOrEmpty(t.Sprache) || t.Sprache == sprache));

        public long Summe(string sprache) => Fuer(sprache).Sum(t => t.Groesse);
    }

    public static class SacraQuelle
    {
        public const string Seite = "https://github.com/byBardur/sacra-ancaria";
        const string Neueste = Seite + "/releases/latest/download/",
            Ausgabe = Seite + "/releases/download/";
        public const string Bild = "https://raw.githubusercontent.com/byBardur/sacra-ancaria/main/docs/images/night.jpg";

        const string Echt =
            "<RSAKeyValue><Modulus>17FHBXgRnnsWdD/3MkN9kcYQKoP96Ng59UNG14b+kcEOvcE7MxgrsNlNG9XyM7o5h7XjH3QK03azKR977Az90iF3NbR3nuNylINRW6JpS3XdBv/DwM3kVJhtHnv+vL8j6l/0h9mQqXA1ejhSIIVrnvQAKYbMJrL7Fi6iTOBJS735XK79pZFwlnLihD9J4pqRK9Maq8Ab5nV4Xs9bPkx0DkKyFOUoGjDT3lxgNgwzeC4lkPQcXNOrXrR3uks2r5E/IWl9Df+NzFT8zHkkB9CCdEKIz31KYhmw2cWcBHfyfNF6QQzNoI/psWc7kksvxjp9iSg2563zDN0IbpOJQtASfFUNVKWMmcUkNUT+cIJOwbhrEC9iTGDMJlSCJC7/mhbE35TtPJsog4T5tfHtNXj/WB8FBB6qAUpBGB0zqJ5N5X8dU1rHpj9X8wgonRryOwQg8hP4Q5zYgBjcGH9WM+BdJcx5DWMC0t/heKxhOnoijBkLREzcv0ZifBAg9SHKXI+R</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        public static IHoler Netz = new Netzweg();
        static string schluessel = Echt;
        static bool test;

        public static void FuerTest(string server, string key)
        {
            Netzweg.Testserver = server;
            test = server != null;
            schluessel = server == null ? Echt : key;
        }

        public static string Lager => Path.Combine(Ablage.Einstellungen, "Sacra-Ancaria");

        static byte[] Hol(string url, long max)
        {
            var a = Netz.Holen(url, null, max, CancellationToken.None).GetAwaiter().GetResult();
            return a.Daten ?? new byte[0];
        }

        public static SacraAusgabe Lesen(byte[] zettel, byte[] unterschrift)
        {
            byte[] u;
            try
            {
                u = Convert.FromBase64String(Encoding.ASCII.GetString(unterschrift).Trim());
            }
            catch (FormatException)
            {
                throw Falsch();
            }
            using (var r = RSA.Create())
            {
                r.FromXmlString(schluessel);
                if (!r.VerifyData(zettel, u, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    throw Falsch();
            }
            var t = Js.Lesen(Dateien.Klartext(zettel));
            string W(string n) => t.TryGetValue(n, out var x) ? x as string ?? "" : "";
            var a = new SacraAusgabe
            {
                Version = W("version"),
                Name = W("name"),
                Sha = W("sha256").ToLowerInvariant(),
                Marke = W("tag"),
                Groesse = t.TryGetValue("size", out var g) ? Convert.ToInt64(g) : 0,
                Zettel = zettel,
                Unterschrift = unterschrift,
            };
            if (
                !Regex.IsMatch(a.Version, @"\A\d+(\.\d+){1,3}\z")
                || !Regex.IsMatch(a.Name, @"\A[\w\-]+\.exe\z")
                || !Regex.IsMatch(a.Marke, @"\A[\w.\-]+\z")
                || !Regex.IsMatch(a.Sha, @"\A[0-9a-f]{64}\z")
                || a.Groesse <= 0
                || a.Groesse > 200 << 20
            )
                throw new HinweisFehler(
                    T.X(
                        "Der Zettel der neuen Ausgabe ist anders aufgebaut als erwartet. Lad Sacra Ancaria bitte auf der Projektseite.",
                        "The note about the new release looks different than expected. Please get Sacra Ancaria from its project page."
                    )
                );
            return a;
        }

        static HinweisFehler Falsch() =>
            new HinweisFehler(
                T.X(
                    "Die Unterschrift des Autors stimmt nicht. Ich habe nichts gestartet.",
                    "The author's signature does not match. I did not start anything."
                )
            );

        public static SacraAusgabe Neu() => Lesen(Hol(Neueste + "launcher.json", 1 << 16), Hol(Neueste + "launcher.json.sig", 1 << 14));

        static string Ort(SacraAusgabe a) => Path.Combine(Lager, a.Version);

        public static string Exe(SacraAusgabe a) => Path.Combine(Ort(a), a.Name);

        public static string Holen(SacraAusgabe a)
        {
            var ziel = Exe(a);
            if (Heil(a))
                return ziel;
            var liste = Encoding.UTF8.GetString(Hol(Ausgabe + a.Marke + "/SHA256SUMS.txt", 1 << 16));
            var z = liste
                .Split('\n')
                .Select(x => Regex.Match(x.Trim(), @"\A([0-9a-fA-F]{64})\s+\*?(.+)\z"))
                .FirstOrDefault(m => m.Success && m.Groups[2].Value.Trim() == a.Name);
            if (z == null || !z.Groups[1].Value.Equals(a.Sha, StringComparison.OrdinalIgnoreCase))
                throw new HinweisFehler(
                    T.X(
                        "Die Prüfsummen auf der offiziellen Seite passen nicht zusammen. Vielleicht wird dort gerade etwas erneuert. Versuch es später noch einmal.",
                        "The checksums on the official site do not match each other. Maybe it is being updated right now. Try again later."
                    )
                );
            var d = Hol(Ausgabe + a.Marke + "/" + a.Name, a.Groesse);
            if (d.LongLength != a.Groesse || Dateien.Sha(d) != a.Sha || d[0] != 'M' || d[1] != 'Z')
                throw new HinweisFehler(
                    T.X(
                        "Der geladene Einrichter ist nicht der, den der Autor beschreibt. Ich habe ihn weggeworfen und nichts gestartet.",
                        "The downloaded installer is not the one the author describes. I threw it away and started nothing."
                    )
                );
            Dateien.Schreiben(Path.Combine(Ort(a), "launcher.json"), a.Zettel);
            Dateien.Schreiben(Path.Combine(Ort(a), "launcher.json.sig"), a.Unterschrift);
            Dateien.Schreiben(ziel, d);
            if (!test)
                AusDemNetz(ziel, Ausgabe + a.Marke + "/" + a.Name);
            return ziel;
        }

        static bool Heil(SacraAusgabe a)
        {
            var p = Exe(a);
            try
            {
                return File.Exists(p) && new FileInfo(p).Length == a.Groesse && Umschalter.Sha(p, true) == a.Sha;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static List<SacraAusgabe> Bereit()
        {
            var l = new List<SacraAusgabe>();
            if (Directory.Exists(Lager))
                foreach (var o in Directory.GetDirectories(Lager))
                    try
                    {
                        var a = Lesen(
                            File.ReadAllBytes(Path.Combine(o, "launcher.json")),
                            File.ReadAllBytes(Path.Combine(o, "launcher.json.sig"))
                        );
                        if (Dateien.Gleich(Ort(a), o) && Heil(a))
                            l.Add(a);
                    }
                    catch (Exception e)
                        when (e is IOException
                            || e is UnauthorizedAccessException
                            || e is HinweisFehler
                            || e is ArgumentException
                            || e is FormatException
                            || e is InvalidOperationException
                        ) { }
            l.Sort((x, y) => ModListe.Vergleiche(y.Version, x.Version));
            return l;
        }

        public static void Aufraeumen(params string[] behalten)
        {
            foreach (var a in Bereit())
                if (!behalten.Contains(a.Version))
                    try
                    {
                        Directory.Delete(Ort(a), true);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string n, uint recht, uint teilen, IntPtr s, uint wie, uint a, IntPtr v);

        internal static void AusDemNetz(string datei, string url)
        {
            using (var h = CreateFileW(datei + ":Zone.Identifier", 0x40000000, 0, IntPtr.Zero, 2, 0x80, IntPtr.Zero))
                if (!h.IsInvalid)
                {
                    var b = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=" + url + "\r\n");
                    using (var f = new FileStream(h, FileAccess.Write))
                        f.Write(b, 0, b.Length);
                }
        }

        static byte[] Zerlegt(string s)
        {
            if (string.IsNullOrEmpty(s))
                return null;
            var b = Convert.FromBase64String(s);
            return b.Length > 0 && b.Length % 32 == 0 ? b : null;
        }

        static readonly Dictionary<string, SacraListe> listen = new Dictionary<string, SacraListe>();

        public static SacraListe Inhalt(SacraAusgabe a)
        {
            lock (listen)
            {
                if (listen.TryGetValue(a.Sha, out var l))
                    return l;
                if (!Heil(a))
                    return null;
                try
                {
                    var asm = Assembly.ReflectionOnlyLoad(File.ReadAllBytes(Exe(a)));
                    string text;
                    using (var s = asm.GetManifestResourceStream("manifest.json"))
                    {
                        if (s == null)
                            return null;
                        using (var r = new StreamReader(s, Encoding.UTF8))
                            text = r.ReadToEnd();
                    }
                    var t = Js.Lesen(text);
                    l = new SacraListe
                    {
                        Version = t.TryGetValue("version", out var v) ? v as string : null,
                        Block = t.TryGetValue("block", out var b) ? Convert.ToInt64(b) : 1 << 24,
                    };
                    foreach (var f in t.Liste("files").OfType<Dictionary<string, object>>())
                    {
                        string W(string n) => f.TryGetValue(n, out var x) ? x as string ?? "" : "";
                        l.Teile.Add(
                            new SacraListe.Teil
                            {
                                Pfad = W("path"),
                                Art = W("kind"),
                                Wahl = W("option"),
                                Sprache = W("lang"),
                                Sha = W("sha256"),
                                Groesse = Convert.ToInt64(f["size"]),
                                Bloecke = Zerlegt(W("blocks")),
                            }
                        );
                    }
                    foreach (var f in t.Liste("exes").OfType<Dictionary<string, object>>())
                        l.Fassungen[Convert.ToInt64(f["stamp"])] = Tuple.Create(
                            f["name"] as string ?? "",
                            f.TryGetValue("tested", out var g) && g is bool q && q
                        );
                    return listen[a.Sha] = l;
                }
                catch (Exception e)
                    when (e is BadImageFormatException
                        || e is IOException
                        || e is ArgumentException
                        || e is FormatException
                        || e is InvalidOperationException
                        || e is KeyNotFoundException
                        || e is InvalidCastException
                        || e is OverflowException
                    )
                {
                    return listen[a.Sha] = null;
                }
            }
        }

        public static string Vorschau(bool laden)
        {
            var p = Path.Combine(Lager, "Vorschau", "night.jpg");
            try
            {
                if (File.Exists(p) && (!laden || File.GetLastWriteTimeUtc(p) > DateTime.UtcNow.AddDays(-30)))
                    return p;
                if (!laden)
                    return null;
                var d = Hol(Bild, 6 << 20);
                if (d.Length > 3 && d[0] == 0xFF && d[1] == 0xD8)
                    Dateien.Schreiben(p, d);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
            return File.Exists(p) ? p : null;
        }
    }
}
