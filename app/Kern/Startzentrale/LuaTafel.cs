using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class LuaTafel
    {
        public readonly Dictionary<string, object> Felder = new Dictionary<string, object>();
        public readonly List<object> Liste = new List<object>();
        public bool Unklar;

        public const int Hoechstens = 500;

        public string Text(string n) =>
            Felder.TryGetValue(n, out var v)
                ? v as string ?? (v is double d ? d.ToString("0.####", CultureInfo.InvariantCulture) : null)
                : null;

        public bool? Ja(string n) => Felder.TryGetValue(n, out var v) && v is bool b ? b : (bool?)null;

        public List<string> Texte(string n)
        {
            var l = new List<string>();
            if (Felder.TryGetValue(n, out var v) && v is LuaTafel t)
                foreach (var x in t.Liste)
                    if (x is string s && s.Length <= 200 && l.Count < 200)
                        l.Add(s);
            return l;
        }

        public static LuaTafel Lesen(string quelle)
        {
            var l = new Leser(quelle);
            var orte = new Dictionary<string, object>();
            LuaTafel letzte = null;
            int tiefe = 0;
            while (l.Art != Z.Ende)
            {
                if (l.Art == Z.Name)
                {
                    var w = l.Wort;
                    if (w == "function" || w == "do" || w == "then" || w == "repeat")
                    {
                        if (w != "then" || !l.Elseif)
                            tiefe++;
                        l.Elseif = false;
                        l.Weiter();
                        continue;
                    }
                    if (w == "elseif")
                    {
                        l.Elseif = true;
                        l.Weiter();
                        continue;
                    }
                    if (w == "end" || w == "until")
                    {
                        tiefe--;
                        l.Weiter();
                        continue;
                    }
                    if (tiefe <= 0 && w == "local")
                    {
                        l.Weiter();
                        if (l.Art == Z.Name && l.Wort != "function")
                        {
                            var n = l.Wort;
                            l.Weiter();
                            if (l.Ist("="))
                            {
                                l.Weiter();
                                orte[n] = l.Ausdruck(orte);
                            }
                        }
                        continue;
                    }
                    if (tiefe <= 0 && w == "for" && l.Schleife(orte))
                        continue;
                    if (tiefe <= 0 && orte.TryGetValue(w, out var x) && x is LuaTafel && l.Zuweisung(orte))
                        continue;
                    if (orte.TryGetValue(w, out var y) && y is LuaTafel u)
                        u.Unklar = true;
                    if (tiefe <= 0 && w == "return")
                    {
                        l.Weiter();
                        if (l.Ausdruck(orte) is LuaTafel t)
                            letzte = t;
                        continue;
                    }
                }
                l.Weiter();
            }
            if (letzte == null)
                throw new FormatException("mod.lua");
            return letzte;
        }

        enum Z
        {
            Ende,
            Name,
            Text,
            Zahl,
            Zeichen,
        }

        sealed class Leser
        {
            readonly string q;
            int p;
            int runde;
            public Z Art;
            public string Wort;
            public double Wert;
            public bool Elseif;

            public Leser(string s)
            {
                q = s ?? "";
                if (q.Length > 512 * 1024)
                    throw new FormatException("mod.lua");
                if (q.Length > 0 && q[0] == '\uFEFF')
                    p = 1;
                Weiter();
            }

            public bool Ist(string z) => Art == Z.Zeichen && Wort == z;

            char C(int i = 0) => p + i < q.Length ? q[p + i] : '\0';

            public void Weiter()
            {
                for (; ; )
                {
                    while (p < q.Length && char.IsWhiteSpace(q[p]))
                        p++;
                    if (C() == '-' && C(1) == '-')
                    {
                        p += 2;
                        if (C() == '[' && Lang(out _))
                            continue;
                        while (p < q.Length && q[p] != '\n')
                            p++;
                        continue;
                    }
                    break;
                }
                if (p >= q.Length)
                {
                    Art = Z.Ende;
                    Wort = "";
                    return;
                }
                char c = C();
                if (char.IsLetter(c) || c == '_')
                {
                    int a = p;
                    while (char.IsLetterOrDigit(C()) || C() == '_')
                        p++;
                    Art = Z.Name;
                    Wort = q.Substring(a, p - a);
                    return;
                }
                if (char.IsDigit(c) || c == '.' && char.IsDigit(C(1)))
                {
                    Zahl();
                    return;
                }
                if (c == '"' || c == '\'')
                {
                    Kette(c);
                    return;
                }
                if (c == '[' && (C(1) == '[' || C(1) == '='))
                {
                    if (Lang(out var s))
                    {
                        Art = Z.Text;
                        Wort = s;
                        return;
                    }
                }
                Art = Z.Zeichen;
                if (c == '.' && C(1) == '.' && C(2) == '.')
                {
                    Wort = "...";
                    p += 3;
                    return;
                }
                var zwei = p + 1 < q.Length ? q.Substring(p, 2) : "";
                if (zwei == ".." || zwei == "==" || zwei == "~=" || zwei == "<=" || zwei == ">=" || zwei == "::")
                {
                    Wort = zwei;
                    p += 2;
                    return;
                }
                Wort = c.ToString();
                p++;
            }

            bool Lang(out string s)
            {
                s = null;
                int i = 1;
                while (C(i) == '=')
                    i++;
                if (C(i) != '[')
                    return false;
                int g = i - 1;
                var ende = "]" + new string('=', g) + "]";
                int a = p + i + 1;
                if (a < q.Length && q[a] == '\r')
                    a++;
                if (a < q.Length && q[a] == '\n')
                    a++;
                int e = q.IndexOf(ende, a, StringComparison.Ordinal);
                if (e < 0)
                {
                    p = q.Length;
                    s = "";
                    return true;
                }
                s = q.Substring(a, e - a);
                p = e + ende.Length;
                return true;
            }

            void Zahl()
            {
                int a = p;
                Art = Z.Zahl;
                if (C() == '0' && (C(1) == 'x' || C(1) == 'X'))
                {
                    p += 2;
                    int h = p;
                    while (Uri.IsHexDigit(C()))
                        p++;
                    Wort = q.Substring(a, p - a);
                    Wert = ulong.TryParse(q.Substring(h, p - h), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var u) ? u : 0;
                    return;
                }
                while (
                    char.IsDigit(C())
                    || C() == '.' && C(1) != '.'
                    || (C() == 'e' || C() == 'E')
                    || (C() == '-' || C() == '+') && (q[p - 1] == 'e' || q[p - 1] == 'E')
                )
                    p++;
                Wort = q.Substring(a, p - a);
                double.TryParse(Wort, NumberStyles.Float, CultureInfo.InvariantCulture, out Wert);
            }

            void Kette(char e)
            {
                var b = new List<byte>();
                p++;
                while (p < q.Length && q[p] != e)
                {
                    char c = q[p++];
                    if (c != '\\')
                    {
                        if (char.IsHighSurrogate(c) && p < q.Length)
                            b.AddRange(Encoding.UTF8.GetBytes(new[] { c, q[p++] }));
                        else
                            b.AddRange(Encoding.UTF8.GetBytes(new[] { c }));
                        continue;
                    }
                    c = C();
                    p++;
                    if (c == 'n')
                        b.Add(10);
                    else if (c == 't')
                        b.Add(9);
                    else if (c == 'r')
                        b.Add(13);
                    else if (c == 'x')
                    {
                        int v = 0;
                        for (int i = 0; i < 2 && Uri.IsHexDigit(C()); i++)
                            v = v * 16 + Convert.ToInt32(q[p++].ToString(), 16);
                        b.Add((byte)v);
                    }
                    else if (c == 'z')
                        while (p < q.Length && char.IsWhiteSpace(q[p]))
                            p++;
                    else if (char.IsDigit(c))
                    {
                        int v = c - '0';
                        for (int i = 0; i < 2 && char.IsDigit(C()); i++)
                            v = v * 10 + (q[p++] - '0');
                        b.Add((byte)v);
                    }
                    else if (c == '\r' || c == '\n')
                    {
                        if (c == '\r' && C() == '\n')
                            p++;
                        b.Add(10);
                    }
                    else
                        b.AddRange(Encoding.UTF8.GetBytes(new[] { c }));
                }
                p++;
                Art = Z.Text;
                Wort = Encoding.UTF8.GetString(b.ToArray());
            }

            public object Ausdruck(Dictionary<string, object> orte)
            {
                if (++runde > 200)
                    throw new FormatException("mod.lua: zu tief");
                try
                {
                    var v = Einfach(orte);
                    for (; ; )
                    {
                        if (Ist(".."))
                        {
                            Weiter();
                            var r = Einfach(orte);
                            v =
                                Kett(v) is string a
                                && Kett(r) is string b
                                && a.Length + b.Length <= Laengste
                                && (gebaut += a.Length + b.Length) <= Zusammen
                                    ? a + b
                                    : null;
                        }
                        else if (Art == Z.Zeichen && "+-*/%^".Contains(Wort))
                        {
                            var o = Wort;
                            Weiter();
                            var r = Einfach(orte);
                            v =
                                v is double x && r is double y
                                    ? (object)(
                                        o == "+" ? x + y
                                        : o == "-" ? x - y
                                        : o == "*" ? x * y
                                        : o == "/" ? x / y
                                        : o == "%" ? x - Math.Floor(x / y) * y
                                        : Math.Pow(x, y)
                                    )
                                    : null;
                        }
                        else if (
                            Art == Z.Name && (Wort == "or" || Wort == "and")
                            || Art == Z.Zeichen
                                && (Wort == "==" || Wort == "~=" || Wort == "<" || Wort == ">" || Wort == "<=" || Wort == ">=")
                        )
                        {
                            var o = Wort;
                            Weiter();
                            var r = Einfach(orte);
                            v = o == "or" ? v ?? r : null;
                        }
                        else
                            return v;
                    }
                }
                finally
                {
                    runde--;
                }
            }

            const int Laengste = 1 << 16,
                Zusammen = 1 << 22;
            long gebaut;

            void Zurueck(int stelle, string name)
            {
                p = stelle;
                Art = Z.Name;
                Wort = name;
            }

            void Setzen(LuaTafel t, object k, object v)
            {
                if (k is string s)
                    t.Felder[s] = v;
                else if (k is double d && d == t.Liste.Count + 1)
                    t.Liste.Add(v);
                else if (k is double e && e >= 1 && e <= t.Liste.Count && e == Math.Floor(e))
                    t.Liste[(int)e - 1] = v;
                else
                    t.Unklar = true;
            }

            public bool Zuweisung(Dictionary<string, object> orte)
            {
                int an = p;
                var n = Wort;
                if (!orte.TryGetValue(n, out var o) || !(o is LuaTafel t))
                    return false;
                Weiter();
                object k;
                if (Ist("["))
                {
                    Weiter();
                    k = Ausdruck(orte);
                    if (!Ist("]"))
                    {
                        Zurueck(an, n);
                        return false;
                    }
                    Weiter();
                }
                else if (Ist("."))
                {
                    Weiter();
                    if (Art != Z.Name)
                    {
                        Zurueck(an, n);
                        return false;
                    }
                    k = Wort;
                    Weiter();
                }
                else
                {
                    Zurueck(an, n);
                    return false;
                }
                if (!Ist("="))
                {
                    Zurueck(an, n);
                    return false;
                }
                Weiter();
                Setzen(t, k, Ausdruck(orte));
                return true;
            }

            long arbeit;

            public bool Schleife(Dictionary<string, object> orte)
            {
                int an = p;
                bool Nein()
                {
                    Zurueck(an, "for");
                    return false;
                }
                Weiter();
                if (Art != Z.Name)
                    return Nein();
                var zahl = Wort;
                Weiter();
                if (!Ist("="))
                    return Nein();
                Weiter();
                var von = Ausdruck(orte);
                if (!Ist(","))
                    return Nein();
                Weiter();
                var bis = Ausdruck(orte);
                object schritt = 1.0;
                if (Ist(","))
                {
                    Weiter();
                    schritt = Ausdruck(orte);
                }
                if (!(von is double a && bis is double b && schritt is double s) || s == 0 || Art != Z.Name || Wort != "do")
                    return Nein();
                double runden = Math.Floor((b - a) / s) + 1;
                if (!(runden <= 200) || (arbeit += 4L * orte.Count) > 2000000)
                    return Nein();
                int innen = p;
                var probe = new Dictionary<string, object>(orte);
                foreach (var x in orte)
                    if (x.Value is LuaTafel)
                        probe[x.Key] = new LuaTafel();
                bool Runde(Dictionary<string, object> wo)
                {
                    p = innen;
                    Weiter();
                    for (; ; )
                    {
                        if (Ist(";"))
                        {
                            Weiter();
                            continue;
                        }
                        if (Art != Z.Name)
                            return false;
                        if (Wort == "end")
                            return true;
                        if (Wort == "local")
                        {
                            Weiter();
                            if (Art != Z.Name || Wort == "function")
                                return false;
                            var n = Wort;
                            Weiter();
                            if (!Ist("="))
                                return false;
                            Weiter();
                            wo[n] = Ausdruck(wo);
                        }
                        else if (!Zuweisung(wo))
                            return false;
                    }
                }
                probe[zahl] = a;
                if (!Runde(probe))
                    return Nein();
                int ende = p;
                arbeit += (long)Math.Max(1, runden) * (ende - innen);
                if (arbeit > 2000000)
                    return Nein();
                var drin = new Dictionary<string, object>(orte);
                for (int i = 0; i < runden; i++)
                {
                    drin[zahl] = a + i * s;
                    Runde(drin);
                }
                p = ende;
                Weiter();
                return true;
            }

            static string Kett(object o) =>
                o as string ?? (o is double d ? d.ToString("0.##########", CultureInfo.InvariantCulture) : null);

            object Einfach(Dictionary<string, object> orte)
            {
                if (++runde > 200)
                    throw new FormatException("mod.lua: zu tief");
                try
                {
                    return Eines(orte);
                }
                finally
                {
                    runde--;
                }
            }

            object Eines(Dictionary<string, object> orte)
            {
                object v = null;
                switch (Art)
                {
                    case Z.Text:
                        v = Wort;
                        Weiter();
                        break;
                    case Z.Zahl:
                        v = Wert;
                        Weiter();
                        return v;
                    case Z.Name:
                        if (Wort == "true")
                        {
                            Weiter();
                            return true;
                        }
                        if (Wort == "false")
                        {
                            Weiter();
                            return false;
                        }
                        if (Wort == "nil")
                        {
                            Weiter();
                            return null;
                        }
                        if (Wort == "not")
                        {
                            Weiter();
                            var n = Einfach(orte);
                            return n is bool b ? !b : (object)null;
                        }
                        if (Wort == "function")
                        {
                            int t = 1;
                            Weiter();
                            while (Art != Z.Ende && t > 0)
                            {
                                if (Art == Z.Name)
                                {
                                    if (Wort == "function" || Wort == "do" || Wort == "if" || Wort == "repeat")
                                        t++;
                                    else if (Wort == "end" || Wort == "until")
                                        t--;
                                }
                                Weiter();
                            }
                            return null;
                        }
                        orte.TryGetValue(Wort, out v);
                        Weiter();
                        break;
                    case Z.Zeichen:
                        if (Wort == "{")
                        {
                            v = Tafel(orte);
                            break;
                        }
                        if (Wort == "(")
                        {
                            Weiter();
                            v = Ausdruck(orte);
                            if (Ist(")"))
                                Weiter();
                            break;
                        }
                        if (Wort == "-")
                        {
                            Weiter();
                            return Einfach(orte) is double d ? -d : (object)null;
                        }
                        if (Wort == "#")
                        {
                            Weiter();
                            return Einfach(orte) is LuaTafel t2 ? (double)t2.Liste.Count : (object)null;
                        }
                        Weiter();
                        return null;
                    default:
                        return null;
                }

                for (; ; )
                {
                    if (Ist("."))
                    {
                        Weiter();
                        v = v is LuaTafel t && t.Felder.TryGetValue(Wort, out var x) ? x : null;
                        Weiter();
                    }
                    else if (Ist("["))
                    {
                        Weiter();
                        var k = Ausdruck(orte);
                        if (Ist("]"))
                            Weiter();
                        v = v is LuaTafel t
                            ? (
                                k is double d && d >= 1 && d <= t.Liste.Count ? t.Liste[(int)d - 1]
                                : k is string s && t.Felder.TryGetValue(s, out var y) ? y
                                : null
                            )
                            : null;
                    }
                    else if (Ist(":"))
                    {
                        Weiter();
                        Weiter();
                        v = null;
                    }
                    else if (Ist("("))
                    {
                        Weiter();
                        while (Art != Z.Ende && !Ist(")"))
                        {
                            Ausdruck(orte);
                            if (Ist(","))
                                Weiter();
                            else if (!Ist(")"))
                                Weiter();
                        }
                        Weiter();
                        v = null;
                    }
                    else
                        return v;
                }
            }

            LuaTafel Tafel(Dictionary<string, object> orte)
            {
                var t = new LuaTafel();
                Weiter();
                while (Art != Z.Ende && !Ist("}"))
                {
                    int vor = p;
                    var artVor = Art;
                    if (Ist("["))
                    {
                        Weiter();
                        var k = Ausdruck(orte);
                        if (Ist("]"))
                            Weiter();
                        if (Ist("="))
                            Weiter();
                        var v = Ausdruck(orte);
                        if (k is string s)
                            t.Felder[s] = v;
                        else if (k is double d && d == t.Liste.Count + 1)
                            t.Liste.Add(v);
                    }
                    else if (Art == Z.Name)
                    {
                        int sp = p;
                        var sw = Wort;
                        Weiter();
                        if (Ist("="))
                        {
                            Weiter();
                            t.Felder[sw] = Ausdruck(orte);
                        }
                        else
                        {
                            p = sp;
                            Art = Z.Name;
                            Wort = sw;
                            t.Liste.Add(Ausdruck(orte));
                        }
                    }
                    else
                        t.Liste.Add(Ausdruck(orte));
                    if (Ist(",") || Ist(";"))
                        Weiter();
                    else if (!Ist("}") && p == vor && Art == artVor)
                        Weiter();
                }
                Weiter();
                return t;
            }
        }
    }
}
