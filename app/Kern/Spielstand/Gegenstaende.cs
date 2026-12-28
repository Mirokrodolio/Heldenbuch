using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Spielstand
{
    public enum Guete
    {
        Normal,
        Magisch,
        Selten,
        Einzelstueck,
        Set,
    }

    public enum Gruppe
    {
        Waffe,
        Ruestung,
        Schmuck,
        Sonstiges,
    }

    public sealed class Art
    {
        public int Typ,
            Kategorie,
            Set;
        public string Name;
        public byte Klassen;
        public byte Merkmale;
        public int Mindeststufe;
    }

    public sealed class SetInfo
    {
        public int Nr;
        public string Name;
        public List<int> Teile = new List<int>();
    }

    public sealed class Gegenstand
    {
        public int Nummer,
            Typ,
            Kategorie,
            Stufe,
            Mindeststufe,
            Seltenheit,
            Fassungen,
            Gefuellt,
            Set,
            Preis;
        public byte Klassen,
            Merkmale;
        public string Name = "",
            Setname = "";
        public bool AusMod;

        public bool Rune => Kategorie == 29 && Typ >= 5375 && Typ <= 5782;

        public Guete Guete =>
            Set > 0 ? Guete.Set
            : Kategorie == 29 && (Rune || Gegenstaende.Klassenbits(Klassen, Merkmale) == 0xFF) ? Guete.Normal
            : Seltenheit >= 15 ? Guete.Einzelstueck
            : Seltenheit >= 12 ? Guete.Selten
            : Seltenheit >= 5 ? Guete.Magisch
            : Guete.Normal;
        public Gruppe Gruppe => Gegenstaende.GruppeVon(Kategorie);
        public string ArtText => Rune ? T.X("Rune", "Rune") : Gegenstaende.KategorieText(Kategorie);
        public string Klassentext => Gegenstaende.Klassentext(Klassen, Merkmale);
        public string Gueteltext => Gegenstaende.GueteText(Guete);

        public bool PasstZu(int klasse) => (Gegenstaende.Klassenbits(Klassen, Merkmale) & Gegenstaende.Klassenbit(klasse)) != 0;
    }

    public sealed class Gegenstaende
    {
        public readonly Dictionary<int, Art> Arten = new Dictionary<int, Art>();
        public readonly SortedDictionary<int, SetInfo> Sets = new SortedDictionary<int, SetInfo>();
        public readonly Spieltexte Texte;

        public Gegenstaende(string spielordner, Spieltexte texte)
        {
            Texte = texte;
            var w = Datei(spielordner, @"PAK\Weapon.pak");
            int n = Lies.I32(w, 4);
            if (w[0] != 'W' || w[1] != 'P' || w[2] != 'N' || n < 0 || 0x100 + 0x102L * n > w.Length)
                throw SacredDatei.Kaputt();
            for (int i = 0; i < n; i++)
            {
                int r = 0x100 + 0x102 * i,
                    typ = Lies.I32(w, r + 0x80);
                if (typ <= 0)
                    continue;
                Arten[typ] = new Art
                {
                    Typ = typ,
                    Klassen = w[r + 0x84],
                    Kategorie = w[r + 0x85],
                    Merkmale = w[r + 0x86],
                    Mindeststufe = w[r + 0x94],
                    Name = texte.Name(typ.ToString()) ?? "",
                };
            }
            var s = Datei(spielordner, @"bin\sets.bin");
            int m = Lies.I32(s, 0);
            for (int k = 1; k < m && 4 + 0x70 * (k + 1) <= s.Length; k++)
            {
                int r = 4 + 0x70 * k,
                    nr = Lies.I32(s, r + 44) >> 8;
                if (nr <= 0 || nr > 9999)
                    continue;
                var e = new SetInfo { Nr = nr, Name = texte.Name("SetName" + nr) };
                for (int i = 0; i < 10; i++)
                {
                    int t = Lies.I32(s, r + 4 * i);
                    if (t > 0 && Arten.TryGetValue(t, out var a))
                    {
                        e.Teile.Add(t);
                        a.Set = nr;
                    }
                }
                if (e.Teile.Count == 0)
                    continue;
                if (string.IsNullOrEmpty(e.Name))
                    e.Name = "Set " + nr;
                Sets[nr] = e;
            }
        }

        static byte[] Datei(string o, string n)
        {
            var p = Path.Combine(o, n);
            if (!File.Exists(p))
                throw new LeseFehler(T.X("Im Spielordner fehlt ", "Missing in the game folder: ") + n + ".");
            return SacredDatei.Roh(p);
        }

        public const int Satz = 0x82;

        public Gegenstand Bauen(byte[] d, int satz, int typ, uint eigenname, int gefuellt)
        {
            if (satz < 0 || satz + Satz > d.Length)
                throw SacredDatei.Kaputt();
            Arten.TryGetValue(typ, out var a);
            var g = new Gegenstand
            {
                Typ = typ,
                Klassen = d[satz + 4],
                Kategorie = d[satz + 5],
                Merkmale = d[satz + 6],
                Seltenheit = d[satz + 6] & 15,
                Preis = Lies.I32(d, satz + 8),
                Mindeststufe = d[satz + 0x14],
                Stufe = d[satz + 0x19],
                Fassungen = Enumerable.Range(0, 8).Count(i => d[satz + 12 + i] != 0),
                Gefuellt = gefuellt,
                Set = a?.Set ?? 0,
                AusMod = a == null,
            };
            string name = eigenname != 0 ? Texte.Text(eigenname) : null;
            if (string.IsNullOrEmpty(name))
                name = a?.Name;
            if (string.IsNullOrEmpty(name))
                name = Texte.Name(typ.ToString());
            g.Name = string.IsNullOrEmpty(name)
                ? (
                    a == null
                        ? T.X("Gegenstand aus einem Mod (Nr. ", "Item from a mod (no. ")
                        : T.X("Unbenannter Gegenstand (Nr. ", "Unnamed item (no. ")
                )
                    + typ
                    + ")"
                : name;
            if (g.Set > 0 && Sets.TryGetValue(g.Set, out var s))
                g.Setname = s.Name;
            return g;
        }

        static readonly string[] kd = new string[33],
            ke = new string[33];

        static Gegenstaende()
        {
            void K(int i, string de, string en)
            {
                kd[i] = de;
                ke[i] = en;
            }
            K(0, "Schwert", "Sword");
            K(1, "Dolch", "Dagger");
            K(3, "Säbel", "Saber");
            K(4, "Zweihandschwert", "Two-handed sword");
            K(5, "Axt", "Axe");
            K(6, "Zweihandaxt", "Two-handed axe");
            K(7, "Schild", "Shield");
            K(8, "Bogen", "Bow");
            K(9, "Armbrust", "Crossbow");
            K(10, "Klingenwaffe", "Blade weapon");
            K(11, "Morgenstern", "Morning star");
            K(13, "Rüstung", "Armor");
            K(14, "Ring", "Ring");
            K(15, "Amulett", "Amulet");
            K(16, "Helm", "Helmet");
            K(17, "Armschienen", "Arm guards");
            K(18, "Beinschienen", "Leg guards");
            K(19, "Gürtel", "Belt");
            K(20, "Schulterpanzer", "Shoulder armor");
            K(21, "Lanze oder Speer", "Lance or spear");
            K(22, "Hammer oder Keule", "Hammer or club");
            K(23, "Stangenwaffe", "Pole weapon");
            K(24, "Magierstab", "Mage staff");
            K(25, "Sattel oder Zaumzeug", "Saddle or bridle");
            K(26, "Stiefel", "Boots");
            K(27, "Handschuhe", "Gloves");
            K(28, "Flügel", "Wings");
            K(29, "Trank oder Sonstiges", "Potion or other");
            K(30, "Pistole", "Pistol");
            K(31, "Gewehr", "Rifle");
            K(32, "Kanone", "Cannon");
        }

        public static string KategorieText(int k) =>
            k >= 0 && k < kd.Length && kd[k] != null ? T.X(kd[k], ke[k]) : T.X("Sonstiges", "Other");

        public static Gruppe GruppeVon(int k) =>
            k == 14 || k == 15 ? Gruppe.Schmuck
            : k == 7 || k == 13 || k >= 16 && k <= 20 || k >= 26 && k <= 28 ? Gruppe.Ruestung
            : k >= 0 && k <= 11 || k >= 21 && k <= 24 || k >= 30 && k <= 32 ? Gruppe.Waffe
            : Gruppe.Sonstiges;

        public static string GueteText(Guete g) =>
            g == Guete.Set ? "Set"
            : g == Guete.Einzelstueck ? T.X("Einzelstück", "Unique")
            : g == Guete.Selten ? T.X("Selten", "Rare")
            : g == Guete.Magisch ? T.X("Magisch", "Magic")
            : "Normal";

        public static readonly int[] Klassennummern = { 1, 2, 3, 4, 5, 6, 8, 9 };

        public static string Klassenname(int k) =>
            k == 1 ? "Seraphim"
            : k == 2 ? "Gladiator"
            : k == 3 ? T.X("Kampfmagier", "Battle Mage")
            : k == 4 ? T.X("Dunkelelf", "Dark Elf")
            : k == 5 ? T.X("Waldelfin", "Wood Elf")
            : k == 6 ? T.X("Vampirin", "Vampiress")
            : k == 8 ? T.X("Zwerg", "Dwarf")
            : k == 9 ? T.X("Dämonin", "Daemon")
            : T.X("unbekannte Klasse", "unknown class");

        public static int Klassenbit(int k) =>
            k >= 1 && k <= 6 ? 1 << (k - 1)
            : k == 8 ? 64
            : k == 9 ? 128
            : 0;

        public static int Klassenbits(byte klassen, byte merkmale)
        {
            int b = klassen & 0x3F | (merkmale & 0xC0);
            return b == 0 ? 0xFF : b;
        }

        public static string Klassentext(byte klassen, byte merkmale) => Klassentext(Klassenbits(klassen, merkmale));

        public static string Klassentext(int b)
        {
            if (b == 0xFF)
                return T.X("alle Klassen", "all classes");
            var l = Klassennummern.Where(k => (b & Klassenbit(k)) != 0).Select(Klassenname).ToList();
            if (l.Count <= 3)
                return string.Join(", ", l);
            return T.X("alle außer ", "all but ")
                + string.Join(", ", Klassennummern.Where(k => (b & Klassenbit(k)) == 0).Select(Klassenname));
        }
    }
}
