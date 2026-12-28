using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Armalion
{
    public static class Armastaende
    {
        public const string Beiseite = ".entwickler";
        const string Info = "armalion-sicherung.json";
        const int Selbst = 20;
        static readonly object riegel = new object();
        public static string Ordner => Path.Combine(Ablage.Sicherungen, "Armalion");

        public sealed class Stand
        {
            public string Datei;
            public int Platz;
            public DateTime Zeit;
            public long Groesse;
            public ushort[] Bild;
        }

        public sealed class Sicherung
        {
            public string Datei;
            public DateTime Zeit;
            public int Zahl;
        }

        static readonly Regex Name = new Regex(@"\AGAME(\d+)\.PAK\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static List<Stand> Lesen(string spiel)
        {
            var l = new List<Stand>();
            var o = spiel == null ? null : Path.Combine(spiel, "save");
            if (o == null || !Directory.Exists(o))
                return l;
            foreach (var f in new DirectoryInfo(o).GetFiles())
            {
                var m = Name.Match(f.Name);
                if (m.Success && m.Groups[1].Length < 5)
                    l.Add(
                        new Stand
                        {
                            Datei = f.Name,
                            Platz = int.Parse(m.Groups[1].Value),
                            Zeit = f.LastWriteTimeUtc,
                            Groesse = f.Length,
                            Bild = Bild(f.FullName),
                        }
                    );
            }
            return l.OrderByDescending(s => s.Zeit).ToList();
        }

        static ushort[] Bild(string pfad)
        {
            const int n = Spielstand.Stand.BildBreite * Spielstand.Stand.BildHoehe * 2;
            try
            {
                using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new BinaryReader(f))
                {
                    var k = r.ReadBytes(0x100 + 12 * 16);
                    if (k.Length < 0x100 + 12 * 16 || k[0] != 'A' || k[1] != 'M' || k[2] != 'S')
                        return null;
                    for (int i = 0; i < 16; i++)
                    {
                        int q = 0x100 + 12 * i;
                        if (BitConverter.ToInt32(k, q) != 0x93)
                            continue;
                        int ort = BitConverter.ToInt32(k, q + 4);
                        if (BitConverter.ToInt32(k, q + 8) != n || ort < 0 || ort > f.Length - n)
                            return null;
                        f.Position = ort;
                        var d = r.ReadBytes(n);
                        if (d.Length != n)
                            return null;
                        var b = new ushort[n / 2];
                        Buffer.BlockCopy(d, 0, b, 0, n);
                        return b;
                    }
                    return null;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        static List<FileInfo> Quellen(string spiel)
        {
            var o = Path.Combine(spiel, "save");
            return !Directory.Exists(o)
                ? new List<FileInfo>()
                : new DirectoryInfo(o)
                    .GetFiles()
                    .Where(f => !f.Name.EndsWith(Beiseite, StringComparison.OrdinalIgnoreCase) && !f.Name.EndsWith(Dateien.Neu))
                    .ToList();
        }

        static Dictionary<string, object> InfoLesen(ZipArchive z)
        {
            var e = z.GetEntry(Info);
            return e == null ? null : Js.Lesen(Encoding.UTF8.GetString(Raus(e)));
        }

        static byte[] Raus(ZipArchiveEntry e)
        {
            using (var s = e.Open())
            using (var m = new MemoryStream())
            {
                s.CopyTo(m);
                return m.ToArray();
            }
        }

        static void Rein(ZipArchive z, string name, byte[] d)
        {
            using (var s = z.CreateEntry(name, CompressionLevel.Fastest).Open())
                s.Write(d, 0, d.Length);
        }

        public static string Sichern(string spiel, string art)
        {
            lock (riegel)
            {
                var q = spiel == null ? new List<FileInfo>() : Quellen(spiel);
                if (!q.Any(f => Name.IsMatch(f.Name)))
                {
                    if (art != "hand")
                        return null;
                    throw new HinweisFehler(T.X("Es gibt noch keine Spielstände zum Sichern.", "There are no saves to back up yet."));
                }
                var inhalt = q.Select(f => new
                    {
                        f.Name,
                        Zeit = f.LastWriteTimeUtc,
                        D = Dateien.Lesen(f.FullName),
                    })
                    .ToList();
                var finger = Dateien.Sha(
                    Encoding.UTF8.GetBytes(
                        string.Join(
                            "\n",
                            inhalt
                                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                                .Select(x => x.Name.ToUpperInvariant() + "|" + Dateien.Sha(x.D))
                        )
                    )
                );
                var letzte = Alle().FirstOrDefault();
                if (art == "bau" && letzte != null && Finger(Path.Combine(Ordner, letzte.Datei)) == finger)
                    return Path.Combine(Ordner, letzte.Datei);
                Directory.CreateDirectory(Ordner);
                var name = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + "_" + art;
                var ziel = Path.Combine(Ordner, name + ".zip");
                for (int n = 2; File.Exists(ziel); n++)
                    ziel = Path.Combine(Ordner, name + "-" + n + ".zip");
                var tmp = ziel + Dateien.Neu;
                try
                {
                    using (var f = new FileStream(tmp, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    {
                        using (var z = new ZipArchive(f, ZipArchiveMode.Create, true))
                        {
                            Rein(
                                z,
                                Info,
                                Encoding.UTF8.GetBytes(
                                    Js.Schreiben(
                                        new Dictionary<string, object>
                                        {
                                            ["Fassung"] = 1,
                                            ["Art"] = art,
                                            ["Ordner"] = spiel,
                                            ["Finger"] = finger,
                                            ["Dateien"] = inhalt
                                                .Select(x => new Dictionary<string, object>
                                                {
                                                    ["Name"] = x.Name,
                                                    ["Sha"] = Dateien.Sha(x.D),
                                                    ["Zeit"] = x.Zeit.Ticks,
                                                })
                                                .ToArray(),
                                        }
                                    )
                                )
                            );
                            foreach (var x in inhalt)
                                Rein(z, "save/" + x.Name, x.D);
                        }
                        f.Flush(true);
                    }
                    Auspacken(tmp);
                    File.Move(tmp, ziel);
                }
                catch
                {
                    try
                    {
                        File.Delete(tmp);
                    }
                    catch (Exception) { }
                    throw;
                }
                foreach (var s in Alle().Where(s => !s.Datei.Contains("_hand")).Skip(Selbst))
                    try
                    {
                        File.Delete(Path.Combine(Ordner, s.Datei));
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                return ziel;
            }
        }

        static string Finger(string zip)
        {
            try
            {
                using (var z = ZipFile.OpenRead(zip))
                    return InfoLesen(z)?["Finger"] as string;
            }
            catch (Exception e) when (Unlesbar(e))
            {
                return null;
            }
        }

        static bool Unlesbar(Exception e) =>
            e is IOException
            || e is InvalidDataException
            || e is UnauthorizedAccessException
            || e is ArgumentException
            || e is FormatException
            || e is KeyNotFoundException
            || e is InvalidCastException;

        public static List<Sicherung> Alle()
        {
            var l = new List<Sicherung>();
            if (!Directory.Exists(Ordner))
                return l;
            foreach (var p in Directory.GetFiles(Ordner, "*.zip"))
                try
                {
                    using (var z = ZipFile.OpenRead(p))
                    {
                        var n = Path.GetFileName(p);
                        l.Add(
                            new Sicherung
                            {
                                Datei = n,
                                Zahl = z.Entries.Count(e => e.FullName.StartsWith("save/") && Name.IsMatch(e.Name)),
                                Zeit =
                                    n.Length > 19
                                    && DateTime.TryParseExact(
                                        n.Substring(0, 19),
                                        "yyyy-MM-dd_HH-mm-ss",
                                        CultureInfo.InvariantCulture,
                                        DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal,
                                        out var t
                                    )
                                        ? t
                                        : File.GetLastWriteTimeUtc(p),
                            }
                        );
                    }
                }
                catch (Exception e) when (Unlesbar(e)) { }
            return l.OrderByDescending(s => s.Zeit).ThenByDescending(s => s.Datei, StringComparer.Ordinal).ToList();
        }

        sealed class Gepackt
        {
            public string Name;
            public byte[] D;
            public DateTime Zeit;
        }

        static List<Gepackt> Auspacken(string zip)
        {
            try
            {
                using (var z = ZipFile.OpenRead(zip))
                {
                    var i = InfoLesen(z) ?? throw new InvalidDataException(Info);
                    var l = new List<Gepackt>();
                    foreach (var x in Js.Liste(i, "Dateien").Cast<Dictionary<string, object>>())
                    {
                        var n = (string)x["Name"];
                        if (n != Path.GetFileName(n) || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                            throw new InvalidDataException(n);
                        var d = Raus(z.GetEntry("save/" + n) ?? throw new InvalidDataException(n));
                        if (Dateien.Sha(d) != (string)x["Sha"])
                            throw new InvalidDataException(n);
                        l.Add(
                            new Gepackt
                            {
                                Name = n,
                                D = d,
                                Zeit = new DateTime(Convert.ToInt64(x["Zeit"]), DateTimeKind.Utc),
                            }
                        );
                    }
                    return l;
                }
            }
            catch (Exception e) when (Unlesbar(e))
            {
                throw new HinweisFehler(T.X("Diese Sicherung ist beschädigt: ", "This backup is damaged: ") + e.Message, e);
            }
        }

        public static void Zurueckholen(string spiel, string datei)
        {
            lock (riegel)
            {
                if (spiel == null)
                    throw new HinweisFehler(
                        T.X(
                            "Bau zuerst die reparierte Fassung, dann kann ich Spielstände hineinlegen.",
                            "Build the repaired version first, then I can put saves into it."
                        )
                    );
                var p = Alle().FirstOrDefault(s => s.Datei == datei)
                    ?? throw new HinweisFehler(T.X("Diese Sicherung gibt es nicht mehr.", "This backup no longer exists."));
                Starter.MussAusSein(new[] { spiel });
                var l = Auspacken(Path.Combine(Ordner, p.Datei));
                Sichern(spiel, "vorher");
                var o = Path.Combine(spiel, "save");
                Directory.CreateDirectory(o);
                var alt = new List<Gepackt>();
                var fertig = new List<string>();
                try
                {
                    foreach (var x in l)
                    {
                        var z = Path.Combine(o, x.Name);
                        if (File.Exists(z))
                            alt.Add(
                                new Gepackt
                                {
                                    Name = x.Name,
                                    D = Dateien.Lesen(z),
                                    Zeit = File.GetLastWriteTimeUtc(z),
                                }
                            );
                        Dateien.Daneben(z + Dateien.Neu, x.D);
                        File.SetLastWriteTimeUtc(z + Dateien.Neu, x.Zeit);
                    }
                    foreach (var x in l)
                    {
                        var z = Path.Combine(o, x.Name);
                        Dateien.Einsetzen(z + Dateien.Neu, z);
                        fertig.Add(x.Name);
                    }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    foreach (var n in fertig)
                        try
                        {
                            var z = Path.Combine(o, n);
                            var a = alt.FirstOrDefault(x => x.Name == n);
                            if (a == null)
                                File.Delete(z);
                            else
                            {
                                Dateien.Schreiben(z, a.D);
                                File.SetLastWriteTimeUtc(z, a.Zeit);
                            }
                        }
                        catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
                    throw new HinweisFehler(
                        T.X(
                            "Das Zurückholen hat nicht geklappt, deine Stände sind wieder wie vorher: ",
                            "Restoring did not work, your saves are back as they were: "
                        ) + e.Message,
                        e
                    );
                }
                finally
                {
                    foreach (var x in l)
                        try
                        {
                            File.Delete(Path.Combine(o, x.Name) + Dateien.Neu);
                        }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                }
            }
        }
    }
}
