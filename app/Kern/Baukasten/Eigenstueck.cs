using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Baukasten
{
    using Zeile = Dictionary<string, string>;

    public sealed class Bonus
    {
        public int Nr,
            Art,
            Min = 1,
            Max,
            Vor;
        public string Gruppe,
            De,
            En,
            Einheit;
        public string Id => Art == 0 ? Nr.ToString() : Nr + ":" + Art;
        public string Name => T.X(De, En);
    }

    public static class Eigenstueck
    {
        public const int Von = 6150,
            Bis = 6199,
            Satz = 0x82,
            Marke = 123,
            Zeichen = 0xA7;

        public static bool Eigen(int typ) => typ >= Von && typ <= Bis;

        static readonly int[] Fremd = { 6150, 6180, 6181, 6182, 6183, 6184, 6190, 6191, 6192, 6193 };

        static List<Bonus> boni;
        public static List<Bonus> Boni
        {
            get
            {
                if (boni != null)
                    return boni;
                var l = new List<Bonus>();
                string g = "";
                void B(int nr, string de, string en, int max, int vor, string einheit = "", int art = 0) =>
                    l.Add(
                        new Bonus
                        {
                            Nr = nr,
                            Art = art,
                            De = de,
                            En = en,
                            Max = max,
                            Vor = vor,
                            Einheit = einheit,
                            Gruppe = g,
                        }
                    );
                g = "kampf";
                B(811, "Angriffstempo", "Attack speed", 60, 10);
                B(859, "Kritische Treffer", "Critical hits", 40, 5);
                B(809, "Angriff", "Attack", 100, 10, "%");
                B(810, "Verteidigung", "Defense", 100, 10, "%");
                B(848, "Angriff und Verteidigung", "Attack and defense", 80, 10, "%");
                B(841, "Leben absaugen", "Life leech", 30, 5, "%");
                B(857, "Offene Wunden", "Open wounds", 30, 5, "%");
                B(846, "Zerteilen", "Dismember", 15, 2, "%");
                B(852, "Gegner sterben bei Blickkontakt", "Enemies die at eye contact", 15, 2, "%");
                B(862, "Gegner schocken", "Shock enemies", 30, 5);
                B(863, "Untote endgültig bannen", "Banish undead for good", 20, 3);
                B(867, "Schaden bei Verwundung", "Damage when wounded", 60, 10, "%");
                g = "schaden";
                B(860, "Alle Schadensarten", "All damage", 60, 10, "%");
                B(805, "Körperschaden", "Physical damage", 100, 15, "%");
                B(806, "Feuerschaden", "Fire damage", 100, 15, "%");
                B(807, "Magieschaden", "Magic damage", 100, 15, "%");
                B(808, "Giftschaden", "Poison damage", 100, 15, "%");
                B(809, "Angriff gegen Untote", "Attack against undead", 100, 20, "%", 5);
                B(809, "Angriff gegen Dämonen", "Attack against demons", 100, 20, "%", 9);
                B(809, "Angriff gegen Goblins", "Attack against goblins", 100, 20, "%", 8);
                B(859, "Kritische Treffer gegen Drachen", "Critical hits against dragons", 40, 10, "", 10);
                g = "schutz";
                B(847, "Alle Resistenzen", "All resistances", 60, 10, "%");
                B(805, "Schutz vor Körperschaden", "Physical resistance", 60, 15, "%", 0x8000);
                B(806, "Schutz vor Feuer", "Fire resistance", 60, 15, "%", 0x8000);
                B(807, "Schutz vor Magie", "Magic resistance", 60, 15, "%", 0x8000);
                B(808, "Schutz vor Gift", "Poison resistance", 60, 15, "%", 0x8000);
                B(810, "Verteidigung gegen Fernkämpfer", "Defense against ranged attacks", 100, 20, "%", 0x80);
                B(858, "Widerstand gegen Zauber", "Resistance to spells", 20, 3);
                B(861, "Widerstand gegen Betäubung", "Resistance to stunning", 25, 5);
                B(866, "Gold fängt Schaden ab", "Gold absorbs damage", 40, 10, "%");
                g = "attribute";
                B(815, "Stärke", "Strength", 60, 5);
                B(817, "Widerstand", "Endurance", 60, 5);
                B(816, "Geschick", "Dexterity", 60, 5);
                B(818, "Physische Regeneration", "Physical regeneration", 60, 5);
                B(819, "Mentale Regeneration", "Mental regeneration", 60, 5);
                B(820, "Charisma", "Charisma", 60, 5);
                B(812, "Lauftempo", "Running speed", 60, 10);
                g = "kuenste";
                B(845, "Alle Kampfkünste", "All combat arts", 10, 1);
                B(844, "Alle Zauber", "All spells", 10, 1);
                B(849, "Alle Fertigkeiten", "All skills", 10, 1);
                B(814, "Kampfkünste laden schneller", "Combat arts recharge faster", 100, 15, "%");
                B(813, "Zauber laden schneller", "Spells recharge faster", 100, 15, "%");
                g = "glueck";
                B(843, "Erfahrung von Gegnern", "Experience from enemies", 50, 10, "%");
                B(840, "Besondere Gegenstände finden", "Find special items", 60, 10);
                B(868, "Mehr Tränke finden", "Find more potions", 15, 3);
                B(856, "Gold bei Treffer", "Gold on hit", 20, 5, "%");
                B(865, "Größerer Lichtkreis", "Larger light radius", 100, 20);
                B(853, "Weitsicht auf der Minikarte", "Farther minimap view", 100, 30);
                g = "fertigkeiten";
                var fd = new[]
                {
                    "Himmelsmagie",
                    "Waffenkunde",
                    "Stumpfe Waffen",
                    "Schwertkunde",
                    "Axtkunde",
                    "Zwei Waffen",
                    "Fernkampf",
                    "Wendigkeit",
                    "Parade",
                    "Konstitution",
                    "Rüstung",
                    "Meditation",
                    "Klingenkampf",
                    "Magiekunde",
                    "Feuermagie",
                    "Wassermagie",
                    "Erdmagie",
                    "Luftmagie",
                    "Mondmagie",
                    "Vampirismus",
                    "Handel",
                    "Reiten",
                    "Entwaffnung",
                    "Faustkampf",
                    "Konzentration",
                    "Ballistik",
                    "Fallenkunst",
                    "Blutrausch",
                    "Waffentechnik",
                    "Zweihandwaffen",
                    "Zwergenkunde",
                    "Höllenmacht",
                    "Schmieden",
                };
                var fe = new[]
                {
                    "Heavenly Magic",
                    "Weapon Lore",
                    "Long-handled Weapons",
                    "Sword Lore",
                    "Axe Lore",
                    "Dual Wielding",
                    "Ranged Combat",
                    "Agility",
                    "Parrying",
                    "Constitution",
                    "Armor",
                    "Meditation",
                    "Blade Combat",
                    "Magic Lore",
                    "Fire Magic",
                    "Water Magic",
                    "Earth Magic",
                    "Air Magic",
                    "Moon Magic",
                    "Vampirism",
                    "Trading",
                    "Riding",
                    "Disarming",
                    "Unarmed Combat",
                    "Concentration",
                    "Ballistics",
                    "Trap Lore",
                    "Bloodlust",
                    "Weapon Technology",
                    "Two-handed Weapons",
                    "Dwarven Lore",
                    "Hellpower",
                    "Forge Lore",
                };
                for (int i = 0; i < fd.Length; i++)
                    B(600 + i, fd[i], fe[i], 30, 3);
                return boni = l;
            }
        }

        public static string Gruppe(string g) =>
            g == "kampf" ? T.X("Im Kampf", "In a fight")
            : g == "schaden" ? T.X("Schaden", "Damage")
            : g == "schutz" ? T.X("Schutz", "Protection")
            : g == "attribute" ? T.X("Stärke und Co.", "Strength and more")
            : g == "kuenste" ? T.X("Künste und Zauber", "Arts and spells")
            : g == "glueck" ? T.X("Glück und Beute", "Luck and loot")
            : T.X("Fertigkeiten", "Skills");

        public static Bonus BonusVon(string id) => Boni.FirstOrDefault(b => b.Id == id);

        public static List<KeyValuePair<Bonus, int>> LiesBoni(string s) =>
            (s ?? "")
                .Split(';')
                .Select(x => x.Split('='))
                .Where(x =>
                    x.Length == 2
                    && BonusVon(x[0].Trim()) != null
                    && int.TryParse(x[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _)
                )
                .Select(x => new KeyValuePair<Bonus, int>(BonusVon(x[0].Trim()), int.Parse(x[1], CultureInfo.InvariantCulture)))
                .ToList();

        public static string SchreibBoni(IEnumerable<KeyValuePair<Bonus, int>> l) =>
            string.Join(";", l.Select(x => x.Key.Id + "=" + x.Value));

        static readonly string[] El = { "0", "1", "2", "3" };

        static int Z(Zeile z, string f) =>
            z.TryGetValue(f, out var s) && int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int i) ? i : 0;

        static void S(byte[] b, int o, int v) => BitConverter.GetBytes((short)Math.Max(-32768, Math.Min(32767, v))).CopyTo(b, o);

        static int S(byte[] b, int o) => BitConverter.ToInt16(b, o);

        static uint U(byte[] b, int o) => BitConverter.ToUInt32(b, o);

        public static bool IstWaffe(int k) => k >= 0 && k <= 6 || k >= 8 && k <= 11 || k >= 21 && k <= 24 || k == 30 || k == 31;

        public static bool IstSchmuck(int k) => k == 14 || k == 15;

        public static bool Tragbar(int k) => IstWaffe(k) || IstSchmuck(k) || k == 7 || k == 13 || k >= 16 && k <= 20 || k >= 26 && k <= 28;

        static List<KeyValuePair<Bonus, int>> BoniAus(byte[] r)
        {
            var l = new List<KeyValuePair<Bonus, int>>();
            for (int i = 0; i < 8; i++)
            {
                uint g = U(r, 74 + 4 * i);
                int art = BitConverter.ToUInt16(r, 58 + 2 * i),
                    v = S(r, 106 + 2 * i);
                if ((g & 0xFFFF) == 0 || g >> 16 != 0)
                    continue;
                var b = Boni.FirstOrDefault(x => x.Nr == (int)(g & 0xFFFF) && x.Art == (x.Art == 0 ? art & ~0x4000 : art));
                if (b != null && v > 0 && !l.Any(x => x.Key == b))
                    l.Add(new KeyValuePair<Bonus, int>(b, Math.Min(b.Max, v)));
            }
            return l;
        }

        public static void AusVorbild(Zeile z, byte[] r)
        {
            for (int e = 0; e < 4; e++)
            {
                int von = S(r, 28 + 2 * e),
                    bis = S(r, 36 + 2 * e);
                z["von" + e] = Math.Max(0, Math.Min(von, bis)).ToString();
                z["bis" + e] = Math.Max(0, Math.Max(von, bis)).ToString();
                z["schutz" + e] = Math.Max(0, S(r, 50 + 2 * e)).ToString();
            }
            z["angriff"] = Math.Max(0, S(r, 44)).ToString();
            z["verteidigung"] = Math.Max(0, S(r, 46)).ToString();
            int q = r[6] & 15;
            z["guete"] =
                q >= 14 ? "15"
                : q >= 12 ? "12"
                : q >= 5 ? "8"
                : "0";
            z["fassungen"] = Math.Min(4, Enumerable.Range(12, 8).Count(i => r[i] != 0)).ToString();
            z["klassen"] = Klassen(r).ToString();
            z["boni"] = SchreibBoni(BoniAus(r));
        }

        public static int Klassen(byte[] r)
        {
            int b = r[4] & 0x3F | r[6] & 0xC0;
            return b == 0 ? 0xFF : b;
        }

        public static byte[] Bauen(Zeile z, byte[] vorbild, string mod)
        {
            var r = (byte[])vorbild.Clone();
            int typ = Z(z, "nr"),
                k = r[5];
            BitConverter.GetBytes(typ).CopyTo(r, 0);
            int kl = Z(z, "klassen") & 0xFF;
            if (kl != 0)
            {
                r[4] = (byte)(kl & 0x3F);
                r[6] = (byte)(r[6] & 0x30 | kl & 0xC0);
            }
            r[6] = (byte)(r[6] & 0xF0 | Z(z, "guete") & 15);
            r[7] = 0x80;
            for (int i = 0; i < 8; i++)
                r[12 + i] = (byte)(i < Z(z, "fassungen") ? 2 : 0);
            for (int e = 0; e < 4; e++)
            {
                int von = Z(z, "von" + e),
                    bis = Z(z, "bis" + e);
                S(r, 28 + 2 * e, von);
                S(r, 36 + 2 * e, bis);
                S(r, 50 + 2 * e, Z(z, "schutz" + e));
            }
            S(r, 44, Z(z, "angriff"));
            S(r, 46, Z(z, "verteidigung"));
            r[26] = r[27] = 0;
            Array.Clear(r, 58, 64);
            int p = 0;
            foreach (var b in LiesBoni(z.TryGetValue("boni", out var s) ? s : "").Take(8))
            {
                BitConverter.GetBytes((ushort)b.Key.Art).CopyTo(r, 58 + 2 * p);
                BitConverter.GetBytes((uint)b.Key.Nr).CopyTo(r, 74 + 4 * p);
                S(r, 106 + 2 * p, b.Value);
                p++;
            }
            r[122] = 0;
            r[Marke] = Zeichen;
            BitConverter.GetBytes((ushort)typ).CopyTo(r, Marke + 1);
            BitConverter.GetBytes((ushort)U(vorbild, 0)).CopyTo(r, Marke + 3);
            r[Marke + 5] = Kennzahl(mod);
            r[25] = (byte)Stufe(r);
            r[20] = (byte)AbStufe(r[25]);
            BitConverter.GetBytes(Wert(r)).CopyTo(r, 8);
            return r;
        }

        public static byte Kennzahl(string mod)
        {
            uint h = 2166136261;
            unchecked
            {
                foreach (char c in (mod ?? "").ToLowerInvariant())
                    h = (h ^ c) * 16777619;
                h ^= h >> 13;
            }
            return (byte)(h % 255 + 1);
        }

        public static bool HatMarke(byte[] d, int satz) =>
            d[satz + Marke] == Zeichen
            && Eigen(BitConverter.ToUInt16(d, satz + Marke + 1))
            && BitConverter.ToUInt16(d, satz + Marke + 3) > 0;

        static double Staerke(byte[] r)
        {
            double mi = 0,
                ma = 0,
                sch = 0;
            for (int i = 0; i < 4; i++)
            {
                mi += S(r, 28 + 2 * i);
                ma += S(r, 36 + 2 * i);
                sch += S(r, 50 + 2 * i);
            }
            return (ma > 0 ? (mi + ma) / 2 : mi) + sch;
        }

        public static int Stufe(byte[] r) => Math.Max(1, (int)Math.Min(255, Math.Max(1, Math.Max(1, Staerke(r)) - 25) * 0.4 + 0.5));

        public static int AbStufe(int stufe) => Math.Max(1, (int)((stufe + 9) * 0.8f - 8.5));

        public static double StaerkeFuer(int ab)
        {
            int l = 1;
            while (l < 255 && AbStufe(l) < ab)
                l++;
            return l <= 1 ? 25 : 25 + l * 2.5;
        }

        static readonly Dictionary<int, double[]> Tafel = Tafeln();

        static Dictionary<int, double[]> Tafeln()
        {
            var t = new Dictionary<int, double[]>();
            void V(int a, int b, double x, double y, double z)
            {
                for (int i = a; i <= b; i++)
                    t[i] = new[] { x, y, z };
            }
            V(801, 804, 0, .12, 5);
            V(805, 808, 55, 5, 5);
            V(809, 810, 60, 6, 5);
            V(811, 812, 25, 2.5, 3);
            V(813, 814, 100, 7.5, 5);
            V(815, 820, 0, .017, 3);
            V(840, 840, 0, .05, 3);
            V(841, 841, 20, 1.5, 5);
            V(842, 842, 25, 1.5, 5);
            V(843, 843, 20, 1.5, 5);
            V(844, 845, 0, .004, 5);
            V(846, 846, 5, .3, 2.5);
            V(847, 847, 45, 3, 3);
            V(848, 848, 60, 4, 6);
            V(849, 849, 0, .008, 3);
            V(850, 850, 18, 2, 3);
            V(851, 851, 18, 4, 3);
            V(852, 852, 10, .7, 3);
            V(853, 853, 80, 10, 3);
            V(854, 854, 10, 1, 3);
            V(855, 855, 25, 2.5, 3);
            V(856, 856, 6, .6, 2);
            V(857, 857, 20, 2, 4);
            V(858, 858, 0, .017, 2);
            V(859, 859, 20, 1.5, 4);
            V(860, 860, 25, 2, 5);
            V(861, 861, 0, .02, 4);
            V(862, 862, 0, .025, 5);
            V(863, 863, 0, .02, 4);
            V(864, 864, 1, .06, 1);
            V(865, 865, 80, 8, 3);
            V(866, 866, 10, .8, 3);
            V(867, 867, 45, 3, 3);
            V(868, 868, 6, .5, 2);
            return t;
        }

        static readonly int[] Aufschlag =
        {
            -20,
            80,
            30,
            50,
            -1000,
            -850,
            50,
            -50,
            -50,
            -500,
            30,
            20,
            -30,
            30,
            50,
            60,
            30,
            50,
            0,
            150,
            0,
            0,
            0,
            0,
            200,
            30,
            -20,
            80,
        };

        public static int Wert(byte[] r)
        {
            int G(int o) => S(r, o);
            double f(double a) => (float)a;
            double x = (G(28) + 2.0 * G(30) + 2.0 * G(32) + 1.7 * G(34) + G(36) + 2.0 * G(38) + 2.0 * G(40) + 1.7 * G(42)) / 2,
                teil = 0;
            long acc = 0;
            bool jew = IstSchmuck(r[5]);
            if (x > 0)
            {
                teil = f((.4 * x + 10) * x + 300);
                acc = (long)teil;
            }
            double y = 1.5 * G(56) + 2.0 * G(54) + 2.0 * G(50) + G(52);
            if (y > 0)
            {
                teil = f((.9 * y + 21) * y + 450);
                acc = (long)(acc + teil);
            }
            int a = G(44),
                d = G(46);
            if (a != 0)
                acc = (long)((.4 * a + 3) * a + acc);
            if (d != 0)
                acc = (long)((.4 * d + 4) * d + acc);
            double m = 1;
            for (int i = 0; i < 8; i++)
            {
                uint g = U(r, 74 + 4 * i);
                int c = (int)(g & 0xFFFF),
                    v = G(106 + 2 * i);
                if (c == 0)
                    continue;
                long e;
                if (c < 200)
                    e = v * 100;
                else if (c > 999)
                    e = v * 90;
                else if (c >= 600 && c < 799)
                    e = v * 40;
                else if (c >= 840 && c < 870)
                {
                    m = 1;
                    int q = c - 840 < 28 ? Aufschlag[c - 840] : 0;
                    e = q < 0 ? -q * v : q;
                }
                else if (c >= 815 && c < 820)
                    e = v * 20;
                else
                    e = v * 7;
                double[] t =
                    c < 200 || c > 999 ? new[] { 0, .017, 3 }
                    : c >= 600 && c < 800 ? new[] { 0, .04, 3 }
                    : Tafel.TryGetValue(c, out var tt) ? tt
                    : new[] { 0.0, 1, 5 };
                if (g >> 16 == 0 && t[0] <= 1e-6)
                    acc += Math.Max(0, e);
                else
                    m += (int)Math.Min(v * (jew ? t[2] : 1) / (double)(float)t[1], t[0]) * (double)0.1f;
            }
            acc = (long)Math.Max(teil, acc);
            acc = (long)(acc * Math.Max(1, m));
            acc = (long)(((r[6] & 15) * (jew ? .5 : .125) + 1) * acc);
            double k = 1;
            for (int i = 0; i < 8; i++)
                if (r[12 + i] >= 1 && r[12 + i] <= 3)
                    k += .1;
            return (int)Math.Min(int.MaxValue, acc * k);
        }

        static IEnumerable<int> InMod(string ordner)
        {
            var l = new List<int>();
            try
            {
                foreach (
                    var f in Directory.GetFiles(ordner, "*.lua", SearchOption.AllDirectories).Where(f => new FileInfo(f).Length < 2 << 20)
                )
                {
                    var t = File.ReadAllText(f);
                    if (t.Contains("define_type") || Path.GetFileName(f) == "items.lua")
                        l.AddRange(Regex.Matches(t, @"(?<![\w.])61[5-9]\d(?![\w.])").Cast<Match>().Select(m => int.Parse(m.Value)));
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return l;
        }

        public static Dictionary<int, string> Belegt(string ziel, string spiel, string ausser)
        {
            var d = Fremd.ToDictionary(
                n => n,
                n =>
                    n == 6150 ? "town-portal"
                    : n < 6190 ? "item-effects"
                    : "weapon-veils"
            );
            var orte = new List<string>();
            if (Directory.Exists(ziel))
                orte.AddRange(Directory.GetDirectories(ziel));
            var m = string.IsNullOrEmpty(spiel) ? null : Path.Combine(spiel, "mods");
            if (m != null && Directory.Exists(m))
                orte.AddRange(Directory.GetDirectories(m));
            foreach (var o in orte)
            {
                var id = Path.GetFileName(o);
                if (string.Equals(id, ausser, StringComparison.OrdinalIgnoreCase) || id.EndsWith("_selftest") || id.EndsWith("-test"))
                    continue;
                foreach (var n in InMod(o))
                    if (!d.ContainsKey(n))
                        d[n] = id;
            }
            return d;
        }

        public static bool Nummern(Werte w, string mod, Dictionary<int, string> belegt)
        {
            var da = new HashSet<int>(w.Liste("teile").Select(z => Z(z, "nr")).Where(n => Eigen(n) && !belegt.ContainsKey(n)));
            uint h = 2166136261;
            unchecked
            {
                foreach (char c in mod)
                    h = (h ^ c) * 16777619;
                h ^= h >> 15;
                h *= 0x85EBCA6B;
                h ^= h >> 13;
            }
            int start = (int)(h % (Bis - Von + 1));
            var schon = new HashSet<int>();
            foreach (var z in w.Liste("teile"))
            {
                int n = Z(z, "nr");
                if (Eigen(n) && !belegt.ContainsKey(n) && schon.Add(n))
                    continue;
                n = Enumerable
                    .Range(0, Bis - Von + 1)
                    .Select(i => Von + (start + i) % (Bis - Von + 1))
                    .FirstOrDefault(i => !belegt.ContainsKey(i) && !da.Contains(i));
                if (n == 0)
                    return false;
                da.Add(n);
                schon.Add(n);
                z["nr"] = n.ToString();
            }
            return true;
        }

        public static void Vergib(Vorlage v, Werte w, string id, string ziel, string spiel)
        {
            if (v.Id == "gegenstand" && !Nummern(w, id, Belegt(ziel, spiel, id)))
                throw new InvalidOperationException(
                    T.X(
                        "Das Spiel hat nur 50 freie Nummern für eigene Gegenstände, und alle sind vergeben. Nimm einen anderen Mod mit eigenen Gegenständen aus dem Spiel.",
                        "The game has only 50 free numbers for own items, and all are taken. Remove another mod with own items from the game."
                    )
                );
        }

        public static List<Eintrag> Alle(string ziel, string spiel)
        {
            var l = new List<Eintrag>();
            var m = string.IsNullOrEmpty(spiel) ? null : Path.Combine(spiel, "mods");
            foreach (
                var p in Bauer
                    .Projekte(ziel)
                    .Concat(m == null ? new List<Bauer.Projekt>() : Bauer.Projekte(m))
                    .Where(p => p.Vorlage == "gegenstand")
            )
            foreach (var z in p.Werte.Liste("teile"))
            {
                int n = Z(z, "nr");
                if (!Eigen(n) || l.Any(e => e.Id == n))
                    continue;
                var name = Name(z, T.Deutsch);
                l.Add(
                    Spieldaten.Suchbar(
                        new Eintrag
                        {
                            Id = n,
                            Name = name == "" ? "Nr. " + n : name,
                            Intern = "",
                            HatName = true,
                            Art = T.X("Dein Gegenstand", "Your item"),
                            Kategorie = -1,
                            Bild = Z(z, "ding"),
                            Mod = p.Id,
                        }
                    )
                );
            }
            return l;
        }

        public static string Name(Zeile z, bool deutsch)
        {
            string G(string f) => z.TryGetValue(f, out var s) ? (s ?? "").Trim() : "";
            var a = G(deutsch ? "name" : "name_en");
            return a != "" ? a : G(deutsch ? "name_en" : "name");
        }
    }
}
