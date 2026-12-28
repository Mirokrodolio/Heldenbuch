using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Baukasten
{
    static class Skriptsatz
    {
        public static readonly string[] Helden =
        {
            "SERAPHIM",
            "GLADIATOR",
            "MAGICIAN",
            "DARKELVE",
            "ELVE",
            "VAMPIRELADY",
            "ZWERG",
            "DAEMONIN",
        };

        public static int Nummer(string kennung)
        {
            uint c = Spieldaten.Crc32(Encoding.UTF8.GetBytes(kennung));
            int n = 3100 + (int)(c % 1900);
            return n >= 3600 ? n : 3600 + (int)(c / 1900 % 1400);
        }

        static readonly Encoding Ansi = Encoding.GetEncoding(1252);

        public static byte[] Befehl(int nummer, params object[] angaben)
        {
            var b = new MemoryStream();
            void W(byte[] x) => b.Write(x, 0, x.Length);
            W(new byte[4]);
            foreach (var a in angaben)
                if (a is int i)
                {
                    b.WriteByte(0x0B);
                    W(BitConverter.GetBytes(i));
                }
                else
                {
                    b.WriteByte(0x01);
                    W(Ansi.GetBytes((string)a));
                    b.WriteByte(0);
                }
            var r = b.ToArray();
            BitConverter.GetBytes((ushort)nummer).CopyTo(r, 0);
            BitConverter.GetBytes((ushort)r.Length).CopyTo(r, 2);
            return r;
        }

        public static byte[] Einrichten(int quest) => Befehl(0x15, quest);

        public static byte[] Buch(int quest, int art, string text) => Befehl(0x35, quest, art, "res:" + text);

        public static byte[] Pfeil(int quest, Ort o) =>
            o == null ? Befehl(0x40, "off", quest) : Befehl(0x3F, (int)(o.X / Ort.Feld), (int)(o.Y / Ort.Feld), quest);

        public static byte[] Nebenquest() => Befehl(0x57, 1);

        public static byte[] Meldung(string text) => Befehl(0x84, 0, "res:" + text);

        public static byte[] Erledigt() => Befehl(0x0F);

        public static byte[] Verloren() => Befehl(0x36);

        public static byte[] Nichts() => Befehl(0x3E);

        public static Dictionary<string, byte[]> Dateien(
            int quest,
            string titel,
            IEnumerable<KeyValuePair<string, byte[][]>> funktionen,
            IDictionary<string, string> texte
        )
        {
            var code = new MemoryStream();
            var tafel = new MemoryStream();
            var f = funktionen.ToList();
            void W(Stream s, byte[] x) => s.Write(x, 0, x.Length);
            void I(int x) => W(tafel, BitConverter.GetBytes(x));
            I(f.Count + 1);
            W(tafel, new byte[84]);
            foreach (var x in f)
            {
                var c = x.Value.SelectMany(b => b).ToArray();
                W(tafel, Fest(x.Key, 64));
                I((int)code.Length);
                I(c.Length);
                I(x.Key.EndsWith("_an") ? -1 : quest);
                I(0);
                I(0);
                W(code, c);
            }
            I(1);
            I(quest);
            W(tafel, Fest(titel, 256));
            W(tafel, new byte[32]);
            var r = new Dictionary<string, byte[]>();
            foreach (var h in Helden)
            {
                string o = "bin\\TYPE_NPC_" + h + "\\";
                r[o + "startcode.bin"] = Einrichten(quest);
                r[o + "FunkCode.bin"] = code.ToArray();
                r[o + "Vectoren.bin"] = tafel.ToArray();
            }
            foreach (var s in new[] { "us", "de" })
                r["scripts\\" + s + "\\global.res"] = Texte(texte);
            return r;
        }

        static byte[] Fest(string s, int n)
        {
            var r = new byte[n];
            var b = Ansi.GetBytes(s);
            Buffer.BlockCopy(b, 0, r, 0, Math.Min(b.Length, n - 1));
            return r;
        }

        static byte[] Texte(IDictionary<string, string> texte)
        {
            var e = texte
                .Select(t => new KeyValuePair<uint, byte[]>(
                    Spieldaten.Schluessel(t.Key),
                    Encoding.Unicode.GetBytes(t.Value.Replace("\r", "").Replace("\n", "<n>"))
                ))
                .OrderBy(t => t.Key)
                .ToList();
            var kopf = new MemoryStream();
            var inhalt = new MemoryStream();
            void I(uint x) => kopf.Write(BitConverter.GetBytes(x), 0, 4);
            I((uint)e.Count);
            foreach (var t in e)
            {
                I(t.Key);
                I((uint)(e.Count * 16 + inhalt.Length));
                I(0);
                I((uint)t.Value.Length);
                inhalt.Write(t.Value, 0, t.Value.Length);
            }
            inhalt.WriteTo(kopf);
            return kopf.ToArray();
        }
    }
}
