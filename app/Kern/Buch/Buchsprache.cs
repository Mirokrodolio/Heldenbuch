using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        public static string Startseite => T.Deutsch ? "index.html" : "englisch.html";

        public static bool Deutsch(string verlangt, string spiel) =>
            (verlangt ?? Gemerkt.Lesen().Sprache) is string s
                ? s != "en"
                : new[] { CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture, CultureInfo.InstalledUICulture }.Any(c =>
                    c.TwoLetterISOLanguageName == "de"
                )
                    || Spiel.Ordner(spiel) && Spiel.Info(spiel).Sprache == "de";

        object Sprachwechsel(Dictionary<string, object> d)
        {
            var neu = S(d, "wert");
            if (neu != "de" && neu != "en")
                throw new HinweisFehler("?");
            lock (gaenge)
                if (gaenge.Values.Any(g => !g.Fertig && g.Fest))
                    throw new HinweisFehler(
                        T.X(
                            "Ich arbeite gerade noch. Wechsle die Sprache gleich danach.",
                            "I am still busy. Change the language right after that."
                        )
                    );
            T.Deutsch = neu == "de";
            var m = Gemerkt.Lesen();
            m.Sprache = neu;
            Spielweisen.Beschriften(m);
            m.Schreiben();
            foreach (var x in sprachwechsel)
                x();
            return Startseite;
        }

        readonly List<Action> sprachwechsel = new List<Action>();
    }
}
