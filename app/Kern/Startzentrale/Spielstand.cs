using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class StandInfo
    {
        public string Datei,
            Name = "",
            Held = "";
        public int Klasse,
            Stufe;
        public DateTime Zeit;
        public long Groesse;
        public bool Netz,
            IstHeld;
        public ushort[] Bild;
        public string Fehler;
        public string Titel =>
            IstHeld
                ? T.X("Heldendatei ", "Hero file ")
                    + Path.GetFileNameWithoutExtension(Datei).Substring(Math.Min(4, Path.GetFileNameWithoutExtension(Datei).Length))
                : NummerText;
        string NummerText
        {
            get
            {
                var n = Path.GetFileNameWithoutExtension(Datei).ToUpperInvariant();
                return n == "GAME00" ? T.X("Schnellspeichern", "Quicksave")
                    : n.StartsWith("GAME") ? T.X("Stand ", "Save ") + n.Substring(4)
                    : n;
            }
        }
        public string Klassenname => Klassen(Klasse);

        public string EigenerName => Name.Length == 0 || Name.StartsWith("<") || Name == "QUICKSAVE" ? "" : Name;
        public string Kurz =>
            Fehler != null
                ? T.X("nicht lesbar", "cannot be read")
                : (Held.Length > 0 ? Held + ", " : "")
                    + (Klassenname.Length > 0 ? Klassenname + " " : "")
                    + T.X("Stufe ", "level ")
                    + Stufe;

        public static string Klassen(int k) =>
            k == 1 ? "Seraphim"
            : k == 2 ? "Gladiator"
            : k == 3 ? T.X("Kampfmagier", "Battle Mage")
            : k == 4 ? T.X("Dunkelelf", "Dark Elf")
            : k == 5 ? T.X("Waldelfin", "Wood Elf")
            : k == 6 ? T.X("Vampirin", "Vampiress")
            : k == 8 ? T.X("Zwerg", "Dwarf")
            : k == 9 ? T.X("Dämonin", "Daemon")
            : "";

        public static bool Passt(string name)
        {
            var e = Path.GetExtension(name).ToLowerInvariant();
            return e == ".pak" || e == ".pax";
        }

        public static StandInfo Lesen(string pfad)
        {
            try
            {
                return Lesen(Dateien.Lesen(pfad), Path.GetFileName(pfad), File.GetLastWriteTime(pfad));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return new StandInfo { Datei = Path.GetFileName(pfad), Fehler = e.Message };
            }
        }

        public static StandInfo Lesen(byte[] d, string name, DateTime zeit)
        {
            var i = new StandInfo
            {
                Datei = name,
                Zeit = zeit,
                Groesse = d.Length,
                IstHeld = d.Length > 3 && d[0] == 'A' && d[1] == 'M' && d[2] == 'H',
            };
            if (d.Length < 0x110 || d[0] != 'A' || d[1] != 'M' || d[2] != 'S' && d[2] != 'H')
            {
                i.Fehler = T.X("kein Spielstand von Sacred", "not a Sacred save");
                return i;
            }
            try
            {
                i.Netz = !i.IstHeld && U(d, 0x2C) == 1;
                if (!i.IstHeld)
                {
                    int J(int n) => (int)U(d, 0x5C + 4 * n);
                    if (J(0) >= 1990 && J(0) < 3000)
                        try
                        {
                            i.Zeit = new DateTime(J(0), J(1), J(2), J(4), J(5), J(6));
                        }
                        catch (ArgumentOutOfRangeException) { }
                }
                foreach (var a in Abschnitte(d))
                {
                    if (a.Typ == 0x83 && a.Roh.Length >= 1)
                        i.Name = Encoding.GetEncoding(1252).GetString(a.Roh, 0, Math.Min(64, a.Roh.Length)).Split('\0')[0].Trim();
                    else if (a.Typ == 0xC3 && a.Roh.Length >= 0x88)
                    {
                        i.Stufe = (int)U(a.Roh, 0);
                        i.Klasse = (int)U(a.Roh, 4);
                        i.Held = Encoding.Unicode.GetString(a.Roh, 8, 128).Split('\0')[0].Trim();
                        if (i.Stufe < 0 || i.Stufe > 999)
                            i.Stufe = 0;
                    }
                    else if (a.Typ == 0x93 && a.Roh.Length >= 128 * 96 * 2)
                    {
                        i.Bild = new ushort[128 * 96];
                        Buffer.BlockCopy(a.Roh, 0, i.Bild, 0, 128 * 96 * 2);
                    }
                }
            }
            catch (Exception e)
            {
                i.Fehler = T.X("beschädigt: ", "damaged: ") + e.Message;
            }
            return i;
        }

        static uint U(byte[] d, int o) => BitConverter.ToUInt32(d, o);

        struct Abschnitt
        {
            public uint Typ;
            public byte[] Roh;
        }

        static IEnumerable<Abschnitt> Abschnitte(byte[] d)
        {
            int n = (int)Math.Min(256u, U(d, 4));
            for (int i = 0; i < n; i++)
            {
                uint typ = U(d, 0x100 + 12 * i),
                    ort = U(d, 0x104 + 12 * i),
                    gr = U(d, 0x108 + 12 * i);
                if (gr == 0 || typ != 0x83 && typ != 0x93 && typ != 0xC3)
                    continue;
                if (ort > d.Length || gr > 1 << 24)
                    throw new InvalidDataException(T.X("Abschnitt fehlt", "section missing"));
                if (ort + 0x20 <= d.Length && U(d, (int)ort) == 0xBAADC0DE)
                {
                    using (var m = new MemoryStream(d, (int)ort + 0x22, (int)Math.Min(U(d, (int)ort + 4) - 2, d.Length - ort - 0x22)))
                    using (var z = new DeflateStream(m, CompressionMode.Decompress))
                    using (var a = new MemoryStream())
                    {
                        z.CopyTo(a);
                        yield return new Abschnitt { Typ = typ, Roh = a.ToArray() };
                    }
                }
                else
                {
                    if (ort + gr > d.Length)
                        throw new InvalidDataException(T.X("Datei zu kurz", "file too short"));
                    var r = new byte[gr];
                    Buffer.BlockCopy(d, (int)ort, r, 0, (int)gr);
                    yield return new Abschnitt { Typ = typ, Roh = r };
                }
            }
        }

        public static string Pruefen(byte[] d)
        {
            if (d.Length < 0x110 || d[0] != 'A' || d[1] != 'M' || d[2] != 'S' && d[2] != 'H')
                return T.X("Das ist kein Spielstand von Sacred.", "This is not a Sacred save.");
            int n = (int)Math.Min(256u, U(d, 4));
            if (0x100 + 12 * n > d.Length)
                return T.X("Der Anfang der Datei fehlt.", "The start of the file is missing.");
            var puffer = new byte[65536];
            for (int i = 0; i < n; i++)
            {
                long ort = U(d, 0x104 + 12 * i),
                    gr = U(d, 0x108 + 12 * i);
                if (gr == 0)
                    continue;
                if (ort > d.Length)
                    return T.X("Ein Teil der Datei fehlt.", "Part of the file is missing.");
                if (ort + 0x22 <= d.Length && U(d, (int)ort) == 0xBAADC0DE)
                {
                    long c = U(d, (int)ort + 4);
                    if (c < 2 || ort + 0x20 + c > d.Length)
                        return T.X("Ein Teil der Datei fehlt.", "Part of the file is missing.");
                    try
                    {
                        using (var m = new MemoryStream(d, (int)ort + 0x22, (int)c - 2))
                        using (var z = new DeflateStream(m, CompressionMode.Decompress))
                        {
                            long s = 0;
                            int k;
                            while ((k = z.Read(puffer, 0, puffer.Length)) > 0)
                                s += k;
                            if (s < gr)
                                return T.X("Ein Teil der Datei ist beschädigt.", "Part of the file is damaged.");
                        }
                    }
                    catch (InvalidDataException)
                    {
                        return T.X("Ein Teil der Datei ist beschädigt.", "Part of the file is damaged.");
                    }
                }
                else if (ort + gr > d.Length)
                    return T.X("Ein Teil der Datei fehlt.", "Part of the file is missing.");
            }
            return null;
        }

        public static List<StandInfo> Alle(string spiel)
        {
            var o = spiel == null ? null : Spielart.Ordner(spiel);
            return o == null || !Spielart.Offen(o)
                ? new List<StandInfo>()
                : Directory.GetFiles(o).Where(Passt).Select(Lesen).OrderByDescending(s => s.Zeit).ToList();
        }

        public static List<StandInfo> Gross(IEnumerable<StandInfo> alle)
        {
            var l = alle.Where(s => !s.IstHeld && s.Fehler == null).ToList();
            return l.Where(s =>
                {
                    if (s.Groesse > 12L << 20)
                        return true;
                    var a = l.Where(x => x != s).Select(x => x.Groesse).OrderBy(x => x).ToList();
                    return a.Count >= 2 && s.Groesse > 5L << 20 && s.Groesse > a[a.Count / 2] * 2.5;
                })
                .ToList();
        }
    }
}
