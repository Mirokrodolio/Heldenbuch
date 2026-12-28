using System;
using System.Collections.Generic;
using System.Linq;

namespace Ancaria.Kern.Packer
{
    public struct Befehl
    {
        public int Op,
            Ort,
            Laenge;
    }

    public enum Argart
    {
        Schalter,
        Zahl,
        Zahl16,
        Text,
        Position,
        Rest,
    }

    public struct Argument
    {
        public int Marke,
            Ort,
            Wert,
            TextLaenge;
        public Argart Art;
    }

    public static class Skript
    {
        public const int OpNichts = 62,
            OpDialoge = 0x28,
            OpDefPos = 23,
            OpSetUpQuest = 21;

        public static IEnumerable<Befehl> Befehle(byte[] d)
        {
            for (int o = 0; o + 4 <= d.Length; )
            {
                int n = Bin.U16(d, o + 2);
                if (n < 4 || o + n > d.Length)
                    yield break;
                yield return new Befehl
                {
                    Op = Bin.U16(d, o),
                    Ort = o,
                    Laenge = n,
                };
                o += n;
            }
        }

        public static int Lesbar(byte[] d)
        {
            int o = 0;
            foreach (var b in Befehle(d))
                o = b.Ort + b.Laenge;
            return o;
        }

        static readonly string[] form = Formen();

        static string[] Formen()
        {
            var f = new string[256];
            Action<string, int[]> s = (k, l) =>
            {
                foreach (var t in l)
                    f[t] = k;
            };
            s(
                "s",
                new[]
                {
                    0x01,
                    0x05,
                    0x09,
                    0x16,
                    0x1E,
                    0x29,
                    0x41,
                    0x60,
                    0x63,
                    0x67,
                    0x69,
                    0x83,
                    0x40,
                    0x47,
                    0x52,
                    0x3E,
                    0x77,
                    0x81,
                    0x82,
                    0x7D,
                    0x8F,
                }
            );
            s("Z", new[] { 0x02, 0x0B, 0x11, 0x1C, 0x1D, 0x1F, 0x36, 0x38, 0x53, 0x54, 0x75, 0x7E, 0x90 });
            s("H", new[] { 0x03, 0x0A, 0x93, 0x9B, 0x9C, 0x6B });
            s("b", new[] { 0x8B, 0x28 });
            s("ZZ", new[] { 0x79, 0x87, 0x88, 0x89, 0x33, 0x34 });
            s("ZZZ", new[] { 0x4D, 0x20, 0x19, 0x35 });
            s("ss", new[] { 0x3A });
            s("HHHH", new[] { 0x15 });
            s("B", new[] { 0x37, 0x4B });
            s("Zs", new[] { 0x7A, 0x48, 0x49, 0x4A, 0x6D, 0x6E });
            s("p", new[] { 0x04, 0x0C, 0x0D, 0x2A, 0x3C });
            s(
                "",
                new[]
                {
                    0x91,
                    0x96,
                    0x97,
                    0x98,
                    0x99,
                    0x9A,
                    0xA0,
                    0x9E,
                    0x45,
                    0x50,
                    0x66,
                    0x32,
                    0x8D,
                    0x85,
                    0x78,
                    0x3F,
                    0x80,
                    0x51,
                    0x1A,
                    0x1B,
                    0x30,
                    0x74,
                    0x06,
                    0x07,
                    0x08,
                    0x0E,
                    0x0F,
                    0x10,
                    0x12,
                    0x13,
                    0x14,
                    0x23,
                    0x24,
                    0x25,
                    0x26,
                    0x27,
                    0x2B,
                    0x2C,
                    0x2D,
                    0x2E,
                    0x39,
                    0x42,
                    0x43,
                    0x46,
                    0x4C,
                    0x8E,
                    0x4E,
                    0x4F,
                    0x61,
                    0x62,
                    0x64,
                    0x65,
                    0x71,
                    0x72,
                    0x7C,
                }
            );
            return f;
        }

        public static List<Argument> Argumente(byte[] d, Befehl b)
        {
            var l = new List<Argument>();
            int o = b.Ort + 4,
                e = b.Ort + b.Laenge;
            if (b.Op == OpDialoge && b.Laenge == 84)
            {
                int n = 0;
                while (n < 64 && d[o + 4 + n] != 0)
                    n++;
                l.Add(
                    new Argument
                    {
                        Marke = -1,
                        Art = Argart.Text,
                        Ort = o + 4,
                        TextLaenge = n,
                    }
                );
                return l;
            }
            while (o < e)
            {
                int m = d[o],
                    p = o + 1;
                var f = form[m];
                bool ok = f != null;
                var neu = new List<Argument>();
                Func<bool> text = () =>
                {
                    int n = p;
                    while (n < e && d[n] != 0)
                        n++;
                    if (n >= e)
                        return false;
                    neu.Add(
                        new Argument
                        {
                            Marke = m,
                            Art = Argart.Text,
                            Ort = p,
                            TextLaenge = n - p,
                        }
                    );
                    p = n + 1;
                    return true;
                };
                Func<bool> zahl = () =>
                {
                    if (p + 4 > e)
                        return false;
                    neu.Add(
                        new Argument
                        {
                            Marke = m,
                            Art = Argart.Zahl,
                            Ort = p,
                            Wert = Bin.I32(d, p),
                        }
                    );
                    p += 4;
                    return true;
                };
                if (ok && f.Length == 0)
                    neu.Add(
                        new Argument
                        {
                            Marke = m,
                            Art = Argart.Schalter,
                            Ort = o,
                        }
                    );
                if (ok)
                    foreach (char c in f)
                    {
                        if (c == 'Z')
                            ok = zahl();
                        else if (c == 's')
                            ok = text();
                        else if (c == 'H')
                        {
                            ok = p + 2 <= e;
                            if (ok)
                            {
                                neu.Add(
                                    new Argument
                                    {
                                        Marke = m,
                                        Art = Argart.Zahl16,
                                        Ort = p,
                                        Wert = Bin.U16(d, p),
                                    }
                                );
                                p += 2;
                            }
                        }
                        else if (c == 'b')
                        {
                            ok = p < e;
                            p++;
                        }
                        else if (c == 'B')
                        {
                            ok = p < e;
                            if (ok)
                            {
                                bool t = d[p] == 1;
                                p++;
                                if (t)
                                    ok = text();
                            }
                        }
                        else if (c == 'p')
                        {
                            if (p + 4 <= e && Bin.I32(d, p) == -2)
                            {
                                p += 4;
                                ok = text();
                            }
                            else
                            {
                                ok = p + 12 <= e;
                                if (ok)
                                {
                                    neu.Add(
                                        new Argument
                                        {
                                            Marke = m,
                                            Art = Argart.Position,
                                            Ort = p,
                                        }
                                    );
                                    p += 12;
                                }
                            }
                        }
                        if (!ok)
                            break;
                    }
                if (!ok)
                {
                    l.Add(
                        new Argument
                        {
                            Marke = m,
                            Art = Argart.Rest,
                            Ort = o,
                            TextLaenge = e - o,
                        }
                    );
                    break;
                }
                l.AddRange(neu);
                o = p;
            }
            return l;
        }

        public static string Text(byte[] d, Argument a) => Bin.Cp1252.GetString(d, a.Ort, a.TextLaenge);

        public static IEnumerable<string> Texte(byte[] d)
        {
            foreach (var b in Befehle(d))
            foreach (var a in Argumente(d, b))
                if (a.Art == Argart.Text && a.TextLaenge > 0)
                    yield return Text(d, a);
        }

        static readonly Dictionary<int, string[]> namen = new Dictionary<int, string[]>
        {
            { 1, new[] { "Person oder Gegner erschaffen", "create creature" } },
            { 8, new[] { "Gegenstand erschaffen", "create object" } },
            { 21, new[] { "Quest einrichten", "set up quest" } },
            { 23, new[] { "Ort benennen", "name a place" } },
            { 40, new[] { "Gespräch anmelden", "register dialog" } },
            { 48, new[] { "Auslöser", "trigger" } },
            { 51, new[] { "Gegner je Feld", "spawns of a sector" } },
            { 67, new[] { "Variable setzen", "set variable" } },
            { 0x89, new[] { "Beute eines Gegners", "drop of a creature" } },
        };

        public static string OpName(int op) => namen.TryGetValue(op, out var n) ? T.X(n[0], n[1]) : T.X("Befehl ", "command ") + op;

        public static string Zeige(byte[] d, Befehl b)
        {
            var t = new List<string>();
            foreach (var a in Argumente(d, b))
            {
                if (a.Art == Argart.Text)
                    t.Add("\"" + Text(d, a) + "\"");
                else if (a.Art == Argart.Zahl || a.Art == Argart.Zahl16)
                    t.Add(a.Wert.ToString());
                else if (a.Art == Argart.Position)
                    t.Add("(" + Bin.I32(d, a.Ort) + "," + Bin.I32(d, a.Ort + 4) + ")");
                if (t.Count == 4)
                    break;
            }
            return OpName(b.Op) + (t.Count > 0 ? ": " + string.Join(" ", t) : "");
        }

        static readonly HashSet<int> questmarken = new HashSet<int> { 0x75, 0x9B, 0x9C };

        static readonly HashSet<int> questbefehle = new HashSet<int> { 10, 11, 12, 13, 15, 20, 21, 41, 53, 54, 63, 64, 77, 87, 117, 128 };

        public static bool IstQuestzahl(Befehl b, Argument a, int stelle, int zahlen) =>
            (a.Art == Argart.Zahl || a.Art == Argart.Zahl16)
            && (questmarken.Contains(a.Marke) || a.Marke == 0x0B && stelle == (b.Op == 63 ? zahlen - 1 : 0) && questbefehle.Contains(b.Op));
    }
}
