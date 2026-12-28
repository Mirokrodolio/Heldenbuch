using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public sealed class Quelle
    {
        public readonly string Id,
            Url,
            Sha;
        public readonly long Groesse;
        public string Datei => Path.GetFileName(Url);

        public Quelle(string id, string url, long groesse, string sha)
        {
            Id = id;
            Url = url;
            Groesse = groesse;
            Sha = sha;
        }
    }

    public static class Beschaffen
    {
        const string Archiv = "https://www.sacred-tribute.com/archive/ARMALION/Builds/";

        public static readonly Quelle[] Alle =
        {
            new Quelle(
                "voodoo",
                "https://github.com/dege-diosg/dgVoodoo2/releases/download/v2.87.4/dgVoodoo2_87_4.zip",
                9235426,
                "74aeb464d829db80e3f4aa8fae235e6e3b38fc01188776c5c2376bb0dea0956e"
            ),
            new Quelle(
                "dez",
                Archiv + "Armalion_11-12-2001.7z",
                362800199,
                "0c3418b7d06c895c999caa464c442e01845aea4f62dd997178f673c221dbae41"
            ),
            new Quelle(
                "dez",
                Archiv + "Patches/ArmaFIX-11-12-2001.7z",
                112840437,
                "1a7a78e796f1496d23bb461abba49dfaab69f340ac5ef51d5638c75b127722e2"
            ),
            new Quelle(
                "sep",
                Archiv + "Armalion_20-09-2001.7z",
                417290044,
                "f1d8ea73eed6f509c55f9165b58fb06727bbf2b133e41f0ba3b7c9f5cadda2ce"
            ),
            new Quelle(
                "sep",
                Archiv + "Patches/ArmaFIX-20-09-2001.7z",
                111215380,
                "6ee8cc16eea2e8a140fec827c077777f27ba386a0412ab71641189ba2188743f"
            ),
        };

        const string Arbeit = "Download" + Fassungen.Neu;
        public const string Sammelname = "Armalion";

        const long DezFertig = 1110000000,
            DezZwischen = 1105264640,
            SepFertig = 985000000,
            SepZwischen = 425768171,
            Reparatur = 1330000000,
            Reserve = 200000000;

        static string Name(string id) => id == "sep" ? "Armalion 2001-09-20" : "Armalion 2001-12-11";

        static long Fertig(string id) => id == "sep" ? SepFertig : DezFertig;

        static long Zwischen(string id) => id == "sep" ? SepZwischen : DezZwischen;

        public static string Ort(string spiel, string gewaehlt)
        {
            if (!string.IsNullOrWhiteSpace(gewaehlt))
                return Passend(Path.GetFullPath(gewaehlt));
            var heim = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            try
            {
                var p = string.IsNullOrWhiteSpace(spiel) ? null : Path.GetDirectoryName(Path.GetFullPath(spiel).TrimEnd('\\'));
                if (p != null && !p.StartsWith(@"\\") && new DriveInfo(p).DriveType == DriveType.Fixed && !Geschuetzt(p))
                    return Passend(p);
            }
            catch (Exception e)
                when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { }
            return Passend(heim);
        }

        static bool Geschuetzt(string p) =>
            p.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase) < 0
            && new[]
            {
                Environment.SpecialFolder.ProgramFiles,
                Environment.SpecialFolder.ProgramFilesX86,
                Environment.SpecialFolder.Windows,
            }
                .Select(Environment.GetFolderPath)
                .Any(x => x.Length > 0 && (p + "\\").StartsWith(x + "\\", StringComparison.OrdinalIgnoreCase));

        static string Passend(string eltern)
        {
            if (Path.GetFileName(eltern).StartsWith(Sammelname, StringComparison.OrdinalIgnoreCase) && Unser(eltern))
                return eltern;
            for (int i = 0; ; i++)
            {
                var p = Path.Combine(
                    eltern,
                    Sammelname
                        + (
                            i == 0 ? ""
                            : i == 1 ? " 2001"
                            : " 2001 (" + i + ")"
                        )
                );
                if (i > 50 || !File.Exists(p) && (!Directory.Exists(p) || Unser(p)))
                    return p;
            }
        }

        static bool Unser(string p)
        {
            try
            {
                return Directory.Exists(p)
                    && (
                        !Directory.EnumerateFileSystemEntries(p).Any()
                        || Directory.Exists(Path.Combine(p, Arbeit))
                        || Fassungen.Suchen(p)?.Ordner.Any() == true
                    );
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        static List<Quelle> Noetig(string ort)
        {
            var o = Fassungen.Suchen(ort);
            var ids = new[] { "dez", "sep" }.Where(x => o == null || !Fassungen.Vollstaendig(o, x)).ToList();
            return ids.Count == 0 ? new List<Quelle>() : Alle.Where(q => q.Id == "voodoo" || ids.Contains(q.Id)).ToList();
        }

        static string Eigen(string ort, Quelle q) => Path.Combine(ort, Arbeit, q.Datei);

        static long Laenge(string p)
        {
            try
            {
                var f = new FileInfo(p);
                return f.Exists ? f.Length : 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return 0;
            }
        }

        static string Fund(string ort, string vorrat, Quelle q)
        {
            var p = Eigen(ort, q);
            if (Laenge(p) == q.Groesse)
                return p;
            p = string.IsNullOrWhiteSpace(vorrat) ? null : Path.Combine(vorrat, q.Datei);
            return p != null && Laenge(p) == q.Groesse ? p : null;
        }

        public static bool Vorrat(string ordner) => Alle.Any(q => q.Id != "voodoo" && Laenge(Path.Combine(ordner, q.Datei)) == q.Groesse);

        public sealed class Lage
        {
            public string Ort;
            public long Ganz,
                Da,
                Braucht,
                Platz = -1;
            public bool Angefangen;
        }

        public static Lage Nachsehen(string ort, string vorrat)
        {
            var n = Noetig(ort);
            var l = new Lage
            {
                Ort = ort,
                Ganz = n.Sum(q => q.Groesse),
                Da = n.Sum(q => Fund(ort, vorrat, q) != null ? q.Groesse : Math.Min(q.Groesse, Laenge(Eigen(ort, q) + ".teil"))),
            };
            l.Angefangen = l.Da > 0;
            var ids = n.Select(q => q.Id).Where(x => x != "voodoo").Distinct().ToList();
            long fertig = ids.Sum(Fertig);
            l.Braucht = Math.Max(l.Ganz - l.Da + ids.Sum(Zwischen) + fertig, fertig + Reparatur) + Reserve;
            try
            {
                var w = Path.GetPathRoot(ort);
                if (!w.StartsWith(@"\\"))
                    l.Platz = new DriveInfo(w).AvailableFreeSpace;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { }
            return l;
        }

        static readonly object riegel = new object();

        public static void Machen(string ort, string vorrat, Action<string, double, bool> melden, CancellationToken ct)
        {
            if (!Monitor.TryEnter(riegel))
                throw new HinweisFehler(T.X("Armalion wird gerade schon geholt.", "Armalion is already being fetched."));
            try
            {
                var n = Noetig(ort);
                if (n.Count == 0)
                    return;
                var arbeit = Path.Combine(ort, Arbeit);
                var l = Nachsehen(ort, vorrat);
                if (l.Platz >= 0 && l.Platz < l.Braucht)
                    throw new HinweisFehler(
                        T.X(
                            "Auf dem Laufwerk ist zu wenig Platz. Zum Einrichten brauche ich ",
                            "There is not enough space on the drive. For setting up I need "
                        )
                            + Dateien.Groesse(l.Braucht)
                            + T.X(", frei sind ", ", free are ")
                            + Dateien.Groesse(l.Platz)
                            + "."
                    );
                try
                {
                    Directory.CreateDirectory(arbeit);
                    using (
                        new FileStream(
                            Path.Combine(arbeit, "probe"),
                            FileMode.Create,
                            FileAccess.Write,
                            FileShare.None,
                            1,
                            FileOptions.DeleteOnClose
                        )
                    ) { }
                }
                catch (UnauthorizedAccessException e)
                {
                    throw new HinweisFehler(
                        T.X(
                            "In diesen Ordner darf ich nicht schreiben. Nimm einen anderen Ort: ",
                            "I am not allowed to write to this folder. Choose another place: "
                        ) + ort,
                        e
                    );
                }
                Laden(ort, vorrat, n, l, melden, ct);
                var ids = n.Select(q => q.Id).Where(x => x != "voodoo").Distinct().ToList();
                long soll = ids.Sum(x => Zwischen(x) + Fertig(x));
                var teile = new long[2];
                var satz = T.X("Ich packe alles aus …", "Unpacking everything …");
                melden(satz, 0, true);
                using (var halt = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    var laeufe = ids.Select(
                            (id, i) =>
                                Task.Run(() =>
                                {
                                    try
                                    {
                                        Auspacken(
                                            ort,
                                            vorrat,
                                            id,
                                            x =>
                                            {
                                                Interlocked.Add(ref teile[i], x);
                                                melden(
                                                    satz,
                                                    Math.Min(
                                                        1,
                                                        (double)(Interlocked.Read(ref teile[0]) + Interlocked.Read(ref teile[1])) / soll
                                                    ),
                                                    true
                                                );
                                            },
                                            halt.Token
                                        );
                                    }
                                    catch
                                    {
                                        halt.Cancel();
                                        throw;
                                    }
                                })
                        )
                        .ToArray();
                    try
                    {
                        Task.WaitAll(laeufe);
                    }
                    catch (AggregateException e)
                    {
                        ct.ThrowIfCancellationRequested();
                        var alle = e.Flatten().InnerExceptions;
                        var g = alle.FirstOrDefault(x => !(x is OperationCanceledException)) ?? alle[0];
                        if (g is InvalidDataException || g is EndOfStreamException)
                            throw new HinweisFehler(
                                T.X(
                                    "Eine Datei ließ sich nicht auspacken. Verwirf den Download und versuch es noch einmal. Stelle: ",
                                    "A file could not be unpacked. Discard the download and try again. Place: "
                                ) + g.Message,
                                g
                            );
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(g).Throw();
                    }
                }
                Verwerfen(ort);
            }
            finally
            {
                Monitor.Exit(riegel);
            }
        }

        public static void Verwerfen(string ort)
        {
            var a = Path.Combine(ort, Arbeit);
            if (Directory.Exists(a))
                Bau.Weg(a);
            if (Directory.Exists(ort) && !Directory.EnumerateFileSystemEntries(ort).Any())
                Bau.Nochmal(() => Directory.Delete(ort));
        }

        static void Laden(string ort, string vorrat, List<Quelle> n, Lage l, Action<string, double, bool> melden, CancellationToken ct)
        {
            var h = new Holer();
            long fertig = 0,
                anfang = l.Da;
            var uhr = Stopwatch.StartNew();
            long zuletzt = -1000;
            foreach (var q in n)
            {
                var p = Fund(ort, vorrat, q);
                if (p != null && p != Eigen(ort, q))
                {
                    melden(T.X("Ich prüfe deine Dateien …", "Checking your files …"), (double)fertig / l.Ganz, false);
                    if (Pruefen(p, ct) != q.Sha)
                        throw new HinweisFehler(
                            T.X(
                                "Diese Datei ist beschädigt. Lösch sie, dann lade ich sie selbst: ",
                                "This file is damaged. Delete it and I will download it myself: "
                            ) + p
                        );
                }
                if (p == null)
                    try
                    {
                        h.Weiterladen(
                            q.Url,
                            Eigen(ort, q),
                            q.Groesse,
                            q.Sha,
                            da =>
                            {
                                if (da < 0)
                                {
                                    melden(
                                        T.X(
                                            "Die Verbindung ist weg. Ich versuche es gleich noch einmal …",
                                            "The connection is gone. I will try again in a moment …"
                                        ),
                                        (double)(fertig + Laenge(Eigen(ort, q) + ".teil")) / l.Ganz,
                                        false
                                    );
                                    return;
                                }
                                if (uhr.ElapsedMilliseconds - zuletzt < 200)
                                    return;
                                zuletzt = uhr.ElapsedMilliseconds;
                                Sagen(fertig + da);
                            },
                            ct
                        );
                    }
                    catch (NetzFehler e)
                    {
                        throw new NetzFehler(
                            e.Message
                                + (
                                    Laenge(Eigen(ort, q) + ".teil") + fertig > 0
                                        ? T.X(" Was schon da ist, bleibt.", " What is already here stays.")
                                        : ""
                                ),
                            e.Status,
                            e
                        );
                    }
                fertig += q.Groesse;
            }
            void Sagen(long da)
            {
                var s =
                    T.X("Ich lade Armalion herunter: ", "Downloading Armalion: ")
                    + (da >> 20)
                    + T.X(" von ", " of ")
                    + (l.Ganz >> 20)
                    + " MB";
                double sek = uhr.Elapsed.TotalSeconds,
                    tempo = (da - anfang) / Math.Max(1, sek);
                if (sek > 4 && tempo > 1000)
                {
                    var rest = (l.Ganz - da) / tempo / 60;
                    s +=
                        rest < 0.8 ? T.X(", gleich fertig", ", almost done")
                        : rest < 1.5 ? T.X(", noch etwa eine Minute", ", about one minute left")
                        : T.X(", noch etwa ", ", about ") + Math.Round(rest) + T.X(" Minuten", " minutes left");
                }
                melden(s, (double)da / l.Ganz, false);
            }
        }

        static string Pruefen(string p, CancellationToken ct)
        {
            using (var s = new System.Security.Cryptography.SHA256Cng())
            using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                var b = new byte[1 << 20];
                for (int n; (n = f.Read(b, 0, b.Length)) > 0; )
                {
                    ct.ThrowIfCancellationRequested();
                    s.TransformBlock(b, 0, n, null, 0);
                }
                s.TransformFinalBlock(b, 0, 0);
                return string.Concat(s.Hash.Select(x => x.ToString("x2")));
            }
        }

        static void Auspacken(string ort, string vorrat, string id, Action<long> plus, CancellationToken ct)
        {
            var arbeit = Path.Combine(ort, Arbeit);
            var neu = Path.Combine(arbeit, id);
            var zwischen = neu + ".zwischen";
            if (Directory.Exists(neu))
                Bau.Weg(neu);
            Directory.CreateDirectory(neu);
            var q = Alle.Where(x => x.Id == id).ToArray();
            string Da(Quelle x) =>
                Fund(ort, vorrat, x) ?? throw new HinweisFehler(T.X("Diese Datei ist nicht mehr da: ", "This file is gone: ") + x.Datei);
            long alt = 0;
            void Bis(long n)
            {
                plus(n - alt);
                alt = n;
            }
            Siebenz.Auspacken(
                Da(q[0]),
                arbeit,
                n => n.EndsWith(id == "sep" ? ".zip" : ".bin", StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(zwischen) : null,
                Bis,
                ct
            );
            alt = 0;
            if (id == "sep")
                Zip(zwischen, neu, n => n.StartsWith("Game/", StringComparison.OrdinalIgnoreCase) ? n.Substring(5) : null, plus, ct);
            else
                Iso.Auspacken(zwischen, neu, plus, ct);
            Bau.Nochmal(() => File.Delete(zwischen));
            Siebenz.Auspacken(Da(q[1]), neu, null, null, ct);
            Voodoo(Da(Alle[0]), neu);
            if (Fassungen.Art(neu) != id || Fassungen.Maengel(id, neu).Count > 0)
                throw new InvalidDataException(Name(id));
            ct.ThrowIfCancellationRequested();
            var ziel = Path.Combine(ort, Name(id));
            for (int i = 2; Directory.Exists(ziel) || File.Exists(ziel); i++)
                ziel = Path.Combine(ort, Name(id) + " (" + i + ")");
            Bau.Nochmal(() => Directory.Move(neu, ziel));
            foreach (var x in q)
                if (File.Exists(Eigen(ort, x)))
                    Bau.Nochmal(() => File.Delete(Eigen(ort, x)));
        }

        static void Zip(string archiv, string ziel, Func<string, string> waehlen, Action<long> plus, CancellationToken ct)
        {
            using (var z = ZipFile.OpenRead(archiv))
                foreach (var e in z.Entries)
                {
                    ct.ThrowIfCancellationRequested();
                    var n = waehlen(e.FullName.Replace('\\', '/'));
                    if (n == null)
                        continue;
                    bool ordner = n.EndsWith("/");
                    n = PaketInhalt.Sauber(n);
                    if (n.Length == 0)
                        continue;
                    var p = Path.Combine(ziel, n.Replace('/', '\\'));
                    if (ordner)
                    {
                        Directory.CreateDirectory(p);
                        continue;
                    }
                    using (var q = e.Open())
                    using (var f = Siebenz.Platz(p, e.Length))
                    {
                        var b = new byte[1 << 17];
                        long g = 0;
                        for (int k; (k = q.Read(b, 0, b.Length)) > 0; )
                        {
                            ct.ThrowIfCancellationRequested();
                            f.Write(b, 0, k);
                            g += k;
                            plus?.Invoke(k);
                        }
                        if (g != e.Length)
                            throw new InvalidDataException(n);
                    }
                    File.SetLastWriteTimeUtc(p, e.LastWriteTime.UtcDateTime);
                }
        }

        static readonly string[] Dateinamen = { "MS/x86/DDraw.dll", "MS/x86/D3DImm.dll", "dgVoodooCpl.exe", "dgVoodoo.conf" };

        static readonly string[] Conf =
        {
            "General/DisableScreenSaver=true",
            "DirectX/Filtering=linearmip",
            "DirectX/dgVoodooWatermark=false",
            "DirectXExt/Dithering=appdriven",
        };

        static void Voodoo(string zip, string ordner)
        {
            Zip(zip, ordner, n => Dateinamen.Contains(n) ? Path.GetFileName(n) : null, null, CancellationToken.None);
            var p = Path.Combine(ordner, "dgVoodoo.conf");
            var i = IniDatei.Lesen(p);
            foreach (var z in Conf)
            {
                var g = z.IndexOf('=');
                var k = z.Substring(0, g).Split('/');
                i.Setzen(k[0], k[1], z.Substring(g + 1));
            }
            File.WriteAllBytes(p, i.Inhalt());
            Bildwahl.Setzen(ordner, Bildwahl.Klein);
        }

        public static bool HatVoodoo(string ordner) => File.Exists(Path.Combine(ordner, "DDraw.dll"));

        public static void VoodooNachlegen(string ordner, CancellationToken ct)
        {
            if (HatVoodoo(ordner))
                return;
            var q = Alle[0];
            var t = Path.Combine(Path.GetTempPath(), "ancaria-" + Guid.NewGuid().ToString("N"));
            try
            {
                var z = Path.Combine(t, q.Datei);
                new Holer().Weiterladen(q.Url, z, q.Groesse, q.Sha, null, ct);
                Voodoo(z, ordner);
            }
            finally
            {
                if (Directory.Exists(t))
                    Bau.Weg(t);
            }
        }
    }

    static class Iso
    {
        const int Sektor = 2048;

        public static void Auspacken(string abbild, string ziel, Action<long> plus, CancellationToken ct)
        {
            using (var f = new FileStream(abbild, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                byte[] wurzel = null;
                for (int s = 16; s < 64; s++)
                {
                    var d = Lesen(f, s, Sektor);
                    if (Encoding.ASCII.GetString(d, 1, 5) != "CD001" || d[0] == 255)
                        break;
                    if (d[0] == 2 && d[88] == '%' && d[89] == '/' && (d[90] == '@' || d[90] == 'C' || d[90] == 'E'))
                    {
                        wurzel = d.Skip(156).Take(34).ToArray();
                        break;
                    }
                }
                if (wurzel == null)
                    throw new InvalidDataException("CD-Abbild");
                int zahl = 0;
                Ordner(wurzel, 0, ziel, 0);
                void Ordner(byte[] e, int p, string nach, int tiefe)
                {
                    if (tiefe > 12)
                        throw new InvalidDataException("CD-Abbild: zu tief");
                    Directory.CreateDirectory(nach);
                    int n = BitConverter.ToInt32(e, p + 10);
                    if (n < 0 || n > 16 << 20)
                        throw new InvalidDataException("CD-Abbild: Ordner");
                    var d = Lesen(f, BitConverter.ToUInt32(e, p + 2), n);
                    for (int i = 0; i < n; )
                    {
                        int l = d[i];
                        if (l == 0)
                        {
                            i = (i / Sektor + 1) * Sektor;
                            continue;
                        }
                        int nl = l > 33 && i + l <= n ? d[i + 32] : 0;
                        if (nl == 0 || 33 + nl > l || ++zahl > 100000)
                            throw new InvalidDataException("CD-Abbild: Eintrag");
                        if (nl == 1 && d[i + 33] < 2)
                        {
                            i += l;
                            continue;
                        }
                        var name = Encoding.BigEndianUnicode.GetString(d, i + 33, nl);
                        int semi = name.IndexOf(';');
                        if (semi >= 0)
                            name = name.Substring(0, semi);
                        name = PaketInhalt.Sauber(name);
                        if (name.Length == 0 || name.Contains("/"))
                            throw new InvalidDataException("CD-Abbild: Name");
                        var z = Path.Combine(nach, name);
                        if ((d[i + 25] & 2) != 0)
                            Ordner(d, i, z, tiefe + 1);
                        else
                            Datei(BitConverter.ToUInt32(d, i + 2), BitConverter.ToUInt32(d, i + 10), z, Zeit(d, i + 18));
                        i += l;
                    }
                }
                void Datei(long ab, long n, string z, DateTime? zeit)
                {
                    if (ab * Sektor + n > f.Length)
                        throw new InvalidDataException("CD-Abbild: zu kurz");
                    f.Position = ab * Sektor;
                    var b = new byte[1 << 18];
                    using (var aus = Siebenz.Platz(z, n))
                        for (int k; n > 0; n -= k)
                        {
                            ct.ThrowIfCancellationRequested();
                            if ((k = f.Read(b, 0, (int)Math.Min(b.Length, n))) <= 0)
                                throw new EndOfStreamException();
                            aus.Write(b, 0, k);
                            plus(k);
                        }
                    if (zeit != null)
                        File.SetLastWriteTimeUtc(z, zeit.Value);
                }
            }
        }

        static byte[] Lesen(FileStream f, long sektor, int n)
        {
            if (sektor * Sektor + n > f.Length)
                throw new InvalidDataException("CD-Abbild: zu kurz");
            f.Position = sektor * Sektor;
            var b = new byte[n];
            for (int k, p = 0; p < n; p += k)
                if ((k = f.Read(b, p, n - p)) <= 0)
                    throw new EndOfStreamException();
            return b;
        }

        static DateTime? Zeit(byte[] d, int p)
        {
            try
            {
                return new DateTime(1900 + d[p], d[p + 1], d[p + 2], d[p + 3], d[p + 4], d[p + 5], DateTimeKind.Utc).AddMinutes(
                    -15 * (sbyte)d[p + 6]
                );
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }
    }
}
