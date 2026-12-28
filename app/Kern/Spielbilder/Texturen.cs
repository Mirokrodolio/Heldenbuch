using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ancaria.Kern.Spielbilder
{
    public sealed class Rohbild
    {
        public int B,
            H;
        public byte[] D;

        public Rohbild(int b, int h, byte[] d = null)
        {
            B = b;
            H = h;
            D = d ?? new byte[4 * b * h];
        }

        public void Legen(Rohbild r, int x, int y)
        {
            for (int z = Math.Max(0, -y); z < r.H && y + z < H; z++)
            {
                int n = Math.Min(r.B, B - x);
                if (n > 0 && x >= 0)
                    Buffer.BlockCopy(r.D, 4 * z * r.B, D, 4 * ((y + z) * B + x), 4 * n);
            }
        }

        public byte[] Png()
        {
            bool deckt = true;
            for (int i = 3; i < D.Length && deckt; i += 4)
                deckt = D[i] == 255;
            int k = deckt ? 3 : 4;
            var zeilen = new byte[H * (1 + k * B)];
            int z = 0,
                q = 0;
            for (int y = 0; y < H; y++)
            {
                zeilen[z++] = 0;
                for (int x = 0; x < B; x++, q += 4)
                for (int i = 0; i < k; i++)
                    zeilen[z++] = D[q + i];
            }
            var m = new MemoryStream();
            m.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 13, 10, 26, 10 }, 0, 8);
            void Stueck(string art, byte[] d)
            {
                var n = Encoding.ASCII.GetBytes(art);
                Zahl(m, (uint)d.Length);
                m.Write(n, 0, 4);
                m.Write(d, 0, d.Length);
                Zahl(m, Crc(d, Crc(n, 0xFFFFFFFF)) ^ 0xFFFFFFFF);
            }
            var kopf = new MemoryStream();
            Zahl(kopf, (uint)B);
            Zahl(kopf, (uint)H);
            kopf.Write(new byte[] { 8, (byte)(deckt ? 2 : 6), 0, 0, 0 }, 0, 5);
            Stueck("IHDR", kopf.ToArray());
            var daten = new MemoryStream();
            daten.WriteByte(0x78);
            daten.WriteByte(0x01);
            using (var s = new DeflateStream(daten, CompressionLevel.Fastest, true))
                s.Write(zeilen, 0, zeilen.Length);
            uint a = 1,
                b = 0;
            foreach (var x in zeilen)
            {
                a = (a + x) % 65521;
                b = (b + a) % 65521;
            }
            Zahl(daten, b << 16 | a);
            Stueck("IDAT", daten.ToArray());
            Stueck("IEND", new byte[0]);
            return m.ToArray();
        }

        static void Zahl(Stream s, uint v)
        {
            s.WriteByte((byte)(v >> 24));
            s.WriteByte((byte)(v >> 16));
            s.WriteByte((byte)(v >> 8));
            s.WriteByte((byte)v);
        }

        static readonly uint[] tafel = Tafel();

        static uint[] Tafel()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1;
                t[i] = c;
            }
            return t;
        }

        static uint Crc(byte[] d, uint c)
        {
            foreach (var x in d)
                c = tafel[(c ^ x) & 255] ^ c >> 8;
            return c;
        }
    }

    public sealed class TexturArchiv : IDisposable
    {
        readonly FileStream datei;
        readonly uint[] art,
            ort,
            groesse;
        readonly string[] namen;
        readonly Dictionary<string, int> nummern = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public TexturArchiv(string pfad)
        {
            datei = new FileStream(
                pfad,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                4096,
                FileOptions.RandomAccess
            );
            try
            {
                var k = Lies(0, 8);
                if (k.Length < 8 || k[0] != 'T' || k[1] != 'E' || k[2] != 'X')
                    throw new InvalidDataException("texture.pak");
                int n = BitConverter.ToInt32(k, 4);
                if (n < 0 || n > 200000 || 256 + 12L * n > datei.Length)
                    throw new InvalidDataException("texture.pak");
                var t = Lies(256, 12 * n);
                art = new uint[n];
                ort = new uint[n];
                groesse = new uint[n];
                namen = new string[n];
                for (int i = 0; i < n; i++)
                {
                    art[i] = BitConverter.ToUInt32(t, 12 * i);
                    ort[i] = BitConverter.ToUInt32(t, 12 * i + 4);
                    groesse[i] = BitConverter.ToUInt32(t, 12 * i + 8);
                    if (ort[i] == 0 || ort[i] + 80L > datei.Length)
                    {
                        ort[i] = 0;
                        continue;
                    }
                    var b = Lies(ort[i], 64);
                    int l = Array.IndexOf(b, (byte)0);
                    namen[i] = Encoding.GetEncoding(28591).GetString(b, 0, l < 0 ? 64 : l);
                    nummern[namen[i]] = i;
                }
            }
            catch
            {
                datei.Dispose();
                throw;
            }
        }

        public string Name(int i) => i >= 0 && i < namen.Length && ort[i] != 0 ? namen[i] : null;

        public int Nummer(string name)
        {
            if (nummern.TryGetValue(name, out var i))
                return i;
            int p = name.LastIndexOf('.');
            return nummern.TryGetValue((p < 0 ? name : name.Substring(0, p)) + ".TGA", out i) ? i : -1;
        }

        public Rohbild Bild(int i)
        {
            if (Name(i) == null || art[i] != 4 && art[i] != 6)
                return null;
            var kopf = Lies(ort[i] + 32L, 4);
            if (kopf.Length < 4)
                return null;
            int b = BitConverter.ToUInt16(kopf, 0),
                h = BitConverter.ToUInt16(kopf, 2);
            if (b == 0 || h == 0 || b > 4096 || h > 4096)
                return null;
            int n = b * h;
            var r = new Rohbild(b, h);
            var roh = Lies(ort[i] + 80L, (int)Math.Min(datei.Length - ort[i] - 80, Math.Min(groesse[i], 32u << 20) + 4096L));
            if (art[i] == 6)
            {
                if (roh.Length < 4 * n)
                    return null;
                for (int k = 0; k < 4 * n; k += 4)
                {
                    r.D[k] = roh[k + 2];
                    r.D[k + 1] = roh[k + 1];
                    r.D[k + 2] = roh[k];
                    r.D[k + 3] = roh[k + 3];
                }
                return r;
            }
            var p = new byte[2 * n];
            int da = 0;
            try
            {
                using (var z = new DeflateStream(new MemoryStream(roh, 2, roh.Length - 2), CompressionMode.Decompress))
                    while (da < p.Length)
                    {
                        int m = z.Read(p, da, p.Length - da);
                        if (m <= 0)
                            break;
                        da += m;
                    }
            }
            catch (InvalidDataException)
            {
                return null;
            }
            if (da < p.Length)
                return null;
            for (int k = 0; k < n; k++)
            {
                int v = p[2 * k] | p[2 * k + 1] << 8;
                r.D[4 * k] = (byte)((v >> 8 & 15) * 17);
                r.D[4 * k + 1] = (byte)((v >> 4 & 15) * 17);
                r.D[4 * k + 2] = (byte)((v & 15) * 17);
                r.D[4 * k + 3] = (byte)((v >> 12) * 17);
            }
            return r;
        }

        byte[] Lies(long o, int anzahl)
        {
            var b = new byte[Math.Max(0, anzahl)];
            int da = 0;
            lock (datei)
            {
                datei.Position = o;
                while (da < b.Length)
                {
                    int n = datei.Read(b, da, b.Length - da);
                    if (n <= 0)
                        break;
                    da += n;
                }
            }
            if (da < b.Length)
                Array.Resize(ref b, da);
            return b;
        }

        public void Dispose() => datei.Dispose();
    }
}
