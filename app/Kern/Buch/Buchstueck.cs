using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Baukasten;
using Ancaria.Kern.Startzentrale;
using Spiel = Ancaria.Kern.Startzentrale.Spiel;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        static string Stuecksatz =>
            T.X(
                "\n\nEigene Gegenstände aus diesem Mod werden in deinen Spielständen zu gewöhnlichen, mit denselben Werten. Ist der Mod wieder da, kommen auch sie zurück.",
                "\n\nItems of your own from this mod become ordinary ones in your saves, with the same values. When the mod is back, they return too."
            );

        string Nachgleichen(string o, out string hinweis)
        {
            hinweis = null;
            try
            {
                return StueckeAbgleichen(o, false);
            }
            catch (HinweisFehler e)
            {
                hinweis = e.Message;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                hinweis =
                    T.X(
                        "Ich konnte deine Spielstände nicht sichern und habe die eigenen Gegenstände darin deshalb nicht angefasst. Vor dem nächsten Start versuche ich es noch einmal.\n\n",
                        "I could not back up your saves, so I did not touch your own items in them. I try again before the next start.\n\n"
                    ) + e.Message;
            }
            return null;
        }

        static string Beides(string a, string b) =>
            a == null ? b
            : b == null ? a
            : a + "\n\n" + b;

        readonly HashSet<string> kaputtgesagt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        string Kaputtsatz(string o)
        {
            var l = Bauer
                .Kaputte(Path.Combine(o, "mods"))
                .Where(x => kaputtgesagt.Add(Path.GetFileName(x)))
                .Select(x =>
                {
                    var n1 = ModListe.Einer(x).Anzeigename;
                    return T.X("„" + n1 + "“", "“" + n1 + "”");
                })
                .ToArray();
            if (l.Length == 0)
                return null;
            var n = string.Join(", ", l);
            return T.X(
                "Die Notizen zu "
                    + n
                    + " sind beschädigt. Im Spiel stört das nicht. Richten kannst du sie im Kapitel „Modden“: Klick auf „Im Buch bauen“, dann auf „Deine Mods“.",
                "The notes of "
                    + n
                    + " are damaged. The game does not mind. You can repair them in the chapter “Modding”: click “Build in the book”, then “Your mods”."
            );
        }

        string StueckeAbgleichen(string o, bool gesichert, bool daneben = false)
        {
            if (Spiel.Laeuft(o))
                return null;
            HashSet<string> an;
            try
            {
                an = Spiel.Info(o).ModsMoeglich
                    ? new HashSet<string>(GearZustand.Lesen(o).Angeschaltet(ModListe.VomSpiel(o)), StringComparer.OrdinalIgnoreCase)
                    : new HashSet<string>();
            }
            catch (HinweisFehler)
            {
                return null;
            }
            Stueckschutz.Lage(o, an.Contains, out var weg, out var heim, out var mods);
            if (weg.Count + heim.Count == 0)
                return null;
            if (!gesichert)
                Sicherungen.Anlegen(o, "aendern", T.X("Bevor eigene Gegenstände umgewandelt wurden", "Before own items were converted"));
            var l = new HashSet<int>(weg.Select(x => x.Typ << 8 | x.Kennzahl));
            var z = new HashSet<int>(heim.Select(x => x.Typ << 8 | x.Kennzahl));
            int a = 0,
                b = 0;
            foreach (var p in weg.Concat(heim).Select(x => x.Pfad).Distinct())
            {
                var d = Path.GetFileName(p);
                try
                {
                    if (daneben)
                        File.Copy(p, p + ".vorher", true);
                    a += Stueckschutz.Datei(p, (t, k) => l.Contains(t << 8 | k), false);
                    b += Stueckschutz.Datei(p, (t, k) => z.Contains(t << 8 | k), true);
                }
                catch (Exception e)
                    when (e is IOException
                        || e is UnauthorizedAccessException
                        || e is InvalidDataException
                        || e is Ancaria.Kern.Spielstand.LeseFehler
                    )
                {
                    throw new HinweisFehler(
                        T.X(
                            "In "
                                + d
                                + " stecken eigene Gegenstände, und die Datei ließ sich nicht ändern. Lass ihren Mod an, sonst gehen sie beim nächsten Speichern verloren.\n\n",
                            d
                                + " holds items of your own, and the file could not be changed. Keep their mod on, or they are lost with the next save.\n\n"
                        ) + e.Message,
                        e
                    );
                }
            }
            return a > 0
                    ? T.X(
                        "Deine eigenen Gegenstände sind jetzt gewöhnliche, mit denselben Werten. Schaltest du den Mod wieder ein, kommen sie zurück.",
                        "Your own items are ordinary ones now, with the same values. Switch the mod back on and they return."
                    )
                : b > 0 ? T.X("Deine eigenen Gegenstände sind wieder da.", "Your own items are back.")
                : null;
        }
    }
}
