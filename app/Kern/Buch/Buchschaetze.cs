using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Held;
using Ancaria.Kern.Spielstand;
using Ancaria.Kern.Startzentrale;
using Fund = Ancaria.Kern.Spielstand.Fund;
using Kammer = Ancaria.Kern.Spielstand.Schatzkammer;
using Lage1 = Ancaria.Kern.Spielstand.Lage;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        Kammer kammer;
        string kammerort;
        List<object> schatzzeilen = new List<object>();
        List<Fund> schatzbasis = new List<Fund>();

        void Schatzwerkzeuge()
        {
            werkzeuge["questdoktor"] = d => Questdoktor(S(d, "datei"));
            werkzeuge["schatzlesen"] = d => Gang(T.X("Die Truhen werden geöffnet …", "Opening the chests …"), g =>
                {
                    var o = O;
                    kammer = Kammer.Lesen(o);
                    kammerort = o;
                    return Schatzkopf();
                });
            werkzeuge["schatz"] = d => Schatz(d);
            werkzeuge["schatzstueck"] = d =>
            {
                int i = Z(d, "nr", -1);
                if (i < 0 || i >= schatzzeilen.Count)
                    return null;
                return schatzzeilen[i] is Setstand e ? Setkarte(e) : Stueckkarte((List<Fund>)schatzzeilen[i]);
            };
        }

        object Questdoktor(string datei)
        {
            var s = Stand.Kurz(Heldenamt.Pfad(O, datei));
            if (s.Fehler != null)
                throw new LeseFehler(s.Fehler);
            if (texte == null || textordner != O)
            {
                texte = new Spieltexte(O);
                textordner = O;
            }
            s.RucksackLesen();
            var b = s.QuestsLesen(texte);
            var eng = s.RucksackEng ? Problem.Allgemein("rucksack") : null;
            return T1(
                "warnung",
                s.Warnung,
                "eng",
                eng == null ? null : T1("n", eng.Titel, "t", eng.Was + " " + eng.Rat),
                "quests",
                b.Quests.Where(q => q.Lage != Lage1.Zufall)
                    .Select(q =>
                    {
                        var p = q.Problem;
                        return T1(
                            "nr",
                            q.Nummer,
                            "lage",
                            q.Lage.ToString().ToLowerInvariant(),
                            "lt",
                            q.Lagetext,
                            "n",
                            q.Titel,
                            "z",
                            q.Ziel,
                            "haupt",
                            q.Haupt,
                            "folgt",
                            q.Verfolgt,
                            "imbuch",
                            q.ImBuch,
                            "ernst",
                            Problem.Wichtig(q),
                            "buch",
                            q.Buch,
                            "mehr",
                            q.Lage != Lage1.Fern ? q.Weitere : new List<string>(),
                            "befund",
                            q.Befund,
                            "p",
                            p == null
                                ? null
                                : T1(
                                    "n",
                                    p.Titel,
                                    "was",
                                    p.Was,
                                    "rat",
                                    q.Rat,
                                    "fix",
                                    p.Bugfixtext,
                                    "fixt",
                                    p.Fixtext,
                                    "tipp",
                                    q.Lage != Lage1.Erledigt && q.Lage != Lage1.Gescheitert ? p.Tipp : "",
                                    "woher",
                                    p.Sicherheit
                                )
                        );
                    })
                    .ToArray()
            );
        }

        object Schatzkopf()
        {
            var k = kammer;
            var h = k
                .Neueste.OrderByDescending(s => s.Zeit)
                .Select(s =>
                {
                    var n = s.Held.Name.Length > 0 ? s.Held.Name : s.Held.Klassenname;
                    return T1(
                        "k",
                        s.Heldenschluessel,
                        "n",
                        k.Neueste.Count(x => string.Equals(x.Held.Name, s.Held.Name, StringComparison.OrdinalIgnoreCase)) > 1
                            ? n + T.X(", Stufe ", ", level ") + s.Held.Stufe
                            : n
                    );
                })
                .ToList();
            if (k.StashZahl > 0)
                h.Add(T1("k", "#stash", "n", T.X("Gemeinsame Truhe", "Shared stash")));
            return T1("helden", h, "aeltere", k.Staende.Count != k.Neueste.Count, "fehler", k.Fehler, "leer", k.Funde.Count == 0);
        }

        static string Wo(Fund f) => f.Held.Length > 0 ? f.Held + ", " + f.Ortstext : f.Ortstext;

        object Schatz(Dictionary<string, object> d)
        {
            var k = kammer;
            if (k == null || kammerort != O)
                throw new HinweisFehler(T.X("Schlag die Schatzkammer noch einmal auf.", "Open the treasury again."));
            var held = S(d, "held");
            var such = (S(d, "such") ?? "").Trim();
            var ansicht = S(d, "ansicht");
            Gruppe? gruppe = Enum.TryParse(S(d, "gruppe"), true, out Gruppe g0) ? g0 : (Gruppe?)null;
            int bis = Z(d, "bis", 120);
            var l = B(d, "alt") ? k.Funde : k.Funde.Where(k.Aktuell);
            if (held == "#stash")
                l = l.Where(f => f.Stand == null);
            else if (!string.IsNullOrEmpty(held))
                l = l.Where(f => f.Stand != null && f.Stand.Heldenschluessel == held);
            var alles = schatzbasis = l.ToList();
            var treffer = alles.Where(f => gruppe == null || f.G.Gruppe == gruppe).Where(f => Kammer.Passt(f, such)).ToList();
            var doppelt = Kammer.Doppelte(treffer);
            var sets = k.Setliste(alles, B(d, "alle"));
            int voll = sets.Count(e => e.Vollstaendig);
            sets = sets.Where(e => Kammer.Passt(e, such)).ToList();
            string satz;

            if (ansicht == "sets")
            {
                schatzzeilen = sets.Cast<object>().ToList();
                satz = voll + T.X(" von ", " of ") + k.Db.Sets.Count + T.X(" Sets vollständig", " sets complete");
            }
            else if (ansicht == "doppelt")
            {
                schatzzeilen = doppelt.Cast<object>().ToList();
                satz = T.X("Set-Teile und Einzelstücke, die du mehrmals hast", "Set pieces and uniques you own more than once");
            }
            else
            {
                schatzzeilen = treffer
                    .GroupBy(f =>
                        f.G.Guete >= Guete.Magisch || f.G.Gruppe != Gruppe.Sonstiges
                            ? (object)f
                            : f.G.Name + "|" + f.Quelle + "|" + f.Held + "|" + f.Ort
                    )
                    .Select(x => x.ToList())
                    .OrderBy(x => x[0].G.Gruppe == Gruppe.Sonstiges)
                    .ThenByDescending(x => x[0].G.Guete)
                    .ThenBy(x => x[0].G.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(x => x[0].Held, StringComparer.CurrentCultureIgnoreCase)
                    .Cast<object>()
                    .ToList();
                int n = treffer.Count,
                    b = treffer.Select(f => f.Stand?.Heldenschluessel ?? "").Distinct().Count();
                satz =
                    n
                    + T.X(n == 1 ? " Gegenstand bei " : " Gegenstände bei ", n == 1 ? " item with " : " items with ")
                    + b
                    + T.X(b == 1 ? " Besitzer" : " Besitzern", b == 1 ? " owner" : " owners");
            }
            return T1(
                "satz",
                satz,
                "alles",
                treffer.Count,
                "doppelt",
                doppelt.Count,
                "sets",
                sets.Count,
                "zahl",
                schatzzeilen.Count,
                "zeilen",
                schatzzeilen
                    .Take(bis)
                    .Select(z =>
                        z is Setstand e
                            ? T1(
                                "n",
                                e.Set.Name,
                                "w",
                                e.Klassen,
                                "z",
                                e.Vollstaendig ? T.X("vollständig", "complete") : e.Vorhanden + T.X(" von ", " of ") + e.Alle,
                                "g",
                                e.Vorhanden == 0 ? "" : "Set",
                                "t",
                                e.Teile.OrderByDescending(x => x.Value.Count).Select(x => x.Key.Typ).FirstOrDefault()
                            )
                            : Zeile1((List<Fund>)z, ansicht == "doppelt")
                    )
                    .ToArray()
            );
        }

        static Dictionary<string, object> Zeile1(List<Fund> l, bool mehrere) =>
            T1(
                "n",
                l[0].G.Name,
                "w",
                mehrere ? string.Join(", ", l.Select(x => x.Held.Length > 0 ? x.Held : x.Ortstext).Distinct()) : Wo(l[0]),
                "z",
                l.Count > 1 ? l.Count + " ×" : "",
                "g",
                l[0].G.Guete.ToString(),
                "t",
                l[0].G.Typ
            );

        static object Teil(Art a, List<Fund> f) =>
            T1(
                "n",
                a.Name.Length > 0 ? a.Name : Gegenstaende.KategorieText(a.Kategorie),
                "da",
                f.Count > 0,
                "w",
                f.Count > 0
                    ? string.Join("; ", f.Select(Wo).Distinct())
                    : T.X("fehlt dir, ", "missing, ") + Gegenstaende.KategorieText(a.Kategorie),
                "t",
                a.Typ
            );

        object Setkarte(Setstand e) =>
            T1(
                "n",
                e.Set.Name,
                "g",
                "Set",
                "schild",
                (e.Vollstaendig ? T.X("vollständig", "complete") : e.Vorhanden + T.X(" von ", " of ") + e.Alle + T.X(" Teilen", " parts"))
                    + ", "
                    + e.Klassen,
                "teile",
                e.Teile.Select(t => Teil(t.Key, t.Value)).ToArray(),
                "t",
                e.Teile.OrderByDescending(x => x.Value.Count).Select(x => x.Key.Typ).FirstOrDefault()
            );

        object Stueckkarte(List<Fund> l)
        {
            var g = l[0].G;
            bool kram = g.Gruppe == Gruppe.Sonstiges;
            var a = new List<object>();
            void A(string was, string wert) => a.Add(new[] { was, wert });
            if (!kram)
            {
                A(
                    T.X("Tragbar ab", "Needs level"),
                    l.Select(x => x.G.Mindeststufe).Distinct().Count() == 1
                        ? T.X("Stufe ", "") + Math.Max(1, g.Mindeststufe)
                        : T.X("je nach Stück", "depends on the item")
                );
                A(T.X("Für", "For"), g.Klassentext);
                if (g.Fassungen > 0 && l.Count == 1)
                    A(
                        T.X("Fassungen", "Sockets"),
                        g.Gefuellt == 0
                            ? g.Fassungen + T.X(", alle leer", ", all empty")
                            : g.Fassungen + T.X(", davon ", ", ") + g.Gefuellt + T.X(" gefüllt", " filled")
                    );
            }
            else if (g.Rune)
                A(T.X("Für", "For"), g.Klassentext);
            var set = g.Set > 0 ? kammer.Setliste(schatzbasis).FirstOrDefault(x => x.Set.Nr == g.Set) : null;
            string Tag(DateTime t) =>
                t.ToString(T.X("d. MMMM yyyy", "d MMMM yyyy"), System.Globalization.CultureInfo.GetCultureInfo(T.X("de-DE", "en-GB")));
            return T1(
                "n",
                g.Name,
                "g",
                g.Guete.ToString(),
                "schild",
                string.Join(
                    ", ",
                    new[] { g.Guete == Guete.Normal ? null : g.Gueteltext, kram && !g.Rune ? null : g.ArtText }.Where(x => x != null)
                ),
                "angaben",
                a,
                "t",
                g.Typ,
                "wo",
                l.GroupBy(x => x.Quelle + "|" + x.Held + "|" + x.Ortstext + "|" + (kram ? 0 : x.G.Mindeststufe))
                    .Select(x =>
                    {
                        var f = x.First();
                        return T1(
                            "n",
                            Wo(f) + (x.Count() > 1 ? " (" + x.Count() + " ×)" : ""),
                            "t",
                            f.Stand == null
                                ? ""
                                : (f.Stand.IstHeld ? f.Stand.Titel : f.Stand.Titel + ", " + Tag(f.Stand.Zeit))
                                    + (l.Count > 1 && !kram ? T.X(", ab Stufe ", ", from level ") + Math.Max(1, f.G.Mindeststufe) : ""),
                            "stand",
                            f.Stand != null && !f.Stand.IstHeld ? f.Stand.Datei : null
                        );
                    })
                    .ToArray(),
                "set",
                set == null
                    ? null
                    : T1(
                        "n",
                        set.Set.Name,
                        "da",
                        set.Vorhanden,
                        "alle",
                        set.Alle,
                        "teile",
                        set.Teile.Select(t => Teil(t.Key, t.Value)).ToArray()
                    )
            );
        }
    }
}
