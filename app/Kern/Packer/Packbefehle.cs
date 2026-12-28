using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Ancaria.Kern.Packer
{
    sealed class Schalter
    {
        readonly List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();

        public Schalter(string[] a)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (!a[i].StartsWith("--"))
                {
                    l.Add(new KeyValuePair<string, string>("", a[i]));
                    continue;
                }
                bool wert = i + 1 < a.Length && !a[i + 1].StartsWith("--");
                l.Add(new KeyValuePair<string, string>(a[i].Substring(2), wert ? a[i + 1] : ""));
                if (wert)
                    i++;
            }
            if (Hat("sprache"))
                T.Deutsch = this["sprache"] != "en";
        }

        public bool Hat(string n) => l.Any(x => x.Key == n);

        public string this[string n] => l.FirstOrDefault(x => x.Key == n).Value;

        public string[] Alle(string n) => l.Where(x => x.Key == n).Select(x => x.Value).ToArray();

        public string Pflicht(string n) =>
            Hat(n) && this[n] != "" ? this[n] : throw new ArgumentException(T.X("Es fehlt: --", "Missing: --") + n);
    }

    public sealed class PackBefehl : IBefehl
    {
        public string Name => "packen";
        public string Hilfe =>
            T.X(
                "Macht aus geänderten Spieldateien einen kleinen Gear-Mod: --original ORDNER --geaendert ORDNER|DATEI|ZIP --id KENNUNG --name NAME --nach ORDNER [--autor A] [--version V] [--text T] [--mods ORDNER] [--nummern behalten] [--ohne-zip]",
                "Turns changed game files into a small Gear mod: --original FOLDER --geaendert FOLDER|FILE|ZIP --id ID --name NAME --nach FOLDER [--autor A] [--version V] [--text T] [--mods FOLDER] [--nummern behalten] [--ohne-zip]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var s = new Schalter(a);
            var u = Stopwatch.StartNew();
            var p = new Packauftrag
            {
                Original = s.Pflicht("original"),
                Geaendert = s.Alle("geaendert"),
                Ziel = s.Pflicht("nach"),
                ModsOrdner = s["mods"],
                NummernUmziehen = s["nummern"] != "behalten",
                Zip = !s.Hat("ohne-zip"),
            };
            if (p.Geaendert.Length == 0)
                s.Pflicht("geaendert");
            p.Mod.Name = s.Hat("name") ? s["name"] : s.Pflicht("id");
            p.Mod.Kennung = s.Hat("id") ? s["id"] : Modangaben.MacheKennung(p.Mod.Name);
            if (s.Hat("version"))
                p.Mod.Version = s["version"];
            p.Mod.Autor = s["autor"] ?? "";
            p.Mod.Beschreibung = s["text"] ?? "";
            var r = Paket.Packe(p);
            foreach (var z in r.Inhalt.Zusammenfassung())
                aus.WriteLine("+ " + z);
            foreach (var m in r.Inhalt.Meldungen)
                aus.WriteLine(m);
            if (r.Geschrieben)
            {
                aus.WriteLine(T.X("Mod: ", "Mod: ") + r.Ordner + " (" + Groesse(r.Ordner) + ")");
                if (r.Zip != null)
                    aus.WriteLine("ZIP: " + r.Zip + " (" + (new FileInfo(r.Zip).Length + 1023) / 1024 + " KB)");
            }
            aus.WriteLine(u.Elapsed.TotalSeconds.ToString("0.0") + " s");
            return r.Inhalt.Meldungen.Any(m => m.Stufe == Stufe.Fehler) ? 3 : 0;
        }

        static string Groesse(string o) =>
            (Directory.GetFiles(o, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) + 1023) / 1024 + " KB";
    }

    public sealed class RundlaufBefehl : IBefehl
    {
        public string Name => "rundlauf";
        public string Hilfe =>
            T.X(
                "Prüft einen gepackten Mod: mischt ihn wie Gear (oder nimmt --gemischt SacredGear-native) und vergleicht mit dem geänderten Stand: --original O --geaendert G --mod M [--gemischt ORDNER]",
                "Checks a packed mod: merges it like Gear (or takes --gemischt SacredGear-native) and compares with the changed files: --original O --geaendert G --mod M [--gemischt FOLDER]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var s = new Schalter(a);
            var temp = Path.Combine(Path.GetTempPath(), "ancaria-rundlauf-" + Process.GetCurrentProcess().Id);
            Aenderung r;
            try
            {
                r = s.Hat("gemischt")
                    ? Paket.Rest(s.Pflicht("original"), s["gemischt"], s.Alle("mod"), s.Alle("geaendert"), temp)
                    : Paket.Rundlauf(s.Pflicht("original"), s.Alle("geaendert"), s.Alle("mod"), temp);
            }
            finally
            {
                if (Directory.Exists(temp))
                    Directory.Delete(temp, true);
            }
            foreach (var z in r.Zusammenfassung())
                aus.WriteLine(T.X("bleibt übrig: ", "left over: ") + z);
            foreach (var m in r.Meldungen)
                aus.WriteLine(m);
            aus.WriteLine(
                r.Leer
                    ? T.X("GLEICH: Original + Mod ergibt den geänderten Stand.", "EQUAL: original + mod gives the changed files.")
                    : T.X("UNGLEICH", "DIFFERENT")
            );
            return r.Leer ? 0 : 1;
        }
    }
}

namespace Ancaria.Kern.Packer
{
    public sealed class KonfliktBefehl : IBefehl
    {
        public string Name => "konflikte";
        public string Hilfe =>
            T.X(
                "Zeigt, welche installierten Mods sich in die Quere kommen: --spiel ORDNER [--mods ORDNER] [--alles]",
                "Shows which installed mods get in each other's way: --spiel FOLDER [--mods FOLDER] [--alles]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var s = new Schalter(a);
            var spiel = s.Pflicht("spiel");
            using (var q = Quelle.Oeffnen(true, spiel))
            {
                var b = Konflikte.Pruefe(Modbestand.Lies(s["mods"] ?? Path.Combine(spiel, "mods")), new Spieldaten(q));
                aus.WriteLine(T.X("Mods: ", "Mods: ") + b.Mods.Count + T.X(", davon an: ", ", switched on: ") + b.Mods.Count(m => m.An));
                foreach (var k in b.Konflikte.Where(k => s.Hat("alles") || k.Gewicht != Gewicht.Harmlos))
                {
                    aus.WriteLine();
                    aus.WriteLine(
                        (
                            k.Gewicht == Gewicht.Schwer ? "X "
                            : k.Gewicht == Gewicht.Mittel ? "! "
                            : "  "
                        )
                            + k.Bereich
                            + ": "
                            + k.Was
                    );
                    foreach (var m in k.Mods)
                        aus.WriteLine("    " + (m.Mod == k.Sieger ? "> " : "- ") + m.Mod.Name + " [" + m.Mod.Ordner + "]: " + m.Was);
                    aus.WriteLine("    " + k.Folge);
                }
                aus.WriteLine();
                foreach (var t in b.Rat)
                    aus.WriteLine("* " + t);
                foreach (var t in b.Hinweise)
                    aus.WriteLine("i " + t);
                return b.Konflikte.Any(k => k.Gewicht == Gewicht.Schwer) ? 3 : 0;
            }
        }
    }

    public sealed class AusgleichBefehl : IBefehl
    {
        public string Name => "ausgleich";
        public string Hilfe =>
            T.X(
                "Baut einen kleinen Mod, der doppelt geänderte Waffen und Kreaturen vereint: --spiel ORDNER [--mods ORDNER]",
                "Builds a small mod that combines weapons and creatures changed twice: --spiel FOLDER [--mods FOLDER]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var s = new Schalter(a);
            var spiel = s.Pflicht("spiel");
            var mods = s["mods"] ?? Path.Combine(spiel, "mods");
            using (var q = Quelle.Oeffnen(true, spiel))
            {
                int n = Ausgleich.Baue(mods, Modbestand.Lies(mods), new Spieldaten(q));
                aus.WriteLine(
                    n == 0
                        ? T.X("Nichts zu vereinen.", "Nothing to combine.")
                        : T.X("Vereint: ", "Combined: ") + n + "  " + Path.Combine(mods, Ausgleich.Kennung)
                );
                return 0;
            }
        }
    }

    public sealed class NummernBefehl : IBefehl
    {
        public string Name => "nummern";
        public string Hilfe =>
            T.X(
                "Zeigt das Register der belegten Nummern [--datei nummern.json]",
                "Shows the register of taken numbers [--datei nummern.json]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            var s = new Schalter(a);
            foreach (var n in Nummernregister.Lade(s["datei"]).OrderBy(n => n.art).ThenBy(n => n.von))
                aus.WriteLine(
                    n.art.PadRight(7)
                        + (n.von == n.bis ? n.von.ToString() : n.von + "-" + n.bis).PadRight(14)
                        + n.mod
                        + "  ("
                        + n.kontakt
                        + ")"
                );
            return 0;
        }
    }
}
