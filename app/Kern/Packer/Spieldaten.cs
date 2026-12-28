using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public sealed class Spieldaten
    {
        public readonly Quelle Original;

        public Spieldaten(Quelle q)
        {
            Original = q;
        }

        SortedDictionary<uint, byte[]> waffen,
            kreaturen;
        Dictionary<string, SortedDictionary<uint, List<Texteintrag>>> texte;
        Dictionary<int, string> quests;
        Dictionary<uint, string> textnamen;
        Dictionary<string, Skriptsatz> saetze;
        HashSet<int> zahlen;
        string[] modelle;
        public SortedDictionary<uint, byte[]> Waffen =>
            waffen
            ?? (
                waffen = Original.Hat("PAK\\Weapon.pak")
                    ? Satzpak.Waffen.Lies(Original.Lies("PAK\\Weapon.pak"))
                    : new SortedDictionary<uint, byte[]>()
            );
        public SortedDictionary<uint, byte[]> Kreaturen =>
            kreaturen
            ?? (
                kreaturen = Original.Hat("PAK\\Creature.pak")
                    ? Satzpak.Kreaturen.Lies(Original.Lies("PAK\\Creature.pak"))
                    : new SortedDictionary<uint, byte[]>()
            );
        public Dictionary<string, SortedDictionary<uint, List<Texteintrag>>> Texte
        {
            get
            {
                if (texte == null)
                {
                    texte = new Dictionary<string, SortedDictionary<uint, List<Texteintrag>>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var n in Original.Dateien.Where(x => x.EndsWith("\\global.res", StringComparison.OrdinalIgnoreCase)))
                        texte[n.Split('\\')[1]] = Texttabelle.Lies(Original.Lies(n), n);
                }
                return texte;
            }
        }

        public Skriptsatz Satz(string ordner)
        {
            if (saetze == null)
                saetze = new Dictionary<string, Skriptsatz>(StringComparer.OrdinalIgnoreCase);
            if (!saetze.TryGetValue(ordner, out var s))
                saetze[ordner] = s = Original.Hat(ordner + "\\StartCode.bin") ? Skriptsatz.Lies(Original, ordner) : null;
            return s;
        }

        public List<string> Skriptordner =>
            Original
                .Dateien.Where(x => x.EndsWith("\\StartCode.bin", StringComparison.OrdinalIgnoreCase))
                .Select(Path.GetDirectoryName)
                .ToList();

        public Dictionary<int, string> Quests
        {
            get
            {
                if (quests == null)
                {
                    quests = new Dictionary<int, string>();
                    foreach (var o in Skriptordner)
                    foreach (var q in Satz(o).Questsaetze)
                    {
                        int n = Skriptsatz.QuestNr(q);
                        if (n > 0 && (!quests.TryGetValue(n, out var t) || t.Length == 0))
                            quests[n] = Skriptsatz.QuestName(q);
                    }
                }
                return quests;
            }
        }

        public HashSet<int> VergebeneZahlen
        {
            get
            {
                if (zahlen != null)
                    return zahlen;
                zahlen = new HashSet<int>(Quests.Keys);
                foreach (var o in Skriptordner)
                {
                    var s = Satz(o);
                    foreach (var f in s.Funktionen)
                    {
                        zahlen.Add(f.Quest);
                        Zahlen(f.Name);
                    }
                }
                var m = Skriptordner.FirstOrDefault();
                if (m != null)
                {
                    var s = Satz(m);
                    foreach (var t in Skript.Texte(s.Start))
                        Zahlen(t);
                    foreach (var f in s.Funktionen)
                    foreach (var t in Skript.Texte(f.Code))
                        Zahlen(t);
                }
                return zahlen;
            }
        }

        void Zahlen(string t)
        {
            for (int i = 0; i < t.Length; )
            {
                if (!char.IsDigit(t[i]))
                {
                    i++;
                    continue;
                }
                int a = i,
                    n = 0;
                while (i < t.Length && t[i] >= '0' && t[i] <= '9')
                {
                    if (i - a < 6)
                        n = n * 10 + t[i] - '0';
                    i++;
                }
                if (i - a >= 3 && i - a <= 5)
                    zahlen.Add(n);
            }
        }

        public string Text(uint schluessel, IEnumerable<Aenderung> mods = null)
        {
            if (mods != null)
                foreach (var m in mods)
                foreach (var s in m.Texte.Values)
                    if (s.TryGetValue(schluessel, out var l))
                        return Texttabelle.Zeige(l);
            foreach (var s in Texte.Values)
                if (s.TryGetValue(schluessel, out var l))
                    return Texttabelle.Zeige(l);
            return "";
        }

        static bool Leer(string t) => string.IsNullOrWhiteSpace(t) || t.StartsWith("+++");

        public string Gegenstand(uint typ, IEnumerable<Aenderung> mods = null, byte[] satz = null)
        {
            var t = Text(Bin.Textschluessel(typ.ToString()), mods);
            if (Leer(t))
            {
                if (satz == null)
                    Waffen.TryGetValue(typ, out satz);
                t = satz != null ? Bin.Name(satz, 0x28, 0x40) : "";
            }
            return (Leer(t) ? T.X("Gegenstand", "item") : t) + " (" + T.X("Nr. ", "no. ") + typ + ")";
        }

        public string Kreatur(uint typ, IEnumerable<Aenderung> mods = null)
        {
            var t = Text(Bin.Textschluessel(typ.ToString()), mods);
            return (Leer(t) ? T.X("Kreatur", "creature") : t) + " (" + T.X("Nr. ", "no. ") + typ + ")";
        }

        public string Modell(uint typ)
        {
            if (modelle == null)
            {
                modelle = new string[0];
                if (Original.Hat("PAK\\Items.pak"))
                    using (var s = Original.Strom("PAK\\Items.pak"))
                    {
                        var v = Verzeichnispak.Verzeichnis(s, "ITM", "Items.pak", out _);
                        modelle = new string[v.Length];
                        var b = new byte[128];
                        for (int i = 0; i < v.Length; i++)
                            if (v[i].Groesse == 128)
                            {
                                s.Position = v[i].Ort;
                                Bin.GenauLesen(s, b, 0, 128);
                                modelle[i] = Bin.Name(b, 0x37, 0x3F);
                            }
                    }
            }
            return typ < modelle.Length ? modelle[typ] ?? "" : "";
        }

        public string Textname(uint schluessel, IEnumerable<Aenderung> mods = null)
        {
            if (textnamen == null)
            {
                textnamen = new Dictionary<uint, string>();
                foreach (
                    var o in Skriptordner
                        .Where(x => !x.EndsWith("NetScript", StringComparison.OrdinalIgnoreCase))
                        .Take(1)
                        .Concat(Skriptordner.Where(x => x.StartsWith("bin\\addon\\", StringComparison.OrdinalIgnoreCase)).Take(1))
                )
                    Namen(textnamen, Satz(o).Start, Satz(o).Funktionen);
                for (int i = 0; i < 40000; i++)
                {
                    var k = Bin.Textschluessel(i.ToString());
                    if (!textnamen.ContainsKey(k))
                        textnamen[k] = i.ToString();
                }
            }
            if (textnamen.TryGetValue(schluessel, out var n))
                return n;
            if (mods != null)
            {
                var d = new Dictionary<uint, string>();
                foreach (var m in mods)
                foreach (var s in m.Skripte.Values)
                    Namen(d, s.Start, s.Funktionen);
                if (d.TryGetValue(schluessel, out n))
                    return n;
            }
            return "#" + schluessel;
        }

        static void Namen(Dictionary<uint, string> z, byte[] start, List<Funktion> f)
        {
            foreach (var t in Skript.Texte(start).Concat(f.SelectMany(x => Skript.Texte(x.Code))))
            {
                var n = t.StartsWith("res:", StringComparison.OrdinalIgnoreCase) ? t.Substring(4) : t;
                if (n.Length == 0)
                    continue;
                var k = Bin.Textschluessel(n);
                if (!z.ContainsKey(k))
                    z[k] = n;
            }
        }

        static readonly Regex qis = new Regex(@"^QIS_(Trigger|OnEnter|OnSetUp|OnExit|OnLose)(\d+)$", RegexOptions.CultureInvariant);

        public string Funktionsname(string name, IEnumerable<Aenderung> mods = null)
        {
            var m = qis.Match(name);
            if (m.Success)
            {
                int q = int.Parse(m.Groups[2].Value);
                var w = m.Groups[1].Value;
                return T.X("Quest ", "Quest ")
                    + Questname(q, mods)
                    + ": "
                    + (
                        w == "Trigger" ? T.X("Bedingung", "condition")
                        : w == "OnEnter" ? T.X("Beginn", "start")
                        : w == "OnSetUp" ? T.X("Aufbau", "set-up")
                        : w == "OnExit" ? T.X("Ende", "end")
                        : T.X("Scheitern", "failure")
                    );
            }
            if (name.StartsWith("Dialog:"))
                return T.X("Gespräch ", "dialog ") + name.Substring(7);
            if (name.StartsWith("fillchest_", StringComparison.OrdinalIgnoreCase))
                return T.X("Truheninhalt ", "chest content ") + name.Substring(10);
            return T.X("Skriptfunktion ", "script function ") + name;
        }

        public string Questname(int nr, IEnumerable<Aenderung> mods = null)
        {
            string n = null;
            if (mods != null)
                foreach (var s in mods.SelectMany(x => x.Skripte.Values).SelectMany(x => x.Questsaetze))
                    if (Skriptsatz.QuestNr(s) == nr)
                    {
                        n = Skriptsatz.QuestName(s);
                        break;
                    }
            if (n == null)
                Quests.TryGetValue(nr, out n);
            return string.IsNullOrWhiteSpace(n) ? nr.ToString() : "\"" + n + "\" (" + nr + ")";
        }

        public static string Feldname(Sektor s) =>
            T.X("Kartenfeld ", "map sector ") + s.Spalte + "/" + s.Zeile + " (" + T.X("Nr. ", "no. ") + s.Nr + ")";

        public string Objektname(uint nr, byte[] o, IEnumerable<Aenderung> mods = null)
        {
            uint typ = Bin.U32(o, 4);
            int x = Bin.I32(o, 0x0E),
                y = Bin.I32(o, 0x12);
            var n = Modell(typ);
            if (n.Length == 0)
                n = Text(Bin.Textschluessel(typ.ToString()), mods);
            if (Leer(n))
                n = T.X("Objekt", "object") + " " + typ;
            double a = x / 48.0,
                b = (y - 24) / 24.0;
            return n
                + " "
                + T.X("bei ", "at ")
                + (int)Math.Round((a + b) / 2)
                + "/"
                + (int)Math.Round((b - a) / 2)
                + " ("
                + T.X("Nr. ", "no. ")
                + nr
                + ")";
        }
    }

    public static class Werte
    {
        struct F
        {
            public int Ort,
                Breite;
            public string De,
                En;
        }

        static readonly List<F> waffe = new List<F>(),
            kreatur = new List<F>();

        static Werte()
        {
            Action<List<F>, int, int, string, string> f = (l, o, b, de, en) =>
                l.Add(
                    new F
                    {
                        Ort = o,
                        Breite = b,
                        De = de,
                        En = en,
                    }
                );
            string[] ade =  { "körperlich", "Feuer", "Magie", "Gift" },
                aen =  { "physical", "fire", "magic", "poison" };
            f(waffe, 0x1C, 1, "Breite im Rucksack", "width in the backpack");
            f(waffe, 0x1D, 1, "Höhe im Rucksack", "height in the backpack");
            f(waffe, 0x22, 1, "Güte", "tier");
            f(waffe, 0x24, 4, "Aussehen von Gegenstand", "looks of item");
            f(waffe, 0x84, 1, "Klassen", "classes");
            f(waffe, 0x85, 1, "Art", "category");
            f(waffe, 0x88, 4, "Preis", "price");
            f(waffe, 0x94, 1, "Mindeststufe", "minimum level");
            f(waffe, 0x99, 1, "Gegenstandsstufe", "item level");
            for (int i = 0; i < 4; i++)
            {
                f(waffe, 0x9C + 2 * i, 2, "Schaden mindestens (" + ade[i] + ")", "minimum damage (" + aen[i] + ")");
                f(waffe, 0xA4 + 2 * i, 2, "Schaden höchstens (" + ade[i] + ")", "maximum damage (" + aen[i] + ")");
                f(waffe, 0xB2 + 2 * i, 2, "Schutz (" + ade[i] + ")", "protection (" + aen[i] + ")");
                f(waffe, 0x8C + i, 1, "Sockel " + (i + 1), "socket " + (i + 1));
            }
            f(waffe, 0xAC, 2, "Angriff", "attack");
            f(waffe, 0xAE, 2, "Verteidigung", "defence");
            for (int i = 0; i < 8; i++)
            {
                f(waffe, 0xCA + 4 * i, 4, "Bonus " + (i + 1) + " (Art)", "bonus " + (i + 1) + " (kind)");
                f(waffe, 0xEA + 2 * i, 2, "Bonus " + (i + 1) + " (Wert)", "bonus " + (i + 1) + " (value)");
            }
            string[] kde =  { "Stärke", "Ausdauer", "Geschick", "körperliche Regeneration", "geistige Regeneration", "Charisma" },
                ken =  { "strength", "endurance", "dexterity", "physical regeneration", "mental regeneration", "charisma" };
            f(kreatur, 8, 2, "Erfahrung (fest)", "experience (fixed)");
            f(kreatur, 10, 2, "Erfahrung je Stufe", "experience per level");
            for (int i = 0; i < 6; i++)
                f(kreatur, 12 + i, 1, kde[i], ken[i]);
            f(kreatur, 0x26, 2, "Gehtempo", "walking speed");
            f(kreatur, 0x28, 2, "Lauftempo", "running speed");
            for (int i = 0; i < 6; i++)
                f(kreatur, 0x36 + i, 1, "Schadensanteil " + (i + 1), "damage share " + (i + 1));
        }

        public static List<string> Unterschiede(bool istWaffe, byte[] a, byte[] b)
        {
            var r = new List<string>();
            if (a == null || b == null)
            {
                r.Add(T.X("neu", "new"));
                return r;
            }
            var bekannt = new bool[a.Length];
            foreach (var f in istWaffe ? waffe : kreatur)
            {
                for (int i = 0; i < f.Breite; i++)
                    bekannt[f.Ort + i] = true;
                long x = Wert(a, f),
                    y = Wert(b, f);
                if (x != y)
                    r.Add(T.X(f.De, f.En) + " " + x + " → " + y);
            }
            if (istWaffe)
            {
                for (int i = 0x28; i < 0x68; i++)
                    bekannt[i] = true;
                string p = Bin.Name(a, 0x28, 0x40),
                    q = Bin.Name(b, 0x28, 0x40);
                if (p != q)
                    r.Add(T.X("interner Name", "internal name") + " " + p + " → " + q);
            }
            int rest = 0;
            for (int i = 0; i < a.Length; i++)
                if (!bekannt[i] && a[i] != b[i])
                    rest++;
            if (rest > 0)
                r.Add(T.X(rest + " weitere Bytes", rest + " more bytes"));
            return r;
        }

        public static List<KeyValuePair<int, int>> Einheiten(bool istWaffe, int laenge)
        {
            var l = (istWaffe ? waffe : kreatur).Select(f => new KeyValuePair<int, int>(f.Ort, f.Breite)).ToList();
            if (istWaffe)
                l.Add(new KeyValuePair<int, int>(0x28, 0x40));
            var da = new bool[laenge];
            foreach (var e in l)
                for (int i = 0; i < e.Value; i++)
                    da[e.Key + i] = true;
            for (int i = 0; i < laenge; i++)
                if (!da[i])
                    l.Add(new KeyValuePair<int, int>(i, 1));
            return l;
        }

        static long Wert(byte[] d, F f) =>
            f.Breite == 1 ? d[f.Ort]
            : f.Breite == 2 ? Bin.I16(d, f.Ort)
            : Bin.U32(d, f.Ort);
    }
}
