using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ancaria.Kern.Packer
{
    public static class Bin
    {
        public static readonly Encoding Cp1252 = Encoding.GetEncoding(1252);

        public static ushort U16(byte[] d, int o) => (ushort)(d[o] | d[o + 1] << 8);

        public static short I16(byte[] d, int o) => (short)U16(d, o);

        public static uint U32(byte[] d, int o) => (uint)(d[o] | d[o + 1] << 8 | d[o + 2] << 16 | d[o + 3] << 24);

        public static int I32(byte[] d, int o) => (int)U32(d, o);

        public static void Setze16(byte[] d, int o, int v)
        {
            d[o] = (byte)v;
            d[o + 1] = (byte)(v >> 8);
        }

        public static void Setze32(byte[] d, int o, uint v)
        {
            d[o] = (byte)v;
            d[o + 1] = (byte)(v >> 8);
            d[o + 2] = (byte)(v >> 16);
            d[o + 3] = (byte)(v >> 24);
        }

        public static byte[] Teil(byte[] d, long o, long n)
        {
            var r = new byte[n];
            Buffer.BlockCopy(d, (int)o, r, 0, (int)n);
            return r;
        }

        public static bool Gleich(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, b))
                return true;
            if (a == null || b == null || a.Length != b.Length)
                return false;
            return Gleich(a, 0, b, 0, a.Length);
        }

        public static unsafe bool Gleich(byte[] a, int ao, byte[] b, int bo, int n)
        {
            if (ao < 0 || bo < 0 || ao + n > a.Length || bo + n > b.Length)
                return false;
            if (n == 0)
                return true;
            fixed (
                byte* pa = &a[ao],
                    pb = &b[bo]
            )
            {
                byte* x = pa,
                    y = pb;
                int i = 0;
                for (; i + 8 <= n; i += 8)
                    if (*(long*)(x + i) != *(long*)(y + i))
                        return false;
                for (; i < n; i++)
                    if (x[i] != y[i])
                        return false;
            }
            return true;
        }

        public static bool LeerAb(byte[] d, int o, int n)
        {
            for (int i = 0; i < n; i++)
                if (d[o + i] != 0)
                    return false;
            return true;
        }

        public static string Name(byte[] d, int o, int max)
        {
            int n = 0;
            while (n < max && o + n < d.Length && d[o + n] != 0)
                n++;
            return Cp1252.GetString(d, o, n);
        }

        static readonly uint[] tafel = Tafel();

        static uint[] Tafel()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[i] = c;
            }
            return t;
        }

        public static uint Crc32(byte[] d, int o = 0, int n = -1)
        {
            if (n < 0)
                n = d.Length - o;
            uint c = 0xFFFFFFFF;
            for (int i = 0; i < n; i++)
                c = tafel[(c ^ d[o + i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFF;
        }

        public static uint Crc32(Stream s)
        {
            var b = new byte[1 << 20];
            uint c = 0xFFFFFFFF;
            int n;
            while ((n = s.Read(b, 0, b.Length)) > 0)
                for (int i = 0; i < n; i++)
                    c = tafel[(c ^ b[i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFF;
        }

        public static uint Textschluessel(string name)
        {
            int h = 0;
            unchecked
            {
                foreach (var z in Cp1252.GetBytes(name))
                {
                    int c = z >= 'a' && z <= 'z' ? z - 32 : (sbyte)z;
                    h = (c + h * 113) % 999999991;
                }
            }
            return (uint)h & 0x7FFFFFFF;
        }

        public static byte[] AllesLesen(Stream s)
        {
            using (var m = new MemoryStream())
            {
                s.CopyTo(m, 1 << 20);
                return m.ToArray();
            }
        }

        public static void GenauLesen(Stream s, byte[] b, int o, int n)
        {
            while (n > 0)
            {
                int k = s.Read(b, o, n);
                if (k <= 0)
                    throw new EndOfStreamException(T.X("Datei ist kürzer als erwartet", "file is shorter than expected"));
                o += k;
                n -= k;
            }
        }

        public static byte[] ZlibAuf(byte[] d)
        {
            try
            {
                using (var m = new MemoryStream(d, 2, d.Length - 2))
                using (var z = new DeflateStream(m, CompressionMode.Decompress))
                    return AllesLesen(z);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void SchreibeDatei(string pfad, byte[] d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pfad));
            File.WriteAllBytes(pfad, d);
        }
    }

    public sealed class Schreiber
    {
        readonly MemoryStream m = new MemoryStream();
        public int Laenge => (int)m.Length;

        public Schreiber U32(uint v)
        {
            m.WriteByte((byte)v);
            m.WriteByte((byte)(v >> 8));
            m.WriteByte((byte)(v >> 16));
            m.WriteByte((byte)(v >> 24));
            return this;
        }

        public Schreiber Bytes(byte[] b)
        {
            m.Write(b, 0, b.Length);
            return this;
        }

        public Schreiber Bytes(byte[] b, int o, int n)
        {
            m.Write(b, o, n);
            return this;
        }

        public byte[] Fertig() => m.ToArray();
    }
}
