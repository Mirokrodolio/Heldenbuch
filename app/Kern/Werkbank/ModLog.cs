using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Werkbank
{
    public enum LogArt
    {
        Ausgabe,
        Geladen,
        Entladen,
        Hinweis,
        Fehler,
        NeuerStart,
    }

    public sealed class LogEintrag
    {
        public LogArt Art;
        public TimeSpan Zeit;
        public string Text = "",
            Version;

        public string Datei;
        public int Zeile;
        public List<string> Mehr = new List<string>();

        public string Klartext => Art == LogArt.Fehler || Art == LogArt.Hinweis ? LuaFehler.Erklaeren(Text) : null;
    }

    public sealed class ModLog
    {
        static readonly Regex Kopf = new Regex(@"^(\d\d):(\d\d):(\d\d)\.(\d\d\d) \[ *\d+\] (.*)$"),
            Stelle = new Regex(@"([^\s:""'<>]+\.lua):(\d+):");
        readonly string pfad,
            id,
            ordner;
        long stand;
        string kopf;
        byte[] rest = new byte[0];
        LogEintrag letzter;
        bool vomMod;

        public ModLog(string pfad, string id, string ordner)
        {
            this.pfad = pfad;
            this.id = id;
            this.ordner = ordner;
        }

        public List<LogEintrag> Neues()
        {
            var raus = new List<LogEintrag>();
            byte[] d;
            try
            {
                if (!File.Exists(pfad))
                    return raus;
                using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var k0 = new byte[60];
                    int kn = f.Read(k0, 0, k0.Length);
                    var kopfNeu = Encoding.ASCII.GetString(k0, 0, kn);
                    if (kn < k0.Length && stand == 0)
                        return raus;
                    if (stand > 0 && (f.Length < stand || kopfNeu != kopf))
                    {
                        stand = 0;
                        rest = new byte[0];
                        letzter = null;
                        vomMod = false;
                        raus.Add(
                            new LogEintrag
                            {
                                Art = LogArt.NeuerStart,
                                Zeit = DateTime.Now.TimeOfDay,
                                Text = T.X("Das Spiel wurde neu gestartet.", "The game was started again."),
                            }
                        );
                    }
                    kopf = kopfNeu;
                    if (f.Length <= stand)
                        return raus;
                    f.Position = stand;
                    d = new byte[Math.Min(f.Length - stand, 8 << 20)];
                    int n = 0,
                        k;
                    while (n < d.Length && (k = f.Read(d, n, d.Length - n)) > 0)
                        n += k;
                    if (n != d.Length)
                        Array.Resize(ref d, n);
                    stand += n;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return raus;
            }

            var alles = rest.Concat(d).ToArray();
            int ende = Array.LastIndexOf(alles, (byte)10) + 1;
            rest = alles.Skip(ende).ToArray();
            foreach (var z in Encoding.UTF8.GetString(alles, 0, ende).Split('\n'))
            {
                var e = Zeile(z.TrimEnd('\r'));
                if (e != null)
                    raus.Add(e);
            }
            return raus;
        }

        public DateTime? Beginn
        {
            get
            {
                var m = Kopf.Match((kopf ?? "").Split('\n')[0].TrimEnd('\r').PadRight(60));
                if (!m.Success)
                    return null;
                try
                {
                    var z = File.GetLastWriteTime(pfad);
                    var b =
                        z.Date
                        + new TimeSpan(
                            0,
                            int.Parse(m.Groups[1].Value),
                            int.Parse(m.Groups[2].Value),
                            int.Parse(m.Groups[3].Value),
                            int.Parse(m.Groups[4].Value)
                        );
                    return b > z ? b.AddDays(-1) : b;
                }
                catch (IOException)
                {
                    return null;
                }
            }
        }

        LogEintrag Zeile(string z)
        {
            var m = Kopf.Match(z);
            if (!m.Success)
            {
                if (vomMod && letzter != null && z.Trim().Length > 0 && letzter.Mehr.Count < 40)
                {
                    letzter.Mehr.Add(z.Trim());
                    if (letzter.Datei == null && letzter.Art == LogArt.Fehler)
                        Ort(letzter, z);
                }
                return null;
            }
            var t = m.Groups[5].Value;
            var e = Deuten(t);
            vomMod = e != null;
            if (e == null)
                return null;
            e.Zeit = new TimeSpan(
                0,
                int.Parse(m.Groups[1].Value),
                int.Parse(m.Groups[2].Value),
                int.Parse(m.Groups[3].Value),
                int.Parse(m.Groups[4].Value)
            );
            if (e.Art == LogArt.Fehler)
                Ort(e, e.Text);
            return letzter = e;
        }

        LogEintrag Deuten(string t)
        {
            string N(string vor) => t.StartsWith(vor, StringComparison.Ordinal) ? t.Substring(vor.Length) : null;
            var r = N("[" + id + "] ");
            if (r != null)
                return new LogEintrag
                {
                    Art = Regex.IsMatch(r, @"^error in |^\d+ errors: | failed: ") ? LogArt.Fehler : LogArt.Ausgabe,
                    Text = r,
                };
            if ((r = N("mods\\" + ordner + ": ")) != null)
                return new LogEintrag { Art = LogArt.Fehler, Text = r };
            if ((r = N("mod " + id)) == null || r.Length == 0 || r[0] != ' ' && r[0] != ':')
                return null;
            r = r.TrimStart(':', ' ');
            if (r == "unloaded")
                return new LogEintrag { Art = LogArt.Entladen, Text = T.X("Aus dem Spiel genommen", "Taken out of the game") };
            var g = Regex.Match(r, @"^(.*) loaded \(mods\\.*\)$");
            if (g.Success)
                return new LogEintrag
                {
                    Art = LogArt.Geladen,
                    Version = g.Groups[1].Value,
                    Text = T.X("Geladen, Version ", "Loaded, version ") + g.Groups[1].Value,
                };
            if (
                r.StartsWith("(mods\\", StringComparison.Ordinal) && r.EndsWith("is disabled", StringComparison.Ordinal)
                || r.StartsWith("not in -gear-mods", StringComparison.Ordinal)
            )
                return new LogEintrag { Art = LogArt.Hinweis, Text = T.X("Beim Start ausgeschaltet", "Switched off at start") };
            return new LogEintrag
            {
                Art = Regex.IsMatch(r, @"\.lua:\d+:|failed|missing|not installed|same id|circular|no source|cannot")
                    ? LogArt.Fehler
                    : LogArt.Hinweis,
                Text = r,
            };
        }

        void Ort(LogEintrag e, string t)
        {
            foreach (Match m in Stelle.Matches(t))
            {
                var p = m.Groups[1].Value.Replace('\\', '/');
                if (!p.StartsWith(ordner + "/", StringComparison.OrdinalIgnoreCase))
                    continue;
                e.Datei = p.Substring(ordner.Length + 1);
                e.Zeile = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                return;
            }
        }

        public static string Kern(string t)
        {
            var m = Regex.Match(t, @"\.lua:\d+: (.*)$");
            return m.Success ? m.Groups[1].Value : t;
        }
    }

    public static class LuaFehler
    {
        sealed class R
        {
            public Regex M;
            public string D,
                E;
        }

        static readonly List<R> Regeln = new List<R>();

        static void X(string muster, string de, string en) =>
            Regeln.Add(
                new R
                {
                    M = new Regex(muster, RegexOptions.CultureInvariant),
                    D = de,
                    E = en,
                }
            );

        static LuaFehler()
        {
            X(
                @"'(?<a>[^']+)' expected \(to close '(?<b>[^']+)' at line (?<z>\d+)\) near '?<eof>'?",
                "Am Ende der Datei fehlt „{a}“. Es gehört zu „{b}“ in Zeile {z}.",
                "“{a}” is missing at the end of the file. It belongs to “{b}” in line {z}."
            );
            X(
                @"'}' expected \(to close '\{' at line (?<z>\d+)\) near '(?<n>[^']*)'",
                "Vor „{n}“ fehlt ein Komma, oder die Klammer aus Zeile {z} ist nicht geschlossen.",
                "A comma is missing before “{n}”, or the bracket from line {z} is not closed."
            );
            X(
                @"'(?<a>[^']+)' expected \(to close '(?<b>[^']+)' at line (?<z>\d+)\) near '(?<n>[^']*)'",
                "Vor „{n}“ fehlt „{a}“. Es gehört zu „{b}“ in Zeile {z}.",
                "“{a}” is missing before “{n}”. It belongs to “{b}” in line {z}."
            );
            X(@"'(?<a>[^']+)' expected near '(?<n>[^']*)'", "Vor „{n}“ fehlt „{a}“.", "“{a}” is missing before “{n}”.");
            X(
                @"unexpected symbol near '?<eof>'?",
                "Die Datei hört mitten in einem Befehl auf.",
                "The file ends in the middle of a statement."
            );
            X(
                @"unexpected symbol near '(?<n>[^']*)'",
                "„{n}“ passt hier nicht hin. Oft steckt der Tippfehler in der Zeile davor.",
                "“{n}” does not belong here. Often the typo is in the line above."
            );
            X(
                @"unfinished (long )?string",
                "Ein Text hat vorn ein Anführungszeichen, aber hinten keins.",
                "A text has an opening quote but no closing one."
            );
            X(
                @"'=' expected|syntax error near",
                "Lua versteht diese Zeile nicht. Prüf Klammern, Kommas und Gleichheitszeichen.",
                "Lua does not understand this line. Check brackets, commas and equal signs."
            );
            X(
                @"attempt to index a nil value",
                "Hier wird etwas benutzt, das es gerade nicht gibt (nil). Prüf vorher, ob es da ist.",
                "Something is used here that does not exist right now (nil). Check for it first."
            );
            X(
                @"attempt to index (global|local|field|upvalue|method) '(?<n>[^']+)' \(a nil value\)",
                "„{n}“ ist hier leer (nil). Prüf die Schreibweise oder frag vorher: if {n} then …",
                "“{n}” is empty (nil) here. Check the spelling, or ask first: if {n} then …"
            );
            X(
                @"attempt to call (global|local|field|upvalue|method) '(?<n>[^']+)' \(a nil value\)",
                "Den Befehl „{n}“ gibt es nicht. Prüf die Schreibweise.",
                "There is no command “{n}”. Check the spelling."
            );
            X(
                @"attempt to call a nil value",
                "Hier wird ein Befehl aufgerufen, den es nicht gibt. Prüf die Schreibweise.",
                "A command is called here that does not exist. Check the spelling."
            );
            X(
                @"attempt to perform arithmetic on (\w+ '(?<n>[^']+)'|a \w+ value)",
                "Hier wird gerechnet, aber {n} ist keine Zahl.",
                "This is a calculation, but {n} is not a number."
            );
            X(
                @"attempt to concatenate (\w+ '(?<n>[^']+)'|a \w+ value)",
                "Hier werden Texte verbunden, aber {n} ist kein Text. tostring(…) hilft.",
                "Texts are joined here, but {n} is not a text. tostring(…) helps."
            );
            X(
                @"attempt to compare",
                "Hier werden zwei Dinge verglichen, die nicht zusammenpassen, zum Beispiel Zahl und Text.",
                "Two things are compared here that do not go together, for example a number and a text."
            );
            X(
                @"bad argument #(?<z>\d+) to '(?<n>[^']+)' \((?<w>[^)]*)\)",
                "Der {z}. Wert in {n}(…) passt nicht: {w}.",
                "Value {z} in {n}(…) does not fit: {w}."
            );
            X(
                @"module (?<n>\S+) not found",
                "Die Datei „{n}.lua“ fehlt im Mod-Ordner.",
                "The file “{n}.lua” is missing in the mod folder."
            );
            X(
                @"declares no setting ""(?<n>[^""]+)""",
                "Die Einstellung „{n}“ steht nicht in mod.lua unter settings.",
                "The setting “{n}” is not listed in mod.lua under settings."
            );
            X(
                @"declares no key ""(?<n>[^""]+)""",
                "Die Taste „{n}“ steht nicht in mod.lua unter keys.",
                "The key “{n}” is not listed in mod.lua under keys."
            );
            X(
                @"^\d+ errors: the mod is switched off",
                "Zu viele Fehler hintereinander: Das Spiel hat den Mod abgeschaltet. Mit F11 aus und wieder an startet er neu.",
                "Too many errors in a row: the game switched the mod off. Press F11 and switch it off and on to start it again."
            );
            X(
                @"main\.lua failed: the mod is switched off",
                "Der Mod konnte nicht starten. Der Grund steht in der Meldung davor.",
                "The mod could not start. The reason is in the message before."
            );
            X(
                @"requires (?<n>\S+), which is not installed",
                "Dieser Mod braucht den Mod „{n}“, und der fehlt.",
                "This mod needs the mod “{n}”, which is missing."
            );
            X(
                @"requirement (?<n>\S+) failed",
                "Ein Mod, den dieser braucht, startet nicht: {n}.",
                "A mod this one needs does not start: {n}."
            );
            X(
                @"the same id as mods\\(?<n>[^:]+)",
                "Zwei Ordner haben dieselbe Kennung. Das Spiel nimmt nur den Ordner „{n}“.",
                "Two folders have the same id. The game only uses the folder “{n}”."
            );
            X(
                @"mod\.lua: version must be a string",
                "Die Version muss in Anführungszeichen stehen: version = '1.0.0'.",
                "The version must be in quotes: version = '1.0.0'."
            );
            X(
                @"mod\.lua: id must be",
                "Die Kennung darf nur aus Buchstaben, Ziffern, _ und - bestehen.",
                "The id may only use letters, digits, _ and -."
            );
            X(
                @"mod\.lua must return a table",
                "mod.lua muss mit return { … } eine Liste zurückgeben.",
                "mod.lua must give back a list with return { … }."
            );
        }

        public static string Erklaeren(string t)
        {
            foreach (var r in Regeln)
            {
                var m = r.M.Match(t ?? "");
                if (!m.Success)
                    continue;
                return Regex.Replace(T.X(r.D, r.E), @"\{(\w)\}", x =>
                {
                    var g = m.Groups[x.Groups[1].Value];
                    return g.Success ? g.Value : T.X("etwas", "something");
                });
            }
            return null;
        }
    }
}
