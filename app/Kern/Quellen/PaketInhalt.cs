using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class Eintrag
    {
        public string Name;
        public long Groesse;
        internal long Gepackt,
            Ort;
        internal uint Crc;
        internal int Methode;
        internal string Pfad;
    }

    public abstract class PaketInhalt : IDisposable
    {
        public const int MaxDateien = 60000;
        public const long MaxEine = 2L << 30,
            MaxAlle = 12L << 30;
        public readonly List<Eintrag> Eintraege = new List<Eintrag>();
        public readonly List<string> Hinweise = new List<string>();
        public string Titel;

        public abstract void Kopieren(Eintrag e, Stream ziel, CancellationToken ct = default(CancellationToken));

        public abstract byte[] Anfang(Eintrag e, int n);

        public byte[] Lesen(Eintrag e, int max)
        {
            if (e.Groesse > max)
                throw new HinweisFehler(T.X("Zu groß: ", "Too large: ") + e.Name);
            using (var m = new MemoryStream((int)e.Groesse))
            {
                Kopieren(e, m);
                return m.ToArray();
            }
        }

        public virtual void Dispose() { }

        public static PaketInhalt Oeffnen(string pfad, CancellationToken ct = default(CancellationToken))
        {
            try
            {
                if (Directory.Exists(pfad))
                    return new OrdnerInhalt(pfad);
                if (!File.Exists(pfad))
                    throw new HinweisFehler(T.X("Das gibt es nicht: ", "Not found: ") + pfad);
                var art = Archivart(pfad);
                var name = Path.GetFileNameWithoutExtension(pfad);
                if (art == "zip")
                {
                    var z = new ZipInhalt(new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read), name);
                    if (!z.Fremd)
                        return z;
                    z.Dispose();
                }
                else if (art == "exe")
                    throw new HinweisFehler(
                        T.X(
                            "Das ist ein Programm, kein Mod-Paket. Die Zentrale startet keine fremden Programme. Wenn du dem Autor vertraust, sichere deine Spielstände und starte es selbst.",
                            "This is a program, not a mod package. This program does not run other people's programs. If you trust the author, back up your saves and start it yourself."
                        )
                    );
                else if (art == null)
                    throw new HinweisFehler(
                        T.X(
                            "Das ist kein Paket, das die Zentrale kennt. Es gehen ZIP, 7z, RAR oder ein Ordner.",
                            "This is not a package this program knows. ZIP, 7z, RAR or a folder work."
                        )
                    );
                return Umwandeln(pfad, name, ct);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new HinweisFehler(T.X("Das Paket lässt sich nicht lesen: ", "The package cannot be read: ") + e.Message, e);
            }
        }

        public static string Archivart(string pfad)
        {
            var b = new byte[512];
            int n = 0,
                k;
            using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                while (n < b.Length && (k = f.Read(b, n, b.Length - n)) > 0)
                    n += k;
            bool A(params int[] x) => n >= x.Length && !x.Where((t, i) => b[i] != t).Any();
            return A('P', 'K', 3, 4) || A('P', 'K', 5, 6) ? "zip"
                : A('M', 'Z') ? "exe"
                : A('7', 'z', 0xBC, 0xAF, 0x27, 0x1C) ? "7z"
                : A('R', 'a', 'r', '!', 0x1A, 7) ? "rar"
                : IstTar(b, n) || A(0x1F, 0x8B) && InnenTar(pfad) ? "tar"
                : null;
        }

        static bool IstTar(byte[] b, int n)
        {
            if (n < 512 || Encoding.ASCII.GetString(b, 257, 5) != "ustar" || Array.IndexOf(b, (byte)10, 0, 512) >= 0)
                return false;
            int summe = 0;
            for (int i = 0; i < 512; i++)
                summe += i >= 148 && i < 156 ? 32 : b[i];
            var z = Regex.Match(Encoding.ASCII.GetString(b, 148, 8), @"\A *([0-7]{1,7})[ \0]*\z");
            return z.Success && Convert.ToInt32(z.Groups[1].Value, 8) == summe;
        }

        static bool InnenTar(string pfad)
        {
            try
            {
                using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var g = new GZipStream(f, CompressionMode.Decompress))
                    return IstTar(ZipInhalt.Voll(g, 512), 512);
            }
            catch (Exception e) when (e is InvalidDataException || e is EndOfStreamException)
            {
                return false;
            }
        }

        static PaketInhalt Umwandeln(string pfad, string name, CancellationToken ct)
        {
            var sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var tar = Path.Combine(sys, "tar.exe");
            var selbst = T.X(
                "Bitte entpacke das Archiv selbst (Rechtsklick, „Alle extrahieren“) und nimm dann den Ordner.",
                "Please unpack the archive yourself (right click, “Extract all”) and use the folder."
            );
            if (!File.Exists(tar))
                throw new HinweisFehler(
                    T.X("Dieses Windows kann das Archiv nicht lesen. ", "This Windows cannot read the archive. ") + selbst
                );
            var temp = Path.Combine(Path.GetTempPath(), "ancaria-" + Guid.NewGuid().ToString("N") + ".zip");
            var aus = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1 << 16, FileOptions.DeleteOnClose);
            try
            {
                var s = new ProcessStartInfo(
                    tar,
                    "-c --format=zip --options zip:hdrcharset=UTF-8,zip:compression=store -f - \"@" + Path.GetFullPath(pfad) + "\""
                )
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true,
                    WorkingDirectory = sys,
                };
                s.EnvironmentVariables["PATH"] = sys;
                s.EnvironmentVariables.Remove("TAR_READER_OPTIONS");
                s.EnvironmentVariables.Remove("TAR_WRITER_OPTIONS");
                using (var p = Process.Start(s))
                {
                    p.StandardInput.Close();
                    var fehler = p.StandardError.ReadToEndAsync();
                    long summe = 0;
                    var platz = new DriveInfo(Path.GetPathRoot(temp)).AvailableFreeSpace - (512L << 20);
                    var puffer = new byte[1 << 17];
                    int n;
                    try
                    {
                        while ((n = p.StandardOutput.BaseStream.Read(puffer, 0, puffer.Length)) > 0)
                        {
                            ct.ThrowIfCancellationRequested();
                            summe += n;
                            if (summe > MaxAlle + (64L << 20))
                                throw ZuGross();
                            if (summe > platz)
                                throw new HinweisFehler(
                                    T.X(
                                        "Auf der Platte ist zu wenig Platz zum Entpacken.",
                                        "There is not enough free disk space to unpack this."
                                    )
                                );
                            aus.Write(puffer, 0, n);
                        }
                    }
                    catch
                    {
                        try
                        {
                            p.Kill();
                        }
                        catch (InvalidOperationException) { }
                        throw;
                    }
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                        throw new HinweisFehler(
                            (
                                fehler.Result.IndexOf("ncrypt", StringComparison.Ordinal) >= 0
                                || fehler.Result.IndexOf("assphrase", StringComparison.Ordinal) >= 0
                                    ? T.X("Das Archiv ist mit einem Passwort geschützt. ", "The archive is protected with a password. ")
                                    : T.X(
                                        "Windows konnte das Archiv nicht lesen. Es ist beschädigt oder ungewöhnlich gepackt. ",
                                        "Windows could not read the archive. It is damaged or packed in an unusual way. "
                                    )
                            ) + selbst
                        );
                }
                Kuerzen(aus);
                var z = new ZipInhalt(aus, name);
                if (z.Fremd)
                {
                    z.Dispose();
                    throw new HinweisFehler(selbst);
                }
                return z;
            }
            catch
            {
                aus.Dispose();
                throw;
            }
        }

        static void Kuerzen(FileStream f)
        {
            int n = (int)Math.Min(f.Length, 1 << 16);
            f.Position = f.Length - n;
            var b = ZipInhalt.Voll(f, n);
            int e = n;
            while (e > 0 && b[e - 1] == 0)
                e--;
            for (int p = Math.Min(e, n - 22); p >= 0 && p > e - 22; p--)
                if (b[p] == 'P' && b[p + 1] == 'K' && b[p + 2] == 5 && b[p + 3] == 6)
                {
                    f.SetLength(f.Length - n + p + 22);
                    break;
                }
        }

        internal static HinweisFehler ZuGross() =>
            new HinweisFehler(
                T.X(
                    "Das Paket ist ungewöhnlich groß oder täuscht seine Größe vor. Die Zentrale packt es nicht aus.",
                    "The package is unusually large or lies about its size. This program will not unpack it."
                )
            );

        internal static HinweisFehler Boese(string was, string name) =>
            new HinweisFehler(
                T.X(
                    "Dieses Paket ist nicht vertrauenswürdig und wird nicht eingebaut: ",
                    "This package cannot be trusted and will not be installed: "
                )
                    + was
                    + (name == null ? "" : " (" + Zeigen(name) + ")")
            );

        static string Zeigen(string s)
        {
            s = Regex.Replace(s, @"[\p{C}]", "?");
            return s.Length > 80 ? s.Substring(0, 80) + "…" : s;
        }

        static readonly Regex Geraet = new Regex(
                @"\A(CON|PRN|AUX|NUL|CLOCK\$|CONIN\$|CONOUT\$|(COM|LPT)[0-9\u00B9\u00B2\u00B3])\s*(\.|\z)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            ),
            Kurzname = new Regex(@"\A[^.]{1,7}~\d{1,6}(\.[^.]{0,3})?\z");

        public static string Sauber(string roh)
        {
            var n = (roh ?? "").Replace('\\', '/');
            while (n.StartsWith("./"))
                n = n.Substring(2);
            if (n.EndsWith("/"))
                n = n.Substring(0, n.Length - 1);
            if (n.Length == 0 || n == ".")
                return "";
            if (n[0] == '/' || n.Contains(":"))
                throw Boese(T.X("Ein Pfad führt aus dem Zielordner heraus", "a path leads out of the target folder"), roh);
            if (n.Length > 200)
                throw Boese(T.X("überlanger Pfad", "path too long"), roh);
            foreach (var c in n)
                if (
                    c < 32
                    || c == 127
                    || "<>\"|?*\uFFFD".IndexOf(c) >= 0
                    || c >= 0x200B && c <= 0x200F
                    || c >= 0x202A && c <= 0x202E
                    || c >= 0x2060 && c <= 0x206F
                    || c == 0xFEFF
                    || c >= 0x80 && c < 0xA0
                )
                    throw Boese(T.X("unerlaubtes Zeichen im Namen", "forbidden character in a name"), roh);
            try
            {
                n = n.Normalize(NormalizationForm.FormC);
            }
            catch (ArgumentException)
            {
                throw Boese(T.X("unerlaubtes Zeichen im Namen", "forbidden character in a name"), roh);
            }
            foreach (var t in n.Split('/'))
            {
                if (t == "" || t == "." || t == "..")
                    throw Boese(T.X("Ein Pfad führt aus dem Zielordner heraus", "a path leads out of the target folder"), roh);
                if (t.EndsWith(".") || t.EndsWith(" ") || t.StartsWith(" "))
                    throw Boese(T.X("Ein Name endet auf Punkt oder Leerzeichen", "a name ends with a dot or space"), roh);
                if (Geraet.IsMatch(t))
                    throw Boese(T.X("Gerätename von Windows", "Windows device name"), roh);
                if (Kurzname.IsMatch(t))
                    throw Boese(T.X("verkürzter Name, der eine andere Datei meinen kann", "short name that can mean another file"), roh);
            }
            return n;
        }

        protected void Abschliessen(IEnumerable<string> ordner)
        {
            if (Eintraege.Count > MaxDateien)
                throw ZuGross();
            var da = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long summe = 0;
            foreach (var e in Eintraege)
            {
                if (!da.Add(e.Name))
                    throw Boese(T.X("Ein Name kommt doppelt vor", "a name appears twice"), e.Name);
                if (e.Groesse < 0 || e.Groesse > MaxEine || (summe += e.Groesse) > MaxAlle)
                    throw ZuGross();
            }
            foreach (var n in Eintraege.Select(e => e.Name))
                for (int i = n.IndexOf('/'); i > 0; i = n.IndexOf('/', i + 1))
                    if (da.Contains(n.Substring(0, i)))
                        throw Boese(T.X("Ein Name ist zugleich Datei und Ordner", "a name is both a file and a folder"), n);
            foreach (var o in ordner)
                if (da.Contains(o))
                    throw Boese(T.X("Ein Name ist zugleich Datei und Ordner", "a name is both a file and a folder"), o);
        }
    }

    public sealed class OrdnerInhalt : PaketInhalt
    {
        static readonly HashSet<string> Weg = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".git",
            ".svn",
            ".hg",
            ".vs",
            ".vscode",
            ".idea",
            "node_modules",
            "__pycache__",
            "__MACOSX",
            "$RECYCLE.BIN",
            "System Volume Information",
        };

        public OrdnerInhalt(string pfad)
        {
            Titel = Path.GetFileName(Dateien.Normal(pfad));
            int v = 0;
            Sammeln(new DirectoryInfo(Dateien.Normal(pfad)), "", 0, ref v);
            if (v > 0)
                Hinweise.Add(T.X(v + " Verknüpfungen auf andere Orte wurden übergangen.", v + " links to other places were skipped."));
            Abschliessen(new string[0]);
        }

        void Sammeln(DirectoryInfo o, string vor, int tiefe, ref int v)
        {
            if (tiefe > 24)
                throw ZuGross();
            foreach (var f in o.EnumerateFiles())
            {
                if ((f.Attributes & FileAttributes.ReparsePoint) != 0 && (f.Attributes & (FileAttributes)0x400000) == 0)
                {
                    v++;
                    continue;
                }
                string n;
                try
                {
                    n = Sauber(vor + f.Name);
                }
                catch (HinweisFehler)
                {
                    Hinweise.Add(
                        T.X(
                            "Übergangen, weil Windows oder das Spiel mit dem Namen nicht zurechtkommt: ",
                            "Skipped because Windows or the game cannot handle the name: "
                        )
                            + vor
                            + f.Name
                    );
                    continue;
                }
                Eintraege.Add(
                    new Eintrag
                    {
                        Name = n,
                        Groesse = f.Length,
                        Pfad = f.FullName,
                    }
                );
                if (Eintraege.Count > MaxDateien)
                    throw ZuGross();
            }
            foreach (var d in o.EnumerateDirectories())
            {
                if (Weg.Contains(d.Name))
                    continue;
                if ((d.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    v++;
                    continue;
                }
                Sammeln(d, vor + d.Name + "/", tiefe + 1, ref v);
            }
        }

        static FileStream Auf(Eintrag e) => new FileStream(e.Pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        public override void Kopieren(Eintrag e, Stream ziel, CancellationToken ct = default(CancellationToken))
        {
            using (var f = Auf(e))
            {
                var b = new byte[1 << 17];
                long summe = 0;
                int n;
                while ((n = f.Read(b, 0, b.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    if ((summe += n) > e.Groesse)
                        break;
                    ziel.Write(b, 0, n);
                }
                if (summe != e.Groesse)
                    throw new HinweisFehler(
                        T.X(
                            "Die Datei hat sich gerade geändert, bitte noch einmal versuchen: ",
                            "The file has just changed, please try again: "
                        ) + e.Name
                    );
            }
        }

        public override byte[] Anfang(Eintrag e, int n)
        {
            using (var f = Auf(e))
                return ZipInhalt.Voll(f, (int)Math.Min(n, e.Groesse));
        }
    }

    public sealed class ZipInhalt : PaketInhalt
    {
        readonly Stream f;
        public bool Fremd;

        static HinweisFehler Kaputt() =>
            new HinweisFehler(
                T.X(
                    "Das ZIP ist beschädigt oder unvollständig. Lade es noch einmal herunter.",
                    "The ZIP is damaged or incomplete. Download it again."
                )
            );

        public ZipInhalt(Stream strom, string titel)
        {
            f = strom;
            Titel = titel;
            try
            {
                Verzeichnis();
            }
            catch (Exception e) when (e is EndOfStreamException || e is ArgumentException || e is OverflowException)
            {
                f.Dispose();
                throw Kaputt();
            }
            catch
            {
                f.Dispose();
                throw;
            }
        }

        internal static byte[] Voll(Stream s, int n)
        {
            var b = new byte[n];
            int k,
                i = 0;
            while (i < n && (k = s.Read(b, i, n - i)) > 0)
                i += k;
            if (i != n)
                throw new EndOfStreamException();
            return b;
        }

        byte[] Bei(long ort, int n)
        {
            if (ort < 0 || ort > f.Length - n)
                throw new EndOfStreamException();
            f.Position = ort;
            return Voll(f, n);
        }

        static ushort U2(byte[] b, int i) => BitConverter.ToUInt16(b, i);

        static uint U4(byte[] b, int i) => BitConverter.ToUInt32(b, i);

        static long U8(byte[] b, int i) => checked((long)BitConverter.ToUInt64(b, i));

        void Verzeichnis()
        {
            int rest = (int)Math.Min(f.Length, 65557);
            var e = Bei(f.Length - rest, rest);
            int p = e.Length - 22;
            while (p >= 0 && !(U4(e, p) == 0x06054b50 && p + 22 + U2(e, p + 20) == e.Length))
                p--;
            if (p < 0)
                throw Kaputt();
            long ende = f.Length - rest + p,
                zahl = U2(e, p + 10),
                lang = U4(e, p + 12),
                ort = U4(e, p + 16);
            if (zahl == 0xFFFF || lang == 0xFFFFFFFF || ort == 0xFFFFFFFF)
            {
                var l = Bei(ende - 20, 20);
                if (U4(l, 0) == 0x07064b50)
                {
                    ende = U8(l, 8);
                    var g = Bei(ende, 56);
                    if (U4(g, 0) != 0x06064b50)
                        throw Kaputt();
                    zahl = U8(g, 32);
                    lang = U8(g, 40);
                    ort = U8(g, 48);
                }
            }
            if (zahl > MaxDateien * 2 || lang > 64 << 20)
                throw ZuGross();
            if (ort + lang > ende)
                throw Kaputt();
            var v = Bei(ort, (int)lang);
            int i = 0;
            var ordner = new List<string>();
            long summe = 0;
            for (long k = 0; k < zahl; k++)
            {
                if (i + 46 > v.Length || U4(v, i) != 0x02014b50)
                    throw Kaputt();
                int nl = U2(v, i + 28),
                    xl = U2(v, i + 30),
                    kl = U2(v, i + 32);
                if (i + 46 + nl + xl + kl > v.Length)
                    throw Kaputt();
                int merker = U2(v, i + 8);
                uint attr = U4(v, i + 38);
                long gross = U4(v, i + 24),
                    klein = U4(v, i + 20),
                    kopf = U4(v, i + 42);
                var roh = new byte[nl];
                Array.Copy(v, i + 46, roh, 0, nl);
                for (int x = i + 46 + nl, xe = x + xl; x + 4 <= xe; )
                {
                    int id = U2(v, x),
                        n = U2(v, x + 2);
                    x += 4;
                    if (x + n > xe)
                        break;
                    if (id == 1)
                    {
                        int y = x;
                        if (gross == 0xFFFFFFFF && y + 8 <= x + n)
                        {
                            gross = U8(v, y);
                            y += 8;
                        }
                        if (klein == 0xFFFFFFFF && y + 8 <= x + n)
                        {
                            klein = U8(v, y);
                            y += 8;
                        }
                        if (kopf == 0xFFFFFFFF && y + 8 <= x + n)
                            kopf = U8(v, y);
                    }
                    x += n;
                }
                var name = Name(roh, (merker & 0x800) != 0);
                if (name.IndexOf('\0') >= 0)
                    throw Boese(T.X("unerlaubtes Zeichen im Namen", "forbidden character in a name"), name);
                int modus = (int)(attr >> 28);
                if (modus != 0 && modus != 8 && modus != 4 || (attr & 0x400) != 0 && attr >> 16 == 0)
                    throw Boese(T.X("enthält eine Verknüpfung auf einen anderen Ort", "contains a link to another place"), name);
                if ((merker & 0x41) != 0)
                    throw new HinweisFehler(
                        T.X(
                            "Das ZIP ist mit einem Passwort geschützt. Bitte entpacke es selbst und nimm dann den Ordner.",
                            "The ZIP is protected with a password. Please unpack it yourself and use the folder."
                        )
                    );
                var sauber = Sauber(name);
                if (name.EndsWith("/") || name.EndsWith("\\") || modus == 4)
                {
                    if (gross != 0)
                        throw Kaputt();
                    if (sauber != "")
                        ordner.Add(sauber);
                }
                else
                {
                    if (sauber == "")
                        throw Kaputt();
                    var m = U2(v, i + 10);
                    if (m != 0 && m != 8)
                        Fremd = true;
                    else if (m == 0 && klein != gross)
                        throw Kaputt();

                    if (gross > klein * 1040 + 64)
                    {
                        if (m == 8 || m == 0)
                            throw ZuGross();
                    }
                    summe += klein;
                    Eintraege.Add(
                        new Eintrag
                        {
                            Name = sauber,
                            Groesse = gross,
                            Gepackt = klein,
                            Ort = kopf,
                            Crc = U4(v, i + 16),
                            Methode = m,
                            Pfad = null,
                        }
                    );
                    var h = Bei(kopf, 30);
                    if (U4(h, 0) != 0x04034b50 || U2(h, 26) != nl || !Bei(kopf + 30, nl).SequenceEqual(roh))
                        throw Boese(
                            T.X("Das Inhaltsverzeichnis passt nicht zum Inhalt", "the table of contents does not match the content"),
                            name
                        );
                    Eintraege[Eintraege.Count - 1].Ort = kopf + 30 + nl + U2(h, 28);
                }
                i += 46 + nl + xl + kl;
            }
            if (i != v.Length || summe > f.Length)
                throw Kaputt();
            long voll = Eintraege.Sum(x => Math.Min(x.Groesse, MaxEine * 2));
            if (voll > 256L << 20 && voll > f.Length * 200)
                throw ZuGross();
            long bis = 0;
            foreach (var x in Eintraege.OrderBy(x => x.Ort))
            {
                if (x.Ort < bis || x.Ort + x.Gepackt > ort)
                    throw Boese(T.X("Dateien überlappen sich", "files overlap"), x.Name);
                bis = x.Ort + x.Gepackt;
            }
            Abschliessen(ordner);
        }

        static string Name(byte[] b, bool utf8)
        {
            if (b.All(x => x < 128))
                return Encoding.ASCII.GetString(b);
            try
            {
                return new UTF8Encoding(false, true).GetString(b);
            }
            catch (ArgumentException)
            {
                if (utf8)
                    throw;
                return Encoding.GetEncoding(850).GetString(b);
            }
        }

        sealed class Stueck : Stream
        {
            readonly Stream s;
            long ort,
                rest;

            public Stueck(Stream s, long ort, long lang)
            {
                this.s = s;
                this.ort = ort;
                rest = lang;
            }

            public override int Read(byte[] b, int o, int n)
            {
                n = (int)Math.Min(n, rest);
                if (n <= 0)
                    return 0;
                s.Position = ort;
                n = s.Read(b, o, n);
                ort += n;
                rest -= n;
                return n;
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override void Flush() { }

            public override long Seek(long a, SeekOrigin b) => throw new NotSupportedException();

            public override void SetLength(long a) => throw new NotSupportedException();

            public override void Write(byte[] a, int b, int c) => throw new NotSupportedException();
        }

        Stream Auf(Eintrag e)
        {
            if (e.Methode != 0 && e.Methode != 8)
                throw Kaputt();
            var s = new Stueck(f, e.Ort, e.Gepackt);
            return e.Methode == 0 ? (Stream)s : new DeflateStream(s, CompressionMode.Decompress);
        }

        static readonly uint[] Tafel = Enumerable
            .Range(0, 256)
            .Select(i =>
            {
                uint c = (uint)i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                return c;
            })
            .ToArray();

        public override void Kopieren(Eintrag e, Stream ziel, CancellationToken ct = default(CancellationToken))
        {
            uint c = 0xFFFFFFFF;
            long summe = 0;
            var b = new byte[1 << 17];
            int n;
            try
            {
                using (var s = Auf(e))
                    while ((n = s.Read(b, 0, b.Length)) > 0)
                    {
                        ct.ThrowIfCancellationRequested();
                        if ((summe += n) > e.Groesse)
                            throw ZuGross();
                        for (int i = 0; i < n; i++)
                            c = Tafel[(byte)(c ^ b[i])] ^ (c >> 8);
                        ziel.Write(b, 0, n);
                    }
            }
            catch (InvalidDataException)
            {
                throw Kaputt();
            }
            if (summe != e.Groesse || ~c != e.Crc)
                throw Kaputt();
        }

        public override byte[] Anfang(Eintrag e, int n)
        {
            try
            {
                using (var s = Auf(e))
                    return Voll(s, (int)Math.Min(n, e.Groesse));
            }
            catch (Exception x) when (x is InvalidDataException || x is EndOfStreamException)
            {
                throw Kaputt();
            }
        }

        public override void Dispose() => f.Dispose();
    }
}
