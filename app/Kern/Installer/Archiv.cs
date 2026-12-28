using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class PaketFehler : HinweisFehler
    {
        public PaketFehler(string text, Exception grund = null)
            : base(text, grund) { }
    }

    public sealed class Archiv : IDisposable
    {
        public const int HoechstensDateien = 20000,
            Namenlaenge = 200;
        public const long JeDatei = 200L << 20,
            Zusammen = 2L << 30;

        public sealed class Eintrag
        {
            public string Name;
            public long Groesse;
            internal uint Crc;
            internal ZipArchiveEntry Quelle;
        }

        readonly long jeDatei = JeDatei,
            zusammen = Zusammen;
        readonly FileStream strom;
        readonly ZipArchive zip;
        public readonly List<Eintrag> Dateien = new List<Eintrag>();
        public readonly string Pfad;

        public Archiv(string datei, bool gross = false)
        {
            Pfad = datei;
            if (gross)
            {
                jeDatei = 2L << 30;
                zusammen = 4L << 30;
            }
            bool gut = false;
            strom = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                var kopf = Verzeichnis(strom);
                strom.Position = 0;
                zip = new ZipArchive(strom, ZipArchiveMode.Read, true);
                if (zip.Entries.Count != kopf.Count)
                    throw Kaputt(null);
                Pruefen(kopf);
                gut = true;
            }
            catch (Exception e)
                when (e is InvalidDataException
                    || e is EndOfStreamException
                    || e is ArgumentException
                    || e is NotSupportedException
                    || e is OverflowException
                    || e is IOException
                )
            {
                throw Kaputt(e);
            }
            finally
            {
                if (!gut)
                {
                    zip?.Dispose();
                    strom.Dispose();
                }
            }
        }

        public void Dispose()
        {
            zip.Dispose();
            strom.Dispose();
        }

        static PaketFehler Kaputt(Exception e) =>
            new PaketFehler(T.X("Das Paket ist beschädigt und lässt sich nicht lesen.", "The package is damaged and cannot be read."), e);

        static PaketFehler Schlecht(string name, string warum) =>
            new PaketFehler(
                T.X(
                    "Das Paket ist nicht sicher. Ich baue nichts daraus ein. ",
                    "The package is not safe. I will not install anything from it. "
                )
                    + warum
                    + ": "
                    + (name.Length > 80 ? name.Substring(0, 80) + "…" : name)
            );

        sealed class Kopf
        {
            public string Name;
            public uint Crc,
                Rechte;
            public int Zeichen,
                Art,
                System;
            public uint Laenge;
        }

        static List<Kopf> Verzeichnis(FileStream f)
        {
            int n = (int)Math.Min(f.Length, 65557);
            var d = new byte[n];
            f.Position = f.Length - n;
            Voll(f, d);
            int e = n - 22;
            while (e >= 0 && BitConverter.ToUInt32(d, e) != 0x06054B50)
                e--;
            if (e < 0)
                throw new InvalidDataException();
            int zahl = BitConverter.ToUInt16(d, e + 10);
            long groesse = BitConverter.ToUInt32(d, e + 12),
                ort = BitConverter.ToUInt32(d, e + 16);
            if (zahl == 0xFFFF || groesse == 0xFFFFFFFF || ort == 0xFFFFFFFF)
                throw new PaketFehler(T.X("Das Paket ist zu groß für den Einbau.", "The package is too large to install."));
            if (zahl > HoechstensDateien)
                throw new PaketFehler(T.X("Im Paket sind zu viele Dateien.", "There are too many files in the package."));
            if (ort + groesse > f.Length || groesse > 32 << 20)
                throw new InvalidDataException();
            var v = new byte[groesse];
            f.Position = ort;
            Voll(f, v);
            var l = new List<Kopf>();
            int p = 0;
            for (int i = 0; i < zahl; i++)
            {
                if (p + 46 > v.Length || BitConverter.ToUInt32(v, p) != 0x02014B50)
                    throw new InvalidDataException();
                int a = BitConverter.ToUInt16(v, p + 28),
                    b = BitConverter.ToUInt16(v, p + 30),
                    c = BitConverter.ToUInt16(v, p + 32);
                if (p + 46 + a > v.Length)
                    throw new InvalidDataException();
                l.Add(
                    new Kopf
                    {
                        System = v[p + 5],
                        Zeichen = BitConverter.ToUInt16(v, p + 8),
                        Art = BitConverter.ToUInt16(v, p + 10),
                        Crc = BitConverter.ToUInt32(v, p + 16),
                        Laenge = BitConverter.ToUInt32(v, p + 24),
                        Rechte = BitConverter.ToUInt32(v, p + 38),
                        Name = Encoding.UTF8.GetString(v, p + 46, a),
                    }
                );
                p += 46 + a + b + c;
            }
            return l;
        }

        static void Voll(Stream s, byte[] d)
        {
            int n = 0,
                k;
            while (n < d.Length && (k = s.Read(d, n, d.Length - n)) > 0)
                n += k;
            if (n < d.Length)
                throw new EndOfStreamException();
        }

        void Pruefen(List<Kopf> kopf)
        {
            var namen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordner = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long summe = 0;
            int i = 0;
            foreach (var e in zip.Entries)
            {
                var k = kopf[i++];
                var roh = e.FullName.Replace('\\', '/');
                bool istOrdner = roh.EndsWith("/");
                var name = roh.StartsWith("./") ? roh.Substring(2) : roh;
                if (istOrdner)
                    name = name.TrimEnd('/');
                if (istOrdner && name == "")
                    continue;
                var warum = NameSchlecht(name);
                if (warum != null)
                    throw Schlecht(roh, warum);
                uint typ = k.Rechte >> 16 & 0xF000;
                if (typ != 0 && typ != 0x8000 && typ != 0x4000 || (k.Rechte & 0x400) != 0 && k.System == 0)
                    throw Schlecht(roh, T.X("Verknüpfung statt Datei", "Link instead of a file"));
                if ((k.Zeichen & 1) != 0)
                    throw Schlecht(roh, T.X("Verschlüsselte Datei", "Encrypted file"));
                if (istOrdner)
                {
                    ordner.Add(name);
                    continue;
                }
                if (e.Length > jeDatei)
                    throw Schlecht(roh, T.X("Datei zu groß", "File too large"));
                summe += e.Length;
                if (summe > zusammen)
                    throw new PaketFehler(T.X("Der Inhalt des Pakets ist zu groß.", "The content of the package is too large."));
                if (!namen.Add(name))
                    throw Schlecht(roh, T.X("Name kommt doppelt vor", "Name appears twice"));
                Dateien.Add(
                    new Eintrag
                    {
                        Name = name,
                        Groesse = e.Length,
                        Crc = k.Crc,
                        Quelle = e,
                    }
                );
            }
            foreach (var d in Dateien)
                for (int p = d.Name.IndexOf('/'); p > 0; p = d.Name.IndexOf('/', p + 1))
                    ordner.Add(d.Name.Substring(0, p));
            foreach (var n in namen)
                if (ordner.Contains(n))
                    throw Schlecht(n, T.X("Name ist zugleich Datei und Ordner", "Name is both a file and a folder"));
        }

        static readonly Regex Geraet = new Regex(
            @"\A(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9\u00B9\u00B2\u00B3])\s*(?:\..*)?\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );

        static readonly Regex Kurzname = new Regex(@"\A[^.]{1,7}~\d{1,6}(?:\.[^.]{0,3})?\z", RegexOptions.CultureInvariant);

        public static string NameSchlecht(string n)
        {
            if (string.IsNullOrEmpty(n))
                return T.X("Leerer Name", "Empty name");
            if (n.Length > Namenlaenge)
                return T.X("Name zu lang", "Name too long");
            if (n.StartsWith("/") || n.IndexOf(':') >= 0)
                return T.X("Führt aus dem Ordner hinaus", "Leads out of the folder");
            foreach (var t in n.Split('/'))
            {
                if (t == ".." || t == ".")
                    return T.X("Führt aus dem Ordner hinaus", "Leads out of the folder");
                if (t == "")
                    return T.X("Leerer Name", "Empty name");
                if (
                    t.EndsWith(".")
                    || t.EndsWith(" ")
                    || t.StartsWith(" ")
                    || t.Any(c =>
                        c < 32
                        || c == 127
                        || "<>\"|?*\\".IndexOf(c) >= 0
                        || c >= 0x202A && c <= 0x202E
                        || c >= 0x2066 && c <= 0x2069
                        || c == 0x200E
                        || c == 0x200F
                        || c == 0xFFFD
                    )
                )
                    return T.X("Ungültiger Name", "Invalid name");
                if (Geraet.IsMatch(t))
                    return T.X("Gerätename von Windows", "Windows device name");
                if (Kurzname.IsMatch(t))
                    return T.X("Verkürzter Name, der eine andere Datei meinen kann", "Short name that can mean another file");
            }
            return null;
        }

        public IEnumerable<KeyValuePair<string, Eintrag>> Unter(string ordner)
        {
            var v = string.IsNullOrEmpty(ordner) ? "" : ordner.TrimEnd('/') + "/";
            return Dateien
                .Where(d => d.Name.StartsWith(v, StringComparison.OrdinalIgnoreCase))
                .Select(d => new KeyValuePair<string, Eintrag>(d.Name.Substring(v.Length), d));
        }

        public Eintrag Suche(string name) => Dateien.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        public string Auspacken(Eintrag e, string ziel)
        {
            Startzentrale.Dateien.Schritt?.Invoke("auspacken");
            Directory.CreateDirectory(Path.GetDirectoryName(ziel));
            using (var sha = SHA256.Create())
            {
                using (var f = new FileStream(ziel, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Kopieren(e, (p, k) =>
                    {
                        f.Write(p, 0, k);
                        sha.TransformBlock(p, 0, k, null, 0);
                    });
                    f.Flush(true);
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                var z = e.Quelle.LastWriteTime;
                if (z.Year > 1980 && z.Year < 2100)
                    File.SetLastWriteTime(ziel, z.LocalDateTime);
                return string.Concat(sha.Hash.Select(b => b.ToString("x2")));
            }
        }

        public byte[] Lesen(Eintrag e, long max = 4 << 20)
        {
            if (e.Groesse > max)
                throw Schlecht(e.Name, T.X("Datei zu groß", "File too large"));
            using (var m = new MemoryStream())
            {
                Kopieren(e, (p, k) => m.Write(p, 0, k));
                return m.ToArray();
            }
        }

        void Kopieren(Eintrag e, Action<byte[], int> hin)
        {
            PaketFehler K(Exception x) => new PaketFehler(T.X("Das Paket ist beschädigt: ", "The package is damaged: ") + e.Name, x);
            long n = 0;
            uint c = 0xFFFFFFFF;
            var p = new byte[81920];
            Stream s;
            try
            {
                s = e.Quelle.Open();
            }
            catch (Exception x) when (x is IOException || x is InvalidDataException || x is NotSupportedException)
            {
                throw K(x);
            }
            using (s)
                while (true)
                {
                    int k;
                    try
                    {
                        k = s.Read(p, 0, p.Length);
                    }
                    catch (Exception x) when (x is IOException || x is InvalidDataException)
                    {
                        throw K(x);
                    }
                    if (k <= 0)
                        break;
                    n += k;
                    if (n > e.Groesse)
                        throw K(null);
                    for (int i = 0; i < k; i++)
                        c = Tafel[(c ^ p[i]) & 255] ^ c >> 8;
                    hin(p, k);
                }
            if (n != e.Groesse || ~c != e.Crc)
                throw K(null);
        }

        static readonly uint[] Tafel = Enumerable
            .Range(0, 256)
            .Select(i =>
            {
                uint c = (uint)i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1;
                return c;
            })
            .ToArray();
    }
}
