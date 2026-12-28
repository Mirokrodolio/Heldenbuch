using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Baukasten;
using Ancaria.Kern.Startzentrale;
using Bkspiel = Ancaria.Kern.Baukasten.Spiel;
using Hinweis1 = Ancaria.Kern.Baukasten.Hinweis;
using Spiel = Ancaria.Kern.Startzentrale.Spiel;
using Spieldaten = Ancaria.Kern.Baukasten.Spieldaten;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        Spieldaten baudaten;
        string baudatenOrt;
        readonly object bausperre = new object();

        Spieldaten Baudaten()
        {
            lock (bausperre)
            {
                var k = Spielordner + "|" + T.Deutsch;
                if (!Spieldaten.IstSpielordner(Spielordner))
                    return null;
                if (baudatenOrt != k)
                {
                    try
                    {
                        baudaten = Spieldaten.Laden(Spielordner);
                    }
                    catch (InvalidDataException e)
                    {
                        throw new HinweisFehler(
                            T.X("Die Spieldaten ließen sich nicht lesen: ", "The game's data could not be read: ") + e.Message,
                            e
                        );
                    }
                    baudatenOrt = k;
                }
                baudaten.Eigene = Eigenstueck.Alle(Bauer.Ziel, Spielordner);
                return codegast == null ? baudaten : Teilcode.Mit(baudaten, codegast);
            }
        }

        static object Feld1(Feld f) =>
            T1(
                "id",
                f.Id,
                "n",
                f.Name,
                "h",
                f.Hilfe,
                "art",
                f.Art.ToString(),
                "pflicht",
                f.Pflicht,
                "laenge",
                f.Laenge,
                "min",
                f.Min,
                "max",
                f.Max,
                "schritt",
                f.Schritt,
                "einheit",
                f.Einheit,
                "auswahl",
                f.Auswahl?.Select(a => new[] { a.Key, a.Value }).ToArray(),
                "unter",
                f.Unterfelder?.Select(Feld1).ToArray(),
                "zeilen",
                f.MaxZeilen,
                "zeile",
                f.ZeileName,
                "vor",
                f.Vorschlaege,
                "gruppe",
                f.Gruppe,
                "nur",
                f.Nur,
                "bei",
                f.Bei?.Split(','),
                "en",
                f.Englisch,
                "selten",
                f.Selten,
                "beiwas",
                f.BeiWas?.Split(',')
            );

        static object Werte1(Werte w) => T1("einzeln", w.Einzeln, "listen", w.Listen);

        Werte Werte2(Dictionary<string, object> d, out Vorlage v)
        {
            v = Bauer.Vorlage(S(d, "vorlage"));
            var w = Bauer.Vorgaben(v);
            var q = d.TryGetValue("werte", out var x) ? x as Dictionary<string, object> : null;
            if (q == null)
                return w;
            if (q.TryGetValue("einzeln", out var e) && e is Dictionary<string, object> ed)
                foreach (var p in ed)
                    w[p.Key] = p.Value as string;
            if (q.TryGetValue("listen", out var l) && l is Dictionary<string, object> ld)
                foreach (var f in v.Felder.Where(f => f.Art == Feldart.Liste && ld.ContainsKey(f.Id)))
                {
                    var z = w.Liste(f.Id);
                    z.Clear();
                    foreach (var r in L(ld, f.Id).OfType<Dictionary<string, object>>().Take(f.MaxZeilen))
                        z.Add(f.Unterfelder.ToDictionary(u => u.Id, u => r.TryGetValue(u.Id, out var s) ? s as string ?? "" : u.Vorgabe));
                }
            return w;
        }

        static string Bauordner(Dictionary<string, object> d, bool neu = false)
        {
            var o = S(d, "ordner");
            if (string.IsNullOrEmpty(o))
                return null;
            var n = Path.GetFileName(o.TrimEnd('\\'));
            var p = Path.Combine(Bauer.Ziel, n);
            return Directory.Exists(p) || neu && n == Bauer.Kennung(n)
                ? p
                : throw new HinweisFehler(
                    T.X(
                        "Der Ordner dieses Mods ist nicht mehr da. Deine Eingaben sind noch da, du kannst ihn neu bauen.",
                        "The folder of this mod is gone. Your entries are still here, you can build it again."
                    )
                );
        }

        static Spieltext Text1(Spieldaten d, string w)
        {
            if (d == null || string.IsNullOrEmpty(w) || w.Length < 3)
                return null;
            var s = w.Substring(2);
            if (w[0] == 'n')
                return int.TryParse(s, out int n) ? d.Texte.FirstOrDefault(t => t.Nummer == n) : null;
            return uint.TryParse(s, NumberStyles.HexNumber, null, out uint k) ? d.Texte.FirstOrDefault(t => t.Schluessel == k) : null;
        }

        static string Dazu1(Eintrag e) =>
            (string.IsNullOrEmpty(e.Art) ? "" : e.Art + (e.Stufe > 0 ? T.X(", Stufe ", ", level ") + e.Stufe : "") + ", ")
            + T.X("Nr. ", "no. ")
            + e.Id;

        void Bauwerkzeuge()
        {
            Bauhilfen();
            Platzwerkzeuge();
            Codewerkzeuge();

            werkzeuge["bauheil"] = d =>
            {
                var n = S(d, "id");
                if (!ModInfo.IdGut(n))
                    n = "-";
                string hier = Path.Combine(Bauer.Ziel, n),
                    dort = Spieldaten.IstSpielordner(Spielordner) ? Path.Combine(Spielordner, "mods", n) : null;
                bool a = Directory.Exists(hier),
                    b = dort != null && Directory.Exists(dort);
                if (!a && !b)
                    throw new HinweisFehler(T.X("Diesen Mod gibt es nicht mehr.", "This mod no longer exists."));
                bool gut = !a || Bauer.Heile(hier, dort);
                return (!b || Bauer.Heile(dort, hier)) && gut;
            };
            werkzeuge["baukasten"] = d =>
                T1(
                    "ich",
                    Meinname(),
                    "spiel",
                    Spieldaten.IstSpielordner(Spielordner),
                    "vorlagen",
                    Vorlagen
                        .Alle()
                        .Select(v =>
                            T1(
                                "id",
                                v.Id,
                                "gr",
                                v.Gruppe,
                                "n",
                                v.Titel,
                                "t",
                                v.Satz,
                                "e",
                                v.Ergebnis,
                                "felder",
                                v.Felder.Concat(new[] { Vorlagen.Modname, Vorlagen.Autor }).Select(Feld1).ToArray()
                            )
                        )
                        .ToArray(),
                    "kaputt",
                    Baukaputt().ToArray(),
                    "projekte",
                    Unterschied(Bauer.Projekte(Bauer.Ziel))
                        .Select(x =>
                        {
                            var p = x.Key;
                            return T1(
                                "ordner",
                                p.Ordner,
                                "n",
                                p.Name,
                                "wo",
                                x.Value,
                                "v",
                                p.Vorlage,
                                "zeit",
                                Ms(p.Zeit),
                                "deutsch",
                                p.Deutsch,
                                "von",
                                Herkunft.Fremd(p.Werte) ? Teilcode.Name(p.Werte[Herkunft.Von]) : null,
                                "werte",
                                Werte1(p.Werte)
                            );
                        })
                        .ToArray(),
                    "beispiele",
                    Beispiel.Alle().Select(b => T1("id", b.Id, "v", b.Vorlage, "n", b.Name, "t", b.Satz)).ToArray(),
                    "kochbuch",
                    Webseite("kochbuch") != null,
                    "boni",
                    Eigenstueck
                        .Boni.Select(b =>
                            T1(
                                "id",
                                b.Id,
                                "g",
                                Eigenstueck.Gruppe(b.Gruppe),
                                "n",
                                b.Name,
                                "min",
                                b.Min,
                                "max",
                                b.Max,
                                "vor",
                                b.Vor,
                                "e",
                                b.Einheit
                            )
                        )
                        .ToArray(),
                    "setboni",
                    Stueckvorlage
                        .Setboni.Select(b => T1("id", b.Id, "n", T.X(b.De, b.En), "max", b.Max, "vor", b.Vor, "e", b.Einheit))
                        .ToArray()
                );
            werkzeuge["stueckvorbild"] = d =>
            {
                var s = Baudaten();
                var r = s?.Satz(Z(d, "ding", 0))
                    ?? throw new HinweisFehler(T.X("Wähle zuerst deinen Spielordner.", "Choose your game folder first."));
                var z = Bauer.NeueZeile(Bauer.Vorlage("gegenstand").Felder.First(f => f.Id == "teile"));
                z["ding"] = Z(d, "ding", 0).ToString();
                Eigenstueck.AusVorbild(z, r);
                return z;
            };
            werkzeuge["bauanfang"] = d => Gang(T.X("Die Spieldaten werden gelesen …", "Reading the game's data …"), g =>
                {
                    Baudaten();
                    var v = Bauer.Vorlage(S(d, "vorlage"));
                    var w = Bauer.Vorgaben(v);
                    v.Anfang?.Invoke(w);
                    if (v.Felder.Any(f => f.Id == "taste"))
                        w["taste"] = Bauer.FreieTaste(w["taste"], Bauer.Ziel, Spielordner);
                    if (Ort.Lies(S(d, "ort") ?? "") is Ort o)
                    {
                        if (v.Felder.Any(f => f.Id == "ort"))
                            w["ort"] = o.ToString();
                        else if (v.Felder.FirstOrDefault(f => f.Id == "orte") is Feld l)
                        {
                            var z = Bauer.NeueZeile(l);
                            z["ort"] = o.ToString();
                            w.Liste("orte").Add(z);
                        }
                    }
                    return Werte1(w);
                });
            werkzeuge["bauzeile"] = d =>
                Bauer.NeueZeile(Bauer.Vorlage(S(d, "vorlage")).Felder.First(f => f.Id == S(d, "feld") && f.Art == Feldart.Liste));
            werkzeuge["bauschau"] = Bauschau;
            werkzeuge["bausuche"] = Bausuche;
            werkzeuge["bauen"] = d => Gang(T.X("Dein Mod wird gebaut …", "Building your mod …"), g => Baue(g, d));
            werkzeuge["baulies"] = d => Gang(T.X("Die Spieldaten werden gelesen …", "Reading the game's data …"), g =>
                {
                    Baudaten();
                    return true;
                });
            werkzeuge["bauort"] = d =>
                Ort.Lies(AblageLesen() ?? "")?.ToString()
                ?? throw new HinweisFehler(
                    T.X(
                        "In der Zwischenablage steht kein Ort. Öffne im Spiel die Modder-Lupe, zeig auf den Boden und kopiere die Position.",
                        "There is no place on the clipboard. Open the modder's magnifier in the game, point at the ground and copy the position."
                    )
                );
            werkzeuge["bautext"] = d => Text1(Baudaten(), S(d, "wert"))?.Text;
            werkzeuge["baustand"] = d => Baustand(Bauordner(d));
            werkzeuge["bauweg"] = d =>
            {
                var b = Bauordner(d) ?? throw new HinweisFehler("?");
                return Gang(T.X("Einen Moment …", "One moment …"), g => Projektweg(g, b));
            };
            werkzeuge["bauauf"] = d =>
            {
                var o = Bauordner(d);
                if (o != null)
                    Oeffnen(o);
                return null;
            };
            werkzeuge["baulegen"] = d =>
            {
                var o = O;
                var b = Bauordner(d) ?? throw new HinweisFehler("?");
                Bauweg(() => Bkspiel.Kopiere(b, o));
                if (B(d, "an"))
                    Anschalten(b, o);
                return Baustand(b);
            };
            werkzeuge["bauzip"] = d => Gang(T.X("Wird gepackt …", "Packing …"), g =>
                {
                    var b = Bauordner(d) ?? throw new HinweisFehler("?");
                    if (!Vorzip(g, b))
                        return null;
                    var z = Path.Combine(Path.GetDirectoryName(Bauer.Ziel.TrimEnd('\\')), "ZIP");
                    Directory.CreateDirectory(z);
                    z = Path.Combine(z, Path.GetFileName(b) + ".zip");
                    Bauweg(() => Bkspiel.Packe(b, z, B(d, "deutsch")));
                    Oeffnen(Path.GetDirectoryName(z));
                    return Path.GetFileName(z);
                });
        }

        IEnumerable<KeyValuePair<Bauer.Projekt, string>> Unterschied(List<Bauer.Projekt> alle)
        {
            string Wo(Bauer.Projekt p)
            {
                var o = Ort.Lies(p.Werte["ort"]);
                return o == null || !Spieldaten.IstSpielordner(Spielordner) ? "" : Ortsname(o);
            }
            var wo = new Dictionary<Bauer.Projekt, string>();
            foreach (var g in alle.GroupBy(p => p.Vorlage + "|" + p.Name.Trim().ToLowerInvariant()).Where(g => g.Count() > 1))
            {
                var l = g.Select(p =>
                    {
                        try
                        {
                            return Wo(p);
                        }
                        catch (HinweisFehler)
                        {
                            return "";
                        }
                    })
                    .ToList();
                int i = 0;
                bool gut = l.All(x => x != "") && l.Distinct().Count() == l.Count;
                foreach (var p in g)
                {
                    wo[p] = gut ? l[i] : T.X("Ordner ", "folder ") + p.Id;
                    i++;
                }
            }
            return alle.Select(p => new KeyValuePair<Bauer.Projekt, string>(p, wo.TryGetValue(p, out var w) ? w : null));
        }

        IEnumerable<object> Baukaputt()
        {
            object Eins(string o) => T1("id", Path.GetFileName(o), "n", ModListe.Einer(o).Anzeigename);
            var hier = Bauer.Kaputte(Bauer.Ziel);
            foreach (var o in hier)
                yield return Eins(o);
            if (Spieldaten.IstSpielordner(Spielordner))
                foreach (var o in Bauer.Kaputte(Path.Combine(Spielordner, "mods")))
                    if (!hier.Any(h => Path.GetFileName(h).Equals(Path.GetFileName(o), StringComparison.OrdinalIgnoreCase)))
                        yield return Eins(o);
        }

        static void Anschalten(string b, string o)
        {
            if (Spiel.Laeuft(o) || !Bkspiel.HatGear(o))
                return;
            var id = Path.GetFileName(b);
            var l = ModListe.VomSpiel(o);
            var z = GearZustand.Lesen(o);
            var an = z.Angeschaltet(l);
            if (an.Add(id))
            {
                z.Setzen(l, ModListe.MitBedarf(an, l.Where(x => !x.Kaputt)));
                z.Schreiben(o);
            }
        }

        object Projektweg(Arbeitsgang g, string b)
        {
            string id = Path.GetFileName(b),
                n = Bauer.Lies(b)?.Name ?? id,
                o = Spieldaten.IstSpielordner(Spielordner) ? Spielordner : null,
                ziel = Bauer.Rueckweg(Bauer.Ziel);
            var spiel = o == null ? new List<ModInfo>() : Mods();
            bool da = spiel.Any(m => m.Id == id);
            if (da)
                Spiel.MussAusSein(o);
            HashSet<string> an;
            try
            {
                an = o == null ? new HashSet<string>() : GearZustand.Lesen(o).Angeschaltet(spiel);
            }
            catch (HinweisFehler)
            {
                an = new HashSet<string>();
            }
            var ab = ModListe.Abhaengige(id, spiel, an);
            string Namen(IEnumerable<ModInfo> l) => string.Join(", ", l.Select(m => m.Anzeigename));
            var sonst = ModListe
                .Lesen(Bauer.Ziel)
                .Concat(spiel)
                .Where(m => m.Braucht.Contains(id) && ab.All(x => x.Id != m.Id))
                .GroupBy(m => m.Id)
                .Select(x => x.First())
                .ToList();
            var text =
                (
                    da
                        ? T.X(
                            "Der Mod kommt aus dem Spiel, und sein Ordner zieht um nach:\n",
                            "The mod comes out of the game, and its folder moves to:\n"
                        )
                        : T.X("Der Ordner des Mods zieht um nach:\n", "The mod's folder moves to:\n")
                )
                + ziel
                + T.X(
                    "\n\nGelöscht wird nichts. Legst du den Ordner von dort wieder in „Mods“, steht der Mod wieder hier.",
                    "\n\nNothing is deleted. Move the folder from there back into “Mods” and the mod is listed here again."
                );
            if (da && Stueckschutz.ImSpiel(o).Any(x => x.Mod == id))
                text += Stuecksatz;
            if (ab.Count > 0)
                text +=
                    T.X("\n\nDiese Mods brauchen ihn und laufen dann nicht mehr: ", "\n\nThese mods need it and will no longer run: ")
                    + Namen(ab)
                    + ".";
            if (sonst.Count > 0)
                text += T.X("\n\nAuch diese brauchen ihn: ", "\n\nThese need it too: ") + Namen(sonst) + ".";
            var titel = n + T.X(" entfernen?", ": remove?");
            string nein = T.X("Abbrechen", "Cancel"),
                ja = T.X("Entfernen", "Remove");
            int k =
                ab.Count > 0
                    ? g.Auswahl(
                        titel,
                        text,
                        nein,
                        T.X("Nur entfernen", "Remove only this"),
                        ab.Count == 1
                            ? T.X("Entfernen und den anderen ausschalten", "Remove and turn the other off")
                            : T.X("Entfernen und die anderen ausschalten", "Remove and turn the others off")
                    )
                    : g.Auswahl(titel, text, nein, ja);
            if (k == 0)
                return false;
            string p = Path.Combine(ziel, id),
                q;
            Directory.CreateDirectory(ziel);
            try
            {
                if (Directory.Exists(p))
                {
                    for (var t = DateTime.Now; Directory.Exists(q = p + " " + t.ToString("yyyy-MM-dd_HH-mm-ss")); t = t.AddSeconds(1)) { }
                    Directory.Move(p, q);
                }
                Directory.Move(b, p);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new HinweisFehler(
                    T.X(
                        "Der Ordner lässt sich gerade nicht verschieben, vielleicht ist er noch in einem anderen Programm offen. Geändert ist nichts.\n\n",
                        "The folder cannot be moved right now, perhaps it is still open in another program. Nothing has been changed.\n\n"
                    ) + e.Message,
                    e
                );
            }
            if (da)
                try
                {
                    Wegnehmen(g, o, id, new HashSet<string>(k == 2 ? ab.Select(m => m.Id) : new string[0]));
                }
                catch
                {
                    Directory.Move(p, b);
                    throw;
                }
            g.Meldung(
                n
                    + T.X(
                        " ist entfernt. Der Ordner liegt jetzt in Ancaria-Werkstatt unter „Ancaria-Rueckweg“.",
                        " is removed. The folder is now in Ancaria-Werkstatt under “Ancaria-Rueckweg”."
                    )
            );
            return true;
        }

        static void Bauweg(Action tu)
        {
            try
            {
                tu();
            }
            catch (InvalidOperationException e)
            {
                throw new HinweisFehler(e.Message, e);
            }
        }

        object Bauschau(Dictionary<string, object> d)
        {
            var w = Werte2(d, out var v);
            var s = Baudaten();
            var alt = S(d, "ordner");
            Fertig f;
            List<Hinweis1> h;
            try
            {
                f = Bauer.Vorschau(v, w, s, B(d, "deutsch"), string.IsNullOrEmpty(alt) ? null : Path.GetFileName(alt.TrimEnd('\\')), out h);
            }
            catch (Exception e)
                when (e is InvalidOperationException || e is FormatException || e is OverflowException || e is KeyNotFoundException)
            {
                throw new HinweisFehler(e.Message, e);
            }

            var namen = new Dictionary<string, object>();
            void Name(Feld q, string wo, string wert)
            {
                if (string.IsNullOrEmpty(wert))
                    return;
                if (q.Art == Feldart.Spieltext)
                    namen[wo] = T1("n", Text1(s, wert)?.Text ?? wert);
                else if (q.Art == Feldart.Kreatur || q.Art == Feldart.Gegenstand)
                {
                    int.TryParse(wert, out int n);
                    var e = q.Art == Feldart.Kreatur ? s?.Kreatur(n) : s?.Gegenstand(n);
                    namen[wo] = T1(
                        "n",
                        e?.Name ?? T.X("Nummer ", "Number ") + wert,
                        "t",
                        q.Gruppe ? T.X("alle mit diesem Namen", "all with this name")
                            : e == null || q.Art == Feldart.Kreatur ? ""
                            : e.Art
                    );
                }
                else if (q.Art == Feldart.Ort)
                {
                    var o = Ort.Lies(wert);
                    namen[wo] = T1(
                        "n",
                        o == null ? T.X("Das sieht nicht wie ein Ort aus.", "This does not look like a place.") : Ortsname(o),
                        "gut",
                        o != null
                    );
                }
            }
            foreach (var q in v.Felder)
                if (q.Art != Feldart.Liste)
                    Name(q, q.Id, w[q.Id]);
                else
                    for (int i = 0; i < w.Liste(q.Id).Count; i++)
                        foreach (var u in q.Unterfelder)
                            Name(u, q.Id + "#" + (i + 1) + "." + u.Id, w.Liste(q.Id)[i][u.Id]);
            return T1(
                "name",
                Bauer.Modname(v, w),
                "dateien",
                f.Dateien.OrderBy(x =>
                        x.Key == "main.lua" ? 0
                        : x.Key == "ablauf.lua" ? 2
                        : x.Key == "schnellladen.lua" ? 3
                        : 1
                    )
                    .Select(x => T1("n", x.Key, "t", x.Value))
                    .ToArray(),
                "fehlt",
                Fehlt(v, h),
                "tut",
                Tut(v, w, s),
                "namen",
                namen,
                "saetze",
                v.Id == "quest" ? w.Liste("schritte").Select(x => Questvorlage.Satz(x, w, s, T.Deutsch)).ToArray() : null,
                "nie",
                v.Id == "quest" ? Questvorlage.Nie(w).ToArray() : null,
                "stuecke",
                v.Id == "gegenstand" ? w.Liste("teile").Select(z => Stueck1(z, s)).ToArray() : null
            );
        }

        static object Stueck1(Dictionary<string, string> z, Spieldaten s)
        {
            var r = s?.Satz(int.TryParse(z["ding"], out int n) ? n : 0);
            if (r == null)
                return null;
            var b = Eigenstueck.Bauen(z, r, "");
            return T1("stufe", (int)b[25], "ab", (int)b[20], "wert", BitConverter.ToInt32(b, 8));
        }

        static object Fehlt(Vorlage v, List<Hinweis1> h) =>
            h.Select(x =>
                {
                    var t = x.Feld.Split('#', '.');
                    var f = v.AlleFelder().FirstOrDefault(q => q.Id == t[0]);
                    return T1(
                        "feld",
                        x.Feld,
                        "n",
                        t.Length > 2 && f?.ZeileName != null
                            ? f.ZeileName + " " + t[1] + ": " + (f.Unterfelder.FirstOrDefault(u => u.Id == t[2])?.Name ?? t[2])
                            : f?.Name ?? t[0],
                        "t",
                        Regex.Replace(x.Text, "^[„“][^“”]*[“”]: ", ""),
                        "satz",
                        x.Satz
                    );
                })
                .ToArray();

        object Bausuche(Dictionary<string, object> d)
        {
            var s = Baudaten()
                ?? throw new HinweisFehler(
                    T.X(
                        "Wähle zuerst deinen Spielordner. Dann kann ich in den Spieldaten suchen.",
                        "Choose your game folder first. Then I can search the game's data."
                    )
                );
            var such = (S(d, "such") ?? "").Trim();
            if (S(d, "art") == "Spieltext")
                return such.Length < 2
                    ? new object[0]
                    : s.SucheTexte(such, 60)
                        .Select(t => T1("w", t.Nummer != null ? "n:" + t.Nummer : "k:" + t.Schluessel.ToString("x"), "n", t.Text, "t", ""))
                        .ToArray<object>();
            bool k = S(d, "art") == "Kreatur";
            var r =
                such == "" && !k ? s.Eigene.Concat(Sorte(s, S(d, "sorte")))
                : such == ""
                    ? (k ? new List<Eintrag>() : s.Eigene).Concat(
                        L(d, "vor").Select(i => k ? s.Kreatur(Convert.ToInt32(i)) : s.Gegenstand(Convert.ToInt32(i))).Where(e => e != null)
                    )
                : Spieldaten.Suche(k ? s.Kreaturen : s.Eigene.Concat(s.Gegenstaende).ToList(), such, 80);
            if (B(d, "gruppe"))
                r = r.GroupBy(e => e.Name).Select(g => g.First());
            return r.Select(e =>
                    T1(
                        "w",
                        e.Id.ToString(),
                        "n",
                        e.Name,
                        "t",
                        Dazu1(e),
                        "typ",
                        k ? 0
                            : e.Bild > 0 ? e.Bild
                            : e.Id
                    )
                )
                .ToArray<object>();
        }

        static IEnumerable<Eintrag> Sorte(Spieldaten s, string sorte)
        {
            int[] kat =
                sorte == "waffe" ? new[] { 0, 1, 3, 4, 5, 6, 8, 9, 10, 11, 21, 22, 23, 24, 30, 31, 32 }
                : sorte == "ruest" ? new[] { 7, 13, 16, 17, 18, 19, 20, 26, 27, 28 }
                : sorte == "schmuck" ? new[] { 14, 15 }
                : null;
            bool rest = sorte == "rest";
            string trank = T.X("Trank", "potion");
            return s
                .Gegenstaende.Where(e =>
                    kat != null ? kat.Contains(e.Kategorie) && e.Stufe > 0
                    : rest ? e.Art != trank && (e.Kategorie >= 29 && e.Kategorie < 30 || e.Kategorie == 25 || e.Stufe == 0)
                    : e.Art == trank
                )
                .GroupBy(e => e.Name)
                .Select(g => g.First())
                .OrderBy(e => e.Stufe)
                .Take(400);
        }

        object Baue(Arbeitsgang g, Dictionary<string, object> d)
        {
            var w = Werte2(d, out var v);
            var s = Baudaten();
            var h = Bauer.Pruefe(v, w, s);
            if (h.Count > 0)
                return T1("fehlt", Fehlt(v, h));
            if (s == null && v.Id == "text")
                throw new HinweisFehler(
                    T.X("Für Textänderungen brauche ich deinen Spielordner.", "Changing texts needs your game folder.")
                );
            bool de = B(d, "deutsch");
            var o = Bauordner(d, true);
            var id = o != null ? Path.GetFileName(o) : Bauer.FreieKennung(Bauer.Ziel, Bauer.Modname(v, w), Spielordner, v.Id == "quest");
            var alt = o == null ? null : Bauer.Lies(o);
            string zweit = o == null && w["modname"].Trim() == "" ? Zweitname(v, w, id) : null;
            if (alt != null)
                foreach (var k in new[] { Herkunft.Id, Herkunft.Von, Herkunft.Ideen, Herkunft.Abdruck })
                    if (alt.Werte[k] != "" || w[k] != "")
                        w[k] = alt.Werte[k];
            if (
                alt != null
                && Bauer.VonHandGeaendert(alt)
                && !g.Frage(
                    T.X("Eigene Änderungen gefunden", "Changes of your own found"),
                    T.X(
                        "Du hast an den Dateien dieses Mods selbst etwas geändert. Der Baukasten schreibt sie neu. Deine Fassung bleibt daneben liegen, mit der Endung .alt.",
                        "You changed files of this mod yourself. The builder writes them anew. Your version stays next to them, ending in .alt."
                    ),
                    T.X("Neu schreiben", "Write anew")
                )
            )
                return null;
            string neu = null;
            if (o != null && B(d, "sichern"))
                Platzsichern(o);
            Bauweg(() =>
            {
                Eigenstueck.Vergib(v, w, id, Bauer.Ziel, Spielordner);
                neu = Bauer.Schreibe(Bauer.Ziel, v, w, Bauer.Erzeuge(v, w, s, de, id), de);
            });
            if (v.Id == Platzvorlage.Id)
                Platzveraltet(id);
            return T1(
                "ordner",
                neu,
                "modname",
                zweit,
                "stand",
                Baustand(neu),
                "nummern",
                v.Id == "gegenstand" ? w.Liste("teile").Select(z => z["nr"]).ToArray() : null
            );
        }

        static bool Imspielgleich(string b, string ziel) =>
            Directory
                .GetFiles(b, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".alt") && Path.GetFileName(f) != Bauer.Merkzettel)
                .All(f =>
                {
                    var q = Path.Combine(ziel, f.Substring(b.TrimEnd('\\').Length + 1));
                    return File.Exists(q) && File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(q));
                });

        object Baustand(string b)
        {
            if (b == null)
                return null;
            string id = Path.GetFileName(b),
                o = Spielordner,
                t,
                s = "aus";
            bool spiel = Spieldaten.IstSpielordner(o);
            var ziel = spiel ? Path.Combine(o, "mods", id) : null;
            bool Gleich() => Imspielgleich(b, ziel);
            if (!spiel)
            {
                t = T.X("Es ist kein Spielordner gewählt.", "No game folder is chosen.");
                s = "stopp";
            }
            else if (!Bkspiel.HatGear(o))
            {
                t = T.X(
                    "In deinem Spielordner fehlt Sacred Gear. Ohne das lädt das Spiel keine Mods.",
                    "Your game folder lacks Sacred Gear. Without it the game loads no mods."
                );
                s = "stopp";
            }
            else if (!Directory.Exists(ziel))
                t = T.X("Fertig gebaut, aber noch nicht im Spiel.", "Built, but not in the game yet.");
            else if (!Gleich())
            {
                t = T.X(
                    "Im Spiel liegt noch die alte Fassung. „Ausprobieren“ bringt die neue hinein.",
                    "The game still has the old version. “Try it out” brings in the new one."
                );
                s = "achtung";
            }
            else if (Bkspiel.Eingeschaltet(o, id) == false)
            {
                t = T.X("Der Mod liegt im Spiel, ist dort aber ausgeschaltet.", "The mod is in the game but switched off there.");
                s = "achtung";
            }
            else if (Bkspiel.ErsterStart(o))
                t = T.X(
                    "Der Mod liegt im Spiel. Beim allerersten Start sind neue Mods aus: Drück dann F11 und schalte ihn ein.",
                    "The mod is in the game. On the very first start new mods are off: press F11 then and switch it on."
                );
            else
            {
                t =
                    Directory.GetFiles(ziel, "texte_*.lua").Length > 0
                        ? T.X(
                            "Der Mod liegt im Spiel. Läuft es schon, starte es neu: Lange Texte liest es nur beim Start.",
                            "The mod is in the game. If the game is running already, restart it: it reads long texts only when it starts."
                        )
                        : T.X(
                            "Der Mod liegt im Spiel. Läuft es schon, schalte ihn mit F11 aus und wieder ein, dann lädt es ihn neu.",
                            "The mod is in the game. If the game is running already, switch the mod off and on with F11 to reload it."
                        );
                s = "gut";
            }
            var p = spiel ? new FileInfo(Protokoll.Pfad(o)) : null;
            List<Logzeile> l = null;
            if (p != null && p.Exists)
                try
                {
                    l = Protokoll.Lies(p.FullName, id, ziel);
                }
                catch (IOException) { }
            return T1(
                "t",
                t,
                "s",
                s,
                "zeit",
                l == null ? null : (object)Ms(p.LastWriteTime),
                "log",
                l?.Skip(Math.Max(0, l.Count - 200))
                    .Select(x =>
                        T1(
                            "z",
                            x.Zeit,
                            "t",
                            x.Text,
                            "e",
                            x.Erklaerung,
                            "d",
                            x.Zeile > 0 ? x.Datei + T.X(", Zeile ", ", line ") + x.Zeile : null,
                            "c",
                            x.Codezeile,
                            "n",
                            x.Anzahl,
                            "a",
                            x.Art == Meldungsart.Fehler ? "stopp"
                                : x.Art == Meldungsart.Gut ? "gut"
                                : x.Art == Meldungsart.Warnung ? "achtung"
                                : "aus"
                        )
                    )
                    .ToArray()
            );
        }
    }
}
