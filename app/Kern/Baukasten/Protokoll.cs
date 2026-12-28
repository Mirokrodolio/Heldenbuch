using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Baukasten
{
    public enum Meldungsart
    {
        Info,
        Gut,
        Warnung,
        Fehler,
    }

    public sealed class Logzeile
    {
        public string Zeit,
            Text,
            Erklaerung,
            Datei,
            Codezeile;
        public int Zeile,
            Anzahl = 1;
        public Meldungsart Art;
    }

    public static class Protokoll
    {
        public static string Pfad(string spiel) => Path.Combine(spiel, "SacredGear.log");

        public static List<Logzeile> Lies(string log, string id, string modordner = null)
        {
            if (!File.Exists(log))
                return new List<Logzeile>();
            string[] roh;
            using (var s = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var r = new StreamReader(s, Encoding.UTF8))
                roh = r.ReadToEnd().Replace("\r\n", "\n").Split('\n');
            return Filter(roh, id, modordner);
        }

        public static List<Logzeile> Filter(IEnumerable<string> roh, string id, string modordner = null)
        {
            var aus = new List<Logzeile>();
            string q = Regex.Escape(id);
            bool meine = false;
            var gehoert = new Regex(
                @"^(\[" + q + @"\]|mod " + q + @"[ :]|mods\\" + q + @":|mod \S+ in mods\\" + q + @":|Overlay: (mod )?" + q + @":)",
                RegexOptions.IgnoreCase
            );
            foreach (var z in roh)
            {
                var m = Regex.Match(z, @"^(\d\d:\d\d:\d\d)\.\d+ \[\s*\d+\] (.*)$");
                if (!m.Success)
                {
                    if (meine && aus.Count > 0 && aus[aus.Count - 1].Zeile == 0)
                        Stelle(aus[aus.Count - 1], z, id);
                    continue;
                }
                string t = m.Groups[2].Value;
                meine = gehoert.IsMatch(t);
                if (!meine || t.EndsWith("not in -gear-mods: skipped"))
                {
                    meine = false;
                    continue;
                }
                var l = Deute(t, id);
                l.Zeit = m.Groups[1].Value;
                Stelle(l, t, id);
                var gleich = aus.LastOrDefault();
                if (gleich != null && gleich.Text == l.Text && gleich.Art == l.Art)
                {
                    gleich.Anzahl++;
                    gleich.Zeit = l.Zeit;
                    continue;
                }
                aus.Add(l);
            }
            foreach (var l in aus)
                if (l.Zeile > 0 && l.Datei != null && modordner != null)
                {
                    string f = Path.Combine(modordner, l.Datei);
                    if (File.Exists(f))
                        l.Codezeile = File.ReadLines(f).Skip(l.Zeile - 1).FirstOrDefault()?.Trim();
                }
            return aus;
        }

        static void Stelle(Logzeile l, string t, string id)
        {
            if (l.Art != Meldungsart.Fehler || l.Zeile != 0)
                return;
            var m = Regex.Match(t, Regex.Escape(id) + @"\\([\w\-.\\]+?\.\w+):(\d+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                l.Datei = m.Groups[1].Value;
                l.Zeile = int.Parse(m.Groups[2].Value);
            }
        }

        static Logzeile Deute(string t, string id)
        {
            var l = new Logzeile { Text = t };
            Match m;
            string X(string de, string en) => T.X(de, en);
            if ((m = Regex.Match(t, @"^mod \S+ (\S+) loaded \(")).Success)
            {
                l.Art = Meldungsart.Gut;
                l.Text = X("Geladen, Version ", "Loaded, version ") + m.Groups[1].Value;
                return l;
            }
            if (Regex.IsMatch(t, @"^mod \S+ unloaded"))
            {
                l.Text = X("Ausgeschaltet", "Switched off");
                return l;
            }
            if ((m = Regex.Match(t, @"requires (\S+), which is not installed")).Success)
                return F(
                    l,
                    X(
                        "Dieser Mod braucht den Mod „" + m.Groups[1].Value + "“. Der fehlt im Ordner mods.",
                        "This mod needs the mod “" + m.Groups[1].Value + "”, which is missing in the folder mods."
                    )
                );
            if ((m = Regex.Match(t, @"requirement (\S+) failed")).Success)
                return F(
                    l,
                    X(
                        "Der Mod „" + m.Groups[1].Value + "“, den dieser hier braucht, läuft selbst nicht.",
                        "The mod “" + m.Groups[1].Value + "”, which this one needs, does not run itself."
                    )
                );
            if (Regex.IsMatch(t, @"the same id as mods\\"))
                return F(
                    l,
                    X(
                        "Zwei Ordner haben dieselbe Kennung (id in mod.lua). Nur einer davon läuft.",
                        "Two folders use the same id (in mod.lua). Only one of them runs."
                    )
                );
            if (Regex.IsMatch(t, @"\) is disabled$"))
            {
                l.Art = Meldungsart.Warnung;
                l.Erklaerung = X(
                    "In mod.lua steht enabled = false. Schalte ihn mit F11 ein.",
                    "mod.lua says enabled = false. Switch it on with F11."
                );
                return l;
            }
            if (Regex.IsMatch(t, @"cannot read the file$"))
                return F(l, X("Die Datei main.lua fehlt im Mod-Ordner.", "The file main.lua is missing in the mod folder."));
            if (Regex.IsMatch(t, @"main\.lua failed: the mod is switched off"))
                return F(
                    l,
                    X(
                        "Weil main.lua einen Fehler hatte, ist der Mod jetzt aus. Die Zeile darüber sagt, wo.",
                        "main.lua had an error, so the mod is off now. The line above says where."
                    )
                );
            if ((m = Regex.Match(t, @"(\d+) errors: the mod is switched off")).Success)
            {
                l.Text = m.Value;
                return F(
                    l,
                    X(
                        "Nach "
                            + m.Groups[1].Value
                            + " Fehlern hat das Spiel den Mod abgeschaltet. Behebe den Fehler darüber und schalte ihn mit F11 wieder ein.",
                        "After "
                            + m.Groups[1].Value
                            + " errors the game switched the mod off. Fix the error above and switch it on again with F11."
                    )
                );
            }
            if (Regex.IsMatch(t, @"^Overlay: .*not applied"))
                return F(
                    l,
                    t.Contains("size or crc32")
                        ? X(
                            "Die Textdatei deines Spiels ist eine andere als die, für die der Mod gemacht ist. Erzeuge den Mod im Baukasten neu, mit deinem Spielordner.",
                            "The text file of your game is not the one the mod was made for. Build the mod again with your own game folder."
                        )
                        : X("Eine Spieldatei konnte nicht ergänzt werden.", "A file of the game could not be patched.")
                );
            if ((m = Regex.Match(t, @"^Overlay: \S+: patched (\S+)")).Success)
            {
                l.Art = Meldungsart.Gut;
                l.Text = X("Neue Texte eingesetzt in ", "New texts put into ") + m.Groups[1].Value;
                return l;
            }
            if (Regex.IsMatch(t, @"^Overlay: "))
                return l;
            if ((m = Regex.Match(t, @"^\[[^\]]+\] spawned (\S+) \(type (\d+)\) as \d+ at (\d+),(\d+)")).Success)
            {
                l.Text =
                    X("In die Welt gesetzt: ", "Put into the world: ")
                    + m.Groups[1].Value
                    + X(" (Nummer ", " (number ")
                    + m.Groups[2].Value
                    + X(") bei ", ") at ")
                    + m.Groups[3].Value
                    + ", "
                    + m.Groups[4].Value;
                return l;
            }
            bool fehler =
                Regex.IsMatch(t, @"error in |\.lua:\d+: |failed: ")
                && !Regex.IsMatch(t, @"^\[[^\]]+\] (?!error in |npc |gear\.|mods page |\S+ failed: |\S+ cannot be)");
            if (!fehler)
            {
                l.Text = Regex.Replace(t, @"^\[[^\]]+\] ", "");
                if (Regex.IsMatch(l.Text, @"^npc \S+: .*(no |not |failed)"))
                    l.Art = Meldungsart.Warnung;
                return l;
            }
            l.Text = Regex.Replace(t, @"^(\[[^\]]+\]|mod \S+:|mods\\\S+:) ", "");
            if ((m = Regex.Match(t, @"attempt to index (?:local|global|field|upvalue|method) '([^']+)' \(a nil value\)")).Success)
                return F(
                    l,
                    X(
                        "„"
                            + m.Groups[1].Value
                            + "“ ist hier leer (nil). Entweder ist der Name falsch geschrieben, oder es gibt die Sache gerade nicht, zum Beispiel keinen Helden im Hauptmenü. Prüfe vorher mit: if "
                            + m.Groups[1].Value
                            + " then ... end",
                        "“"
                            + m.Groups[1].Value
                            + "” is empty (nil) here. Either the name is misspelt, or the thing does not exist right now, such as a hero in the main menu. Check first: if "
                            + m.Groups[1].Value
                            + " then ... end"
                    )
                );
            if (Regex.IsMatch(t, @"attempt to index a nil value"))
                return F(
                    l,
                    X(
                        "Das Ergebnis eines Aufrufs war leer (nil). Oft läuft der Code zu früh: Beim Laden gibt es noch keinen Helden. Warte auf das Ereignis session.start.",
                        "The result of a call was empty (nil). Often the code runs too early: there is no hero yet while loading. Wait for the event session.start."
                    )
                );
            if ((m = Regex.Match(t, @"attempt to call (?:local|global|field|upvalue|method) '([^']+)' \(a nil value\)")).Success)
                return F(
                    l,
                    X(
                        "Die Funktion „"
                            + m.Groups[1].Value
                            + "“ gibt es nicht. Meist ein Tippfehler, oder Punkt und Doppelpunkt sind vertauscht (hero:level(), aber gear.toast.show()).",
                        "There is no function “"
                            + m.Groups[1].Value
                            + "”. Usually a typo, or dot and colon are mixed up (hero:level(), but gear.toast.show())."
                    )
                );
            if (
                (
                    m = Regex.Match(t, @"attempt to \w+(?: \w+)? (?:local|global|field|upvalue|method) '([^']+)' \(a function value\)")
                ).Success
            )
                return F(
                    l,
                    X(
                        "„"
                            + m.Groups[1].Value
                            + "“ ist eine Funktion. Es fehlen die Klammern, bei Dingen aus der Welt auch der Doppelpunkt: hero:gold().",
                        "“"
                            + m.Groups[1].Value
                            + "” is a function. The brackets are missing, and for things of the world the colon, too: hero:gold()."
                    )
                );
            if (Regex.IsMatch(t, @"attempt to (perform arithmetic|compare|concatenate)"))
                return F(
                    l,
                    X(
                        "Hier wird mit etwas gerechnet, verglichen oder verkettet, das keine Zahl oder kein Text ist. Oft ist ein Wert leer (nil).",
                        "This line calculates, compares or joins something that is no number or text. Often a value is empty (nil)."
                    )
                );
            if ((m = Regex.Match(t, @"'([^']+)' expected \(to close '([^']+)' at line (\d+)\)")).Success)
                return F(
                    l,
                    X(
                        "Es fehlt ein „"
                            + m.Groups[1].Value
                            + "“. Es gehört zu dem „"
                            + m.Groups[2].Value
                            + "“ in Zeile "
                            + m.Groups[3].Value
                            + ". In Tabellen ist es oft nur ein vergessenes Komma.",
                        "A “"
                            + m.Groups[1].Value
                            + "” is missing. It belongs to the “"
                            + m.Groups[2].Value
                            + "” in line "
                            + m.Groups[3].Value
                            + ". In tables it is often just a forgotten comma."
                    )
                );
            if (Regex.IsMatch(t, @"'then' expected near '='"))
                return F(
                    l,
                    X(
                        "Zum Vergleichen braucht es zwei Gleichheitszeichen: if a == 5 then. Ein einzelnes = weist einen Wert zu.",
                        "Comparing needs two equals signs: if a == 5 then. A single = assigns a value."
                    )
                );
            if ((m = Regex.Match(t, @"'([^']+)' expected near '([^']+)'")).Success)
                return F(
                    l,
                    X(
                        "Vor „" + m.Groups[2].Value + "“ fehlt „" + m.Groups[1].Value + "“.",
                        "“" + m.Groups[1].Value + "” is missing before “" + m.Groups[2].Value + "”."
                    )
                );
            if (Regex.IsMatch(t, @"unfinished string"))
                return F(
                    l,
                    X(
                        "Ein Text wurde nicht geschlossen: Es fehlt das zweite Anführungszeichen.",
                        "A text was not closed: the second quote is missing."
                    )
                );
            if (Regex.IsMatch(t, @"unexpected symbol near '\)'"))
                return F(
                    l,
                    X(
                        "Hier geht eine Klammer zu, obwohl noch etwas offen ist. Oft fehlt weiter oben ein „end“: Jedes if, for, while und function braucht eins.",
                        "A bracket closes here while something is still open. Often an “end” is missing further up: every if, for, while and function needs one."
                    )
                );
            if (Regex.IsMatch(t, @"unexpected symbol|syntax error"))
                return F(
                    l,
                    X(
                        "An dieser Stelle versteht Lua den Code nicht. Schau auch in die Zeile davor.",
                        "Lua does not understand the code here. Look at the line before, too."
                    )
                );
            if ((m = Regex.Match(t, @"declares no (key|setting) ""([^""]+)""")).Success)
                return F(
                    l,
                    m.Groups[1].Value == "key"
                        ? X(
                            "Die Taste „" + m.Groups[2].Value + "“ steht nicht in mod.lua unter keys.",
                            "The key “" + m.Groups[2].Value + "” is not listed in mod.lua under keys."
                        )
                        : X(
                            "Die Einstellung „" + m.Groups[2].Value + "“ steht nicht in mod.lua unter settings.",
                            "The setting “" + m.Groups[2].Value + "” is not listed in mod.lua under settings."
                        )
                );
            if ((m = Regex.Match(t, @"module '([^']+)' not found|no file '?([^']+\.lua)")).Success)
                return F(
                    l,
                    X(
                        "Eine Datei, die mit require geladen werden soll, fehlt im Mod-Ordner.",
                        "A file that require should load is missing in the mod folder."
                    )
                );
            if ((m = Regex.Match(t, @"(?:kernel|gear\\?\w*|\w+)(?:\.lua)?:\d+: (.+)$")).Success && !t.Contains(id + "\\"))
                return F(
                    l,
                    X(
                        "Das Spiel hat den Aufruf abgelehnt: „"
                            + m.Groups[1].Value
                            + "“. Prüfe, was du in dieser Zeile in die Klammern geschrieben hast.",
                        "The game refused the call: “" + m.Groups[1].Value + "”. Check what you wrote between the brackets in this line."
                    )
                );
            return F(
                l,
                X(
                    "Für diese Meldung habe ich keine Erklärung. Datei und Zeile zeigen dir, wo du suchen musst.",
                    "I have no explanation for this message. File and line show you where to look."
                )
            );
        }

        static Logzeile F(Logzeile l, string e)
        {
            l.Art = Meldungsart.Fehler;
            l.Erklaerung = e;
            return l;
        }
    }
}
