using System;
using System.Collections.Generic;
using System.Linq;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbruecke
{
    public interface IModLieferant
    {
        int Reihenfolge { get; }
        List<Angebot> Angebote(string spiel);
        void Einbauen(string spiel, Angebot a, Action<string> sagt);
    }

    public sealed class BeilagenLieferant : IModLieferant
    {
        public int Reihenfolge => 100;

        static List<ModInfo> Mods()
        {
            var q = ModEinbau.Quelle();
            return q == null ? new List<ModInfo>() : ModListe.Lesen(q).Where(m => !m.Test && !m.Kaputt).ToList();
        }

        public List<Angebot> Angebote(string spiel) =>
            Mods()
                .Select(m => new Angebot
                {
                    Id = m.Id,
                    Name = m.Name,
                    Version = m.Version,
                    Autor = m.Autor,
                    Beschreibung = m.Text,
                    Art = PaketArt.GearMod,
                    Braucht = m.Braucht,
                })
                .ToList();

        public void Einbauen(string spiel, Angebot a, Action<string> sagt)
        {
            var m = Mods().FirstOrDefault(x => x.Id == a.Id)
                ?? throw new HinweisFehler(
                    T.X("Dieser Mod liegt der Zentrale nicht mehr bei: ", "This mod no longer comes with the program: ") + a.Id
                );
            ModEinbau.Einbauen(spiel, m);
        }
    }

    public sealed class Lage
    {
        public const string ModId = "ancaria-mods";
        public string Spiel,
            Aktiv;
        public List<ModInfo> Da;
        public HashSet<string> An;
        public List<Spielweise> Eigene;

        public Dictionary<string, KeyValuePair<Angebot, IModLieferant>> Holbar =
            new Dictionary<string, KeyValuePair<Angebot, IModLieferant>>();

        public static Func<List<IModLieferant>> Lieferanten = () =>
            typeof(IModLieferant)
                .Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(IModLieferant).IsAssignableFrom(t))
                .Select(t => (IModLieferant)Activator.CreateInstance(t))
                .OrderBy(l => l.Reihenfolge)
                .ToList();

        public static string ModOrdner(IEnumerable<ModInfo> da) => da.FirstOrDefault(m => m.Id == ModId && !m.Kaputt)?.Pfad;

        public static Lage Lesen(string spiel, Gemerkt g)
        {
            var l = new Lage
            {
                Spiel = spiel,
                Da = ModListe.VomSpiel(spiel),
                Aktiv = g.AktivIn(spiel),
                Eigene = g.Spielweisen.ToList(),
            };
            l.An = GearZustand.Lesen(spiel).Angeschaltet(l.Da);
            foreach (var x in Lieferanten())
            {
                List<Angebot> a;
                try
                {
                    a = x.Angebote(spiel);
                }
                catch (Exception)
                {
                    continue;
                }
                foreach (var m in a ?? new List<Angebot>())
                    if (
                        ModInfo.IdGut(m?.Id)
                        && !string.IsNullOrEmpty(m.Version)
                        && (!l.Holbar.TryGetValue(m.Id, out var alt) || ModListe.Vergleiche(m.Version, alt.Key.Version) > 0)
                    )
                        l.Holbar[m.Id] = new KeyValuePair<Angebot, IModLieferant>(m, x);
            }
            return l;
        }

        public ModInfo Mod(string id) => Da.FirstOrDefault(m => m.Id == id && !m.Kaputt);

        public Angebot Holen(string id) => Holbar.TryGetValue(id, out var h) ? h.Key : null;

        public Angebot Neuer(ModInfo m)
        {
            var h = Holen(m.Id);
            return h != null && ModListe.Vergleiche(h.Version, m.Version) > 0 ? h : null;
        }

        public List<Spielweise> Weisen() => Spielweisen.Feste(Da).Concat(Eigene).ToList();

        public string Name(string id) =>
            Da.FirstOrDefault(m => m.Id == id)?.Anzeigename
            ?? ModTexte.Name(id)
            ?? (Holen(id) is Angebot a ? new ModInfo { Id = id, Name = a.Name ?? id }.Anzeigename : id);
    }
}
