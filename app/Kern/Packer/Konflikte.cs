using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public enum Gewicht
    {
        Schwer,
        Mittel,
        Harmlos,
    }

    public sealed class Beteiligt
    {
        public Installiert Mod;
        public string Was;
    }

    public sealed class Konflikt
    {
        public Gewicht Gewicht;
        public string Bereich,
            Was,
            Folge;
        public List<Beteiligt> Mods = new List<Beteiligt>();
        public Installiert Sieger;
        public int Anzahl = 1;
        public bool EinerAus;
        public string Kurz =>
            Gewicht == Gewicht.Schwer ? T.X("Vertragen sich nicht", "Do not work together")
            : Gewicht == Gewicht.Mittel ? T.X("Nur einer gilt", "Only one counts")
            : T.X("Harmlos", "Harmless");
    }

    public sealed class Konfliktbericht
    {
        public List<Installiert> Mods;
        public List<Konflikt> Konflikte = new List<Konflikt>();
        public List<string> Rat = new List<string>();
        public int Vereinbar;
        public bool AusgleichVeraltet;
        public List<string> Hinweise = new List<string>();
    }

    public sealed class Konflikte
    {
        readonly bool vormStart;
        readonly List<Installiert> alle,
            mods,
            laufen;
        readonly Spieldaten s;
        readonly Konfliktbericht r;
        readonly List<Aenderung> daten;
        readonly Installiert ausgleich;
        Aenderung vereint;

        Konflikte(List<Installiert> l, Spieldaten s, bool vormStart)
        {
            this.vormStart = vormStart;
            alle = l;
            mods = l.Where(m => m.DatenAn && m.Fehler == null && !Ausgleich.Ist(m)).ToList();
            laufen = l.Where(m => m.An && m.Fehler == null).ToList();
            ausgleich = l.FirstOrDefault(m => m.DatenAn && Ausgleich.Ist(m));
            this.s = s;
            r = new Konfliktbericht { Mods = l };
            daten = mods.Select(m => m.Daten).ToList();
        }

        public static Konfliktbericht Pruefe(List<Installiert> mods, Spieldaten s, bool vormStart = false)
        {
            var k = new Konflikte(mods, s, vormStart);
            k.Alles();
            return k.r;
        }

        static readonly string[] GameKeys = "1 2 3 4 5 6 7 8 9 0 space q w e r b a i f c l m tab o s h n f9 f8 p add subtract escape".Split(
            ' '
        );

        static string Spieltaste(string k)
        {
            switch (k)
            {
                case "space":
                    return T.X("Heiltrank", "healing potion");
                case "i":
                    return T.X("Rucksack", "inventory");
                case "a":
                    return T.X("alles aufsammeln", "collect everything");
                case "m":
                    return T.X("Weltkarte", "world map");
                case "tab":
                    return T.X("Übersichtskarte", "overview map");
                case "l":
                    return T.X("Questbuch", "log book");
                case "f9":
                    return T.X("schnell speichern", "quick save");
                case "f8":
                    return T.X("schnell laden", "quick load");
                case "escape":
                    return T.X("Spielmenü", "game menu");
                case "p":
                    return "Pause";
                case "q":
                    return T.X("Trank gegen Untote", "Potion of Undead Death");
                case "w":
                    return T.X("Trank des Mentors", "Potion of the Mentor");
                case "e":
                    return T.X("Gegengift", "Viper's Antidote");
                case "r":
                    return T.X("Trank der Konzentration", "Potion of Concentration");
                case "b":
                    return T.X("Begleiter heilen", "heal hirelings");
                case "f":
                    return T.X("Kampfkünste", "combat arts");
                case "c":
                    return T.X("Kombos", "combo menu");
                case "o":
                    return T.X("Optionen", "options");
                case "s":
                    return T.X("Speichermenü", "save menu");
                case "h":
                    return T.X("Hilfe", "help");
                case "n":
                    return T.X("Gruppe", "party");
                case "add":
                case "subtract":
                    return T.X("Zoom", "zoom");
                default:
                    return k.Length == 1 && char.IsDigit(k[0])
                        ? T.X("Waffe oder Kampfkunst", "weapon or combat art")
                        : T.X("eine Funktion des Spiels", "a function of the game");
            }
        }

        void Alles()
        {
            foreach (var m in alle.Where(m => m.Fehler != null))
                r.Hinweise.Add(m.Ordner + ": " + m.Fehler);
            foreach (var m in mods)
            foreach (var x in m.Daten.Meldungen)
                r.Hinweise.Add(m.Name + ": " + x.Text);
            foreach (var g in alle.GroupBy(m => m.Kennung, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
                Dazu(
                    Gewicht.Schwer,
                    T.X("Mods", "Mods"),
                    T.X("Kennung ", "id ") + g.Key,
                    g.Select(m => B(m, T.X("Ordner ", "folder ") + m.Ordner)),
                    null,
                    T.X(
                        "Zwei Ordner haben dieselbe Kennung. Gear lädt nur einen davon. Lösche den, den du nicht brauchst.",
                        "Two folders have the same id. Gear loads only one of them. Delete the one you do not need."
                    )
                );
            foreach (var m in alle.Where(m => m.Fehler == null && m.HatDaten && m.An != m.DatenAn))
                Dazu(
                    Gewicht.Mittel,
                    T.X("Mods", "Mods"),
                    T.X("Ordner ", "folder ") + m.Ordner,
                    new[] { B(m, T.X("Kennung ", "id ") + m.Kennung) },
                    null,
                    m.DatenAn
                        ? T.X(
                            "Dieser Mod ist ausgeschaltet, seine Spieldaten wirken aber weiter: Gear richtet sich dabei nach dem Ordnernamen, und der ist anders als die Kennung. Nenne den Ordner \""
                                + m.Kennung
                                + "\", dann stimmt der Schalter wieder.",
                            "This mod is switched off but its game data still counts: for that Gear goes by the folder name, which differs from the id. Name the folder \""
                                + m.Kennung
                                + "\" and the switch works again."
                        )
                        : T.X(
                            "Dieser Mod ist an, seine Spieldaten fehlen aber: Gear richtet sich dabei nach dem Ordnernamen, und der ist anders als die Kennung. Nenne den Ordner \""
                                + m.Kennung
                                + "\".",
                            "This mod is on but its game data is missing: for that Gear goes by the folder name, which differs from the id. Name the folder \""
                                + m.Kennung
                                + "\"."
                        )
                );
            foreach (var m in laufen)
            foreach (
                var b in m.Braucht.Where(b =>
                    !laufen.Any(x => x.Kennung.Equals(Regex.Replace(b, "[<>=].*$", ""), StringComparison.OrdinalIgnoreCase))
                )
            )
                Dazu(
                    Gewicht.Schwer,
                    T.X("Mods", "Mods"),
                    T.X("Es fehlt ", "missing: ") + (Startzentrale.ModTexte.Name(b) ?? b),
                    new[] { B(m, T.X("braucht ", "needs ") + (Startzentrale.ModTexte.Name(b) ?? b)) },
                    null,
                    T.X(
                        "Ohne diesen Mod startet \"" + m.Name + "\" nicht. Installiere ihn oder schalte ihn ein.",
                        "Without that mod \"" + m.Name + "\" does not start. Install it or switch it on."
                    )
                );
            bool Will(Installiert a, Installiert b) => a.VertraegtNicht.Contains(b.Kennung, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < laufen.Count; i++)
            for (int j = i + 1; j < laufen.Count; j++)
            {
                Installiert a = laufen[i],
                    b = laufen[j];
                if (a.Kennung.Equals(b.Kennung, StringComparison.OrdinalIgnoreCase) || !Will(a, b) && !Will(b, a))
                    continue;
                if (!Will(a, b))
                {
                    var x = a;
                    a = b;
                    b = x;
                }
                Dazu(
                    Gewicht.Schwer,
                    T.X("Mods", "Mods"),
                    T.X("Beide zugleich an", "Both on at the same time"),
                    new[]
                    {
                        B(a, T.X("läuft nicht zusammen mit ", "does not run together with ") + b.Name),
                        B(
                            b,
                            Will(b, a)
                                ? T.X("läuft nicht zusammen mit ", "does not run together with ") + a.Name
                                : T.X("ist auch an", "is on too")
                        ),
                    },
                    null,
                    T.X(
                        "Im Spiel liegen dürfen beide, aber nur einer darf an sein. Schalte einen davon aus.",
                        "Both may be in the game, but only one may be on. Switch one of them off."
                    )
                ).EinerAus = true;
            }
            var soll = Ausgleich.Berechne(alle, s);
            r.Vereinbar = Ausgleich.Anzahl(soll);
            if (ausgleich != null)
            {
                if (Gleichstand(soll, ausgleich.Daten))
                    vereint = soll;
                else
                    r.AusgleichVeraltet = true;
            }
            Quests();
            Saetze(m => m.Waffen, true);
            Saetze(m => m.Kreaturen, false);
            Texte();
            Skripte();
            Balance();
            Nummern(
                m => m.Bildgruppen.ToDictionary(x => x.Key, x => x.Value),
                T.X("Bilder und Klänge", "Pictures and sounds"),
                n => T.X("Bildgruppe ", "sprite group ") + n
            );
            Nummern(
                m => m.Klangprofile.ToDictionary(x => x.Key, x => x.Value),
                T.X("Bilder und Klänge", "Pictures and sounds"),
                n => T.X("Klangprofil ", "sound profile ") + n
            );
            Nummern(
                m => m.Klaenge.ToDictionary(x => x.Key, x => x.Value.Daten),
                T.X("Bilder und Klänge", "Pictures and sounds"),
                n => T.X("Klang ", "sound ") + n
            );
            Welt();
            Paks();
            Regeln();
            Tasten();
            Luanummern();
            Rat();
            r.Konflikte = r.Konflikte.OrderBy(k => k.Gewicht).ThenBy(k => k.Bereich, StringComparer.CurrentCulture).ToList();
        }

        static bool Gleichstand(Aenderung a, Aenderung b) =>
            a.Skripte.Count == b.Skripte.Count
            && a.Skripte.All(x => b.Skripte.TryGetValue(x.Key, out var y) && Bin.Gleich(x.Value.Start, y.Start))
            && a.Waffen.Count == b.Waffen.Count
            && a.Kreaturen.Count == b.Kreaturen.Count
            && a.Waffen.All(x => b.Waffen.TryGetValue(x.Key, out var y) && Bin.Gleich(x.Value, y))
            && a.Kreaturen.All(x => b.Kreaturen.TryGetValue(x.Key, out var y) && Bin.Gleich(x.Value, y));

        static Beteiligt B(Installiert m, string was) => new Beteiligt { Mod = m, Was = was };

        Konflikt Dazu(Gewicht g, string bereich, string was, IEnumerable<Beteiligt> b, Installiert sieger, string folge)
        {
            var k = new Konflikt
            {
                Gewicht = g,
                Bereich = bereich,
                Was = was,
                Folge = folge,
                Sieger = sieger,
                Mods = b.ToList(),
            };
            r.Konflikte.Add(k);
            return k;
        }

        static string Gilt(Installiert m) =>
            T.X(
                "Es gilt die Fassung von \"" + m.Name + "\", die anderen Änderungen an diesem Eintrag entfallen.",
                "The version of \"" + m.Name + "\" counts; the other changes to this entry are dropped."
            );

        static string Gleich =>
            T.X("Alle ändern es genau gleich. Nichts zu tun.", "All of them change it in exactly the same way. Nothing to do.");

        Dictionary<K, List<KeyValuePair<Installiert, V>>> Sammle<K, V>(
            Func<Aenderung, IEnumerable<KeyValuePair<K, V>>> f,
            IEqualityComparer<K> v = null
        )
        {
            var d = new Dictionary<K, List<KeyValuePair<Installiert, V>>>(v ?? EqualityComparer<K>.Default);
            foreach (var m in mods)
            foreach (var x in f(m.Daten))
            {
                if (!d.TryGetValue(x.Key, out var l))
                    d[x.Key] = l = new List<KeyValuePair<Installiert, V>>();
                l.Add(new KeyValuePair<Installiert, V>(m, x.Value));
            }
            return d.Where(x => x.Value.Count > 1).ToDictionary(x => x.Key, x => x.Value, v ?? EqualityComparer<K>.Default);
        }

        readonly HashSet<string> doppelt = new HashSet<string>();

        void Quests()
        {
            var d = Sammle(m =>
                m.Quests()
                    .Select(q => new KeyValuePair<int, string>(
                        q,
                        m.Skripte.Values.SelectMany(k => k.Questsaetze)
                            .Where(x => Skriptsatz.QuestNr(x) == q)
                            .Select(Skriptsatz.QuestName)
                            .First()
                    ))
            );
            foreach (var q in d.OrderBy(x => x.Key))
            {
                doppelt.Add(q.Key.ToString());
                bool spiel = s.Quests.ContainsKey(q.Key);
                var letzter = q.Value.Last().Key;
                var k = Dazu(
                    Gewicht.Schwer,
                    "Quests",
                    T.X("Questnummer ", "quest number ") + q.Key,
                    q.Value.Select(x => B(x.Key, x.Value.Length > 0 ? "\"" + x.Value + "\"" : T.X("ohne Namen", "no name"))),
                    letzter,
                    spiel
                        ? T.X(
                            "Alle ändern dieselbe Quest des Spiels. Es gilt \"" + letzter.Name + "\".",
                            "All of them change the same quest of the game. \"" + letzter.Name + "\" counts."
                        )
                        : T.X(
                            "Zwei verschiedene Quests mit derselben Nummer: Die eine überschreibt die andere, beide gehen kaputt.",
                            "Two different quests with the same number: one overwrites the other and both break."
                        )
                );
            }
            var leute = Sammle(m => W77Leute(m).Select(x => new KeyValuePair<string, string>(x.Key, x.Value)));
            foreach (var p in leute)
            {
                doppelt.Add(p.Key);
                Dazu(
                    Gewicht.Schwer,
                    T.X("Personen", "People"),
                    T.X("Person " + p.Key.Substring(5) + " aus dem W77-Editor", "person " + p.Key.Substring(5) + " from the W77 editor"),
                    p.Value.Select(x => B(x.Key, x.Value)),
                    p.Value.Last().Key,
                    T.X(
                        "Beide Projekte haben eine Person mit derselben Nummer. Im Spiel sagen dann beide dasselbe.",
                        "Both projects have a person with the same number. In the game both then say the same."
                    )
                );
            }
        }

        static readonly Regex sme = new Regex(@"^(?:Dialog:)?SME_?P(\d+)_", RegexOptions.CultureInvariant);

        static Dictionary<string, string> W77Leute(Aenderung a)
        {
            var d = new Dictionary<string, string>();
            foreach (var f in a.Skripte.Values.SelectMany(k => k.Funktionen))
            {
                var m = sme.Match(f.Name);
                if (m.Success)
                {
                    var n = "SME_P" + m.Groups[1].Value;
                    if (!d.ContainsKey(n))
                    {
                        var k = Bin.Textschluessel("SMEP" + m.Groups[1].Value + "_NAME");
                        d[n] = a.Texte.Values.Select(t => t.TryGetValue(k, out var l) ? Texttabelle.Zeige(l) : null)
                            .FirstOrDefault(x => x != null)
                            ?? T.X("ohne Namen", "no name");
                    }
                }
            }
            return d;
        }

        bool Schon(string name)
        {
            if (doppelt.Count == 0)
                return false;
            var m = sme.Match(name);
            if (m.Success && doppelt.Contains("SME_P" + m.Groups[1].Value))
                return true;
            foreach (Match z in Regex.Matches(name, @"(?<!\d)\d{3,5}(?!\d)"))
                if (doppelt.Contains(z.Value))
                    return true;
            return false;
        }

        void Saetze(Func<Aenderung, SortedDictionary<uint, byte[]>> f, bool waffe)
        {
            var orig = waffe ? s.Waffen : s.Kreaturen;
            var bereich = waffe ? T.X("Gegenstände", "Items") : T.X("Kreaturen", "Creatures");
            foreach (var x in Sammle(f).OrderBy(x => x.Key))
            {
                orig.TryGetValue(x.Key, out var o);
                var was = waffe ? s.Gegenstand(x.Key, daten, x.Value.Last().Value) : s.Kreatur(x.Key, daten);
                var letzter = x.Value.Last();
                bool gleich = x.Value.All(y => Bin.Gleich(y.Value, letzter.Value));
                bool neu = o == null || waffe && Nummernumzug.FreierPlatz(x.Key, o);
                if (!gleich && !neu && vereint != null && (waffe ? vereint.Waffen : vereint.Kreaturen).ContainsKey(x.Key))
                {
                    Dazu(
                        Gewicht.Harmlos,
                        bereich,
                        was,
                        x.Value.Select(y => B(y.Key, string.Join(", ", Werte.Unterschiede(waffe, o, y.Value).Take(8)))),
                        ausgleich,
                        T.X(
                            "Der Ausgleich-Mod vereint die Änderungen. Nichts zu tun.",
                            "The balance mod combines the changes. Nothing to do."
                        )
                    );
                    continue;
                }
                Dazu(
                    gleich ? Gewicht.Harmlos
                        : neu ? Gewicht.Schwer
                        : Gewicht.Mittel,
                    bereich,
                    was,
                    x.Value.Select(y =>
                        B(
                            y.Key,
                            neu
                                ? (waffe ? "\"" + EigenerName(y.Key.Daten, x.Key, y.Value) + "\"" : T.X("neu", "new"))
                                : string.Join(", ", Werte.Unterschiede(waffe, o, y.Value).Take(8))
                        )
                    ),
                    letzter.Key,
                    gleich ? Gleich
                        : neu
                            ? T.X(
                                "Zwei verschiedene neue Einträge auf demselben Platz. Es gibt im Spiel nur den von \""
                                    + letzter.Key.Name
                                    + "\".",
                                "Two different new entries in the same place. Only the one of \""
                                    + letzter.Key.Name
                                    + "\" exists in the game."
                            )
                        : Gilt(letzter.Key)
                );
            }
        }

        static string EigenerName(Aenderung a, uint typ, byte[] satz)
        {
            var k = Bin.Textschluessel(typ.ToString());
            foreach (var t in a.Texte.Values)
                if (t.TryGetValue(k, out var l))
                    return Texttabelle.Zeige(l);
            return Bin.Name(satz, 0x28, 0x40);
        }

        void Texte()
        {
            foreach (var sp in mods.SelectMany(m => m.Daten.Texte.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            foreach (
                var x in Sammle(m => m.Texte.TryGetValue(sp, out var t) ? t : Enumerable.Empty<KeyValuePair<uint, List<Texteintrag>>>())
            )
            {
                var name = s.Textname(x.Key, daten);
                if (Schon(name) && !name.All(char.IsDigit))
                    continue;
                var letzter = x.Value.Last();
                bool gleich = x.Value.All(y => Texttabelle.Gleich(y.Value, letzter.Value));

                if (int.TryParse(name, out var nr) && r.Konflikte.Any(k => k.Gewicht == Gewicht.Schwer && k.Was.Contains(" " + nr + ")")))
                    continue;
                var alt = s.Text(x.Key);
                string vor = name;
                if (alt.Length > 0)
                    vor += " (" + Kurz(alt) + ")";
                Dazu(
                    gleich ? Gewicht.Harmlos : Gewicht.Mittel,
                    T.X("Texte", "Texts"),
                    "Text " + vor,
                    x.Value.Select(y => B(y.Key, "\"" + Kurz(Texttabelle.Zeige(y.Value)) + "\"")),
                    letzter.Key,
                    gleich ? Gleich : Gilt(letzter.Key)
                );
            }
        }

        static string Kurz(string t)
        {
            t = t.Replace("\r", " ").Replace("\n", " ").Trim();
            return t.Length > 90 ? t.Substring(0, 87) + "..." : t;
        }

        void Skripte()
        {
            var d = new Dictionary<string, Dictionary<string, List<KeyValuePair<Installiert, Funktion>>>>();
            foreach (var m in mods)
            foreach (var k in m.Daten.Skripte)
            foreach (var f in k.Value.Funktionen)
            {
                if (!d.TryGetValue(f.Name, out var e))
                    d[f.Name] = e = new Dictionary<string, List<KeyValuePair<Installiert, Funktion>>>(StringComparer.OrdinalIgnoreCase);
                if (!e.TryGetValue(k.Key, out var l))
                    e[k.Key] = l = new List<KeyValuePair<Installiert, Funktion>>();
                l.Add(new KeyValuePair<Installiert, Funktion>(m, f));
            }
            foreach (var x in d)
            {
                var treffer = x.Value.Where(e => e.Value.Count > 1).ToList();
                if (treffer.Count == 0 || Schon(x.Key))
                    continue;
                bool gleich = treffer.All(e => e.Value.All(y => Bin.Gleich(y.Value.Code, e.Value.Last().Value.Code)));
                var letzter = treffer[0].Value.Last().Key;
                var satz =
                    treffer.Count == 1
                        ? T.X("Skriptsatz ", "script set ") + treffer[0].Key.Substring(4)
                        : T.X("in " + treffer.Count + " Skriptsätzen", "in " + treffer.Count + " script sets");
                Dazu(
                    gleich ? Gewicht.Harmlos : Gewicht.Mittel,
                    T.X("Skripte", "Scripts"),
                    s.Funktionsname(x.Key, daten) + ", " + satz,
                    treffer.SelectMany(e => e.Value).Select(y => y.Key).Distinct().Select(m => B(m, T.X("eigene Fassung", "own version"))),
                    letzter,
                    gleich ? Gleich : Gilt(letzter)
                );
            }
            foreach (var g in Ausloeser.Falsche(mods, s).GroupBy(x => x.Item2))
            {
                bool held = g.Any(x => x.Item1.IndexOf("TYPE_NPC_", StringComparison.OrdinalIgnoreCase) >= 0),
                    heil = vereint != null;
                var namen = g.Select(x => x.Item3).Distinct().ToList();
                int bis = mods.IndexOf(g.Key);
                var andere = mods.Take(bis).Where(m => m.Daten.Skripte.Values.Any(k => k.Funktionen.Count > 0)).ToList();
                Dazu(
                    heil ? Gewicht.Harmlos
                        : held ? Gewicht.Schwer
                        : Gewicht.Mittel,
                    T.X("Tore und Auslöser", "Portals and triggers"),
                    string.Join(", ", namen.Take(4)) + (namen.Count > 4 ? " ..." : ""),
                    new[]
                    {
                        B(
                            g.Key,
                            T.X(
                                "Tor oder andere Stelle, die beim Betreten etwas auslöst",
                                "portal or other spot that triggers something when entered"
                            )
                        ),
                    }.Concat(andere.Select(m => B(m, T.X("bringt eigene Skriptfunktionen mit", "brings script functions of its own")))),
                    heil ? ausgleich : null,
                    heil
                            ? T.X(
                                "Der Ausgleich-Mod stellt die Nummern richtig. Nichts zu tun.",
                                "The balance mod corrects the numbers. Nothing to do."
                            )
                        : held
                            ? T.X(
                                "Die Stelle ruft die falsche Funktion auf, weil sich die Nummern verschieben. Der Ausgleich-Mod stellt das richtig.",
                                "The spot calls the wrong function because the numbers shift. The balance mod corrects that."
                            )
                        : T.X(
                            "Nur in Mehrspielerpartien: Die Stelle ruft die falsche Funktion auf. Der Ausgleich-Mod stellt das richtig.",
                            "Only in multiplayer games: the spot calls the wrong function. The balance mod corrects that."
                        )
                );
            }

            var orte = new Dictionary<string, Dictionary<Installiert, string>>();
            foreach (var m in mods)
            foreach (var k in m.Daten.Skripte.Values)
            foreach (var b in Skript.Befehle(k.Start).Where(b => b.Op == Skript.OpDefPos))
            {
                var t = Skript.Argumente(k.Start, b).Where(a => a.Art == Argart.Text).Select(a => Skript.Text(k.Start, a)).FirstOrDefault();
                if (string.IsNullOrEmpty(t))
                    continue;
                if (!orte.TryGetValue(t, out var e))
                    orte[t] = e = new Dictionary<Installiert, string>();
                e[m] = Convert.ToBase64String(Bin.Teil(k.Start, b.Ort, b.Laenge));
            }
            foreach (var o in orte.Where(o => o.Value.Count > 1 && o.Value.Values.Distinct().Count() > 1 && !Schon(o.Key)))
                Dazu(
                    Gewicht.Mittel,
                    T.X("Skripte", "Scripts"),
                    T.X("Ort ", "place ") + o.Key,
                    o.Value.Keys.Select(m => B(m, T.X("eigene Stelle auf der Karte", "own spot on the map"))),
                    o.Value.Keys.Last(),
                    T.X(
                        "Zwei Mods benennen verschiedene Stellen gleich. Was dort steht, kann am falschen Ort erscheinen.",
                        "Two mods give different spots the same name. What belongs there may appear in the wrong place."
                    )
                );
        }

        void Balance()
        {
            var o = s.Original.Hat("bin\\Balance.bin") ? s.Original.Lies("bin\\Balance.bin") : null;
            var l = mods.Where(m => m.Daten.Balance != null).ToList();
            if (o == null)
                return;
            foreach (var m in l)
            {
                m.Daten.BalanceStellen.Clear();
                if (m.Daten.Balance.Length != o.Length)
                {
                    r.Hinweise.Add(
                        m.Name
                            + ": "
                            + T.X(
                                "Balance.bin hat eine falsche Größe, Gear lässt sie weg.",
                                "Balance.bin has a wrong size, Gear leaves it out."
                            )
                    );
                    continue;
                }
                for (int i = 0; i + 4 <= o.Length; i += 4)
                    if (!Bin.Gleich(o, i, m.Daten.Balance, i, 4))
                        m.Daten.BalanceStellen.Add(i / 4);
            }
            foreach (
                var g in l.SelectMany(m => m.Daten.BalanceStellen.Select(i => new { m, i })).GroupBy(x => x.i).Where(g => g.Count() > 1)
            )
            {
                var letzter = g.Last().m;
                int p = g.Key * 4;
                bool gleich = g.All(x => Bin.Gleich(x.m.Daten.Balance, p, letzter.Daten.Balance, p, 4));
                Dazu(
                    gleich ? Gewicht.Harmlos : Gewicht.Mittel,
                    "Balance",
                    T.X("Balance-Wert ", "balance value ") + g.Key,
                    g.Select(x => B(x.m, Bin.I32(o, p) + " → " + Bin.I32(x.m.Daten.Balance, p))),
                    letzter,
                    gleich ? Gleich : Gilt(letzter)
                );
            }
        }

        void Nummern(Func<Aenderung, Dictionary<int, byte[]>> f, string bereich, Func<int, string> name)
        {
            foreach (var x in Sammle(f).OrderBy(x => x.Key))
            {
                var letzter = x.Value.Last();
                bool gleich = x.Value.All(y => Bin.Gleich(y.Value, letzter.Value));
                Dazu(
                    gleich ? Gewicht.Harmlos : Gewicht.Mittel,
                    bereich,
                    name(x.Key),
                    x.Value.Select(y => B(y.Key, T.X("eigene Fassung", "own version"))),
                    letzter.Key,
                    gleich ? Gleich : Gilt(letzter.Key)
                );
            }
        }

        void Welt()
        {
            var karte = T.X("Karte", "Map");
            foreach (var x in Sammle(m => m.Sektoren).OrderBy(x => x.Key))
            {
                var letzter = x.Value.Last();
                bool gleich = x.Value.All(y => y.Value.Gleich(letzter.Value));
                Dazu(
                    gleich ? Gewicht.Harmlos : Gewicht.Schwer,
                    karte,
                    Spieldaten.Feldname(letzter.Value),
                    x.Value.Select(y => B(y.Key, T.X("eigene Fassung", "own version"))),
                    letzter.Key,
                    gleich
                        ? Gleich
                        : T.X(
                            "Beide Mods bauen im selben Kartenfeld. Zu sehen ist nur, was \"" + letzter.Key.Name + "\" gebaut hat.",
                            "Both mods build in the same map sector. Only what \"" + letzter.Key.Name + "\" built can be seen."
                        )
                );
            }
            var o = Sammle(m => m.Objekte)
                .Where(x => !x.Value.All(y => Bin.Gleich(y.Value, x.Value.Last().Value)))
                .OrderBy(x => x.Key)
                .ToList();
            if (o.Count == 0)
                return;
            uint anzahl = 0;
            if (s.Original.Hat("World\\Static.PAK"))
                using (var d = s.Original.Strom("World\\Static.PAK"))
                {
                    var b = new byte[8];
                    Bin.GenauLesen(d, b, 0, 8);
                    anzahl = Bin.U32(b, 4);
                }
            foreach (var neu in new[] { true, false })
            {
                var l = o.Where(x => x.Key >= anzahl == neu).ToList();
                if (l.Count == 0)
                    continue;
                var letzter = l[0].Value.Last().Key;
                var k = Dazu(
                    neu ? Gewicht.Schwer : Gewicht.Mittel,
                    karte,
                    neu
                        ? T.X(l.Count + " neue Weltobjekte mit gleicher Nummer", l.Count + " new world objects with the same number")
                        : T.X(l.Count + " Weltobjekte des Spiels", l.Count + " world objects of the game"),
                    l.SelectMany(x => x.Value)
                        .GroupBy(x => x.Key)
                        .Select(g => B(g.Key, T.X("z. B. ", "e.g. ") + s.Objektname(Bin.U32(g.First().Value, 0), g.First().Value, daten))),
                    letzter,
                    neu
                        ? T.X(
                            "Beide Mods haben neue Dinge auf die Karte gestellt und ihnen dieselben Nummern gegeben. Es bleiben nur die von \""
                                + letzter.Name
                                + "\", und auf den Kartenfeldern des anderen Mods fehlt oder steht Falsches.",
                            "Both mods placed new things on the map and gave them the same numbers. Only those of \""
                                + letzter.Name
                                + "\" remain, and the sectors of the other mod show wrong things or nothing."
                        )
                        : Gilt(letzter)
                );
                k.Anzahl = l.Count;
            }
        }

        void Paks()
        {
            var bereich = T.X("Zusatz-Paks", "Add-on paks");
            foreach (var x in Sammle(m => m.Zusatzpaks, StringComparer.OrdinalIgnoreCase))
            {
                var erster = x.Value.First();
                bool gleich = x.Value.All(y => Bin.Gleich(y.Value, erster.Value));
                Dazu(
                    gleich ? Gewicht.Harmlos : Gewicht.Schwer,
                    bereich,
                    x.Key.Substring(4),
                    x.Value.Select(y => B(y.Key, (y.Value.Length + 1023) / 1024 + " KB")),
                    erster.Key,
                    gleich
                        ? Gleich
                        : T.X(
                            "Gear lädt nur die Datei von \"" + erster.Key.Name + "\". Den anderen Mods fehlt ihr Zusatz-Pak ganz.",
                            "Gear loads only the file of \"" + erster.Key.Name + "\". The other mods lose their whole add-on pak."
                        )
                );
            }
            foreach (var m in mods)
            foreach (var p in m.Daten.Zusatzpaks.Keys.Where(p => s.Original.Hat(p)))
                Dazu(
                    Gewicht.Schwer,
                    bereich,
                    p.Substring(4),
                    new[] { B(m, T.X("eigene Fassung", "own version")) },
                    null,
                    T.X(
                        "Diese Nummer benutzt das Spiel selbst. Gear lädt die Datei des Mods nicht.",
                        "The game itself uses this number. Gear does not load the mod's file."
                    )
                );
            var typen = new Dictionary<int, List<KeyValuePair<Installiert, string>>>();
            foreach (var m in mods)
            foreach (var p in m.Daten.Zusatzpaks.Where(p => p.Key.IndexOf("ITEMS", StringComparison.OrdinalIgnoreCase) >= 0))
            foreach (int t in Nummernumzug.Typen(p.Value))
            {
                if (!typen.TryGetValue(t, out var l))
                    typen[t] = l = new List<KeyValuePair<Installiert, string>>();
                l.Add(new KeyValuePair<Installiert, string>(m, p.Key.Substring(4)));
            }
            foreach (
                var t in typen.Where(t =>
                    t.Key != 0 && t.Value.Select(x => x.Key).Distinct().Count() > 1 && t.Value.Select(x => x.Value).Distinct().Count() > 1
                )
            )
                Dazu(
                    Gewicht.Mittel,
                    bereich,
                    T.X("Aussehen von ", "looks of ") + s.Gegenstand((uint)t.Key, daten),
                    t.Value.Select(x => B(x.Key, x.Value)),
                    null,
                    T.X(
                        "Beide Mods geben diesem Gegenstand ein eigenes Aussehen. Zu sehen ist nur eins davon.",
                        "Both mods give this item its own looks. Only one of them can be seen."
                    )
                );
        }

        static IEnumerable<KeyValuePair<string, bool>> Gemischt(Aenderung a)
        {
            Func<string, bool, KeyValuePair<string, bool>> k = (n, b) => new KeyValuePair<string, bool>(n.ToLowerInvariant(), b);
            yield return k("PAK\\Weapon.pak", a.Waffen.Count > 0);
            yield return k("PAK\\Creature.pak", a.Kreaturen.Count > 0);
            yield return k("bin\\Balance.bin", a.Balance != null);
            yield return k("PAK\\mixed.pak", a.Bildgruppen.Count > 0);
            yield return k("PAK\\sndProfiles.pak", a.Klangprofile.Count > 0);
            yield return k("PAK\\sound.pak", a.Klaenge.Count > 0);
            foreach (var t in a.Texte)
                yield return k("scripts\\" + t.Key + "\\global.res", t.Value.Count > 0);
            yield return k("World\\Static.PAK", a.Objekte.Count > 0);
            yield return k("World\\sectors.keyx", a.Sektoren.Count > 0);
            yield return k("World\\sectors.wldx", a.Sektoren.Count > 0);
            foreach (var s in a.Skripte.Values)
            {
                bool f = s.Funktionen.Count > 0 || s.Questsaetze.Count > 0;
                yield return k(s.Ordner + "\\StartCode.bin", s.Start.Length > 0 || f);
                yield return k(s.Ordner + "\\FunkCode.bin", f);
                yield return k(s.Ordner + "\\Vectoren.bin", f);
                yield return k(s.Ordner + "\\QuestCode.bin", s.Quests.Length > 0);
                yield return k(s.Ordner + "\\questpoolcode.bin", s.Pool.Length > 0);
            }
        }

        void Regeln()
        {
            var bereich = T.X("Dateien", "Files");
            var verdraengt = new List<Tuple<string, Installiert, List<Installiert>>>();
            foreach (var g in mods.SelectMany(m => m.Regeln.Select(x => new { m, x })).GroupBy(x => x.x.Ziel))
            {
                var l = g.ToList();
                var erster = l[0].m;
                if (l.Select(x => x.m).Distinct().Count() > 1)
                {
                    bool harmlos = l.All(x => x.x.Harmlos);
                    bool stand = g.Key == "saves";
                    Dazu(
                        harmlos ? Gewicht.Harmlos : Gewicht.Schwer,
                        bereich,
                        stand ? T.X("Ordner für Spielstände", "save folder") : g.Key,
                        l.Select(x =>
                            B(x.m, x.x.Flicken ? T.X("ändert einzelne Stellen", "changes single places") : T.X("eigene Datei", "own file"))
                        ),
                        erster,
                        harmlos
                            ? T.X(
                                "Nur ein Zwischenspeicher, den das Spiel neu aufbaut. Nichts zu tun.",
                                "Only a cache the game builds again. Nothing to do."
                            )
                            : T.X(
                                "Diese Datei kann Gear nicht mischen. Es gilt nur \"" + erster.Name + "\", die Änderung der anderen fehlt.",
                                "Gear cannot merge this file. Only \"" + erster.Name + "\" counts; the change of the others is missing."
                            )
                    );
                }
                if (l.All(x => x.x.Harmlos))
                    continue;
                var opfer = mods.Where(m => Gemischt(m.Daten).Any(x => x.Value && x.Key == g.Key)).ToList();
                if (opfer.Count > 0)
                    verdraengt.Add(Tuple.Create(g.Key, erster, opfer));
            }

            foreach (
                var g in verdraengt.GroupBy(x =>
                    Regex.Replace(x.Item1, @"^bin\\(addon\\)?(type_npc_\w+|netscript\w*)\\", "bin\\$1*\\")
                    + "|"
                    + x.Item2.Ordner
                    + "|"
                    + string.Join("|", x.Item3.Select(m => m.Ordner))
                )
            )
            {
                var x = g.First();
                var erster = x.Item2;
                bool skript = Regex.IsMatch(x.Item1, @"\\(funkcode|vectoren|startcode)\.bin$");
                var was =
                    g.Count() == 1
                        ? x.Item1
                        : T.X(
                            "Skripte von " + g.Count() + " Helden und Spielarten (" + Path.GetFileName(x.Item1) + ")",
                            "scripts of " + g.Count() + " heroes and game types (" + Path.GetFileName(x.Item1) + ")"
                        );
                if (
                    vormStart
                    && erster.Kennung == "ancaria-bugfix"
                    && skript
                    && g.All(y => erster.Regeln.Any(z => z.Ziel == y.Item1 && z.Flicken))
                )
                {
                    Dazu(
                        Gewicht.Harmlos,
                        bereich,
                        was,
                        new[] { erster }.Concat(x.Item3).Select(m => B(m, T.X("ändert einzelne Stellen", "changes single places"))),
                        null,
                        T.X(
                            "Das Buch führt beide vor dem Start zusammen. Nichts zu tun.",
                            "The book combines them before the game starts. Nothing to do."
                        )
                    ).Anzahl = g.Count();
                    continue;
                }
                var k = Dazu(
                    Gewicht.Schwer,
                    bereich,
                    was,
                    new[]
                    {
                        B(erster, T.X("setzt seine eigene Fassung der ganzen Datei ein", "puts in its own version of the whole file")),
                    }.Concat(x.Item3.Select(m => B(m, T.X("ändert einzelne Einträge darin", "changes single entries in it")))),
                    erster,
                    T.X(
                        "\""
                            + erster.Name
                            + "\" ersetzt diese Datei beim Öffnen. Was die anderen Mods darin ändern, kommt nicht im Spiel an.",
                        "\""
                            + erster.Name
                            + "\" replaces this file when it is opened. What the other mods change in it does not reach the game."
                    )
                        + (
                            skript
                                ? T.X(
                                    " Neue Quests und Personen der anderen Mods gehen dadurch nicht, und das Spiel kann abstürzen.",
                                    " New quests and people of the other mods do not work because of that, and the game may crash."
                                )
                                : ""
                        )
                );
                k.Anzahl = g.Count();
                k.EinerAus = true;
            }
        }

        void Tasten()
        {
            var bereich = T.X("Tasten", "Keys");
            foreach (
                var g in laufen.SelectMany(m => m.Tasten.Where(t => t.Taste.Length > 0).Select(t => new { m, t })).GroupBy(x => x.t.Taste)
            )
                if (g.Select(x => x.m).Distinct().Count() > 1)
                    Dazu(
                        Gewicht.Mittel,
                        bereich,
                        T.X("Taste ", "Key ") + Zeige(g.Key),
                        g.Select(x => B(x.m, x.t.Name)),
                        null,
                        T.X(
                            "Ein Druck löst alles zugleich aus. Lege im Spiel mit F11 eine andere Taste fest.",
                            "One press triggers all of it at once. Choose another key in the game with F11."
                        )
                    );
            foreach (var m in laufen)
            foreach (var t in m.Tasten.Where(t => t.Taste.Length > 0))
            {
                var k = t.Taste.Split('+').Last();
                if (GameKeys.Contains(k) && t.Taste != "")
                    Dazu(
                        Gewicht.Mittel,
                        bereich,
                        T.X("Taste ", "Key ") + Zeige(t.Taste),
                        new[] { B(m, t.Name) },
                        null,
                        T.X(
                            "Das Spiel benutzt diese Taste selbst ("
                                + Spieltaste(k)
                                + ") und reagiert auch mit Strg, Alt oder Umschalt darauf.",
                            "The game itself uses this key (" + Spieltaste(k) + ") and reacts to it even with Ctrl, Alt or Shift."
                        )
                    );
                else if (t.Taste == "f11")
                    Dazu(
                        Gewicht.Mittel,
                        bereich,
                        T.X("Taste F11", "Key F11"),
                        new[] { B(m, t.Name) },
                        null,
                        T.X("F11 öffnet die Mod-Liste von Gear.", "F11 opens Gear's mod list.")
                    );
            }
        }

        static string Zeige(string t) =>
            string.Join(
                "+",
                t.Split('+')
                    .Select(x =>
                        x == "ctrl" ? T.X("Strg", "Ctrl")
                        : x == "shift" ? T.X("Umschalt", "Shift")
                        : x == "alt" ? "Alt"
                        : x.Length <= 3 && x != "end" && x != "tab" ? x.ToUpperInvariant()
                        : tastennamen.TryGetValue(x, out var n) ? n[T.Deutsch ? 0 : 1]
                        : x
                    )
            );

        static readonly Dictionary<string, string[]> tastennamen = new Dictionary<string, string[]>
        {
            { "home", new[] { "Pos1", "Home" } },
            { "end", new[] { "Ende", "End" } },
            { "pageup", new[] { "Bild auf", "Page Up" } },
            { "pagedown", new[] { "Bild ab", "Page Down" } },
            { "insert", new[] { "Einfg", "Insert" } },
            { "delete", new[] { "Entf", "Delete" } },
            { "space", new[] { "Leertaste", "Space" } },
            { "escape", new[] { "Esc", "Esc" } },
            { "tab", new[] { "Tab", "Tab" } },
            { "enter", new[] { "Eingabe", "Enter" } },
            { "back", new[] { "Rücktaste", "Backspace" } },
            { "add", new[] { "Plus (Ziffernblock)", "Plus (number pad)" } },
            { "subtract", new[] { "Minus (Ziffernblock)", "Minus (number pad)" } },
            { "left", new[] { "Pfeil links", "Left arrow" } },
            { "right", new[] { "Pfeil rechts", "Right arrow" } },
            { "up", new[] { "Pfeil hoch", "Up arrow" } },
            { "down", new[] { "Pfeil runter", "Down arrow" } },
        };

        void Luanummern()
        {
            foreach (
                var g in laufen
                    .SelectMany(m => m.Gegenstandsnummern.Select(n => new { m, n }))
                    .GroupBy(x => x.n)
                    .Where(g => g.Select(x => x.m).Distinct().Count() > 1)
            )
                Dazu(
                    Gewicht.Schwer,
                    T.X("Gegenstände", "Items"),
                    T.X("Gegenstandsnummer ", "item number ") + g.Key,
                    g.Select(x => B(x.m, T.X("legt einen eigenen Gegenstand an", "makes an item of its own"))),
                    null,
                    T.X(
                        "Beide Mods legen unter dieser Nummer einen eigenen Gegenstand an. Nur einer davon funktioniert. Das kann nur der Autor eines der beiden Mods ändern.",
                        "Both mods make an item of their own under this number. Only one of them works. Only the author of one of the two mods can change that."
                    )
                );
        }

        void Rat()
        {
            var schwer = r.Konflikte.Where(k => k.Gewicht == Gewicht.Schwer).ToList();
            var mittel = r.Konflikte.Where(k => k.Gewicht == Gewicht.Mittel && k.Sieger != null).ToList();
            if (r.AusgleichVeraltet)
                r.Rat.Add(
                    T.X(
                        "Der Ausgleich-Mod passt nicht mehr zu deinen Mods. Baue ihn neu, sonst überschreibt er sie mit alten Werten.",
                        "The balance mod no longer fits your mods. Build it again, otherwise it overwrites them with old values."
                    )
                );
            if (schwer.Count + mittel.Count == 0 && !r.Konflikte.Any(k => k.Gewicht == Gewicht.Mittel))
            {
                if (!r.AusgleichVeraltet)
                    r.Rat.Add(
                        T.X(
                            "Deine eingeschalteten Mods kommen sich nicht in die Quere.",
                            "The mods you switched on do not get in each other's way."
                        )
                    );
                return;
            }
            if (!r.AusgleichVeraltet && r.Vereinbar > 0 && vereint == null)
                r.Rat.Add(
                    T.X(
                        (r.Vereinbar == 1 ? "Ein Konflikt lässt" : r.Vereinbar + " Konflikte lassen")
                            + " sich lösen: Baue den Ausgleich-Mod, dann gelten die Änderungen aller Mods zusammen.",
                        (r.Vereinbar == 1 ? "One conflict" : r.Vereinbar + " conflicts")
                            + " can be solved: build the balance mod and the changes of all mods count together."
                    )
                );
            foreach (var k in schwer.Where(k => k.EinerAus && k.Bereich == T.X("Mods", "Mods")).Take(3))
                r.Rat.Add(
                    T.X(
                        "\"" + k.Mods[0].Mod.Name + "\" und \"" + k.Mods[1].Mod.Name + "\" laufen nicht zusammen. Schalte einen davon aus.",
                        "\"" + k.Mods[0].Mod.Name + "\" and \"" + k.Mods[1].Mod.Name + "\" do not run together. Switch one of them off."
                    )
                );
            var nummern = schwer
                .Where(k =>
                    k.Bereich == "Quests"
                    || k.Bereich == T.X("Personen", "People")
                    || k.Bereich == T.X("Zusatz-Paks", "Add-on paks")
                    || k.Bereich == T.X("Gegenstände", "Items") && k.Sieger != null
                )
                .SelectMany(k => k.Mods)
                .Select(b => b.Mod)
                .Distinct()
                .ToList();
            if (nummern.Count > 1)
                r.Rat.Add(
                    T.X(
                        "Doppelte Nummern: Packe einen dieser Mods mit der Seite \"Mod packen\" aus seinen ursprünglichen Dateien neu, während die anderen installiert sind. Er bekommt dann eigene Nummern: ",
                        "Double numbers: pack one of these mods again from its original files with the page \"Pack a mod\" while the others are installed. It then gets its own numbers: "
                    )
                        + string.Join(", ", nummern.Select(m => "\"" + m.Name + "\""))
                        + "."
                );
            foreach (
                var p in mittel
                    .Where(k => k.Mods.Count == 2)
                    .GroupBy(k => new
                    {
                        a = k.Mods[0].Mod,
                        b = k.Mods[1].Mod,
                        s = k.Sieger,
                    })
                    .OrderByDescending(g => g.Count())
                    .Take(6)
            )
            {
                var v = p.Key.s == p.Key.a ? p.Key.b : p.Key.a;
                int n = p.Sum(k => k.Anzahl);
                r.Rat.Add(
                    T.X(
                        "\""
                            + p.Key.s.Name
                            + "\" setzt sich an "
                            + n
                            + (n == 1 ? " Stelle" : " Stellen")
                            + " gegen \""
                            + v.Name
                            + "\" durch. Bei Spieldaten gilt der Ordner, der im Alphabet weiter hinten steht, die Reihenfolge in F11 ändert daran nichts. Soll es umgekehrt sein, "
                            + (
                                v.VomPacker
                                    ? "packe \""
                                        + v.Name
                                        + "\" noch einmal mit dem Ordnernamen \"z-"
                                        + v.Ordner
                                        + "\" und lösche den alten Ordner."
                                    : "nenne den Ordner \""
                                        + v.Ordner
                                        + "\" jetzt \"z-"
                                        + v.Ordner
                                        + "\" und trage in seiner mod.lua bei id dasselbe ein."
                            ),
                        "\""
                            + p.Key.s.Name
                            + "\" wins over \""
                            + v.Name
                            + "\" in "
                            + n
                            + (n == 1 ? " place" : " places")
                            + ". For game data the folder that comes later in the alphabet counts; the order in F11 does not change that. If you want it the other way round, "
                            + (
                                v.VomPacker
                                    ? "pack \"" + v.Name + "\" again with the folder name \"z-" + v.Ordner + "\" and delete the old folder."
                                    : "rename the folder \""
                                        + v.Ordner
                                        + "\" to \"z-"
                                        + v.Ordner
                                        + "\" and put the same into its mod.lua at id."
                            )
                    )
                );
            }
            foreach (var k in schwer.Where(k => k.Bereich == T.X("Dateien", "Files")).GroupBy(k => k.Sieger).Take(3))
                r.Rat.Add(
                    T.X(
                        "\""
                            + k.Key.Name
                            + "\" und "
                            + string.Join(
                                ", ",
                                k.SelectMany(x => x.Mods)
                                    .Select(b => b.Mod)
                                    .Where(m => m != k.Key)
                                    .Select(m => "\"" + m.Name + "\"")
                                    .Distinct()
                            )
                            + " brauchen dieselbe Datei. Schalte einen davon aus.",
                        "\""
                            + k.Key.Name
                            + "\" and "
                            + string.Join(
                                ", ",
                                k.SelectMany(x => x.Mods)
                                    .Select(b => b.Mod)
                                    .Where(m => m != k.Key)
                                    .Select(m => "\"" + m.Name + "\"")
                                    .Distinct()
                            )
                            + " need the same file. Switch one of them off."
                    )
                );
            if (schwer.Any(k => k.Bereich == T.X("Karte", "Map")))
                r.Rat.Add(
                    T.X(
                        "Zwei Mods bauen an derselben Stelle der Karte: Spiele sie nacheinander, nicht zusammen.",
                        "Two mods build at the same spot of the map: play them one after the other, not together."
                    )
                );
            if (r.Konflikte.Any(k => k.Bereich == T.X("Tasten", "Keys")))
                r.Rat.Add(
                    T.X(
                        "Doppelte Tasten änderst du im Spiel mit F11 beim jeweiligen Mod.",
                        "You change double keys in the game with F11 at the mod in question."
                    )
                );
        }
    }
}
