using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Uebersetzen
{
    public sealed class Paar
    {
        public string Wo,
            Deutsch,
            Englisch;
    }

    public sealed class Ergebnis
    {
        public string Inhalt;
        public string Fehler;
        public List<Paar> Paare = new List<Paar>();
        public List<CodeStelle> Code = new List<CodeStelle>();
        public List<Paar> Wahl = new List<Paar>();
        public List<string> Fehlt = new List<string>();
        public List<string> Offen = new List<string>();
        public int Anzahl => Paare.Count + Wahl.Count + Code.Count;
    }

    public static class Uebersetzer
    {
        static readonly Regex Sichtbar = new Regex(
            @"^(label|tooltip|section|note|name|description|title)=(\.\.)*$|^rml:[a-z0-9]+(@(title|data-title|placeholder))?$",
            RegexOptions.Compiled
        );

        public static Ergebnis Uebersetze(string datei, string inhalt, Tabelle t, Dateitabelle d, bool genau)
        {
            var r = new Ergebnis();
            var s = inhalt;
            foreach (var c in d?.Code ?? new List<CodeStelle>())
            {
                if (Anzahl(s, c.Suche) == 1)
                {
                    s = Tausche(s, c.Suche, c.Ersetze);
                    r.Code.Add(c);
                }
                else
                    r.Fehlt.Add(Kuerze(c.Suche));
            }
            var benutzt = new HashSet<Eintrag>();
            var stellen = Zerleger.Finde(datei, s);
            var soll = new List<string>();
            var b = new StringBuilder();
            int p = 0;
            foreach (var x in stellen)
            {
                if (x.Start < p)
                {
                    soll.Add(null);
                    continue;
                }
                var e = Suche(x, t, d, genau);
                if (e != null)
                    benutzt.Add(e);
                if (e == null || e.Wahl)
                {
                    soll.Add(x.Text);
                    if (
                        e == null
                        && Sichtbar.IsMatch(x.Wo)
                        && Englisch(x.Text)
                        && !t.Gleich.Contains(Tabelle.Kurz(x.Text))
                        && !r.Code.Any(c => c.Ersetze.Contains(x.Text))
                    )
                        r.Offen.Add(Kuerze(x.Text));
                    continue;
                }
                b.Append(s, p, x.Start - p).Append(Zerleger.Verpacken(e.Deutsch, x.Huelle));
                p = x.Start + x.Laenge;
                soll.Add(x.Huelle == '<' ? Zerleger.Glatt(e.Deutsch) : e.Deutsch);
                r.Paare.Add(
                    new Paar
                    {
                        Wo = x.Wo,
                        Deutsch = e.Deutsch,
                        Englisch = x.Text,
                    }
                );
            }
            var neu = b.Append(s, p, s.Length - p).ToString();

            var ist = Zerleger.Finde(datei, neu);
            if (ist.Count != stellen.Count || Zerleger.Geruest(datei, neu) != Zerleger.Geruest(datei, s))
            {
                r.Fehler = T.X("Der Austausch würde den Code verändern.", "The replacement would change the code.");
                return r;
            }
            for (int i = 0; i < ist.Count; i++)
                if (soll[i] != null && ist[i].Text != soll[i])
                {
                    r.Fehler =
                        T.X("Der Austausch ergab einen anderen Text: ", "The replacement gave a different text: ") + Kuerze(ist[i].Text);
                    return r;
                }

            foreach (var x in Enumerable.Reverse(Zerleger.Finde(datei, neu)))
            {
                var e = Suche(x, t, d, genau);
                if (e == null || !e.Wahl || x.Huelle == '<')
                    continue;
                var alt = neu.Substring(x.GanzStart, x.GanzLaenge);
                var ers = "{value = " + alt + ", label = '" + Zerleger.Verpacken(e.Deutsch, '\'') + "'}";
                neu = neu.Substring(0, x.GanzStart) + ers + neu.Substring(x.GanzStart + x.GanzLaenge);
                r.Wahl.Add(
                    new Paar
                    {
                        Wo = x.Wo,
                        Deutsch = ers,
                        Englisch = alt,
                    }
                );
            }
            if (d != null)
                foreach (var e in d.Texte)
                    if (!e.Alt && !benutzt.Contains(e))
                        r.Fehlt.Add(Kuerze(e.Anfang));
            r.Inhalt = neu;
            return r;
        }

        public static string Zurueck(string datei, string inhalt, List<Paar> paare, List<Paar> wahl, List<CodeStelle> code, out int anzahl)
        {
            anzahl = 0;
            var s = inhalt;
            foreach (var c in code)
                if (Anzahl(s, c.Ersetze) == 1)
                {
                    s = Tausche(s, c.Ersetze, c.Suche);
                    anzahl++;
                }
            foreach (var w in wahl)
                if (Anzahl(s, w.Deutsch) >= 1)
                {
                    s = Tausche(s, w.Deutsch, w.Englisch);
                    anzahl++;
                }
            var b = new StringBuilder();
            int p = 0,
                zeiger = 0;
            foreach (var x in Zerleger.Finde(datei, s))
            {
                if (x.Start < p)
                    continue;
                bool Gleich(Paar q) => q.Wo == x.Wo && (x.Huelle == '<' ? Zerleger.Glatt(q.Deutsch) : q.Deutsch) == x.Text;
                int k = paare.FindIndex(zeiger, Gleich);
                if (k < 0)
                    k = paare.FindIndex(Gleich);
                if (k < 0)
                    continue;
                zeiger = k + 1;
                b.Append(s, p, x.Start - p).Append(Zerleger.Verpacken(paare[k].Englisch, x.Huelle));
                p = x.Start + x.Laenge;
                anzahl++;
            }
            return b.Append(s, p, s.Length - p).ToString();
        }

        static Eintrag Suche(Stelle x, Tabelle t, Dateitabelle d, bool genau)
        {
            var k = Tabelle.Kurz(x.Text);
            if (d != null)
            {
                var e = Waehle(d.NachSchluessel[k], x, genau);
                if (e != null)
                    return e;
            }
            return genau ? null : Waehle(t.Alle[k], x, false);
        }

        static Eintrag Waehle(IEnumerable<Eintrag> l, Stelle x, bool genau)
        {
            Eintrag satz = null;
            foreach (var e in l)
            {
                if (Array.IndexOf(e.Wo, x.Wo) >= 0)
                    return e;
                if (!genau && !e.Nur && !e.Wahl && satz == null && Satz(x))
                    satz = e;
            }
            return satz;
        }

        static bool Satz(Stelle x) =>
            !x.Wo.EndsWith("==", StringComparison.Ordinal)
            && !x.Wo.EndsWith("~=", StringComparison.Ordinal)
            && (x.Huelle == '<' || Sichtbar.IsMatch(x.Wo) || (x.Text.Trim().IndexOf(' ') > 0 && x.Text.Length >= 8));

        static bool Englisch(string t)
        {
            int b = 0;
            foreach (var c in t)
                if (char.IsLetter(c))
                    b++;
            return b >= 3 && !(t.StartsWith("{{") && t.EndsWith("}}") && t.IndexOf("}}", StringComparison.Ordinal) == t.Length - 2);
        }

        public static int Anzahl(string s, string was)
        {
            int n = 0,
                i = 0;
            while (was.Length > 0 && (i = s.IndexOf(was, i, StringComparison.Ordinal)) >= 0)
            {
                n++;
                i += was.Length;
            }
            return n;
        }

        static string Tausche(string s, string was, string durch)
        {
            int i = s.IndexOf(was, StringComparison.Ordinal);
            return s.Substring(0, i) + durch + s.Substring(i + was.Length);
        }

        static string Kuerze(string t)
        {
            t = Zerleger.Glatt(t);
            return t.Length <= 60 ? t : t.Substring(0, 57) + "...";
        }
    }
}
