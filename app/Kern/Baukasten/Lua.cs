using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Baukasten
{
    public static class Lua
    {
        public static string Str(string s)
        {
            var b = new StringBuilder("'");
            foreach (char c in (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n'))
                switch (c)
                {
                    case '\\':
                        b.Append("\\\\");
                        break;
                    case '\'':
                        b.Append("\\'");
                        break;
                    case '\n':
                        b.Append("\\n");
                        break;
                    case '\t':
                        b.Append(' ');
                        break;
                    default:
                        if (c >= ' ')
                            b.Append(c);
                        break;
                }
            return b.Append('\'').ToString();
        }

        public static string Zahl(double d) => d.ToString("0.####", CultureInfo.InvariantCulture);

        public static string Kommentar(string s)
        {
            s = Regex.Replace(s ?? "", @"\s+", " ").Trim();
            return s.Length > 70 ? s.Substring(0, 67) + "..." : s;
        }

        public static string Baue(string vorlage, IDictionary<string, string> werte, IDictionary<string, string> teile, bool deutsch)
        {
            var aus = new List<string>();
            var stapel = new Stack<bool>();
            Zeilen(vorlage, werte, teile, deutsch, aus, stapel);
            if (stapel.Count != 0)
                throw new InvalidOperationException("Vorlage: --@ende fehlt");

            var b = new StringBuilder();
            bool leer = true;
            foreach (var z in aus)
            {
                bool l = z.Length == 0;
                if (l && leer)
                    continue;
                b.Append(z).Append('\n');
                leer = l;
            }
            return b.ToString().TrimEnd('\n') + "\n";
        }

        static void Zeilen(
            string vorlage,
            IDictionary<string, string> werte,
            IDictionary<string, string> teile,
            bool deutsch,
            List<string> aus,
            Stack<bool> stapel
        )
        {
            foreach (var roh in vorlage.Replace("\r\n", "\n").Split('\n'))
            {
                string t = roh.Trim();
                if (t.StartsWith("--@wenn "))
                {
                    string x = t.Substring(8).Trim();
                    bool nicht = x.StartsWith("!");
                    if (nicht)
                        x = x.Substring(1);
                    stapel.Push((werte.TryGetValue("?" + x, out var v) && v == "1") != nicht);
                    continue;
                }
                if (t == "--@sonst")
                {
                    stapel.Push(!stapel.Pop());
                    continue;
                }
                if (t == "--@ende")
                {
                    stapel.Pop();
                    continue;
                }
                bool an = true;
                foreach (var s in stapel)
                    an &= s;
                if (!an)
                    continue;
                if (t.StartsWith("--@teil "))
                {
                    Zeilen(teile[t.Substring(8).Trim()], werte, teile, deutsch, aus, stapel);
                    continue;
                }
                string z = roh.TrimEnd();
                if (z.EndsWith("--@de"))
                {
                    if (!deutsch)
                        continue;
                    z = z.Substring(0, z.Length - 5).TrimEnd();
                }
                else if (z.EndsWith("--@en"))
                {
                    if (deutsch)
                        continue;
                    z = z.Substring(0, z.Length - 5).TrimEnd();
                }

                var allein = Regex.Match(z, @"^(\s*)\{\{(\w+)\}\}$");
                if (allein.Success)
                {
                    string w = werte[allein.Groups[2].Value];
                    if (w.Length > 0)
                        foreach (var teil in w.TrimEnd('\n').Split('\n'))
                            aus.Add(allein.Groups[1].Value + teil);
                    continue;
                }
                aus.Add(
                    Regex.Replace(z, @"\{\{(\w+)\}\}", m =>
                        werte.TryGetValue(m.Groups[1].Value, out var v)
                            ? v
                            : throw new InvalidOperationException("Vorlage: Wert fehlt: " + m.Value)
                    )
                );
            }
        }
    }
}
