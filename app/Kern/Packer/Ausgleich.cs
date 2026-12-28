using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Packer
{
    public static class Ausgleich
    {
        public const string Kennung = "zz-ancaria-ausgleich";

        public static bool Ist(Installiert m) => m.Kennung == Kennung;

        public static Aenderung Berechne(IEnumerable<Installiert> alle, Spieldaten s)
        {
            var a = new Aenderung();
            var mods = alle.Where(m => m.DatenAn && m.Fehler == null && !Ist(m)).ToList();
            foreach (bool waffe in new[] { true, false })
            {
                var orig = waffe ? s.Waffen : s.Kreaturen;
                var ziel = waffe ? a.Waffen : a.Kreaturen;
                foreach (
                    var g in mods.SelectMany(m => waffe ? m.Daten.Waffen : m.Daten.Kreaturen).GroupBy(x => x.Key).Where(g => g.Count() > 1)
                )
                {
                    if (!orig.TryGetValue(g.Key, out var o) || waffe && Nummernumzug.FreierPlatz(g.Key, o))
                        continue;
                    var r = (byte[])o.Clone();
                    foreach (var f in g)
                    foreach (var e in Werte.Einheiten(waffe, o.Length))
                        if (!Bin.Gleich(o, e.Key, f.Value, e.Key, e.Value))
                            Buffer.BlockCopy(f.Value, e.Key, r, e.Key, e.Value);
                    if (!Bin.Gleich(r, g.Last().Value))
                        ziel[g.Key] = r;
                }
            }

            foreach (var g in Ausloeser.Falsche(mods, s).GroupBy(x => x.Item1, StringComparer.OrdinalIgnoreCase))
            {
                var w = new Schreiber();
                foreach (var x in g)
                    w.Bytes(x.Item4);
                a.Skripte[g.Key] = new Skriptaenderung { Ordner = g.Key, Start = w.Fertig() };
            }
            return a;
        }

        public static int Anzahl(Aenderung a) =>
            a.Waffen.Count + a.Kreaturen.Count + (a.Skripte.Count == 0 ? 0 : a.Skripte.Values.Max(k => Skript.Befehle(k.Start).Count()));

        public static int Baue(string modsOrdner, List<Installiert> mods, Spieldaten s)
        {
            var a = Berechne(mods, s);
            var ordner = Path.Combine(modsOrdner, Kennung);
            int n = Anzahl(a);
            if (n == 0)
            {
                if (File.Exists(Path.Combine(ordner, Modordner.Paketdatei)))
                    Directory.Delete(ordner, true);
                return 0;
            }
            var wer = mods.Where(m =>
                    m.DatenAn
                    && !Ist(m)
                    && (
                        a.Waffen.Keys.Any(m.Daten.Waffen.ContainsKey)
                        || a.Kreaturen.Keys.Any(m.Daten.Kreaturen.ContainsKey)
                        || a.Skripte.Count > 0 && m.Daten.Skripte.Count > 0
                    )
                )
                .ToList();
            var namen = string.Join(", ", wer.Select(m => m.Name));
            var m2 = new Modangaben
            {
                Kennung = Kennung,
                Name = T.X("Ausgleich", "Balance between mods"),
                Autor = "Ancaria-Werkstatt",
                Beschreibung =
                    T.X("Vereint die Änderungen von: ", "Combines the changes of: ")
                    + namen
                    + T.X(". Nach jeder Änderung an diesen Mods neu bauen.", ". Build it again after any change to these mods."),
            };
            Modordner.Schreibe(
                a,
                m2,
                ordner,
                new Dictionary<string, object>
                {
                    { "format", 1 },
                    { "werkzeug", "Ancaria-Packer " + Paket.Version },
                    { "kennung", Kennung },
                    { "vereint", wer.Select(m => m.Kennung).ToList() },
                }
            );
            return n;
        }
    }
}
