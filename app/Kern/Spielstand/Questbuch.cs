using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Spielstand
{
    public enum Lage
    {
        Laeuft,
        Gescheitert,
        Erledigt,
        Wartet,
        Fern,
        Zufall,
    }

    public sealed class Quest
    {
        public int Nummer;
        public uint Bits;
        public string Titel = "",
            Ziel = "",
            InternerName = "";
        public Lage Lage;
        public bool Haupt,
            ImBuch,
            Verfolgt;
        public int KarteX,
            KarteY;

        public List<string> Buch = new List<string>();

        public List<string> Weitere = new List<string>();

        public int Textzahl;
        public bool BuchVoll,
            FremderTitel;
        public Problem Problem;

        public string Befund;
        public bool Ernst;

        public string Rat
        {
            get => rat ?? Problem?.Rat;
            set => rat = value;
        }
        string rat;
        public string Lagetext => Text(Lage);

        public static string Text(Lage l) =>
            l == Lage.Laeuft ? T.X("läuft", "in progress")
            : l == Lage.Erledigt ? T.X("erledigt", "done")
            : l == Lage.Gescheitert ? T.X("gescheitert", "failed")
            : l == Lage.Wartet ? T.X("wartet auf dich", "waiting for you")
            : l == Lage.Fern ? T.X("kommt später", "comes later")
            : T.X("Zufallsauftrag", "random task");
    }

    public sealed class Questbuch
    {
        const uint Marke = 0x12341234;
        static readonly byte[] MarkeB = { 0x34, 0x12, 0x34, 0x12 };
        const int FunktionGr = 84,
            QuestGr = 0x124,
            EintragGr = 0x170,
            Buchzeilen = 10;
        readonly byte[] a;
        readonly Spieltexte t;
        readonly int tafel,
            buch;
        public readonly List<Quest> Quests = new List<Quest>();
        public bool HatSkript { get; }

        public Quest Nr(int n) => Quests.FirstOrDefault(q => q.Nummer == n);

        public Questbuch(byte[] abschnitt, Spieltexte texte, int klasse)
        {
            a = abschnitt;
            t = texte;
            Orte(a, out int fn, out tafel, out int zahl, out buch);
            VariablenLesen(tafel + 8 + zahl * QuestGr, buch);
            var skript = Skriptkopie(fn, out var texteJeQuest);
            HatSkript = skript;
            var nachNummer = new Dictionary<int, Quest>();
            for (int i = 0; i < zahl; i++)
            {
                int r = tafel + 8 + i * QuestGr,
                    nr = Lies.I32(a, r);
                if (nr == 0 || nachNummer.ContainsKey(nr))
                    continue;
                var q = new Quest
                {
                    Nummer = nr,
                    Bits = Lies.U32(a, r + 0x120),
                    InternerName = Lies.Text(a, r + 4, 64).Trim(' ', '"', '\t'),
                    Haupt = nr < 100,
                };
                Quests.Add(q);
                nachNummer[nr] = q;
            }
            int eintraege = Lies.I32(a, buch + 0x88),
                haupt = Lies.I32(a, buch + 4),
                neben = Lies.I32(a, buch + 8);
            var titelJe = new Dictionary<int, uint>();
            var zeilenJe = new Dictionary<int, HashSet<string>>();
            for (int i = 0; i < eintraege; i++)
            {
                int e = buch + 0x8C + i * EintragGr,
                    nr = Lies.I32(a, e + 8),
                    stand = Lies.I32(a, e + 4);
                if (!nachNummer.TryGetValue(nr, out var q))
                {
                    q = new Quest { Nummer = nr, Bits = stand >= 100 ? 3u : 5u };
                    Quests.Add(q);
                    nachNummer[nr] = q;
                }
                q.ImBuch = true;
                q.Haupt = Lies.I32(a, e) == 3;
                q.KarteX = Lies.I32(a, e + 0x14);
                q.KarteY = Lies.I32(a, e + 0x18);
                q.Lage =
                    stand == 100 ? Lage.Erledigt
                    : stand == 101 ? Lage.Gescheitert
                    : Lage.Laeuft;
                q.Verfolgt = q.Lage == Lage.Laeuft && (i == haupt || i == neben);
                uint titel = Lies.U32(a, e + 0x20);
                titelJe[nr] = titel;
                q.Titel = titel == 0 ? "" : t.Text(titel) ?? "";
                var z = zeilenJe[nr] = new HashSet<string>();
                int voll = 0;
                for (int k = 0; k < Buchzeilen; k++)
                {
                    uint s = Lies.U32(a, e + 0x24 + 4 * k);
                    if (s == 0)
                        continue;
                    voll++;
                    var tx = t.Text(s);
                    if (string.IsNullOrEmpty(tx))
                        continue;
                    z.Add(tx);
                    if (k == 0)
                        q.Ziel = tx;
                    else
                        q.Buch.Add(tx);
                }
                q.BuchVoll = voll >= Buchzeilen;
            }
            foreach (var q in Quests)
            {
                if (!q.ImBuch)
                    q.Lage =
                        (q.Bits & 2) != 0 ? Lage.Erledigt
                        : (q.Bits & 4) != 0 ? Lage.Laeuft
                        : (q.Bits & 1) != 0 ? Lage.Wartet
                        : q.Nummer >= 2600 && q.Nummer < 3600 ? Lage.Zufall
                        : Lage.Fern;
                if (texteJeQuest.TryGetValue(q.Nummer, out var l))
                {
                    var ziele = new List<string>();
                    var rest = new List<string>();
                    string titel = null;
                    bool titelPasst = false,
                        titelBekannt = false;
                    foreach (var x in l)
                    {
                        var name = Aufloesen(x.Value);
                        var tx = name == null ? null : t.Name(name);
                        if (x.Key == 0)
                        {
                            if (name != null)
                            {
                                titelBekannt = true;
                                if (titelJe.TryGetValue(q.Nummer, out var h) && (h & 0x7FFFFFFF) == Spieltexte.Schluessel(name))
                                    titelPasst = true;
                            }
                            if (titel == null && !string.IsNullOrEmpty(tx))
                                titel = tx;
                        }
                        else if (!string.IsNullOrEmpty(tx))
                        {
                            if (name.IndexOf("HEADER", StringComparison.OrdinalIgnoreCase) >= 0)
                                ziele.Add(tx);
                            else if (!rest.Contains(tx))
                                rest.Add(tx);
                        }
                    }
                    q.Textzahl = l.Where(x => x.Key != 0).Select(x => x.Value.ToUpperInvariant()).Distinct().Count();
                    if (q.Titel.Length == 0 && titel != null)
                        q.Titel = titel;
                    if (q.Ziel.Length == 0 && ziele.Count > 0 && !q.ImBuch)
                        q.Ziel = ziele[0];
                    zeilenJe.TryGetValue(q.Nummer, out var da);
                    q.Weitere = rest.Where(x => da == null || !da.Contains(x)).ToList();

                    q.FremderTitel =
                        q.ImBuch
                        && titelBekannt
                        && !titelPasst
                        && l.Where(x => x.Key == 0).All(x => x.Value.IndexOf("VAR(", StringComparison.OrdinalIgnoreCase) < 0);
                }
                if (q.Titel.Length == 0)
                    q.Titel = q.InternerName.Length > 0 ? q.InternerName : T.X("Quest Nr. ", "Quest no. ") + q.Nummer;
            }
            Quests = Quests
                .OrderBy(q => q.Lage)
                .ThenByDescending(q => q.Verfolgt)
                .ThenByDescending(q => q.Haupt)
                .ThenBy(q => q.Titel, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            Problem.Zuordnen(this);
        }

        internal const int QuestLaenge = QuestGr,
            EintragLaenge = EintragGr;

        internal static void Orte(byte[] a, out int fn, out int tafel, out int zahl, out int buch)
        {
            fn = tafel = buch = 0;
            for (int p = Lies.Suche(a, MarkeB, 0); p >= 0; p = Lies.Suche(a, MarkeB, p + 4))
            {
                long n = p + 8 <= a.Length ? Lies.U32(a, p + 4) : 0,
                    w = p + 8 + n * FunktionGr;
                if (n > 0 && n < 400000 && w + 8 <= a.Length && Lies.U32(a, (int)w) == Marke)
                {
                    fn = p;
                    tafel = (int)w;
                    break;
                }
            }
            if (tafel == 0)
                throw SacredDatei.Kaputt();
            zahl = Lies.I32(a, tafel + 4);
            if (zahl < 0 || zahl > 100000 || tafel + 8 + (long)zahl * QuestGr > a.Length)
                throw SacredDatei.Kaputt();
            for (int p = Lies.Suche(a, MarkeB, tafel + 8 + zahl * QuestGr); p >= 0; p = Lies.Suche(a, MarkeB, p + 4))
                if (IstBuch(a, p))
                {
                    buch = p;
                    break;
                }
            if (buch == 0)
                throw SacredDatei.Kaputt();
        }

        static bool IstBuch(byte[] a, int p)
        {
            if (p + 0x8C > a.Length)
                return false;
            int leer = 0;
            for (int i = 0; i < 32; i++)
                if (Lies.U32(a, p + 4 + 4 * i) == 0xFFFFFFFF)
                    leer++;
            int n = Lies.I32(a, p + 0x88);
            if (leer < 24 || n < 0 || n > 5000 || p + 0x8C + (long)n * EintragGr > a.Length)
                return false;
            for (int i = 0; i < n; i++)
            {
                int nr = Lies.I32(a, p + 0x8C + i * EintragGr + 8);
                if (nr < 0 || nr > 1000000)
                    return false;
            }
            return true;
        }

        bool Skriptkopie(int fn, out Dictionary<int, List<KeyValuePair<int, string>>> aus)
        {
            aus = new Dictionary<int, List<KeyValuePair<int, string>>>();
            int n = Lies.I32(a, fn + 4);
            long laenge = 0;
            for (int i = 0; i < n; i++)
            {
                int r = fn + 8 + i * FunktionGr;
                laenge = Math.Max(laenge, (long)Lies.U32(a, r + 64) + Lies.U32(a, r + 68));
            }
            if (laenge < 8 || laenge > a.Length)
                return false;
            var such = BitConverter.GetBytes((uint)laenge);
            for (int p = Lies.Suche(a, such, buch); p >= 0; p = Lies.Suche(a, such, p + 1))
            {
                int s = p + 4,
                    ende = (int)(s + laenge);
                if (ende > a.Length || ende < s)
                    return false;
                if (!Kette(s, ende, null))
                    continue;
                Kette(s, ende, aus);
                return true;
            }
            return false;
        }

        bool Kette(int p, int ende, Dictionary<int, List<KeyValuePair<int, string>>> aus)
        {
            int zahl = 0;
            while (p + 4 <= ende)
            {
                int op = a[p] | a[p + 1] << 8,
                    l = a[p + 2] | a[p + 3] << 8;
                if (l < 4 || p + l > ende)
                    return false;
                if (aus == null && ++zahl > 500)
                    return true;
                if (aus != null && op == 53 && l >= 18 && a[p + 4] == 0x0B && a[p + 9] == 0x0B && a[p + 14] == 1)
                {
                    int nr = Lies.I32(a, p + 5),
                        platz = Lies.I32(a, p + 10);
                    var s = Lies.Text(a, p + 15, l - 15);
                    if (s.StartsWith("res:", StringComparison.OrdinalIgnoreCase))
                        s = s.Substring(4);
                    if (!aus.TryGetValue(nr, out var liste))
                        aus[nr] = liste = new List<KeyValuePair<int, string>>();
                    liste.Add(new KeyValuePair<int, string>(platz, s));
                }
                p += l;
            }
            return p == ende;
        }

        void VariablenLesen(int ab, int bis)
        {
            bool Name(int o)
            {
                if (a[o] <= 0x20)
                    return false;
                for (int k = 1; k < 32; k++)
                {
                    if (a[o + k] == 0)
                        return true;
                    if (a[o + k] < 0x20)
                        return false;
                }
                return false;
            }
            for (int p = ab; p + 40 <= bis; p++)
            {
                if (a[p + 3] != 0 || a[p + 2] != 0)
                    continue;
                int n = a[p] | a[p + 1] << 8;
                if (n < 8 || p + 4 + (long)n * 36 > bis || !Name(p + 4))
                    continue;
                bool gut = true;
                for (int i = 1; i < n && gut; i++)
                    gut = Name(p + 4 + 36 * i);
                if (!gut)
                    continue;
                for (int i = 0; i < n; i++)
                    variablen[Lies.Text(a, p + 4 + 36 * i, 32)] = Lies.I32(a, p + 36 + 36 * i);
                return;
            }
        }

        readonly Dictionary<string, int> variablen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public int Variablenzahl => variablen.Count;

        public int? Variable(string name) => variablen.TryGetValue(name, out var w) ? w : (int?)null;

        string Aufloesen(string name)
        {
            if (name.IndexOf('+') < 0)
                return name;
            bool gut = true;
            var s = Regex.Replace(
                name,
                @"\+?VAR\(([^)]+)\)\+?",
                m =>
                {
                    var w = Variable(m.Groups[1].Value);
                    if (w == null)
                        gut = false;
                    return w.ToString();
                },
                RegexOptions.IgnoreCase
            );
            return gut ? s : null;
        }
    }
}
