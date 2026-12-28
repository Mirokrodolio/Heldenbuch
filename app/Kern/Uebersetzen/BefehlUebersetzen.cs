using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Uebersetzen
{
    public sealed class BefehlUebersetzen : IBefehl
    {
        public string Name => "uebersetzen";
        public string Hilfe =>
            T.X(
                "Mods auf Deutsch stellen: anwenden|zurueck|pruefen SPIELORDNER [Mod ...] [--gear] [--alles] [--tabellen ORDNER], auszug MODORDNER",
                "Mods in German: anwenden (apply)|zurueck (undo)|pruefen (check) GAMEFOLDER [mod ...] [--gear] [--alles] [--tabellen FOLDER], auszug (list texts) MODFOLDER"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var frei = new List<string>();
            string tabellen = null;
            bool gear = false,
                lang = false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "--gear")
                    gear = true;
                else if (a[i] == "--alles")
                    lang = true;
                else if (a[i] == "--tabellen" && i + 1 < a.Length)
                    tabellen = a[++i];
                else if (a[i].StartsWith("--"))
                    return Fehler(
                        aus,
                        a[i] == "--tabellen"
                            ? T.X("Hinter --tabellen fehlt der Ordner.", "--tabellen needs a folder.")
                            : T.X("Unbekannter Schalter: ", "Unknown option: ") + a[i]
                    );
                else
                    frei.Add(a[i]);
            }
            if (frei.Count < 2 || !new[] { "anwenden", "pruefen", "zurueck", "auszug" }.Contains(frei[0]))
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            foreach (var o in new[] { frei[1], tabellen })
                if (o != null && !Directory.Exists(o))
                    return Fehler(aus, T.X("Diesen Ordner gibt es nicht: ", "There is no such folder: ") + o);
            if (frei[0] == "auszug")
            {
                Auszug(frei[1], aus);
                return 0;
            }
            var p = new Sprachpaket(Path.GetFullPath(frei[1]), tabellen);
            var da = p.ModNamen().ToList();
            var nur = frei.Count > 2 ? frei.Skip(2).ToList() : null;
            if (da.Count == 0 && !p.HatGear)
                return Fehler(
                    aus,
                    T.X(
                        "Hier sind keine Mods. Gemeint ist der Spielordner, in dem der Ordner „mods“ liegt.",
                        "There are no mods here. Name the game folder, the one that holds the folder “mods”."
                    )
                );
            if (nur != null)
                foreach (var m in nur)
                    if (m != Sprachpaket.Gear && frei[0] != "zurueck" && !da.Contains(m, StringComparer.OrdinalIgnoreCase))
                        return Fehler(aus, T.X("Dieser Mod ist nicht installiert: ", "This mod is not installed: ") + m);
            bool dll = gear || nur != null && nur.Contains(Sprachpaket.Gear) || nur == null && frei[0] == "pruefen";
            switch (frei[0])
            {
                case "anwenden":
                    return Liste(p.Anwenden(nur, gear || dll), nur, dll, lang, aus);
                case "pruefen":
                    return Liste(p.Pruefe(), nur, dll, lang, aus);
                default:
                    if (gear && nur != null)
                        nur.Add(Sprachpaket.Gear);
                    int vorher = p.Umgestellt(nur);
                    var x = p.Zuruecknehmen(nur);
                    foreach (var z in x)
                        aus.WriteLine("    ! " + z);
                    aus.WriteLine(
                        vorher == 0 ? T.X("Hier ist nichts umgestellt.", "Nothing is switched here.")
                        : x.Count > 0 ? T.X("Nicht alles ging zurück.", "Not everything could be undone.")
                        : vorher + T.X(" Dateien sind wieder wie vorher.", " files are as they were before.")
                    );
                    return x.Count == 0 ? 0 : 1;
            }
        }

        static int Fehler(TextWriter aus, string text)
        {
            aus.WriteLine(text);
            return 2;
        }

        static int Liste(List<ModStand> l, List<string> nur, bool dll, bool lang, TextWriter aus)
        {
            int fehler = 0;
            foreach (
                var x in l.Where(x =>
                    x.Mod == Sprachpaket.Gear ? dll : nur == null || nur.Contains(x.Mod, StringComparer.OrdinalIgnoreCase)
                )
            )
            {
                var z =
                    x.Zustand == Zustand.Deutsch ? T.X("deutsch", "German")
                    : x.Zustand == Zustand.Veraltet ? T.X("neu anwenden", "apply again")
                    : x.Zustand == Zustand.OhneTabelle ? T.X("keine Tabelle", "no table")
                    : T.X("englisch", "English");
                aus.WriteLine(
                    $"{x.Mod, -22} {x.Version, -9} {z, -14} {(x.Zustand == Zustand.Englisch ? x.InTabelle : x.Texte), 4} {(x.Zustand == Zustand.Englisch ? T.X("Texte bereit", "texts ready") : T.X("Texte", "texts"))}"
                        + (x.AndereVersion ? T.X("  (Tabelle für ", "  (table for ") + x.TabelleVersion + ")" : "")
                        + (x.Fehlt.Count > 0 ? "  " + x.Fehlt.Count + T.X(" passen nicht mehr", " no longer fit") : "")
                        + (x.Offen.Count > 0 ? "  " + x.Offen.Count + T.X(" noch englisch", " still English") : "")
                );
                foreach (var f in x.Fehler)
                {
                    aus.WriteLine("    ! " + f);
                    fehler++;
                }
                if (lang)
                {
                    foreach (var f in x.Fehlt)
                        aus.WriteLine("    - " + f);
                    foreach (var f in x.Offen)
                        aus.WriteLine("    + " + f);
                }
            }
            return fehler == 0 ? 0 : 1;
        }

        static void Auszug(string ordner, TextWriter aus)
        {
            foreach (
                var f in Directory
                    .GetFiles(ordner, "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".lua") || f.EndsWith(".rml"))
                    .OrderBy(f => f, StringComparer.Ordinal)
            )
            foreach (var g in Zerleger.Finde(f, File.ReadAllText(f)).GroupBy(s => s.Text))
                aus.WriteLine(
                    string.Join(
                        "\t",
                        f.Substring(ordner.Length).TrimStart('/', '\\').Replace('\\', '/'),
                        string.Join(" ", g.Select(s => s.Wo).Distinct()),
                        string.Join(",", g.Select(s => s.Zeile)),
                        g.Key.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\r", "\\r"),
                        Tabelle.Kurz(g.Key)
                    )
                );
        }
    }
}
