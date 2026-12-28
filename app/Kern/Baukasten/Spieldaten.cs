using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Baukasten
{
    public sealed class Eintrag
    {
        public int Id;
        public string Name;
        public string Intern;
        public string Art;
        public int Stufe;
        public int Kategorie = -1;
        public bool HatName;

        public int Bild;
        public string Mod;
        internal string Suchtext;
        internal string[] Woerter;

        public override string ToString() => Name;
    }

    public sealed class Spieltext
    {
        public uint Schluessel;
        public int? Nummer;
        public string Text;
        internal string Suchtext;
    }

    public sealed class Spieldaten
    {
        public string Ordner { get; private set; }
        public List<Eintrag> Kreaturen { get; private set; } = new List<Eintrag>();
        public List<Eintrag> Gegenstaende { get; private set; } = new List<Eintrag>();
        public List<Spieltext> Texte { get; private set; } = new List<Spieltext>();

        public List<Textdatei> Textdateien { get; private set; } = new List<Textdatei>();

        public sealed class Textdatei
        {
            public string Pfad;
            public long Groesse;
            public uint Crc;
            internal Dictionary<uint, string> Inhalt;

            public bool Hat(uint k) => Inhalt.ContainsKey(k);
        }

        Dictionary<int, Eintrag> kreaturNachId = new Dictionary<int, Eintrag>(),
            dingNachId = new Dictionary<int, Eintrag>();

        public static bool IstSpielordner(string o) =>
            !string.IsNullOrEmpty(o) && File.Exists(Path.Combine(o, "sacred.exe")) && File.Exists(Path.Combine(o, "PAK", "Creature.pak"));

        public static Spieldaten Laden(string ordner)
        {
            if (!IstSpielordner(ordner))
                throw new InvalidOperationException(
                    T.X("In diesem Ordner liegt kein Sacred Gold: ", "This folder does not hold Sacred Gold: ") + ordner
                );
            var d = new Spieldaten { Ordner = ordner };
            var texte = d.LiesTexte();
            byte[] items = File.ReadAllBytes(Path.Combine(ordner, "PAK", "Items.pak"));
            d.LiesKreaturen(File.ReadAllBytes(Path.Combine(ordner, "PAK", "Creature.pak")), items, texte);
            d.LiesGegenstaende(File.ReadAllBytes(Path.Combine(ordner, "PAK", "Weapon.pak")), items, texte);
            d.LiesSets(Path.Combine(ordner, "bin", "sets.bin"));
            return d;
        }

        public static uint Schluessel(string name)
        {
            int h = 0;
            foreach (char c in name)
            {
                char g = c >= 'a' && c <= 'z' ? (char)(c - 32) : c;
                h = unchecked(g + h * 113) % 999999991;
            }
            return (uint)h & 0x7FFFFFFF;
        }

        Dictionary<uint, string> LiesTexte()
        {
            string basis = Path.Combine(Ordner, "scripts");
            if (!Directory.Exists(basis))
                return new Dictionary<uint, string>();
            foreach (var u in Directory.GetDirectories(basis))
            {
                string f = Path.Combine(u, "global.res");
                if (!File.Exists(f))
                    continue;
                byte[] b = File.ReadAllBytes(f);
                Textdateien.Add(
                    new Textdatei
                    {
                        Pfad = "scripts\\" + Path.GetFileName(u) + "\\global.res",
                        Groesse = b.Length,
                        Crc = Crc32(b),
                        Inhalt = LiesGlobalRes(b),
                    }
                );
            }
            if (Textdateien.Count == 0)
                return new Dictionary<uint, string>();

            string sprache = Sprachordner(Path.Combine(Ordner, "settings.cfg"));
            var aktiv = Textdateien.FirstOrDefault(t => t.Pfad.StartsWith("scripts\\" + sprache + "\\", StringComparison.OrdinalIgnoreCase))
                ?? Textdateien[0];
            Textdateien.Remove(aktiv);
            Textdateien.Insert(0, aktiv);
            var nummern = new Dictionary<uint, int>();
            for (int i = 0; i < 32768; i++)
            {
                uint k = Schluessel(i.ToString(CultureInfo.InvariantCulture));
                if (!nummern.ContainsKey(k))
                    nummern[k] = i;
            }
            foreach (var p in aktiv.Inhalt)
            {
                if (string.IsNullOrWhiteSpace(p.Value) || p.Value.StartsWith("+++"))
                    continue;
                Texte.Add(
                    new Spieltext
                    {
                        Schluessel = p.Key,
                        Nummer = nummern.TryGetValue(p.Key, out int n) ? n : (int?)null,
                        Text = p.Value,
                        Suchtext = Glatt(p.Value),
                    }
                );
            }
            return aktiv.Inhalt;
        }

        static string Sprachordner(string cfg)
        {
            try
            {
                foreach (var z in File.ReadLines(cfg))
                {
                    var t = z.Trim();
                    if (t.StartsWith("LANGUAGE", StringComparison.OrdinalIgnoreCase))
                    {
                        int i = t.IndexOf(':');
                        if (i > 0)
                            return t.Substring(i + 1).Trim().ToLowerInvariant();
                    }
                }
            }
            catch (IOException) { }
            return "us";
        }

        static Dictionary<uint, string> LiesGlobalRes(byte[] b)
        {
            var r = new Dictionary<uint, string>();
            if (b.Length < 4)
                return r;
            int n = BitConverter.ToInt32(b, 0);
            if (n <= 0 || 4L + 16L * n > b.Length)
                return r;
            for (int i = 0; i < n; i++)
            {
                int p = 4 + 16 * i;
                uint k = BitConverter.ToUInt32(b, p);
                long o = BitConverter.ToUInt32(b, p + 4) + 4L;
                long l = BitConverter.ToUInt32(b, p + 12);
                if (o + l > b.Length || l < 0)
                    continue;
                r[k] = Encoding.Unicode.GetString(b, (int)o, (int)l).TrimEnd('\0');
            }
            return r;
        }

        public static uint Crc32(byte[] b)
        {
            uint c = 0xFFFFFFFF;
            foreach (byte x in b)
            {
                c ^= x;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320u : c >> 1;
            }
            return ~c;
        }

        static byte[] Typsatz(byte[] items, int typ)
        {
            int p = 0x100 + 12 * typ;
            if (typ < 0 || p + 12 > items.Length)
                return null;
            int o = BitConverter.ToInt32(items, p + 4),
                l = BitConverter.ToInt32(items, p + 8);
            if (o <= 0 || l < 0x40 || (long)o + l > items.Length)
                return null;
            var r = new byte[l];
            Buffer.BlockCopy(items, o, r, 0, l);
            return r;
        }

        static string Null(byte[] b, int o, int max)
        {
            int e = o;
            while (e < b.Length && e < o + max && b[e] != 0)
                e++;
            return Encoding.GetEncoding(1252).GetString(b, o, e - o);
        }

        void LiesKreaturen(byte[] c, byte[] items, Dictionary<uint, string> texte)
        {
            int n = BitConverter.ToInt32(c, 4);
            for (int i = 0; i < n && 0x100 + 86 * (i + 1) <= c.Length; i++)
            {
                int id = BitConverter.ToInt32(c, 0x100 + 86 * i);
                var s = Typsatz(items, id);
                if (s == null || s[0x2E] != 3 || kreaturNachId.ContainsKey(id))
                    continue;
                string intern = Null(s, 0x37, 60);
                texte.TryGetValue(Schluessel(id.ToString(CultureInfo.InvariantCulture)), out string name);
                Neu(
                    Kreaturen,
                    kreaturNachId,
                    new Eintrag
                    {
                        Id = id,
                        Name = name,
                        Intern = intern,
                        Art = id >= 1 && id <= 9 ? T.X("Heldenklasse", "hero class") : "",
                    }
                );
            }
            Kreaturen.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        }

        void LiesGegenstaende(byte[] w, byte[] items, Dictionary<uint, string> texte)
        {
            int n = BitConverter.ToInt32(w, 4);
            for (int i = 0; i < n && 0x100 + 0x102 * (i + 1) <= w.Length; i++)
            {
                int p = 0x100 + 0x102 * i;
                int id = BitConverter.ToInt32(w, p + 0x80);
                if (id > 0 && !saetze.ContainsKey(id))
                {
                    var satz = new byte[0x82];
                    Buffer.BlockCopy(w, p + 0x80, satz, 0, 0x82);
                    saetze[id] = satz;
                }
                if (id <= 0 || dingNachId.ContainsKey(id))
                    continue;
                texte.TryGetValue(Schluessel(id.ToString(CultureInfo.InvariantCulture)), out string name);
                if (string.IsNullOrWhiteSpace(name) || name.StartsWith("+++"))
                    continue;
                byte kat = w[p + 0x85],
                    flag = w[p + 0x86],
                    klasse = w[p + 0x84];
                if (klasse == 0x40 && kat != 29)
                    continue;
                string art = Kategorie(kat, items, id);
                if ((flag & 0x0F) == 0x0F)
                    art += T.X(", einzigartig oder Set", ", unique or set");
                else if ((flag & 0x0F) == 0x0E)
                    art += T.X(", Questgegenstand", ", quest item");
                Neu(
                    Gegenstaende,
                    dingNachId,
                    new Eintrag
                    {
                        Id = id,
                        Name = name,
                        Intern = Null(w, p + 0x28, 88),
                        Art = art,
                        Stufe = w[p + 0x94],
                        Kategorie = kat,
                    }
                );
            }
            Gegenstaende.Sort(
                (a, b) =>
                {
                    int v = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                    return v != 0 ? v : a.Stufe.CompareTo(b.Stufe);
                }
            );
        }

        static string Kategorie(int k, byte[] items, int id)
        {
            if (k == 0 && Typsatz(items, id) is byte[] q && q[0x2E] == 16)
                k = -1;
            switch (k)
            {
                case 0:
                case 4:
                case 3:
                    return T.X("Schwert", "sword");
                case 1:
                    return T.X("Dolch", "dagger");
                case 5:
                case 6:
                    return T.X("Axt", "axe");
                case 7:
                    return T.X("Schild", "shield");
                case 8:
                    return T.X("Bogen", "bow");
                case 9:
                    return T.X("Armbrust", "crossbow");
                case 10:
                case 11:
                    return T.X("Klingen", "blades");
                case 13:
                    return T.X("Rüstung", "armor");
                case 14:
                    return "Ring";
                case 15:
                    return T.X("Amulett", "amulet");
                case 16:
                    return T.X("Helm", "helmet");
                case 17:
                    return T.X("Armschutz", "arm guards");
                case 18:
                    return T.X("Beinschutz", "leg guards");
                case 19:
                    return T.X("Gürtel", "belt");
                case 20:
                    return T.X("Schulterschutz", "shoulder guards");
                case 21:
                    return T.X("Speer", "spear");
                case 22:
                    return T.X("Hammer", "hammer");
                case 23:
                    return T.X("Stangenwaffe", "polearm");
                case 24:
                    return T.X("Stab", "staff");
                case 25:
                    return T.X("Pferd", "horse");
                case 26:
                    return T.X("Stiefel", "boots");
                case 27:
                    return T.X("Handschuhe", "gloves");
                case 28:
                    return T.X("Flügel", "wings");
                case 30:
                case 31:
                case 32:
                    return T.X("Schusswaffe", "firearm");
            }
            var s = Typsatz(items, id);
            int art = s == null ? 0 : s[0x2E];
            switch (art)
            {
                case 9:
                    return T.X("Trank", "potion");
                case 28:
                    return T.X("Rune", "rune");
                case 16:
                    return T.X("Buch oder Schriftrolle", "book or scroll");
                case 15:
                    return T.X("Questgegenstand", "quest item");
                case 14:
                    return T.X("Schlüssel", "key");
                case 29:
                    return T.X("Pferd", "horse");
            }
            return T.X("Sonstiges", "other");
        }

        internal static Eintrag Suchbar(Eintrag e)
        {
            e.Name = e.Name.Trim();
            e.Suchtext = Glatt(e.Name + " " + e.Intern + " " + e.Art);
            e.Woerter = Glatt(e.Name).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return e;
        }

        void Neu(List<Eintrag> liste, Dictionary<int, Eintrag> nach, Eintrag e)
        {
            e.HatName = !string.IsNullOrWhiteSpace(e.Name) && !e.Name.StartsWith("+++");
            if (!e.HatName)
                e.Name = e.Intern.Length > 0 ? e.Intern : "Nr. " + e.Id;
            Suchbar(e);
            liste.Add(e);
            nach[e.Id] = e;
        }

        HashSet<int> sektoren;

        public bool Welt(int x, int y)
        {
            lock (saetze)
                if (sektoren == null)
                {
                    sektoren = new HashSet<int>();
                    try
                    {
                        var k = File.ReadAllBytes(Path.Combine(Ordner, "World", "sectors.keyx"));
                        for (int i = 0, n = BitConverter.ToInt32(k, 4); i < n && 256 + 768 * (i + 1) <= k.Length; i++)
                            sektoren.Add(BitConverter.ToInt32(k, 256 + 768 * i + 32));
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { }
                }
            return sektoren.Count == 0 || sektoren.Contains(((int)(y / Ort.Feld) >> 6) * 100 + ((int)(x / Ort.Feld) >> 6));
        }

        public Eintrag Kreatur(int id) => kreaturNachId.TryGetValue(id, out var e) ? e : null;

        public Eintrag Gegenstand(int id) => dingNachId.TryGetValue(id, out var e) ? e : Eigene.FirstOrDefault(x => x.Id == id);

        public List<Eintrag> Eigene = new List<Eintrag>();
        readonly Dictionary<int, byte[]> saetze = new Dictionary<int, byte[]>();

        public byte[] Satz(int id) => saetze.TryGetValue(id, out var s) ? s : null;

        readonly HashSet<int> setteile = new HashSet<int>();

        public bool Setteil(int id) => setteile.Contains(id);

        void LiesSets(string datei)
        {
            if (!File.Exists(datei))
                return;
            var s = File.ReadAllBytes(datei);
            int m = BitConverter.ToInt32(s, 0);
            for (int k = 1; k < m && 4 + 0x70 * (k + 1) <= s.Length; k++)
            for (int i = 0; i < 10; i++)
                setteile.Add(BitConverter.ToInt32(s, 4 + 0x70 * k + 4 * i));
        }

        public static string Glatt(string s)
        {
            var b = new StringBuilder(s.Length);
            foreach (char c in s.ToLowerInvariant().Replace("ß", "ss").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;
                b.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }
            return b.ToString();
        }

        public static List<Eintrag> Suche(List<Eintrag> liste, string text, int hoechstens = 200)
        {
            string g = Glatt(text ?? "").Trim();
            if (g.Length == 0)
                return liste.Take(hoechstens).ToList();
            var worte = g.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var treffer = new List<KeyValuePair<int, Eintrag>>();

            var worte2 = worte.Select(w => w.Replace("ae", "a").Replace("oe", "o").Replace("ue", "u")).ToArray();
            foreach (var e in liste)
            {
                int punkte = 0;
                bool alle = true;
                if (worte.Length == 1 && worte[0] == e.Id.ToString(CultureInfo.InvariantCulture))
                    punkte = 1000;
                else
                    for (int i = 0; i < worte.Length && alle; i++)
                    {
                        string w = worte[i],
                            v = worte2[i];
                        if (e.Woerter.Contains(w) || e.Woerter.Contains(v))
                            punkte += 30;
                        else if (e.Woerter.Any(x => x.EndsWith(w) || x.EndsWith(v)))
                            punkte += 22;
                        else if (e.Woerter.Any(x => x.StartsWith(w) || x.StartsWith(v)))
                            punkte += 20;
                        else if (e.Suchtext.Contains(w) || e.Suchtext.Contains(v))
                            punkte += 5;
                        else
                            alle = false;
                    }
                if (alle && punkte > 0)
                    treffer.Add(new KeyValuePair<int, Eintrag>(punkte - Math.Min(e.Woerter.Length, 9) + (e.HatName ? 2 : -40), e));
            }
            return treffer
                .OrderByDescending(t => t.Key)
                .ThenBy(t => t.Value.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(t => t.Value.Stufe)
                .Take(hoechstens)
                .Select(t => t.Value)
                .ToList();
        }

        public List<Spieltext> SucheTexte(string text, int hoechstens = 100)
        {
            string g = Glatt(text ?? "").Trim();
            if (g.Length == 0)
                return new List<Spieltext>();
            var worte = g.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return Texte
                .Where(t => worte.All(w => t.Suchtext.Contains(w)))
                .OrderBy(t =>
                    t.Suchtext.Trim() == g ? 0
                    : t.Suchtext.StartsWith(g) ? 1
                    : 2
                )
                .ThenBy(t => t.Text.Length)
                .Take(hoechstens)
                .ToList();
        }
    }
}
