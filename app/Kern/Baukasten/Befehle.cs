using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Baukasten
{
    public sealed class NeuMod : IBefehl
    {
        public string Name => "neu-mod";
        public string Hilfe => T.X("Baut einen fertigen Lua-Mod aus einer Vorlage", "Builds a finished Lua mod from a template");
        string Anleitung =>
            T.X(
                @"ancaria neu-mod VORLAGE [--FELD WERT ...] [--ziel ORDNER] [--spiel SPIELORDNER] [--ins-spiel] [--zip DATEI] [--sprache de|en]
  ancaria neu-mod                         zeigt alle Vorlagen
  ancaria neu-mod boss                    zeigt die Felder der Vorlage
  ancaria neu-mod --suche WORT --spiel O  sucht Kreaturen, Gegenstände und Texte im Spiel
Listen: Unterfelder mit | trennen und das Feld wiederholen:  --ware 5169 --ware ""3000|8""  --orte ""Zuhause|163749, 152336, 0""
Ein fertiges Beispiel: --beispiel brosche
Alles aus einer Datei: --werte eingaben.json  (gleiches Format wie baukasten.json im Mod-Ordner)",
                @"ancaria neu-mod TEMPLATE [--FIELD VALUE ...] [--ziel FOLDER] [--spiel GAME FOLDER] [--ins-spiel] [--zip FILE] [--sprache de|en]
  ancaria neu-mod                         lists all templates
  ancaria neu-mod boss                    lists the fields of a template
  ancaria neu-mod --suche WORD --spiel F  searches creatures, items and texts of the game
Lists: separate the sub-fields with | and repeat the field:  --ware 5169 --ware ""3000|8""  --orte ""Home|163749, 152336, 0""
A finished example: --beispiel brosche
Everything from a file: --werte input.json  (same format as baukasten.json in the mod folder)"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string ziel = Directory.GetCurrentDirectory(),
                spiel = null,
                zip = null,
                suche = null,
                werte = null,
                id = null,
                beispiel = null;
            bool insSpiel = false;
            var felder = new List<KeyValuePair<string, string>>();
            string vorlage = null;
            for (int i = 0; i < a.Length; i++)
            {
                string Wert() =>
                    i + 1 < a.Length
                        ? a[++i]
                        : throw new ArgumentException(T.X("Nach diesem Schalter fehlt ein Wert: ", "A value is missing after: ") + a[i]);
                switch (a[i])
                {
                    case "--ziel":
                        ziel = Wert();
                        break;
                    case "--spiel":
                        spiel = Wert();
                        break;
                    case "--zip":
                        zip = Wert();
                        break;
                    case "--suche":
                        suche = Wert();
                        break;
                    case "--werte":
                        werte = Wert();
                        break;
                    case "--id":
                        id = Wert();
                        break;
                    case "--beispiel":
                        beispiel = Wert();
                        break;
                    case "--ins-spiel":
                        insSpiel = true;
                        break;
                    case "--sprache":
                        T.Deutsch = Wert() == "de";
                        break;
                    case "--hilfe":
                    case "--help":
                        aus.WriteLine(Anleitung);
                        return 0;
                    default:
                        if (a[i].StartsWith("--"))
                        {
                            string f = a[i].Substring(2);
                            felder.Add(new KeyValuePair<string, string>(f, Wert()));
                        }
                        else if (vorlage == null)
                            vorlage = a[i];
                        else
                            throw new ArgumentException(T.X("Das verstehe ich nicht: ", "I do not understand: ") + a[i]);
                        break;
                }
            }
            var daten = spiel != null ? Spieldaten.Laden(spiel) : null;
            if (suche != null)
                return Suche(daten, suche, aus);
            if (vorlage == null && werte == null && beispiel == null)
            {
                aus.WriteLine(Anleitung);
                aus.WriteLine();
                foreach (var x in Vorlagen.Alle())
                    aus.WriteLine("  " + x.Id.PadRight(13) + x.Satz);
                aus.WriteLine();
                foreach (var x in Beispiele())
                    aus.WriteLine("  --beispiel " + x.Id.PadRight(13) + x.Name + ": " + x.Satz);
                return 0;
            }
            Werte w;
            Vorlage v;
            if (werte != null)
            {
                string tmp = Path.Combine(Path.GetTempPath(), "ancaria-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                try
                {
                    var j = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(werte, Encoding.UTF8));
                    foreach (var n in new[] { "summen", "listen", "werte" })
                        if (!j.ContainsKey(n))
                            j[n] = new Dictionary<string, object>();
                    if (!j.ContainsKey("sprache"))
                        j["sprache"] = T.Deutsch ? "de" : "en";
                    File.WriteAllText(Path.Combine(tmp, Bauer.Merkzettel), new JavaScriptSerializer().Serialize(j));
                    var p = Bauer.Lies(tmp)
                        ?? throw new InvalidOperationException(
                            T.X("Diese Datei kann ich nicht lesen: ", "I cannot read this file: ") + werte
                        );
                    T.Deutsch = p.Deutsch;
                    v = Bauer.Vorlage(p.Vorlage);
                    w = Bauer.Vorgaben(v);
                    foreach (var e in p.Werte.Einzeln)
                        w[e.Key] = e.Value;
                    foreach (var l in p.Werte.Listen)
                        w.Listen[l.Key] = l.Value;
                }
                finally
                {
                    Directory.Delete(tmp, true);
                }
            }
            else if (beispiel != null)
            {
                var x = Beispiele().FirstOrDefault(y => y.Id == beispiel)
                    ?? throw new ArgumentException(T.X("Dieses Beispiel gibt es nicht: ", "There is no such example: ") + beispiel);
                v = Bauer.Vorlage(x.Vorlage);
                w = x.Werte;
            }
            else
            {
                v = Bauer.Vorlage(vorlage);
                w = Bauer.Vorgaben(v);
                if (felder.Count == 0)
                {
                    Felder(v, aus);
                    return 0;
                }
            }
            var alle = v.AlleFelder().ToList();
            foreach (var f in felder)
            {
                var feld = alle.FirstOrDefault(x => x.Id == f.Key)
                    ?? throw new ArgumentException(
                        T.X("Dieses Feld kennt die Vorlage nicht: ", "The template has no such field: ") + f.Key
                    );
                if (feld.Art != Feldart.Liste)
                {
                    w[f.Key] = f.Value;
                    continue;
                }
                var z = Bauer.NeueZeile(feld);
                var teile = f.Value.Split('|');
                for (int i = 0; i < teile.Length && i < feld.Unterfelder.Length; i++)
                    z[feld.Unterfelder[i].Id] = teile[i].Trim();
                w.Liste(f.Key).Add(z);
            }
            if (daten != null)
                daten.Eigene = Eigenstueck.Alle(ziel, spiel);
            if (v.Id == "gegenstand")
            {
                id = id ?? Bauer.Kennung(Bauer.Modname(v, w));
                Eigenstueck.Vergib(v, w, id, ziel, spiel);
            }
            var fertig = Bauer.Erzeuge(v, w, daten, T.Deutsch, id);
            string o = Bauer.Schreibe(ziel, v, w, fertig, T.Deutsch);
            aus.WriteLine(T.X("Mod gebaut: ", "Mod built: ") + o);
            foreach (var d in fertig.Dateien.Keys)
                aus.WriteLine("  " + d);
            if (fertig.Binaer.Count > 0)
                aus.WriteLine(
                    T.X("  und die Skripte fürs Questbuch (bin, scripts)", "  and the scripts for the quest book (bin, scripts)")
                );
            if (insSpiel)
                aus.WriteLine(
                    T.X("Ins Spiel kopiert: ", "Copied into the game: ")
                        + Spiel.Kopiere(
                            o,
                            spiel
                                ?? throw new ArgumentException(
                                    T.X("--ins-spiel braucht auch --spiel ORDNER.", "--ins-spiel needs --spiel FOLDER, too.")
                                )
                        )
                );
            if (zip != null)
            {
                Spiel.Packe(o, zip, T.Deutsch);
                aus.WriteLine("ZIP: " + Path.GetFullPath(zip));
            }
            return 0;
        }

        static List<Beispiel> Beispiele() => Beispiel.Alle();

        static void Felder(Vorlage v, TextWriter aus)
        {
            aus.WriteLine(v.Titel + ": " + v.Satz);
            void F(Feld f, string ein)
            {
                aus.WriteLine(
                    ein
                        + (ein == "  " ? "--" + f.Id : f.Id).PadRight(16)
                        + f.Name
                        + (f.Pflicht ? " *" : "")
                        + (f.Vorgabe != "" && f.Art != Feldart.Liste ? "  [" + f.Vorgabe + "]" : "")
                        + (
                            f.Art == Feldart.Auswahl && f.Auswahl.Count < 12
                                ? "  (" + string.Join(", ", f.Auswahl.Select(x => x.Key)) + ")"
                                : ""
                        )
                );
                if (f.Unterfelder != null)
                    foreach (var u in f.Unterfelder)
                        F(u, "      ");
            }
            foreach (var f in v.AlleFelder())
                F(f, "  ");
        }

        static int Suche(Spieldaten d, string s, TextWriter aus)
        {
            if (d == null)
                throw new ArgumentException(T.X("Zum Suchen brauche ich --spiel ORDNER.", "Searching needs --spiel FOLDER."));
            aus.WriteLine(T.X("Kreaturen", "Creatures"));
            foreach (var e in Spieldaten.Suche(d.Kreaturen, s, 15))
                aus.WriteLine("  " + e.Id.ToString().PadRight(7) + e.Name);
            aus.WriteLine(T.X("Gegenstände", "Items"));
            foreach (var e in Spieldaten.Suche(d.Gegenstaende, s, 15))
                aus.WriteLine(
                    "  "
                        + e.Id.ToString().PadRight(7)
                        + e.Name
                        + "  ("
                        + e.Art
                        + (e.Stufe > 0 ? T.X(", Stufe ", ", level ") + e.Stufe : "")
                        + ")"
                );
            aus.WriteLine(T.X("Texte", "Texts"));
            foreach (var t in d.SucheTexte(s, 15))
                aus.WriteLine(
                    "  " + (t.Nummer != null ? "n:" + t.Nummer : "k:" + t.Schluessel.ToString("x")).PadRight(13) + Lua.Kommentar(t.Text)
                );
            return 0;
        }
    }

    public sealed class ModLog : IBefehl
    {
        public string Name => "mod-log";
        public string Hilfe =>
            T.X(
                "Zeigt die Log-Zeilen eines Mods und erklärt Fehler: mod-log KENNUNG SPIELORDNER",
                "Shows the log lines of one mod and explains errors: mod-log ID GAME-FOLDER"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            if (a.Length < 2)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            string log = File.Exists(a[1]) ? a[1] : Protokoll.Pfad(a[1]),
                ordner = Directory.Exists(a[1]) ? Path.Combine(a[1], "mods", a[0])
                : a.Length > 2 ? a[2]
                : null;
            var l = Protokoll.Lies(log, a[0], ordner);
            if (l.Count == 0)
            {
                aus.WriteLine(T.X("Im Log steht nichts über diesen Mod.", "The log does not mention this mod."));
                return 0;
            }
            foreach (var z in l)
            {
                aus.WriteLine(
                    z.Zeit
                        + "  "
                        + (
                            z.Art == Meldungsart.Fehler ? "!! "
                            : z.Art == Meldungsart.Warnung ? "!  "
                            : "   "
                        )
                        + z.Text
                        + (z.Anzahl > 1 ? "  (" + z.Anzahl + "x)" : "")
                );
                if (z.Zeile > 0)
                    aus.WriteLine(
                        "             " + z.Datei + T.X(", Zeile ", ", line ") + z.Zeile + (z.Codezeile != null ? ":  " + z.Codezeile : "")
                    );
                if (z.Erklaerung != null)
                    aus.WriteLine("             -> " + z.Erklaerung);
            }
            return l.Any(z => z.Art == Meldungsart.Fehler) ? 1 : 0;
        }
    }
}
