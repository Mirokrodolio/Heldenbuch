using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbruecke
{
    public sealed class Plan
    {
        public readonly Lage Lage;
        public readonly List<Angebot> Einbauen = new List<Angebot>(),
            Aktualisieren = new List<Angebot>();
        public readonly List<string> An = new List<string>(),
            Aus = new List<string>(),
            Unbekannt = new List<string>(),
            FehltDanach = new List<string>();
        public Spielweise Weise;
        public bool FensterWeg;
        public bool Leer => Einbauen.Count + Aktualisieren.Count + An.Count + Aus.Count == 0 && Weise == null;

        Plan(Lage l)
        {
            Lage = l;
        }

        public static Plan Machen(Wunsch w, Lage l)
        {
            var p = new Plan(l);
            void Holen(string id)
            {
                if (l.Mod(id) != null || p.Einbauen.Any(a => a.Id == id))
                    return;
                var h = l.Holen(id);
                if (h == null)
                {
                    if (!p.FehltDanach.Contains(id))
                        p.FehltDanach.Add(id);
                    return;
                }
                p.Einbauen.Add(h);
                foreach (var b in h.Braucht ?? new List<string>())
                    if (ModInfo.IdGut(b))
                        Holen(b);
            }
            foreach (var id in w.Einbauen)
                if (l.Mod(id) != null || l.Holen(id) != null)
                    Holen(id);
                else
                    p.Unbekannt.Add(id);
            foreach (var id in w.Aktualisieren)
            {
                var m = l.Mod(id);
                if (m == null)
                    p.Unbekannt.Add(id);
                else if (l.Neuer(m) is Angebot n)
                    p.Aktualisieren.Add(n);
            }
            if (w.Spielweise != null)
            {
                p.Weise = l.Weisen().FirstOrDefault(x => x.Id == w.Spielweise);
                if (p.Weise == null)
                    p.Unbekannt.Add(w.Spielweise);
                else
                    foreach (var id in Angebotsdatei.Fehlt(p.Weise, l))
                        Holen(id);
            }
            var ziel = p.Weise == null ? l.An : Spielweisen.Ziel(p.Weise, l.Da);
            foreach (var id in w.An)
                if (l.Mod(id) == null)
                    p.Unbekannt.Add(id);
                else if (!ziel.Contains(id))
                    p.An.Add(id);
            var jetzt = new HashSet<string>(ziel.Concat(p.An));
            foreach (var id in w.Aus)
                if (l.Mod(id) == null)
                    p.Unbekannt.Add(id);
                else if (jetzt.Contains(id))
                    p.Aus.Add(id);
            foreach (var id in p.Aus.ToList())
            foreach (var m in ModListe.Abhaengige(id, l.Da, jetzt))
                if (!p.Aus.Contains(m.Id))
                    p.Aus.Add(m.Id);
            p.An.RemoveAll(p.Aus.Contains);
            p.FensterWeg = l.An.Contains(Lage.ModId) && (!jetzt.Contains(Lage.ModId) || p.Aus.Contains(Lage.ModId));
            return p;
        }

        public List<string> Zeilen(bool danach = false, ICollection<string> ohne = null)
        {
            var z = new List<string>();
            string N(IEnumerable<string> ids) => string.Join(", ", ids.Where(i => ohne == null || !ohne.Contains(i)).Select(Lage.Name));
            void Z(string wort, string was)
            {
                if (was.Length > 0)
                    z.Add(wort + was);
            }
            if (Weise != null)
                Z(
                    danach ? T.X("Mod-Auswahl eingestellt: ", "Mod selection set up: ") : T.X("Mod-Auswahl: ", "Mod selection: "),
                    (Lage.Weisen().FirstOrDefault(x => x.Id == Weise.Id) ?? Weise).Name
                );
            Z(danach ? T.X("Eingebaut: ", "Installed: ") : T.X("Einbauen: ", "Install: "), N(Einbauen.Select(a => a.Id)));
            Z(
                danach ? T.X("Erneuert: ", "Updated: ") : T.X("Erneuern: ", "Update: "),
                string.Join(
                    ", ",
                    Aktualisieren
                        .Where(a => ohne == null || !ohne.Contains(a.Id))
                        .Select(a => Lage.Name(a.Id) + " " + (danach ? "" : Lage.Mod(a.Id).Version + " → ") + a.Version)
                )
            );
            Z(danach ? T.X("Eingeschaltet: ", "Turned on: ") : T.X("Einschalten: ", "Turn on: "), N(An));
            Z(danach ? T.X("Ausgeschaltet: ", "Turned off: ") : T.X("Ausschalten: ", "Turn off: "), N(Aus));
            if (!danach && FehltDanach.Count > 0)
                Z(T.X("Fehlt danach noch: ", "Still missing afterwards: "), N(FehltDanach));
            if (!danach && FensterWeg)
                z.Add(
                    T.X(
                        "Das Mods-Fenster im Spiel ist danach auch aus. Zurück kommst du hier auf der Seite „Spielen“.",
                        "The Mods window in the game is off afterwards, too. You can switch back here on the page “Play”."
                    )
                );
            return z;
        }

        public List<KeyValuePair<string, string>> Ausfuehren(Gemerkt g, Action<string> sagt = null)
        {
            var spiel = Lage.Spiel;
            Spiel.MussAusSein(spiel);
            var fehler = new List<KeyValuePair<string, string>>();
            if (Leer)
                return fehler;
            sagt = sagt ?? (x => { });
            sagt(T.X("Spielstände werden gesichert …", "Backing up saves …"));
            Sicherungen.Anlegen(spiel, "start", "", Weise?.Name ?? "");
            var neu = new List<string>();
            foreach (var a in Einbauen.Concat(Aktualisieren))
            {
                sagt(Lage.Name(a.Id) + " …");
                try
                {
                    Lage.Holbar[a.Id].Value.Einbauen(spiel, a, sagt);
                    if (ModListe.VomSpiel(spiel).All(m => m.Id != a.Id || m.Kaputt))
                        throw new HinweisFehler(
                            T.X("Der Mod ist danach nicht im Ordner mods.", "The mod is not in the mods folder afterwards.")
                        );
                    if (Einbauen.Contains(a))
                        neu.Add(a.Id);
                }
                catch (Exception e)
                    when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
                {
                    fehler.Add(new KeyValuePair<string, string>(a.Id, e.Message));
                }
            }
            sagt(T.X("Mods werden eingestellt …", "Setting up mods …"));
            var da = ModListe.VomSpiel(spiel);
            if (Weise != null)
                Spielweisen.Umstellen(g, Weise, spiel, da);
            if (neu.Count + An.Count + Aus.Count > 0)
            {
                var z = GearZustand.Lesen(spiel);
                var an = ModListe.MitBedarf(z.Angeschaltet(da).Concat(neu).Concat(An), da.Where(m => !m.Kaputt));
                foreach (var id in Aus)
                {
                    foreach (var m in ModListe.Abhaengige(id, da, an))
                        an.Remove(m.Id);
                    an.Remove(id);
                }
                z.Setzen(da, an);
                z.Schreiben(spiel);
            }
            return fehler;
        }

        public Ergebnis Bericht(List<KeyValuePair<string, string>> fehler, DateTime jetzt)
        {
            var ohne = fehler.Select(f => f.Key).ToList();
            return new Ergebnis
            {
                Zeit = jetzt,
                Gut = fehler.Count == 0,
                Text = Zweisprachig.Aus(() =>
                    string.Join(
                        ". ",
                        Zeilen(true, ohne)
                            .Concat(
                                ohne.Count == 0
                                    ? new string[0]
                                    : new[] { T.X("Nicht geklappt: ", "Did not work: ") + string.Join(", ", ohne.Select(Lage.Name)) }
                            )
                    ) + "."
                ),
            };
        }
    }
}
