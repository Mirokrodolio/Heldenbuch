using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Spielstand
{
    public sealed class Setstand
    {
        public SetInfo Set;
        public readonly List<KeyValuePair<Art, List<Fund>>> Teile = new List<KeyValuePair<Art, List<Fund>>>();
        public int Vorhanden => Teile.Count(t => t.Value.Count > 0);
        public int Alle => Teile.Count;
        public bool Vollstaendig => Vorhanden == Alle;

        public string Klassen
        {
            get
            {
                int b = Teile.Aggregate(0xFF, (n, t) => n & Gegenstaende.Klassenbits(t.Key.Klassen, t.Key.Merkmale));
                return b == 0 ? T.X("verschiedene Klassen", "different classes") : Gegenstaende.Klassentext(b);
            }
        }
    }

    public sealed class Schatzkammer
    {
        public readonly List<Fund> Funde = new List<Fund>();
        public readonly List<Stand> Staende = new List<Stand>();
        public readonly List<string> Fehler = new List<string>();
        public Gegenstaende Db;

        public readonly HashSet<Stand> Neueste = new HashSet<Stand>();
        public int StashZahl;

        public static Schatzkammer Lesen(string spielordner, bool boden = false, Action<string> fortschritt = null)
        {
            var s = new Schatzkammer { Db = new Gegenstaende(spielordner, new Spieltexte(spielordner)) };
            foreach (var st in Stand.Alle(spielordner))
            {
                if (st.Fehler != null)
                {
                    s.Fehler.Add(st.Datei + ": " + st.Fehler);
                    continue;
                }
                fortschritt?.Invoke(st.Datei);
                try
                {
                    s.Funde.AddRange(st.GegenstaendeLesen(s.Db, boden));
                    s.Staende.Add(st);
                    if (st.Warnung != null)
                        s.Fehler.Add(st.Datei + ": " + st.Warnung);
                }
                catch (LeseFehler e)
                {
                    s.Fehler.Add(st.Datei + ": " + e.Message);
                }
                catch (Exception)
                {
                    s.Fehler.Add(st.Datei + ": " + SacredDatei.Kaputt().Message);
                }
            }
            foreach (var g in s.Staende.GroupBy(x => x.NameUndKlasse))
                Helden(g.OrderByDescending(x => x.Zeit), s.Neueste);
            s.StashLesen(spielordner);
            return s;
        }

        static void Helden(IEnumerable<Stand> neuesteZuerst, HashSet<Stand> neueste)
        {
            var koepfe = new List<Stand>();
            foreach (var x in neuesteZuerst)
            {
                int i = koepfe.FindIndex(k => x.Held.Stufe <= k.Held.Stufe + 2);
                if (i < 0)
                {
                    i = koepfe.Count;
                    koepfe.Add(x);
                    neueste.Add(x);
                }
                x.HeldNr = i;
            }
        }

        public bool Aktuell(Fund f) => f.Stand == null || Neueste.Contains(f.Stand);

        void StashLesen(string spielordner)
        {
            var p = Path.Combine(spielordner, "mods", "shared-stash", "stash.json");
            if (!File.Exists(p))
                return;
            try
            {
                var d =
                    new JavaScriptSerializer { MaxJsonLength = 16 << 20 }.DeserializeObject(
                        Encoding.UTF8.GetString(SacredDatei.Roh(p)).TrimStart('\uFEFF')
                    ) as Dictionary<string, object>;
                if (d == null || !d.TryGetValue("version", out var v) || Convert.ToInt32(v) != 1)
                    throw new LeseFehler(
                        T.X("Diese Fassung der gemeinsamen Truhe kenne ich nicht.", "This version of the shared stash is not known.")
                    );
                if (!d.TryGetValue("items", out var l) || !(l is IEnumerable alle) || l is Dictionary<string, object>)
                    return;
                foreach (var e in alle.Cast<object>().OfType<Dictionary<string, object>>())
                {
                    var b = Hex(e.TryGetValue("data", out var h) ? h as string : null);
                    if (b == null || b.Length < 6 + Gegenstaende.Satz)
                    {
                        Fehler.Add(T.X("stash.json: ein Eintrag ist beschädigt.", "stash.json: one entry is damaged."));
                        continue;
                    }
                    int typ = Lies.I32(b, 0),
                        n = Lies.U16(b, 4),
                        satz = 6 + Gegenstaende.Satz * n,
                        rest = b.Length - satz - Gegenstaende.Satz;
                    if (rest < 0)
                    {
                        Fehler.Add(T.X("stash.json: ein Eintrag ist beschädigt.", "stash.json: one entry is damaged."));
                        continue;
                    }
                    uint name = rest == 4 || rest == 20 ? Lies.U32(b, b.Length - 4) : 0;
                    var g = Db.Bauen(b, satz, typ, name, n);
                    Funde.Add(
                        new Fund
                        {
                            G = g,
                            Ort = Ort.GemeinsameTruhe,
                            Von = "",
                        }
                    );
                    StashZahl++;
                }
            }
            catch (Exception e)
                when (e is LeseFehler
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is FormatException
                    || e is InvalidCastException
                )
            {
                Fehler.Add("stash.json: " + (e is LeseFehler ? e.Message : T.X("Die Datei ist beschädigt.", "The file is damaged.")));
            }
        }

        static byte[] Hex(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length % 2 != 0)
                return null;
            var b = new byte[s.Length / 2];
            for (int i = 0; i < b.Length; i++)
            {
                int H(char c) =>
                    c >= '0' && c <= '9' ? c - '0'
                    : c >= 'a' && c <= 'f' ? c - 87
                    : c >= 'A' && c <= 'F' ? c - 55
                    : -1;
                int x = H(s[2 * i]),
                    y = H(s[2 * i + 1]);
                if (x < 0 || y < 0)
                    return null;
                b[i] = (byte)(x << 4 | y);
            }
            return b;
        }

        public static bool Passt(Fund f, string suche)
        {
            if (string.IsNullOrWhiteSpace(suche))
                return true;
            var t = string.Join("\n", f.G.Name, f.G.Setname, f.G.ArtText, f.G.Klassentext, f.G.Gueteltext, f.Held, f.Quelle);

            var orte = f.Ortstext.Split(' ');
            return Worte(suche)
                .All(w =>
                    t.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || orte.Any(o => o.StartsWith(w, StringComparison.CurrentCultureIgnoreCase))
                );
        }

        static string[] Worte(string s) => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        public static bool Passt(Setstand e, string suche)
        {
            var t = e.Set.Name + "\n" + e.Klassen + "\n" + string.Join("\n", e.Teile.Select(x => x.Key.Name));
            return Worte(suche ?? "").All(w => t.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0);
        }

        public static List<List<Fund>> Doppelte(IEnumerable<Fund> funde) =>
            funde
                .Where(f => f.G.Guete >= Guete.Einzelstueck)
                .GroupBy(f => f.G.Typ + "|" + f.G.Name)
                .Where(g => g.Count() > 1)
                .Select(g => g.ToList())
                .OrderBy(g => g[0].G.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        public List<Setstand> Setliste(IEnumerable<Fund> funde, bool alle = false)
        {
            var nach = funde.Where(f => f.G.Set > 0).GroupBy(f => f.G.Typ).ToDictionary(g => g.Key, g => g.ToList());
            var l = new List<Setstand>();
            foreach (var s in Db.Sets.Values)
            {
                var e = new Setstand { Set = s };
                foreach (var t in s.Teile)
                    e.Teile.Add(new KeyValuePair<Art, List<Fund>>(Db.Arten[t], nach.TryGetValue(t, out var f) ? f : new List<Fund>()));
                if (alle || e.Vorhanden > 0)
                    l.Add(e);
            }
            return l.OrderBy(e => e.Vorhanden == 0)
                .ThenBy(e => e.Alle - e.Vorhanden)
                .ThenBy(e => e.Set.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
    }
}
