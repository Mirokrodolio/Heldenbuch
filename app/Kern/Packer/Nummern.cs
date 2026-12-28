using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public sealed class Nummernblock
    {
        public string art { get; set; }
        public int von { get; set; }
        public int bis { get; set; }
        public string mod { get; set; }
        public string kontakt { get; set; }
    }

    public static class Nummernregister
    {
        public static List<Nummernblock> Lade(string datei = null)
        {
            var r = Json.Lies<List<Nummernblock>>(NummernEingebaut.Json) ?? new List<Nummernblock>();
            var d = datei ?? Finde();
            if (d == null)
                return r;
            foreach (var n in Json.Lies<List<Nummernblock>>(File.ReadAllText(d)) ?? new List<Nummernblock>())
                if (n != null && n.art != null && !r.Any(x => x.art == n.art && x.von == n.von && x.bis == n.bis && x.mod == n.mod))
                    r.Add(n);
            return r;
        }

        public static string Finde()
        {
            var v = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int i = 0; v != null && i < 7; i++, v = v.Parent)
                foreach (var n in new[] { "nummern.json", "doku\\nummern.json" })
                {
                    var p = Path.Combine(v.FullName, n);
                    if (File.Exists(p))
                        return p;
                }
            return null;
        }

        public static Nummernblock Wer(IEnumerable<Nummernblock> r, string art, int nr, string ausser = null) =>
            r.FirstOrDefault(x =>
                x.art == art && nr >= x.von && nr <= x.bis && !string.Equals(x.mod, ausser, StringComparison.OrdinalIgnoreCase)
            );
    }

    public sealed class Zuordnung
    {
        public SortedDictionary<int, int> Quest = new SortedDictionary<int, int>(),
            Item = new SortedDictionary<int, int>(),
            Text = new SortedDictionary<int, int>();
        public SortedDictionary<string, string> Pak = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string Marke;

        public Dictionary<string, object> AlsJson()
        {
            Func<SortedDictionary<int, int>, object> f = d => d.ToDictionary(x => x.Key.ToString(), x => (object)x.Value);
            return new Dictionary<string, object>
            {
                { "quest", f(Quest) },
                { "item", f(Item) },
                { "text", f(Text) },
                { "pak", Pak.ToDictionary(x => x.Key, x => (object)x.Value) },
                { "marke", Marke },
            };
        }

        public static Zuordnung AusPaket(string datei)
        {
            var z = new Zuordnung();
            if (datei == null || !File.Exists(datei))
                return z;
            try
            {
                if (
                    !(Json.Lies(File.ReadAllText(datei)) is Dictionary<string, object> j)
                    || !j.TryGetValue("nummern", out var n)
                    || !(n is Dictionary<string, object> d)
                )
                    return z;
                Action<string, SortedDictionary<int, int>> f = (k, ziel) =>
                {
                    if (d.TryGetValue(k, out var o) && o is Dictionary<string, object> m)
                        foreach (var e in m)
                            ziel[int.Parse(e.Key)] = Convert.ToInt32(e.Value);
                };
                f("quest", z.Quest);
                f("item", z.Item);
                f("text", z.Text);
                if (d.TryGetValue("pak", out var p) && p is Dictionary<string, object> pm)
                    foreach (var e in pm)
                        z.Pak[e.Key] = (string)e.Value;
                if (d.TryGetValue("marke", out var mk))
                    z.Marke = mk as string;
            }
            catch (Exception e)
                when (e is FormatException || e is ArgumentException || e is InvalidCastException || e is InvalidOperationException)
            {
                return new Zuordnung();
            }
            return z;
        }
    }

    public sealed class Nummernumzug
    {
        readonly Aenderung a;
        readonly Spieldaten s;
        readonly string kennung;
        readonly List<Nummernblock> register;
        readonly List<KeyValuePair<string, Aenderung>> andere;
        readonly Zuordnung alt;
        public readonly Zuordnung Neu = new Zuordnung();

        static readonly int[][] itemplaetze = { new[] { 7822, 7897 }, new[] { 7928, 7940 }, new[] { 7942, 7967 } };
        const int GearItemVon = 6150,
            GearItemBis = 6199;
        readonly HashSet<string> eigeneTexte = new HashSet<string>();

        Nummernumzug(Aenderung a, Spieldaten s, string k, List<Nummernblock> r, List<KeyValuePair<string, Aenderung>> an, Zuordnung alt)
        {
            this.a = a;
            this.s = s;
            kennung = k;
            register = r;
            andere = an ?? new List<KeyValuePair<string, Aenderung>>();
            this.alt = alt ?? new Zuordnung();
        }

        public static Zuordnung Anwenden(
            Aenderung a,
            Spieldaten s,
            string kennung,
            List<Nummernblock> register,
            List<KeyValuePair<string, Aenderung>> andere,
            Zuordnung alt,
            bool nurPak = false
        )
        {
            var n = new Nummernumzug(a, s, kennung, register, andere, alt);
            if (nurPak)
                n.Paknummern(true);
            else
                n.Alles();
            return n.Neu;
        }

        static uint Streu(string t)
        {
            uint h = 2166136261;
            unchecked
            {
                foreach (char c in t)
                    h = (h ^ c) * 16777619;
                h ^= h >> 15;
                h *= 0x85EBCA6B;
                h ^= h >> 13;
            }
            return h;
        }

        void Alles()
        {
            foreach (var k in a.Skripte.Values)
            {
                var o = s.Satz(k.Ordner);
                foreach (var t in Skript.Texte(k.Start))
                    eigeneTexte.Add(t);
                foreach (var f in k.Funktionen)
                foreach (var t in Skript.Texte(f.Code))
                    eigeneTexte.Add(t);
            }
            Gegenstaende();
            Quests();
            W77Marke();
            Freitexte();
            Paknummern();
            Weltnummern();
        }

        void Quests()
        {
            var neu = new SortedSet<int>(a.Quests().Where(q => !s.Quests.ContainsKey(q)));
            var vergeben = new HashSet<int>(andere.SelectMany(m => m.Value.Quests()));
            var um = new Dictionary<int, int>();
            foreach (int q in neu)
            {
                var wer = Nummernregister.Wer(register, "quest", q, kennung);
                var mod = andere.FirstOrDefault(m => m.Value.Quests().Contains(q));
                bool eng = wer != null || mod.Key != null || s.VergebeneZahlen.Contains(q);
                if (!alt.Quest.TryGetValue(q, out var ziel))
                {
                    if (!eng)
                    {
                        vergeben.Add(q);
                        a.Melde(Stufe.Gut, "Questnummer " + q + " ist frei und bleibt.", "Quest number " + q + " is free and stays.");
                        continue;
                    }
                    ziel = 0;
                }
                if (
                    ziel != 0
                    && (vergeben.Contains(ziel) || neu.Contains(ziel) && ziel != q || ziel.ToString().Length != q.ToString().Length)
                )
                    ziel = 0;
                if (ziel == 0)
                {
                    int l = q.ToString().Length,
                        von = l == 4 ? 6100
                        : l == 5 ? 30000
                        : 0,
                        bis = l == 4 ? 8999 : 59999;
                    if (von == 0)
                    {
                        a.Melde(
                            Stufe.Warnung,
                            "Questnummer "
                                + q
                                + " ist belegt ("
                                + (wer?.mod ?? mod.Key ?? T.X("Spiel", "game"))
                                + "), lässt sich aber nicht umziehen, weil sie nicht vier oder fünf Ziffern hat.",
                            "Quest number "
                                + q
                                + " is taken ("
                                + (wer?.mod ?? mod.Key ?? "game")
                                + ") but cannot be moved because it does not have four or five digits."
                        );
                        continue;
                    }
                    int n = bis - von + 1,
                        start = (int)(Streu(kennung) % (uint)(n / 10)) * 10;
                    for (int i = 0; i < n; i++)
                    {
                        int k = von + (start + i) % n;
                        if (
                            vergeben.Contains(k)
                            || neu.Contains(k)
                            || um.ContainsValue(k)
                            || s.VergebeneZahlen.Contains(k)
                            || Nummernregister.Wer(register, "quest", k, kennung) != null
                            || TexteBelegt(q, k)
                        )
                            continue;
                        ziel = k;
                        break;
                    }
                    if (ziel == 0)
                    {
                        a.Melde(
                            Stufe.Fehler,
                            "Für Quest " + q + " ist keine freie Nummer da.",
                            "There is no free number for quest " + q + "."
                        );
                        continue;
                    }
                }
                vergeben.Add(ziel);
                um[q] = ziel;
                Neu.Quest[q] = ziel;
            }
            foreach (var u in um.Where(x => x.Key != x.Value))
                Questumzug(u.Key, u.Value);
        }

        static readonly string[] w77Texte =
        {
            "NPC",
            "ITEM",
            "T_OFFER",
            "T_OPEN",
            "T_DONE",
            "LOG_TITLE",
            "LOG_START",
            "LOG_FOUND",
            "LOG_DONE",
            "TARGET",
            "T_TARGET",
            "T_LOCKED",
            "B_ONE",
            "B_TWO",
            "LOG_DONE2",
        };

        IEnumerable<string> Textnamen(int q) =>
            eigeneTexte
                .Select(t => t.StartsWith("res:", StringComparison.OrdinalIgnoreCase) ? t.Substring(4) : t)
                .Where(t => HatZahl(t, q) && !IstZahl(t))
                .Concat(w77Texte.Select(t => "SQ" + q + "_" + t))
                .Concat(
                    Enumerable
                        .Range(1, 7)
                        .SelectMany(k => new[] { "ITEM", "TARGET", "T_TARGET", "LOG" }.Select(t => "SQ" + q + "_S" + k + "_" + t))
                )
                .Distinct();

        bool TexteBelegt(int q, int k) =>
            Textnamen(q)
                .Select(t => Bin.Textschluessel(Tausche(t, q, k)))
                .Any(x => s.Texte.Values.Any(v => v.ContainsKey(x)) || andere.Any(m => m.Value.Texte.Values.Any(v => v.ContainsKey(x))));

        static bool IstZahl(string t) => t.Length > 0 && t.All(c => c >= '0' && c <= '9');

        static bool HatZahl(string t, int q) => Regex.IsMatch(t, @"(?<![0-9])" + q + @"(?![0-9])");

        static string Tausche(string t, int q, int r) => Regex.Replace(t, @"(?<![0-9])" + q + @"(?![0-9])", r.ToString());

        void Questumzug(int q, int r)
        {
            int unklar = 0,
                stellen = 0;
            Func<string, string> f = t =>
                IstZahl(t.StartsWith("res:", StringComparison.OrdinalIgnoreCase) ? t.Substring(4) : t) ? t : Tausche(t, q, r);
            var texte = Textnamen(q).ToDictionary(t => Bin.Textschluessel(t), t => Bin.Textschluessel(Tausche(t, q, r)));
            Umbenennen(
                f,
                (b, x, i, n) =>
                {
                    if (x.Wert != q)
                        return null;
                    if (Skript.IstQuestzahl(b, x, i, n))
                    {
                        stellen++;
                        return r;
                    }
                    if (x.Marke == 0x0B && !(b.Op == 17 || b.Op == 18 || b.Op == 23))
                        unklar++;
                    return null;
                },
                texte
            );
            foreach (var k in a.Skripte.Values)
            {
                foreach (var x in k.Questsaetze)
                    if (Skriptsatz.QuestNr(x) == q)
                        Bin.Setze32(x, 0, (uint)r);
                foreach (var x in k.Funktionen)
                    if (x.Quest == q)
                        Bin.Setze32(x.Schluss, 0, (uint)r);
            }
            var wer = Nummernregister.Wer(register, "quest", q, kennung)?.mod
                ?? andere.FirstOrDefault(m => m.Value.Quests().Contains(q)).Key
                ?? T.X("Spiel", "game");
            a.Melde(
                Stufe.Gut,
                "Quest " + q + " heißt jetzt " + r + ", denn " + q + " ist schon belegt (" + wer + ").",
                "Quest " + q + " is now " + r + " because " + q + " is already taken (" + wer + ")."
            );
            if (unklar > 0)
                a.Melde(
                    Stufe.Warnung,
                    unklar
                        + "-mal steht die Zahl "
                        + q
                        + " in Befehlen, bei denen nicht klar ist, ob die Quest gemeint ist. Dort blieb sie stehen, bitte die Quest im Spiel prüfen.",
                    "The number "
                        + q
                        + " appears "
                        + unklar
                        + " times in commands where it is unclear whether the quest is meant. It was left alone there; please check the quest in the game."
                );
        }

        void Umbenennen(Func<string, string> name, Func<Befehl, Argument, int, int, int?> zahl, Dictionary<uint, uint> texte)
        {
            foreach (var k in a.Skripte.Values)
            {
                var orig = s.Satz(k.Ordner);
                var ori = new Dictionary<string, Funktion>();
                if (orig != null)
                    foreach (var x in orig.Funktionen)
                        if (!ori.ContainsKey(x.Name))
                            ori[x.Name] = x;
                foreach (var x in k.Funktionen)
                {
                    HashSet<string> tabu = null;
                    if (ori.TryGetValue(x.Name, out var o))
                        tabu = new HashSet<string>(Skript.Texte(o.Code));
                    else
                        x.Name = Gleichlang(name, x.Name);
                    Code(x.Code, name, zahl, tabu);
                }
                Code(k.Start, name, zahl, null);
                Code(k.Quests, name, zahl, null);
                Code(k.Pool, name, zahl, null);
            }
            if (texte != null)
                foreach (var t in a.Texte.Values)
                {
                    var weg = t.Where(x =>
                            texte.ContainsKey(x.Key) && texte[x.Key] != x.Key && !s.Texte.Values.Any(v => v.ContainsKey(x.Key))
                        )
                        .ToList();
                    foreach (var x in weg)
                        t.Remove(x.Key);
                    foreach (var x in weg)
                        t[texte[x.Key]] = x.Value;
                }
        }

        static string Gleichlang(Func<string, string> f, string t)
        {
            var n = f(t);
            return n.Length == t.Length ? n : t;
        }

        void Code(byte[] d, Func<string, string> name, Func<Befehl, Argument, int, int, int?> zahl, HashSet<string> tabu)
        {
            foreach (var b in Skript.Befehle(d))
            {
                var arg = Skript.Argumente(d, b).ToList();
                int i = 0,
                    zahlen = arg.Count(x => x.Marke == 0x0B);
                foreach (var x in arg)
                {
                    if (x.Art == Argart.Text)
                    {
                        var t = Skript.Text(d, x);
                        if (t.Length == 0 || tabu != null && tabu.Contains(t))
                            continue;
                        var n = Gleichlang(name, t);
                        if (n != t)
                        {
                            var by = Bin.Cp1252.GetBytes(n);
                            Buffer.BlockCopy(by, 0, d, x.Ort, by.Length);
                        }
                    }
                    else if (x.Art == Argart.Zahl || x.Art == Argart.Zahl16)
                    {
                        var n = zahl?.Invoke(b, x, x.Marke == 0x0B ? i++ : 0, zahlen);
                        if (n != null)
                        {
                            if (x.Art == Argart.Zahl)
                                Bin.Setze32(d, x.Ort, (uint)n.Value);
                            else
                                Bin.Setze16(d, x.Ort, n.Value);
                        }
                    }
                }
            }
        }

        void W77Marke()
        {
            var r = new Regex(@"(?<![A-Za-z0-9])SME(?=P?\d*_|P_)|(?<=OMO-1)SME(?=_)", RegexOptions.CultureInvariant);
            if (!eigeneTexte.Any(t => r.IsMatch(t)) && !a.Skripte.Values.SelectMany(k => k.Funktionen).Any(f => r.IsMatch(f.Name)))
                return;
            const string z = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            var m = alt.Marke;
            if (m == null || m.Length != 3)
            {
                uint h = Streu(kennung);
                m = "" + z[(int)(h % 24)] + z[(int)(h / 24 % 24)] + z[(int)(h / 576 % 24)];
                if (m == "SME")
                    m = "SMX";
            }
            Neu.Marke = m;
            Func<string, string> f = t => r.Replace(t, m);
            var namen = eigeneTexte
                .Select(t => t.StartsWith("res:", StringComparison.OrdinalIgnoreCase) ? t.Substring(4) : t)
                .Where(t => r.IsMatch(t))
                .ToList();
            foreach (
                var p in namen
                    .Select(t => Regex.Match(t, @"^SMEP(\d+)_"))
                    .Where(x => x.Success)
                    .Select(x => x.Groups[1].Value)
                    .Distinct()
                    .ToList()
            )
            foreach (
                var e in new[] { "NAME", "HORSE" }.Concat(
                    Enumerable.Range(0, 12).SelectMany(i => new[] { "T" + i, "B" + i, "Q" + i, "A" + i })
                )
            )
                namen.Add("SMEP" + p + "_" + e);
            namen.AddRange(new[] { "SMEP_LEAVE", "SMEP_BACK", "SMEP_MORE" });
            var texte = new Dictionary<uint, uint>();
            foreach (var t in namen)
                texte[Bin.Textschluessel(t)] = Bin.Textschluessel(f(t));
            Umbenennen(f, null, texte);
            a.Melde(
                Stufe.Gut,
                "Personen und Wege aus dem W77-Editor heißen in jedem Projekt gleich. In diesem Mod tragen sie jetzt das eigene Kürzel "
                    + m
                    + ".",
                "People and connections from the W77 editor have the same names in every project. In this mod they now carry their own tag "
                    + m
                    + "."
            );
        }

        public static bool FreierPlatz(uint t, byte[] satz) => Bin.U32(satz, 0x24) == 0 && itemplaetze.Any(p => t >= p[0] && t <= p[1]);

        bool NeuerGegenstand(uint t) => !s.Waffen.TryGetValue(t, out var o) || FreierPlatz(t, o);

        void Gegenstaende()
        {
            var neu = a.Waffen.Keys.Where(NeuerGegenstand).Select(x => (int)x).ToList();
            var vergeben = new HashSet<int>(andere.SelectMany(m => m.Value.Waffen.Keys).Select(x => (int)x));
            foreach (var m in andere)
            foreach (int t in Luanummern(m.Value))
                vergeben.Add(t);
            var um = new Dictionary<int, int>();
            foreach (int t in neu)
            {
                var wer = Nummernregister.Wer(register, "item", t, kennung);
                var mod = andere.FirstOrDefault(m => m.Value.Waffen.ContainsKey((uint)t));
                bool gear = t >= GearItemVon && t <= GearItemBis,
                    platz = itemplaetze.Any(p => t >= p[0] && t <= p[1]);
                if (!alt.Item.TryGetValue(t, out var ziel))
                {
                    if (wer == null && mod.Key == null)
                    {
                        vergeben.Add(t);
                        a.Melde(
                            Stufe.Gut,
                            "Gegenstand " + t + " hat eine freie Nummer und behält sie.",
                            "Item " + t + " has a free number and keeps it."
                        );
                        continue;
                    }
                    ziel = 0;
                }
                if (!gear && !platz)
                {
                    a.Melde(
                        Stufe.Warnung,
                        "Gegenstand "
                            + t
                            + " benutzt eine Nummer von "
                            + (wer?.mod ?? mod.Key)
                            + ". Außerhalb der bekannten freien Plätze kann ich sie nicht umziehen.",
                        "Item " + t + " uses a number of " + (wer?.mod ?? mod.Key) + ". Outside the known free places I cannot move it."
                    );
                    continue;
                }
                if (ziel != 0 && (vergeben.Contains(ziel) || neu.Contains(ziel) && ziel != t))
                    ziel = 0;
                if (ziel == 0)
                {
                    var plaetze = gear
                        ? Enumerable.Range(GearItemVon, GearItemBis - GearItemVon + 1).ToList()
                        : itemplaetze.SelectMany(p => Enumerable.Range(p[0], p[1] - p[0] + 1)).ToList();
                    int start = (int)(Streu(kennung) % (uint)plaetze.Count);
                    for (int i = 0; i < plaetze.Count && ziel == 0; i++)
                    {
                        int k = plaetze[(start + i) % plaetze.Count];
                        var w = Nummernregister.Wer(register, "item", k, kennung);
                        if (
                            vergeben.Contains(k)
                            || neu.Contains(k)
                            || um.ContainsValue(k)
                            || !NeuerGegenstand((uint)k)
                            || w != null && !(platz && w.mod.StartsWith("W77"))
                        )
                            continue;
                        ziel = k;
                    }
                    if (ziel == 0)
                    {
                        a.Melde(
                            Stufe.Fehler,
                            "Für Gegenstand " + t + " ist kein Platz mehr frei.",
                            "There is no free place left for item " + t + "."
                        );
                        continue;
                    }
                }
                vergeben.Add(ziel);
                um[t] = ziel;
                Neu.Item[t] = ziel;
            }
            foreach (var u in um.Where(x => x.Key != x.Value))
                Gegenstandsumzug(u.Key, u.Value);
        }

        static IEnumerable<int> Luanummern(Aenderung m) =>
            m.Zusatzpaks.Where(p => p.Key.StartsWith("PAK\\ITEMS")).SelectMany(p => Typen(p.Value));

        public static IEnumerable<int> Typen(byte[] pak)
        {
            int n = pak.Length >= 0x100 ? Bin.I32(pak, 4) : 0;
            for (int i = 0; i < n && 0x100 + (i + 1) * 12 <= pak.Length; i++)
            {
                uint o = Bin.U32(pak, 0x104 + i * 12),
                    g = Bin.U32(pak, 0x108 + i * 12);
                if (g == 128 && o + g <= pak.Length && pak[o + 0x37] != 0)
                    yield return Bin.U16(pak, (int)o + 0x76);
            }
        }

        void Gegenstandsumzug(int t, int u)
        {
            int unklar = 0;
            foreach (var k in a.Waffen.ToList())
            {
                if (Bin.U32(k.Value, 0x24) == t)
                    Bin.Setze32(k.Value, 0x24, (uint)u);
                if (k.Key != t)
                    continue;
                a.Waffen.Remove(k.Key);
                Bin.Setze32(k.Value, 0x80, (uint)u);
                a.Waffen[(uint)u] = k.Value;
            }
            foreach (var p in a.Zusatzpaks.Where(p => p.Key.StartsWith("PAK\\ITEMS")))
            {
                int n = Bin.I32(p.Value, 4);
                for (int i = 0; i < n; i++)
                {
                    int o = Bin.I32(p.Value, 0x104 + i * 12);
                    if (Bin.I32(p.Value, 0x108 + i * 12) == 128 && Bin.U16(p.Value, o + 0x76) == t)
                    {
                        Bin.Setze16(p.Value, o + 0x76, u);
                        if (Bin.U32(p.Value, o + 0x20) == t)
                            Bin.Setze32(p.Value, o + 0x20, (uint)u);
                    }
                }
            }
            foreach (var o in a.Objekte.Values)
                if (Bin.U32(o, 4) == t)
                    Bin.Setze32(o, 4, (uint)u);
            string alt1 = t.ToString(),
                neu1 = u.ToString();
            Func<string, string> f = x =>
                x == alt1 ? neu1
                : x == "res:" + alt1 ? "res:" + neu1
                : x;
            Umbenennen(
                f,
                (b, x, i, n) =>
                {
                    if (x.Wert != t)
                        return null;
                    if (x.Marke == 0x02 || x.Marke == 0x1D)
                        return u;
                    if (x.Marke == 0x0B && b.Op != 17 && b.Op != 18 && b.Op != 23)
                        unklar++;
                    return null;
                },
                new Dictionary<uint, uint> { { Bin.Textschluessel(alt1), Bin.Textschluessel(neu1) } }
            );
            foreach (var x in eigeneTexte.Where(x => x == "res:" + alt1).ToList())
            {
                eigeneTexte.Remove(x);
                eigeneTexte.Add("res:" + neu1);
            }
            a.Melde(Stufe.Gut, "Gegenstand " + t + " hat jetzt die Nummer " + u + ".", "Item " + t + " now has the number " + u + ".");
            if (unklar > 0)
                a.Melde(
                    Stufe.Warnung,
                    unklar + "-mal steht die Zahl " + t + " in Befehlen, die ich nicht zuordnen kann. Dort blieb sie stehen.",
                    "The number " + t + " appears " + unklar + " times in commands I cannot place. It was left alone there."
                );
        }

        void Freitexte()
        {
            var neu = new HashSet<uint>(a.Texte.Values.SelectMany(t => t.Keys).Where(k => !s.Texte.Values.Any(v => v.ContainsKey(k))));
            if (neu.Count == 0)
                return;
            var items = new HashSet<uint>(a.Waffen.Keys.Select(k => Bin.Textschluessel(k.ToString())));
            var um = new Dictionary<int, int>();
            foreach (var t in eigeneTexte.Where(t => Regex.IsMatch(t, @"^res:\d{4,6}$")).Select(t => int.Parse(t.Substring(4))).Distinct())
            {
                var k = Bin.Textschluessel(t.ToString());
                if (!neu.Contains(k) || items.Contains(k))
                    continue;
                var wer = Nummernregister.Wer(register, "text", t, kennung);
                var mod = andere.FirstOrDefault(m => m.Value.Texte.Values.Any(v => v.ContainsKey(k)));
                if (wer == null && mod.Key == null && !alt.Text.ContainsKey(t))
                    continue;
                int l = t.ToString().Length,
                    basis = (int)Math.Pow(10, l - 1),
                    ziel = alt.Text.TryGetValue(t, out var z) ? z : 0;
                for (int i = 0; ziel == 0 && i < 9 * basis; i++)
                {
                    int n = basis + (int)((Streu(kennung) + (uint)i) % (uint)(9 * basis));
                    var x = Bin.Textschluessel(n.ToString());
                    if (
                        !neu.Contains(x)
                        && !um.ContainsValue(n)
                        && !s.Texte.Values.Any(v => v.ContainsKey(x))
                        && !s.Waffen.ContainsKey((uint)n)
                        && !andere.Any(m => m.Value.Texte.Values.Any(v => v.ContainsKey(x)))
                        && Nummernregister.Wer(register, "text", n, kennung) == null
                    )
                        ziel = n;
                }
                if (ziel == 0)
                    continue;
                um[t] = ziel;
                Neu.Text[t] = ziel;
                string p = "res:" + t,
                    q = "res:" + ziel;
                Umbenennen(x => x == p ? q : x, null, new Dictionary<uint, uint> { { k, Bin.Textschluessel(ziel.ToString()) } });
                a.Melde(
                    Stufe.Gut,
                    "Text " + t + " hat jetzt die Nummer " + ziel + ", denn " + t + " benutzt schon " + (wer?.mod ?? mod.Key) + ".",
                    "Text " + t + " now has the number " + ziel + " because " + (wer?.mod ?? mod.Key) + " already uses " + t + "."
                );
            }
            foreach (var m in andere)
            {
                int n = a.Texte.Sum(t =>
                    m.Value.Texte.TryGetValue(t.Key, out var v)
                        ? t.Value.Count(x =>
                            !s.Texte.Values.Any(y => y.ContainsKey(x.Key))
                            && v.TryGetValue(x.Key, out var w)
                            && !Texttabelle.Gleich(x.Value, w)
                        )
                        : 0
                );
                if (n > 0)
                    a.Melde(
                        Stufe.Warnung,
                        n + " neue Texte benutzen denselben Schlüssel wie der Mod " + m.Key + ". Umziehen geht hier nicht sicher.",
                        n + " new texts use the same key as the mod " + m.Key + ". They cannot be moved safely."
                    );
            }
        }

        void Paknummern(bool nurNeues = false)
        {
            foreach (var p in a.Zusatzpaks.Keys.Where(x => !nurNeues || Vergleich.IstNeuesPak(x)).ToList())
            {
                var m = Vergleich.Zusatzpak.Match(p);
                var art = m.Groups[1].Value.ToUpperInvariant();
                int nr = int.Parse(m.Groups[2].Value);
                Func<int, string> name = n => "PAK\\" + art + n.ToString("00") + ".PAK";
                var fremd = andere.FirstOrDefault(x => x.Value.Zusatzpaks.ContainsKey(p));
                var wer = Nummernregister.Wer(register, "pak", nr, kennung);
                Func<int, bool> frei = n =>
                    n <= 15
                    && !s.Original.Hat(name(n))
                    && !andere.Any(x => x.Value.Zusatzpaks.ContainsKey(name(n)))
                    && Nummernregister.Wer(register, "pak", n, kennung) == null
                    && (n == nr || !a.Zusatzpaks.ContainsKey(name(n)));
                int ziel = -1;
                if (
                    alt.Pak.TryGetValue(p, out var az)
                    && Vergleich.Zusatzpak.IsMatch(az)
                    && frei(int.Parse(Vergleich.Zusatzpak.Match(az).Groups[2].Value))
                )
                    ziel = int.Parse(Vergleich.Zusatzpak.Match(az).Groups[2].Value);
                else if (nr <= 15 && frei(nr))
                    continue;
                for (int i = 0; ziel < 0 && i < 16; i++)
                {
                    int n = (int)((Streu(kennung) + i) % 16);
                    if (frei(n))
                        ziel = n;
                }
                if (ziel < 0)
                {
                    a.Melde(
                        Stufe.Fehler,
                        "Für " + p.Substring(4) + " ist keine der 16 Pak-Nummern mehr frei.",
                        "None of the 16 pak numbers is free for " + p.Substring(4) + "."
                    );
                    continue;
                }
                var d = a.Zusatzpaks[p];
                a.Zusatzpaks.Remove(p);
                a.Zusatzpaks[name(ziel)] = d;
                Neu.Pak[p] = name(ziel);
                a.Melde(
                    Stufe.Gut,
                    (nr == 99 ? T.X("Das Zusatz-Pak", "The add-on pak") : p.Substring(4))
                        + " heißt im Mod "
                        + name(ziel).Substring(4)
                        + ".",
                    (nr == 99 ? "The add-on pak" : p.Substring(4)) + " is called " + name(ziel).Substring(4) + " in the mod."
                );
            }
        }

        void Weltnummern()
        {
            foreach (var m in andere)
            {
                int o = a.Objekte.Keys.Count(k => m.Value.Objekte.ContainsKey(k)),
                    f = a.Sektoren.Keys.Count(k => m.Value.Sektoren.ContainsKey(k));
                if (o + f > 0)
                    a.Melde(
                        Stufe.Warnung,
                        "Der Mod "
                            + m.Key
                            + " ändert auch die Karte: "
                            + o
                            + " gleiche Objektnummern, "
                            + f
                            + " gleiche Kartenfelder. Zusammen passen die beiden Karten nicht.",
                        "The mod "
                            + m.Key
                            + " changes the map too: "
                            + o
                            + " equal object numbers, "
                            + f
                            + " equal map sectors. The two maps do not fit together."
                    );
            }
        }
    }
}
