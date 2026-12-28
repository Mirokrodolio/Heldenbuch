using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ancaria.Kern.Uebersetzen
{
    public sealed class Stelle
    {
        public int Start,
            Laenge;
        public string Text;
        public string Wo;
        public int Zeile;
        public char Huelle;
        public int GanzStart,
            GanzLaenge;
    }

    public static class Zerleger
    {
        public static List<Stelle> Finde(string datei, string inhalt) =>
            datei.EndsWith(".rml", StringComparison.OrdinalIgnoreCase) ? Rml(inhalt, 0, inhalt.Length, 1, "rml:") : Lua(inhalt);

        sealed class Ebene
        {
            public string Name = "";
            public char Art;
            public int Nr;
            public string Zuweisung = "";
        }

        static readonly HashSet<string> Woerter = new HashSet<string>
        {
            "and",
            "break",
            "do",
            "else",
            "elseif",
            "end",
            "false",
            "for",
            "function",
            "if",
            "in",
            "local",
            "nil",
            "not",
            "or",
            "repeat",
            "return",
            "then",
            "true",
            "until",
            "while",
        };

        public static string Geruest(string datei, string s)
        {
            var b = new StringBuilder();
            int p = 0;
            foreach (var x in Finde(datei, s))
            {
                int a = x.Start,
                    e = x.Start + x.Laenge;
                if (a < p)
                    continue;
                b.Append(s, p, a - p).Append('\u0001');
                p = e;
            }
            return b.Append(s, p, s.Length - p).ToString();
        }

        public static List<Stelle> Lua(string s)
        {
            var l = new List<Stelle>();
            var stapel = new Stack<Ebene>();
            stapel.Push(new Ebene());
            int i = 0,
                zeile = 1;
            string vor = "",
                vorvor = "";
            Stelle offen = null;
            void Danach(string t)
            {
                if (offen == null)
                    return;
                offen.Wo += t == ".." || t == ":" || t == "]" || t == "==" || t == "~=" || t == "or" ? t : "";
                offen = null;
            }
            void Zeichen(string t)
            {
                Danach(t);
                vorvor = vor;
                vor = t;
            }
            string Ort()
            {
                var e = stapel.Peek();
                var w =
                    e.Zuweisung.Length > 0 ? e.Zuweisung + "="
                    : e.Art == 0 ? ""
                    : e.Name + (e.Art == '{' ? "{}" : "#" + e.Nr);
                switch (vor)
                {
                    case "..":
                    case "==":
                    case "~=":
                    case "and":
                    case "or":
                    case "return":
                    case "[":
                    case "?":
                        return w + vor;
                }
                return w;
            }
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '\n')
                {
                    zeile++;
                    i++;
                    continue;
                }
                if (char.IsWhiteSpace(c) || c == '\uFEFF')
                {
                    i++;
                    continue;
                }
                if (c == '-' && i + 1 < s.Length && s[i + 1] == '-')
                {
                    int g = i + 2 < s.Length && s[i + 2] == '[' ? LangGrad(s, i + 2) : -1;
                    if (g >= 0)
                    {
                        int e = LangEnde(s, i + 2 + g + 2, g);
                        zeile += Zeilen(s, i, e);
                        i = e;
                    }
                    else
                    {
                        while (i < s.Length && s[i] != '\n')
                            i++;
                    }
                    continue;
                }
                if (c == '\'' || c == '"')
                {
                    int a = i + 1,
                        z = zeile;
                    i++;
                    while (i < s.Length && s[i] != c && s[i] != '\n')
                    {
                        if (s[i] == '\\' && i + 1 < s.Length)
                        {
                            if (s[i + 1] == '\n')
                                zeile++;
                            i++;
                        }
                        i++;
                    }
                    var t = Aufloesen(s.Substring(a, i - a));
                    if (t != null)
                    {
                        Danach("text");
                        l.Add(
                            offen = new Stelle
                            {
                                Start = a,
                                Laenge = i - a,
                                Text = t,
                                Wo = Ort(),
                                Zeile = z,
                                Huelle = c,
                                GanzStart = a - 1,
                                GanzLaenge = i - a + 2,
                            }
                        );
                        vorvor = vor;
                        vor = "text";
                    }
                    else
                        Zeichen("text");
                    i++;
                    continue;
                }
                if (c == '[')
                {
                    int g = LangGrad(s, i);
                    if (g >= 0)
                    {
                        int a = i + g + 2,
                            e = LangEnde(s, a, g),
                            z = zeile,
                            ende = Math.Max(a, e - g - 2);
                        zeile += Zeilen(s, i, e);
                        var t = s.Substring(a, ende - a);
                        if (t.IndexOf('<') >= 0 && t.IndexOf('>') >= 0)
                        {
                            Zeichen("text");
                            l.AddRange(Rml(s, a, ende, z, "lua-rml:"));
                        }
                        else
                        {
                            Danach("text");
                            l.Add(
                                offen = new Stelle
                                {
                                    Start = a,
                                    Laenge = ende - a,
                                    Text = t,
                                    Wo = Ort(),
                                    Zeile = z,
                                    Huelle = '[',
                                    GanzStart = i,
                                    GanzLaenge = e - i,
                                }
                            );
                            vorvor = vor;
                            vor = "text";
                        }
                        i = e;
                        continue;
                    }
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int a = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_'))
                        i++;
                    var w = s.Substring(a, i - a);
                    Zeichen(w);
                    if (stapel.Count == 1 && Woerter.Contains(w) && w != "and" && w != "or" && w != "not")
                        stapel.Peek().Zuweisung = "";
                    else if (w == "function" || w == "then" || w == "do" || w == "end" || w == "else" || w == "return" || w == "local")
                        stapel.Peek().Zuweisung = "";
                    continue;
                }
                if (char.IsDigit(c))
                {
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '.' && !(i + 1 < s.Length && s[i + 1] == '.')))
                        i++;
                    Zeichen("0");
                    continue;
                }
                string zwei = i + 1 < s.Length ? s.Substring(i, 2) : "";
                if (zwei == "..")
                {
                    bool drei = i + 2 < s.Length && s[i + 2] == '.';
                    Zeichen(drei ? "..." : "..");
                    i += drei ? 3 : 2;
                    continue;
                }
                if (zwei == "==" || zwei == "~=" || zwei == "<=" || zwei == ">=")
                {
                    Zeichen(zwei);
                    i += 2;
                    continue;
                }
                i++;
                switch (c)
                {
                    case '(':
                    case '{':
                    {
                        var e = new Ebene { Art = c };
                        bool ruf = c == '(' && vor.Length > 0 && (char.IsLetter(vor[0]) || vor[0] == '_') && !Woerter.Contains(vor);
                        if (ruf)
                            e.Name = vor;
                        else
                        {
                            var o = stapel.Peek();
                            e.Name = o.Zuweisung.Length > 0 ? o.Zuweisung : o.Name;
                        }
                        Zeichen(c.ToString());
                        stapel.Push(e);
                        break;
                    }
                    case ')':
                    case '}':
                        Zeichen(c.ToString());
                        if (stapel.Count > 1)
                            stapel.Pop();
                        break;
                    case ',':
                    case ';':
                        Zeichen(",");

                        {
                            var e = stapel.Peek();
                            e.Nr++;
                            e.Zuweisung = "";
                        }
                        break;
                    case '=':
                    {
                        var n = vor;
                        Zeichen("=");
                        if (n.Length > 0 && (char.IsLetter(n[0]) || n[0] == '_') && !Woerter.Contains(n))
                            stapel.Peek().Zuweisung = n;
                        else if (n == "]")
                            stapel.Peek().Zuweisung = "[]";
                        break;
                    }
                    default:
                        Zeichen(c.ToString());
                        break;
                }
            }
            return l;
        }

        internal static int LangGrad(string s, int i)
        {
            int j = i + 1;
            while (j < s.Length && s[j] == '=')
                j++;
            return j < s.Length && s[j] == '[' ? j - i - 1 : -1;
        }

        internal static int LangEnde(string s, int a, int g)
        {
            int e = s.IndexOf("]" + new string('=', g) + "]", a, StringComparison.Ordinal);
            return e < 0 ? s.Length : e + g + 2;
        }

        static int Zeilen(string s, int a, int e)
        {
            int n = 0;
            for (int i = a; i < e && i < s.Length; i++)
                if (s[i] == '\n')
                    n++;
            return n;
        }

        public static string Aufloesen(string roh)
        {
            if (roh.IndexOf('\\') < 0)
                return roh;
            var b = new List<byte>();
            var k = new StringBuilder();
            void Rein()
            {
                if (k.Length > 0)
                {
                    b.AddRange(Encoding.UTF8.GetBytes(k.ToString()));
                    k.Clear();
                }
            }
            for (int i = 0; i < roh.Length; i++)
            {
                if (roh[i] != '\\')
                {
                    k.Append(roh[i]);
                    continue;
                }
                if (++i >= roh.Length)
                    break;
                char c = roh[i];
                switch (c)
                {
                    case 'n':
                        k.Append('\n');
                        break;
                    case 't':
                        k.Append('\t');
                        break;
                    case 'r':
                        k.Append('\r');
                        break;
                    case 'a':
                        k.Append('\a');
                        break;
                    case 'b':
                        k.Append('\b');
                        break;
                    case 'f':
                        k.Append('\f');
                        break;
                    case 'v':
                        k.Append('\v');
                        break;
                    case 'x':
                        if (
                            i + 2 < roh.Length
                            && byte.TryParse(roh.Substring(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var h)
                        )
                        {
                            Rein();
                            b.Add(h);
                            i += 2;
                        }
                        break;
                    case 'u':
                    {
                        int e = i + 1 < roh.Length && roh[i + 1] == '{' ? roh.IndexOf('}', i) : -1;
                        if (
                            e > 0
                            && int.TryParse(
                                roh.Substring(i + 2, e - i - 2),
                                NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture,
                                out var u
                            )
                            && u < 0x110000
                            && (u < 0xD800 || u > 0xDFFF)
                        )
                        {
                            k.Append(char.ConvertFromUtf32(u));
                            i = e;
                        }
                        else
                            k.Append(c);
                        break;
                    }
                    case 'z':
                        while (i + 1 < roh.Length && char.IsWhiteSpace(roh[i + 1]))
                            i++;
                        break;
                    default:
                        if (char.IsDigit(c))
                        {
                            int n = 0,
                                j = i;
                            while (j < roh.Length && j < i + 3 && char.IsDigit(roh[j]))
                                n = n * 10 + roh[j++] - '0';
                            Rein();
                            b.Add((byte)n);
                            i = j - 1;
                        }
                        else
                            k.Append(c);
                        break;
                }
            }
            Rein();
            try
            {
                return new UTF8Encoding(false, true).GetString(b.ToArray());
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static string Verpacken(string t, char huelle)
        {
            if (huelle == '[' || huelle == '<')
                return t;
            var b = new StringBuilder();
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if (c == '\\' || c == huelle)
                    b.Append('\\').Append(c);
                else if (c == '\n')
                    b.Append("\\n");
                else if (c == '\t')
                    b.Append("\\t");
                else if (c == '\r')
                    b.Append("\\r");
                else if (c < 32)
                    b.Append('\\').Append(((int)c).ToString("000"));
                else
                    b.Append(c);
            }
            return b.ToString();
        }

        static readonly HashSet<string> Sichtbar = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "title",
            "data-title",
            "placeholder",
            "alt",
            "value",
            "label",
            "data-label",
            "data-tooltip",
        };

        public static List<Stelle> Rml(string s, int a, int ende, int zeile, string vorsatz)
        {
            var l = new List<Stelle>();
            int i = a,
                z = zeile;
            string marke = "";
            void Text(int von, int bis, string wo)
            {
                int zz = z + Zeilen(s, von, bis);
                while (von < bis && char.IsWhiteSpace(s[von]))
                {
                    if (s[von] == '\n')
                        z++;
                    von++;
                }
                while (bis > von && char.IsWhiteSpace(s[bis - 1]))
                    bis--;
                if (bis > von)
                    l.Add(
                        new Stelle
                        {
                            Start = von,
                            Laenge = bis - von,
                            Text = Glatt(s.Substring(von, bis - von)),
                            Wo = vorsatz + wo,
                            Zeile = z,
                            Huelle = '<',
                            GanzStart = von,
                            GanzLaenge = bis - von,
                        }
                    );
                z = zz;
            }
            while (i < ende)
            {
                int m = s.IndexOf('<', i, ende - i);
                if (m < 0)
                {
                    Text(i, ende, marke);
                    break;
                }
                if (m > i)
                    Text(i, m, marke);
                if (string.CompareOrdinal(s, m, "<!--", 0, 4) == 0)
                {
                    int k = s.IndexOf("-->", m, ende - m, StringComparison.Ordinal);
                    k = k < 0 ? ende : k + 3;
                    z += Zeilen(s, m, k);
                    i = k;
                    continue;
                }
                int j = m + 1;
                char q = '\0';
                while (j < ende && (q != '\0' || s[j] != '>'))
                {
                    if (q != '\0')
                    {
                        if (s[j] == q)
                            q = '\0';
                    }
                    else if (s[j] == '"' || s[j] == '\'')
                        q = s[j];
                    j++;
                }
                int n = m + 1;
                while (n < j && (char.IsLetterOrDigit(s[n]) || s[n] == '-' || s[n] == '/' || s[n] == '_'))
                    n++;
                var name = s.Substring(m + 1, n - m - 1);
                int p = n,
                    pz = z;
                while (p < j)
                {
                    int g = s.IndexOf('=', p, j - p);
                    if (g < 0)
                        break;
                    int an = g;
                    while (an > p && !char.IsWhiteSpace(s[an - 1]))
                        an--;
                    int w = g + 1;
                    while (w < j && char.IsWhiteSpace(s[w]))
                        w++;
                    if (w >= j)
                        break;
                    char u = s[w];
                    if (u != '"' && u != '\'')
                    {
                        p = w;
                        continue;
                    }
                    int we = s.IndexOf(u, w + 1, j - w - 1);
                    if (we < 0)
                        break;
                    var eig = s.Substring(an, g - an).Trim();
                    var wert = s.Substring(w + 1, we - w - 1);
                    bool ausdruck = eig.StartsWith("data-", StringComparison.Ordinal) && wert.IndexOf('\'') >= 0;
                    if (wert.Trim().Length > 0 && (Sichtbar.Contains(eig) || ausdruck))
                    {
                        z = pz + Zeilen(s, m, w);
                        Text(w + 1, we, name + "@" + eig);
                    }
                    p = we + 1;
                }
                z = pz + Zeilen(s, m, Math.Min(j + 1, ende));
                i = Math.Min(j + 1, ende);
                marke = name.TrimStart('/');
                if (name == "style" || name == "script")
                {
                    int k = s.IndexOf("</" + name, i, ende - i, StringComparison.OrdinalIgnoreCase);
                    k = k < 0 ? ende : k;
                    z += Zeilen(s, i, k);
                    i = k;
                }
            }
            return l;
        }

        public static string Glatt(string t)
        {
            var b = new StringBuilder();
            bool leer = false;
            foreach (var c in t)
            {
                if (char.IsWhiteSpace(c))
                {
                    leer = true;
                    continue;
                }
                if (leer && b.Length > 0)
                    b.Append(' ');
                leer = false;
                b.Append(c);
            }
            return b.ToString();
        }
    }
}
