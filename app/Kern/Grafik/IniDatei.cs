using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public sealed class IniDatei
    {
        static readonly Encoding Bytes = Encoding.GetEncoding(28591);
        readonly Encoding art;
        readonly byte[] vorspann;
        readonly List<string> zeilen;

        IniDatei(Encoding a, byte[] v, string text)
        {
            art = a;
            vorspann = v;
            zeilen = Teilen(text);
        }

        public static IniDatei Lesen(string pfad) => Aus(File.Exists(pfad) ? Dateien.Lesen(pfad) : new byte[0]);

        public static IniDatei Aus(byte[] d) =>
            d.Length > 1 && d[0] == 0xFF && d[1] == 0xFE
                ? new IniDatei(Encoding.Unicode, new byte[] { 0xFF, 0xFE }, Encoding.Unicode.GetString(d, 2, d.Length - 2))
                : new IniDatei(Bytes, new byte[0], Bytes.GetString(d));

        public byte[] Inhalt() => vorspann.Concat(art.GetBytes(string.Concat(zeilen))).ToArray();

        static List<string> Teilen(string t)
        {
            var l = new List<string>();
            int a = 0;
            for (int i = 0; i < t.Length; i++)
                if (t[i] == '\n' || t[i] == '\r' && (i + 1 >= t.Length || t[i + 1] != '\n'))
                {
                    l.Add(t.Substring(a, i + 1 - a));
                    a = i + 1;
                }
            if (a < t.Length)
                l.Add(t.Substring(a));
            return l;
        }

        static string Abschnitt(string z)
        {
            z = z.Trim();
            int e;
            return z.StartsWith("[") && (e = z.IndexOf(']')) > 0 ? z.Substring(1, e - 1).Trim() : null;
        }

        static int Gleich(string z)
        {
            var t = z.TrimStart();
            return t.Length == 0 || t[0] == ';' || t[0] == '#' || t[0] == '[' ? -1 : z.IndexOf('=');
        }

        static bool Eins(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        void Bereich(string abschnitt, out int von, out int bis)
        {
            von = zeilen.FindIndex(z => Eins(Abschnitt(z), abschnitt));
            bis = -1;
            if (von < 0)
                return;
            von++;
            bis = zeilen.FindIndex(von, z => Abschnitt(z) != null);
            if (bis < 0)
                bis = zeilen.Count;
        }

        int Zeile(string abschnitt, string name)
        {
            Bereich(abschnitt, out var a, out var b);
            if (a >= 0)
                for (int i = a; i < b; i++)
                {
                    int g = Gleich(zeilen[i]);
                    if (g > 0 && Eins(zeilen[i].Substring(0, g).Trim(), name))
                        return i;
                }
            return -1;
        }

        public string Wert(string abschnitt, string name)
        {
            int i = Zeile(abschnitt, name);
            if (i < 0)
                return null;
            var w = zeilen[i].Substring(zeilen[i].IndexOf('=') + 1).Trim();
            return w.Length > 1 && (w[0] == '"' || w[0] == '\'') && w[w.Length - 1] == w[0] ? w.Substring(1, w.Length - 2) : w;
        }

        public void Setzen(string abschnitt, string name, string wert)
        {
            if (wert.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
                throw new ArgumentException("wert");
            int i = Zeile(abschnitt, name);
            var ende = zeilen
                .Select(z =>
                    z.EndsWith("\r\n") ? "\r\n"
                    : z.EndsWith("\n") ? "\n"
                    : null
                )
                .FirstOrDefault(z => z != null)
                ?? "\r\n";
            if (i >= 0)
            {
                var z = zeilen[i];
                int g = z.IndexOf('=') + 1,
                    a = g;
                while (a < z.Length && (z[a] == ' ' || z[a] == '\t'))
                    a++;
                int b = z.Length;
                while (b > a && char.IsWhiteSpace(z[b - 1]))
                    b--;
                zeilen[i] = z.Substring(0, a) + wert + z.Substring(b);
                return;
            }
            Bereich(abschnitt, out var von, out var bis);
            if (zeilen.Count > 0 && !zeilen[zeilen.Count - 1].EndsWith("\n"))
                zeilen[zeilen.Count - 1] += ende;
            if (von < 0)
            {
                if (zeilen.Count > 0 && zeilen[zeilen.Count - 1].Trim().Length > 0)
                    zeilen.Add(ende);
                zeilen.Add("[" + abschnitt + "]" + ende);
                zeilen.Add(name + "=" + wert + ende);
                return;
            }
            int nach = von;
            for (int k = von; k < bis; k++)
                if (Gleich(zeilen[k]) > 0)
                    nach = k + 1;
            zeilen.Insert(nach, name + "=" + wert + ende);
        }
    }
}
