using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        string artsatz,
            artwarnung;

        void Artwerkzeuge()
        {
            werkzeuge["spielartwahl"] = d =>
            {
                var o = O;
                bool tiere = B(d, "tiere");
                var vorher = Spielart.Haupt(o, Spielart.Aktiv(o));
                var a = tiere ? Spielart.Neu : Spielart.Alt;
                if (Spielart.Vier(o) && GearDa(o) && (!tiere || ModsAn(o)))
                    a = Spielart.Zwilling(a);
                Spielartwerk.Setzen(o, a);
                artwarnung = null;
                artsatz = Mitgenommen(o, vorher)
                    ?? T.X("Umgestellt. Gilt ab dem nächsten Start.", "Changed. It applies from the next start.");
                return Lage();
            };
            werkzeuge["staendeholen"] = d =>
            {
                var o = O;
                var von = S(d, "von");
                if (!Spielart.Vorhandene(o).Contains(von))
                    throw new HinweisFehler("?");
                var l = Spielartwerk.Mitnehmen(o, von, Spielart.Haupt(o, Spielart.Aktiv(o)), false);
                artsatz = l.Count == 0 ? T.X("Es war schon alles hier.", "Everything was already here.") : Geholt(l);
                return Lage();
            };
            werkzeuge["spielartheim"] = d =>
            {
                Spielartwerk.Heim(O);
                artwarnung = null;
                artsatz = T.X("Jetzt gelten die Spielstände in deinem Spielordner.", "The saves in your game folder apply now.");
                return Lage();
            };
        }

        static bool GearDa(string o) => File.Exists(Path.Combine(o, "SacredGear.dll"));

        static bool ModsAn(string o)
        {
            try
            {
                return GearDa(o) && GearZustand.Lesen(o).Angeschaltet(ModListe.VomSpiel(o)).Any(x => x != Bote);
            }
            catch (HinweisFehler)
            {
                return false;
            }
        }

        static bool Partie(string datei) => datei.StartsWith("GAME", StringComparison.OrdinalIgnoreCase);

        static string Geholt(List<Spielartwerk.Kopie> l)
        {
            int n = l.Count(k => Partie(k.Datei));
            if (n == 0)
                return l.Count == 1
                    ? T.X("Ein exportierter Held ist mitgekommen.", "One exported hero came along.")
                    : T.X(l.Count + " exportierte Helden sind mitgekommen.", l.Count + " exported heroes came along.");
            return n == 1
                ? T.X("Ein neuerer Spielstand ist mitgekommen: ", "One newer save came along: ") + l.First(k => Partie(k.Datei)).Als + "."
                : T.X(n + " neuere Spielstände sind mitgekommen.", n + " newer saves came along.");
        }

        static string Wechselsatz(string o, string vorher)
        {
            var jetzt = Spielart.Haupt(o, Spielart.Aktiv(o));
            if (jetzt == Spielart.Haupt(o, vorher) || Artleer(o) != null)
                return null;
            if (Spielartwerk.Darf(vorher, jetzt))
            {
                var l = Spielartwerk.Mitnehmen(o, vorher, jetzt, true);
                return T.X("Umgestellt. ", "Changed. ")
                    + (l.Count > 0 ? Geholt(l) : T.X("Deine Spielstände sind da.", "Your saves are here."));
            }
            return Spielartwerk.Andere(o, vorher, jetzt, false).Any(f => Partie(f.Name))
                ? T.X(
                    "Umgestellt. Die Spielstände mit den neuen Tieren laufen nur dort. Sie warten, bis du zurückwechselst.",
                    "Changed. The saves with the new animals only work there. They wait until you switch back."
                )
                : null;
        }

        void Umschalten(string o, Bildart ziel, bool fremdweg)
        {
            var vorher = Spielart.Haupt(o, Spielart.Aktiv(o));
            Umschalter.Wechseln(o, ziel, fremdweg);
            Artabgleich(o);
            artsatz = Mitgenommen(o, vorher);
        }

        string Mitgenommen(string o, string vorher)
        {
            try
            {
                return Wechselsatz(o, vorher);
            }
            catch (Exception e) when (Normal(e))
            {
                return T.X(
                        "Umgestellt. Deine neueren Spielstände sind noch nicht mitgekommen: ",
                        "Changed. Your newer saves did not come along yet: "
                    )
                    + (e is HinweisFehler ? e.Message : Dateigrund(e))
                    + T.X(" Auf der Seite Spielstände holst du sie später her.", " You can bring them over later on the Saves page.");
            }
        }

        void Artabgleich(string o)
        {
            if (Geschuetzt() || Spiel.Laeuft(o) || SacraLauf.Von(o)?.Laeuft == true || Spielart.Da(o) && SacraLauf.AnderesFenster(o))
                return;
            try
            {
                var l = Spielartwerk.Abgleichen(o);
                artwarnung = null;
                if (l.Count > 0)
                    artsatz = Geholt(l);
            }
            catch (HinweisFehler e)
            {
                artwarnung = e.Message;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                artwarnung = Dateigrund(e);
            }
        }

        static string Artleer(string o)
        {
            var p = Spielart.Ordner(o);
            if (!Directory.Exists(p) || Spielart.Offen(p))
                return null;
            var z = Verknuepfung.Ziel(p) ?? p;
            return T.X(
                "Sacred sucht deine Spielstände in „"
                    + z
                    + "“. Dorthin komme ich gerade nicht. Liegen sie auf einem anderen Laufwerk, schließ es an.",
                "Sacred looks for your saves in “" + z + "”. I cannot get there right now. If they are on another drive, connect it."
            );
        }

        static void Artbereit(string o)
        {
            Spielartwerk.Abgleichen(o);
            if (Artleer(o) is string s)
                throw new HinweisFehler(
                    s
                        + (
                            Spielartwerk.Woanders(o) == null
                                ? ""
                                : T.X(
                                    " Unter Grafik kannst du auch die Spielstände in deinem Spielordner nehmen.",
                                    " Under Graphics you can also use the saves in your game folder."
                                )
                        )
                );
        }

        object Spielart1()
        {
            var o = O;
            var a = Spielart.Aktiv(o);
            var satz = artsatz;
            artsatz = null;
            var leer = Artleer(o);
            if (Spielart.Modart(o) is string ma)
                return T1(
                    "id",
                    ma,
                    "aktiv",
                    a,
                    "tiere",
                    Spielart.Tiere(a),
                    "wahl",
                    Spielart.Da(o) && Spielart.HatTiere(o),
                    "merktnicht",
                    false,
                    "wo",
                    T.X("Diese Spielstände gehören zu ", "These saves belong to ")
                        + Spielart.Modname(ma)
                        + T.X(
                            ". Deine anderen siehst du wieder, sobald der Mod aus ist.",
                            ". You see your others again as soon as the mod is off."
                        ),
                    "anderswo",
                    new object[0],
                    "satz",
                    satz,
                    "warnung",
                    leer ?? artwarnung,
                    "leer",
                    leer != null,
                    "woanders",
                    null
                );
            var da = Spielart
                .Vorhandene(o)
                .Where(x => Spielart.Dateien1(Path.Combine(o, Spielart.Rel(x))).Any(f => Partie(f.Name)))
                .ToList();
            var hier = Spielart.Haupt(o, a);
            bool mehrere = da.Any(x => x != hier);
            object[] anderswo;
            try
            {
                anderswo = Spielartwerk
                    .Anderswo(o)
                    .Select(x =>
                        (object)T1(
                            "von",
                            x.Key,
                            "zahl",
                            x.Value,
                            "satz",
                            x.Value == 1
                                ? T.X("Ein anderer Spielstand liegt ", "One other save is ") + Spielart.Wo(o, x.Key) + "."
                                : T.X(x.Value + " andere Spielstände liegen ", x.Value + " other saves are ") + Spielart.Wo(o, x.Key) + "."
                        )
                    )
                    .ToArray();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                anderswo = new object[0];
            }
            return T1(
                "id",
                hier,
                "aktiv",
                a,
                "tiere",
                Spielart.Tiere(a),
                "wahl",
                Spielart.Da(o) && Spielart.HatTiere(o),
                "merktnicht",
                Spielart.BrauchtUmlenkung(o, a) && ModsAn(o),
                "wo",
                mehrere
                    ? T.X("Diese Spielstände liegen ", "These saves are ")
                        + Spielart.Wo(o, a)
                        + "."
                        + (
                            !Spielart.Tiere(a) && da.Any(Spielart.Tiere)
                                ? T.X(
                                    " Die mit neuen Tieren siehst du, sobald du in Sacra Ancaria diese Welt nimmst.",
                                    " You see the ones with the new animals as soon as you choose that world in Sacra Ancaria."
                                )
                                : ""
                        )
                    : null,
                "anderswo",
                anderswo,
                "satz",
                satz,
                "warnung",
                leer ?? artwarnung,
                "leer",
                leer != null,
                "woanders",
                Spielartwerk.Woanders(o)
            );
        }

        int Artstart(string o, int nr)
        {
            Artbereit(o);
            var a = Spielart.Aktiv(o);
            var ziel = Spielartwerk.Passend(o, ModsAn(o), GearDa(o));
            if (ziel == a)
                return nr;
            var datei = nr < 0 ? null : "GAME" + nr.ToString("00") + ".PAK";
            var vorher = Spielart.Haupt(o, a);
            try
            {
                Spielartwerk.Setzen(o, ziel);
            }
            catch (HinweisFehler e)
            {
                Nachricht(
                    T1(
                        "ereignis",
                        "hinweis",
                        "text",
                        T.X("Deine Mods sind diesmal nicht dabei. ", "Your mods are not in this time. ") + e.Message
                    )
                );
                return nr;
            }
            var jetzt = Spielart.Haupt(o, ziel);
            if (jetzt == vorher)
                return nr;
            var l = Spielartwerk.Mitnehmen(o, vorher, jetzt, true);
            Nachricht(
                T1(
                    "ereignis",
                    "start",
                    "text",
                    T.X("Sacra Ancaria läuft jetzt mit deinen Mods. ", "Sacra Ancaria now runs with your mods. ")
                        + (l.Count > 0 ? Geholt(l) : T.X("Deine Spielstände sind mitgekommen.", "Your saves came along."))
                )
            );
            return datei == null ? nr : Spielartwerk.Dort(o, vorher, jetzt, datei);
        }

        void Artwache(Dictionary<string, object> d)
        {
            var s = S(d, "spielart");
            if (string.IsNullOrEmpty(s) || !Spiel.Ordner(Spielordner) || Spielart.Geltend(Spielordner) == s)
                return;
            throw new HinweisFehler(
                Spielart.VomMod(s) || Spielart.Modart(Spielordner) != null
                    ? T.X(
                        "Inzwischen gelten andere Spielstände, weil ein Mod mit eigenen an- oder ausgeschaltet wurde. Geändert habe ich nichts. Hier siehst du jetzt die richtigen.",
                        "Other saves apply now, because a mod with its own was switched on or off. I changed nothing. You now see the right ones."
                    )
                    : T.X(
                        "Die Grafik wurde inzwischen umgestellt, und dort gelten andere Spielstände. Geändert habe ich nichts. Hier siehst du jetzt die richtigen.",
                        "The graphics were changed in the meantime, and other saves apply there. I changed nothing. You now see the right ones."
                    )
            );
        }
    }
}
