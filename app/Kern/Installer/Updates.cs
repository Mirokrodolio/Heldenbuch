using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class Neuheit
    {
        public Stueck Stueck;
        public Eintrag Eintrag;
        public Regel Regel;
        public string Sperre;
        public bool Wartet;
        public string Id => Stueck.Id;
        public GemerkteQuelle Eigen;
        public string Von => Stueck.Version;
        public string Auf => Eintrag.Angebot.Version;

        public bool VonAllein =>
            Regel == Regel.Automatisch
            && Sperre == null
            && (
                Eigen != null
                    ? EigeneMods.VonAllein(Eigen, Stueck)
                    : (Eintrag.Angebot.Sha256 != null || Eintrag.Ordner != null)
                        && (Eintrag.Quelle.Fest || Eintrag.Angebot.Art == PaketArt.GearMod)
            );
    }

    public static class Updates
    {
        public static List<Neuheit> Suchen(string spiel, Katalog k)
        {
            var l = new List<Neuheit>();
            if (spiel == null)
                return l;
            var e = Einstellung.Lesen();
            var sacra = SacraAncaria.ImSpiel(spiel);
            foreach (var s in Bestand.Lesen(spiel).Alles(spiel))
            {
                if (s.Mod?.Kaputt == true && s.Vermerk == null)
                    continue;
                var a = k.Update(s);
                if (a == null || string.IsNullOrEmpty(a.Angebot.Version) || ModListe.Vergleiche(a.Angebot.Version, s.Vergleich) <= 0)
                    continue;
                l.Add(
                    new Neuheit
                    {
                        Stueck = s,
                        Eintrag = a,
                        Regel = e.Fuer(spiel, s.Id, a.Quelle.Eingabe),
                        Wartet = s.Id == Bestand.Bild && sacra.Eingebaut,
                        Sperre =
                            s.Id == Bestand.Bild && sacra.Eingebaut ? SacraAncaria.Sperre
                            : a.Angebot.NurBrowser
                                ? T.X(
                                    "Dieses Update lädst du selbst auf der Webseite herunter.",
                                    "You download this update yourself from the website."
                                )
                            : null,
                    }
                );
            }
            l.AddRange(EigeneMods.Neues(spiel, e));
            return l.OrderBy(n =>
                    n.Id == Bestand.Bild ? 0
                    : n.Id == Bestand.Gear ? 1
                    : 2
                )
                .ThenBy(n => n.Eintrag.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public static List<Neuheit> Automatisch(string spiel, Katalog k, Holer holer, CancellationToken ct, out Ergebnis ergebnis)
        {
            ergebnis = null;
            if (Spiel.Laeuft(spiel))
                return new List<Neuheit>();
            var l = Suchen(spiel, k).Where(n => n.VonAllein && n.Eigen == null).ToList();
            if (l.Count == 0)
                return l;
            var p = Einbau.Planen(spiel, k, l.Select(n => n.Eintrag));
            if (p.GehtNicht.Count > 0 || p.Streit.Count > 0 || p.Posten.Any(x => x.Vorher == null))
            {
                l = l.Where(n =>
                    {
                        var q = Einbau.Planen(spiel, k, new[] { n.Eintrag });
                        return q.GehtNicht.Count == 0 && q.Streit.Count == 0 && q.Posten.All(x => x.Vorher != null);
                    })
                    .ToList();
                if (l.Count == 0)
                    return l;
                p = Einbau.Planen(spiel, k, l.Select(n => n.Eintrag));
            }
            ergebnis = Einbau.Ausfuehren(spiel, p, holer, null, ct, true);
            return l;
        }
    }
}
