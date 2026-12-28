using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Uebersetzen
{
    public static class GearDll
    {
        public sealed class Teil
        {
            public string Name;
            public int Ort,
                Groesse,
                Eintrag;
        }

        public static Dictionary<string, Teil> Teile(byte[] b)
        {
            int pe = I(b, 0x3c);
            if (b[0] != 'M' || I(b, pe) != 0x4550)
                throw new InvalidDataException("PE");
            int n = W(b, pe + 6),
                oh = W(b, pe + 20),
                dd = pe + 24 + (W(b, pe + 24) == 0x10b ? 96 : 112),
                rva = I(b, dd + 16);
            int Datei(int r)
            {
                for (int i = 0; i < n; i++)
                {
                    int o = pe + 24 + oh + 40 * i,
                        va = I(b, o + 12),
                        vs = I(b, o + 8),
                        rs = I(b, o + 16);
                    if (r >= va && r < va + Math.Max(vs, rs))
                        return I(b, o + 20) + r - va;
                }
                throw new InvalidDataException("RVA");
            }
            int basis = Datei(rva);
            var erg = new Dictionary<string, Teil>();
            IEnumerable<int[]> Kinder(int o)
            {
                int z = W(b, o + 12) + W(b, o + 14);
                for (int i = 0; i < z; i++)
                    yield return new[] { I(b, o + 16 + 8 * i), I(b, o + 20 + 8 * i) & 0x7fffffff };
            }
            foreach (var typ in Kinder(basis).Where(k => k[0] == 10))
            foreach (var name in Kinder(basis + typ[1]).Where(k => k[0] < 0))
            foreach (var sprache in Kinder(basis + name[1]))
            {
                int so = basis + (name[0] & 0x7fffffff),
                    l = W(b, so);
                var s = Encoding.Unicode.GetString(b, so + 2, 2 * l);
                int e = basis + sprache[1];
                erg[s] = new Teil
                {
                    Name = s,
                    Ort = Datei(I(b, e)),
                    Groesse = I(b, e + 4),
                    Eintrag = e,
                };
            }
            return erg;
        }

        static bool Gepackt(byte[] b, Teil t) => t.Groesse > 2 && b[t.Ort] == 0x1f && b[t.Ort + 1] == 0x8b;

        public static byte[] Lies(byte[] b, Teil t)
        {
            if (!Gepackt(b, t))
                return b.Skip(t.Ort).Take(t.Groesse).ToArray();
            using (var q = new GZipStream(new MemoryStream(b, t.Ort, t.Groesse), CompressionMode.Decompress))
            using (var z = new MemoryStream())
            {
                q.CopyTo(z);
                return z.ToArray();
            }
        }

        public static bool Schreibe(byte[] b, Teil t, string text, bool lua)
        {
            var roh = new UTF8Encoding(false).GetBytes(lua ? OhneKommentare(text) : Schlank(text));
            byte[] p;

            if (!Gepackt(b, t))
                p = roh;
            else
                using (var z = new MemoryStream())
                {
                    using (var q = new GZipStream(z, CompressionLevel.Optimal, true))
                        q.Write(roh, 0, roh.Length);
                    p = z.ToArray();
                }
            if (p.Length > t.Groesse)
                return false;
            Buffer.BlockCopy(p, 0, b, t.Ort, p.Length);
            for (int i = p.Length; i < t.Groesse; i++)
                b[t.Ort + i] = 0;

            Buffer.BlockCopy(BitConverter.GetBytes(p.Length), 0, b, t.Eintrag + 4, 4);
            t.Groesse = p.Length;
            return Lies(b, t).SequenceEqual(roh);
        }

        public static bool NurTexteAnders(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;
            try
            {
                var x = (byte[])a.Clone();
                var y = (byte[])b.Clone();
                foreach (var t in Teile(a).Values)
                foreach (var z in new[] { x, y })
                {
                    Array.Clear(z, t.Ort, t.Groesse);
                    Array.Clear(z, t.Eintrag + 4, 4);
                }
                return x.SequenceEqual(y);
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        static string Schlank(string s) =>
            Regex.Replace(Regex.Replace(s, @"<!--.*?-->|/\*.*?\*/", "", RegexOptions.Singleline), @"[ \t]*\r?\n[ \t]*", "\n");

        static string OhneKommentare(string s)
        {
            var b = new StringBuilder(s.Length);
            int i = 0;
            bool leer = true;
            while (i < s.Length)
            {
                char c = s[i];
                int e = i + 1;
                if (c == '\'' || c == '"')
                {
                    while (e < s.Length && s[e] != c)
                        e += s[e] == '\\' ? 2 : 1;
                    e = Math.Min(e + 1, s.Length);
                }
                else if (c == '[' && Zerleger.LangGrad(s, i) >= 0)
                {
                    int g = Zerleger.LangGrad(s, i);
                    e = Zerleger.LangEnde(s, i + g + 2, g);
                }
                else if (c == '-' && i + 1 < s.Length && s[i + 1] == '-')
                {
                    int g = i + 2 < s.Length && s[i + 2] == '[' ? Zerleger.LangGrad(s, i + 2) : -1;
                    if (g >= 0)
                        e = Zerleger.LangEnde(s, i + 2 + g + 2, g);
                    else
                    {
                        while (e < s.Length && s[e] != '\n')
                            e++;
                        if (leer)
                        {
                            i = e;
                            continue;
                        }
                    }
                }
                b.Append(s, i, e - i);
                leer = c == '\n' || leer && (c == ' ' || c == '\t' || c == '\r');
                i = e;
            }
            return b.ToString();
        }

        static int I(byte[] b, int o) => BitConverter.ToInt32(b, o);

        static int W(byte[] b, int o) => BitConverter.ToUInt16(b, o);
    }
}
