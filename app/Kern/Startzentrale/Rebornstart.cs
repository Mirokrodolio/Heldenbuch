using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ancaria.Kern.Grafikwahl;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class Rebornzettel
    {
        public Dictionary<string, string> Neu { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> Vorher { get; set; } = new Dictionary<string, string>();
        public string Groesse { get; set; }
        public List<string> Mods { get; set; } = new List<string>();
    }

    public static class Rebornstart
    {
        const string An = "SR_HD_ENABLE",
            Breite = "SR_HD_WIDTH",
            Hoehe = "SR_HD_HEIGHT";
        const int Niedrig = 1300;

        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int n);

        public static int[] SchirmFuerTest;
        static int[] Schirm => SchirmFuerTest ?? new[] { GetSystemMetrics(0), GetSystemMetrics(1) };

        public static bool Da(string spiel) => File.Exists(Path.Combine(spiel, Reborn.Eigenexe));

        static int Zahl(string w) => int.TryParse((w ?? "").Trim(), out var n) ? n : 0;

        static bool Eins(string w) =>
            double.TryParse(
                (w ?? "").Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var d
            )
            && d == 1;

        public static List<string> Vorbereiten(string spiel, bool mods)
        {
            Zurueck(spiel);
            var z = new Rebornzettel();
            var namen = new List<string>();
            List<ModInfo> da = null;
            GearZustand liste = null;
            HashSet<string> an = null;
            if (mods)
            {
                da = ModListe.VomSpiel(spiel);
                liste = GearZustand.Lesen(spiel);
                an = liste.Angeschaltet(da);
                foreach (var m in da.Where(m => an.Contains(m.Id) && (m.Id == Reborn.Id || m.VertraegtNicht.Contains(Reborn.Id))))
                {
                    z.Mods.Add(m.Id);
                    namen.Add(ModTexte.Name(m.Id) ?? m.Name);
                }
            }
            if (Umschalter.Lesen(spiel).Aktiv == Bildart.SacredBild)
                Bild(spiel, z);
            if (z.Neu.Count == 0 && z.Groesse == null && z.Mods.Count == 0)
                return namen;
            Startzettel.Notieren(spiel, s => s.Reborn = z);
            foreach (var x in z.Neu)
                Spielcfg.Eintragen(spiel, x.Key, x.Value);
            if (z.Groesse != null)
                Groesse(spiel, "1");
            if (z.Mods.Count > 0)
            {
                an.ExceptWith(z.Mods);
                liste.Setzen(da, an);
                liste.Schreiben(spiel);
            }
            return namen;
        }

        static void Bild(string spiel, Rebornzettel z)
        {
            if (!File.Exists(Path.Combine(spiel, "settings.cfg")))
                return;
            string W(string n) => Spielcfg.Wert(spiel, n);
            int b = 0,
                h = 0;
            if (Zahl(W(An)) != 0)
            {
                b = Zahl(W(Breite));
                h = Zahl(W(Hoehe));
            }
            if (b <= 0 || h <= 0)
            {
                b = Zahl(W("SR_WIDTH"));
                h = Zahl(W("SR_HEIGHT"));
            }
            var ini = IniDatei.Lesen(BildEinstellungen.Pfad(spiel));
            if (b <= 0 || h <= 0)
            {
                b = Zahl(ini.Wert("Display", "Width"));
                h = Zahl(ini.Wert("Display", "Height"));
                if (b <= 0 || h <= 0)
                {
                    b = Schirm[0];
                    h = Schirm[1];
                }
                b = Math.Max(b, 1024);
                h = Math.Max(h, 768);
                if (b != 1024 || h != 768)
                    foreach (var x in new[] { new[] { An, "1" }, new[] { Breite, b.ToString() }, new[] { Hoehe, h.ToString() } })
                    {
                        z.Neu[x[0]] = x[1];
                        z.Vorher[x[0]] = W(x[0]);
                    }
            }
            var g = ini.Wert("UI", "Scale");
            if (h > 768 && h < Niedrig && !Eins(g))
                z.Groesse = string.IsNullOrWhiteSpace(g) ? "0" : g;
        }

        static void Groesse(string spiel, string wert)
        {
            var p = BildEinstellungen.Pfad(spiel);
            if (!File.Exists(p))
                return;
            var i = IniDatei.Lesen(p);
            i.Setzen("UI", "Scale", wert);
            Dateien.Schreiben(p, i.Inhalt());
        }

        public static bool Zurueck(string spiel)
        {
            var z = Startzettel.Lesen(spiel).Reborn;
            if (z == null || Spiel.Laeuft(spiel))
                return false;
            if (z.Neu != null && z.Neu.Count > 0 && z.Neu.All(x => Spielcfg.Wert(spiel, x.Key) == x.Value))
                foreach (var x in z.Neu)
                    Spielcfg.Eintragen(spiel, x.Key, z.Vorher != null && z.Vorher.TryGetValue(x.Key, out var alt) ? alt : null);
            if (
                z.Groesse != null
                && File.Exists(BildEinstellungen.Pfad(spiel))
                && Eins(IniDatei.Lesen(BildEinstellungen.Pfad(spiel)).Wert("UI", "Scale"))
            )
                Groesse(spiel, z.Groesse);
            if (z.Mods != null && z.Mods.Count > 0)
            {
                var da = ModListe.VomSpiel(spiel);
                var liste = GearZustand.Lesen(spiel);
                var an = liste.Angeschaltet(da);
                int vorher = an.Count;
                an.UnionWith(z.Mods.Where(id => da.Any(m => m.Id == id && !m.Kaputt)));
                if (an.Count > vorher)
                {
                    liste.Setzen(da, an);
                    liste.Schreiben(spiel);
                    Questsatz.Bauen(spiel, da.Where(m => an.Contains(m.Id)));
                }
            }
            Startzettel.Notieren(spiel, s => s.Reborn = null);
            return true;
        }
    }
}
