using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ancaria.Kern.Spielstand
{
    public sealed class LeseFehler : Exception
    {
        public LeseFehler(string text, Exception grund = null)
            : base(text, grund) { }
    }

    public sealed class SacredDatei
    {
        const uint Gepackt = 0xBAADC0DE;
        readonly byte[] d;
        readonly Dictionary<uint, KeyValuePair<uint, uint>> tafel = new Dictionary<uint, KeyValuePair<uint, uint>>();
        public string Pfad { get; }
        public bool IstHeld { get; }
        public bool Netz { get; }
        public DateTime Zeit { get; }
        public long Groesse => d.Length;

        public bool Abgeschnitten { get; }

        public SacredDatei(string pfad)
        {
            Pfad = pfad;
            d = Roh(pfad);
            if (d.Length == 0)
                throw new LeseFehler(T.X("Die Datei ist leer.", "The file is empty."));
            if (d.Length < 0x110 || d[0] != 'A' || d[1] != 'M' || (d[2] != 'S' && d[2] != 'H'))
                throw new LeseFehler(T.X("Das ist keine Datei von Sacred.", "This is not a Sacred file."));
            IstHeld = d[2] == 'H';
            if (d[3] != 0x1B)
                throw new LeseFehler(
                    T.X("Die Datei stammt aus einer anderen Fassung von Sacred.", "The file comes from another version of Sacred.")
                );
            uint n = U(4);
            if (n > 1024 || 0x100 + 12 * n > d.Length)
                throw Kaputt();
            for (int i = 0; i < n; i++)
            {
                uint typ = U(0x100 + 12 * i),
                    ort = U(0x104 + 12 * i),
                    gr = U(0x108 + 12 * i);
                if (ort == 0 || gr == 0 || tafel.ContainsKey(typ))
                    continue;
                tafel[typ] = new KeyValuePair<uint, uint>(ort, gr);
                if (ort + 8L > d.Length || ort + (U((int)ort) == Gepackt ? 0x20L + U((int)ort + 4) : gr) > d.Length)
                    Abgeschnitten = true;
            }
            Zeit = File.GetLastWriteTime(pfad);
            if (!IstHeld)
            {
                Netz = U(0x2C) == 1;
                try
                {
                    if (U(0x5C) > 2000 && U(0x5C) < 2200)
                        Zeit = new DateTime((int)U(0x5C), (int)U(0x60), (int)U(0x64), (int)U(0x6C), (int)U(0x70), (int)U(0x74));
                }
                catch (ArgumentOutOfRangeException) { }
            }
        }

        public static byte[] Roh(string pfad)
        {
            try
            {
                using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (f.Length > 256L << 20)
                        throw new LeseFehler(T.X("Die Datei ist viel zu groß.", "The file is far too large."));
                    var r = new byte[f.Length];
                    int p = 0,
                        k;
                    while (p < r.Length && (k = f.Read(r, p, r.Length - p)) > 0)
                        p += k;
                    if (p != r.Length)
                        Array.Resize(ref r, p);
                    return r;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new LeseFehler(T.X("Die Datei lässt sich nicht öffnen: ", "The file cannot be opened: ") + e.Message, e);
            }
        }

        internal static LeseFehler Kaputt(Exception e = null) =>
            new LeseFehler(
                T.X(
                    "Die Datei ist beschädigt oder unvollständig. Falls das Spiel gerade speichert, bitte gleich noch einmal versuchen.",
                    "The file is damaged or incomplete. If the game is saving right now, please try again in a moment."
                ),
                e
            );

        public bool Hat(uint typ) => tafel.ContainsKey(typ);

        public byte[] Abschnitt(uint typ)
        {
            if (!tafel.TryGetValue(typ, out var t))
                return null;
            uint ort = t.Key,
                gr = t.Value;
            if (ort >= d.Length || gr > 128u << 20)
                throw Kaputt();
            var aus = new byte[gr];
            if (ort + 0x22 <= d.Length && U((int)ort) == Gepackt)
            {
                long laenge = Math.Min(U((int)ort + 4), d.Length - ort - 0x20);
                if (laenge < 3)
                    throw Kaputt();
                try
                {
                    using (var m = new MemoryStream(d, (int)ort + 0x22, (int)laenge - 2))
                    using (var z = new DeflateStream(m, CompressionMode.Decompress))
                    {
                        int p = 0,
                            k;
                        while (p < aus.Length && (k = z.Read(aus, p, aus.Length - p)) > 0)
                            p += k;
                        if (p != aus.Length)
                            throw Kaputt();
                    }
                }
                catch (InvalidDataException e)
                {
                    throw Kaputt(e);
                }
                return aus;
            }
            if (ort + gr > d.Length)
                throw Kaputt();
            Buffer.BlockCopy(d, (int)ort, aus, 0, aus.Length);
            return aus;
        }

        uint U(int o) => BitConverter.ToUInt32(d, o);
    }

    static class Lies
    {
        public static readonly Encoding Alt = Encoding.GetEncoding(1252);

        public static uint U32(byte[] d, int o)
        {
            if (o < 0 || o + 4 > d.Length)
                throw SacredDatei.Kaputt();
            return BitConverter.ToUInt32(d, o);
        }

        public static int I32(byte[] d, int o) => unchecked((int)U32(d, o));

        public static int U16(byte[] d, int o)
        {
            if (o < 0 || o + 2 > d.Length)
                throw SacredDatei.Kaputt();
            return BitConverter.ToUInt16(d, o);
        }

        public static string Text(byte[] d, int o, int hoechstens)
        {
            int n = 0;
            while (n < hoechstens && o + n < d.Length && d[o + n] != 0)
                n++;
            return Alt.GetString(d, o, n);
        }

        public static string Text16(byte[] d, int o, int zeichen)
        {
            int n = 0;
            while (n < zeichen && o + 2 * n + 2 <= d.Length && (d[o + 2 * n] | d[o + 2 * n + 1]) != 0)
                n++;
            return Encoding.Unicode.GetString(d, o, 2 * n);
        }

        public static int Suche(byte[] d, byte[] was, int ab)
        {
            int ende = d.Length - was.Length;
            for (int i = Math.Max(0, ab); i <= ende; )
            {
                i = Array.IndexOf(d, was[0], i, ende - i + 1);
                if (i < 0)
                    return -1;
                int k = 1;
                while (k < was.Length && d[i + k] == was[k])
                    k++;
                if (k == was.Length)
                    return i;
                i++;
            }
            return -1;
        }
    }
}
