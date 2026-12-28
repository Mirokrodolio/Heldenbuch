using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Ancaria.Kern.Baukasten
{
    static class Platzvorlage
    {
        public const string Id = "aufstellen",
            Liste = "figuren";
        public const int Hoechstens = 60;
        public static readonly string[] Arten = { "figur", "gegner", "haendler", "schmied", "kampfkunst" };
        static readonly Dictionary<string, string> Lua_ = new Dictionary<string, string>
        {
            ["figur"] = "figure",
            ["gegner"] = "enemy",
            ["haendler"] = "trader",
            ["schmied"] = "smith",
            ["kampfkunst"] = "master",
        };

        public static Vorlage Neu() =>
            new Vorlage
            {
                Id = Id,
                Gruppe = "leute",
                Bild = Id,
                Titel = T.X("Figuren aufstellen", "Place figures"),
                Lua = PlatzLua.Aufstellen,
                Satz = T.X(
                    "Stell Figuren, Gegner und Händler dahin, wo du sie haben willst. Am schnellsten geht das mit der Maus im Spiel.",
                    "Put figures, enemies and merchants where you want them. The quickest way is with the mouse in the game."
                ),
                Ergebnis = T.X(
                    "Sieh dich um: Alles steht so da, wie du es aufgestellt hast.",
                    "Look around: everything stands the way you placed it."
                ),
                Felder = new[]
                {
                    Feld.L(
                        Liste,
                        T.X("Wer steht wo?", "Who stands where?"),
                        "",
                        T.X("Figur", "Figure"),
                        Hoechstens,
                        Feld.T("id", "", "", "", 12),
                        Feld.W(
                            "art",
                            T.X("Was ist das?", "What is it?"),
                            "",
                            "figur",
                            "figur",
                            T.X("Figur", "Figure"),
                            "gegner",
                            T.X("Gegner", "Enemy"),
                            "haendler",
                            T.X("Händler", "Merchant"),
                            "schmied",
                            T.X("Schmied", "Blacksmith"),
                            "kampfkunst",
                            T.X("Kombomeister", "Combo master")
                        ),
                        Feld.K("kreatur", T.X("Aussehen", "Look"), "", 0, Vorlagen.Leute.Concat(Vorlagen.Gegner).ToArray()),
                        Feld.T("name", T.X("Name", "Name"), T.X("Leer: so heißt sie im Spiel.", "Empty: its name in the game."), "", 40),
                        Feld.O("ort", T.X("Ort", "Place"), T.X("Klick die Stelle auf der Karte an.", "Click the spot on the map.")),
                        Feld.W(
                            "richtung",
                            T.X("Blick", "Facing"),
                            "",
                            "0",
                            "0",
                            T.X("zu dir", "towards you"),
                            "1",
                            T.X("nach links vorn", "front left"),
                            "2",
                            T.X("nach links", "left"),
                            "3",
                            T.X("nach links hinten", "back left"),
                            "4",
                            T.X("von dir weg", "away from you"),
                            "5",
                            T.X("nach rechts hinten", "back right"),
                            "6",
                            T.X("nach rechts", "right"),
                            "7",
                            T.X("nach rechts vorn", "front right")
                        ),
                        Feld.M(
                                "spruch",
                                T.X("Was sagt sie?", "What do they say?"),
                                T.X(
                                    "Erscheint, wenn man sie anklickt. Darf leer bleiben.",
                                    "Appears when they are clicked. May stay empty."
                                ),
                                "",
                                400
                            )
                            .NurBei("figur"),
                        Feld.Z("stufe", T.X("Stufe", "Level"), T.X("0 = so stark wie dein Held", "0 = as strong as your hero"), 0, 0, 250)
                            .NurBei("gegner"),
                        Feld.W(
                                "staerke",
                                T.X("Stärke", "Strength"),
                                T.X(
                                    "Schwach: halbes Leben. Stark: doppelt. Sehr stark: fünffach.",
                                    "Weak: half the health. Strong: twice. Mighty: five times."
                                ),
                                "normal",
                                "schwach",
                                T.X("schwach", "weak"),
                                "normal",
                                T.X("normal", "normal"),
                                "stark",
                                T.X("stark", "strong"),
                                "riese",
                                T.X("sehr stark", "mighty")
                            )
                            .NurBei("gegner"),
                        Feld.W(
                                "verhalten",
                                T.X("Wann greift er an?", "When does it attack?"),
                                "",
                                "wacht",
                                "wacht",
                                T.X("wenn dein Held nahe kommt", "when your hero comes close"),
                                "jagt",
                                T.X("sofort, schon von Weitem", "at once, from far away")
                            )
                            .NurBei("gegner"),
                        Feld.Z(
                                "wieder",
                                T.X("Kommt wieder nach", "Comes back after"),
                                T.X("Minuten, 0 = nie", "Minutes, 0 = never"),
                                0,
                                0,
                                600
                            )
                            .NurBei("gegner"),
                        Feld.T(
                            "weg",
                            T.X("Laufweg", "Route"),
                            T.X("Den setzt du im Spiel mit der Maus.", "You set it in the game with the mouse."),
                            "",
                            300
                        ),
                        Feld.W(
                            "wegart",
                            T.X("So läuft sie", "How they go"),
                            "",
                            "kreis",
                            "kreis",
                            T.X("im Kreis", "in a circle"),
                            "rueck",
                            T.X("hin und zurück", "back and forth")
                        ),
                        Feld.W("gang", T.X("Tempo", "Pace"), "", "gehen", "gehen", T.X("gehen", "walk"), "rennen", T.X("rennen", "run")),
                        Feld.Z(
                            "pause",
                            T.X("Pause an jedem Punkt", "Break at every point"),
                            T.X("Sekunden, 0 = keine", "Seconds, 0 = none"),
                            0,
                            0,
                            60
                        )
                    ),
                },
                Fuellen = b =>
                {
                    var l = b.W.Liste(Liste);
                    string S(Dictionary<string, string> z, string f) => z.TryGetValue(f, out var s) ? (s ?? "").Trim() : "";
                    int Zahl(Dictionary<string, string> z, string f) => int.TryParse(S(z, f), out int n) ? n : 0;
                    var ids = Kennungen(l);
                    int i = 0;
                    var zeilen = new List<string>();
                    foreach (var z in l)
                    {
                        var o = Ort.Lies(S(z, "ort"))
                            ?? throw new InvalidOperationException(b.X("Der Ort fehlt.", "The place is missing."));
                        var art = S(z, "art");
                        var s = new StringBuilder(
                            "{id = "
                                + Lua.Str(ids[i++])
                                + ", kind = '"
                                + (Lua_.TryGetValue(art, out var k) ? k : "figure")
                                + "', type = "
                                + Bau.Nr(S(z, "kreatur"))
                        );
                        s.Append(", x = " + o.X + ", y = " + o.Y + ", layer = " + o.Ebene + ", facing = " + Zahl(z, "richtung") % 8);
                        if (art == "gegner")
                        {
                            s.Append(", level = " + Zahl(z, "stufe"));
                            if (Kraft.TryGetValue(S(z, "staerke"), out var kraft))
                                s.Append(", strength = '" + kraft + "'");
                            if (S(z, "verhalten") == "jagt")
                                s.Append(", hunts = true");
                            if (Zahl(z, "wieder") > 0)
                                s.Append(", returns = " + Zahl(z, "wieder"));
                        }
                        var weg = Weg(S(z, "weg"));
                        if (weg.Count > 0)
                        {
                            s.Append(",\n    route = {" + string.Join(", ", weg.Select(p => "{" + p[0] + ", " + p[1] + "}")) + "}");
                            if (S(z, "wegart") == "rueck")
                                s.Append(", back = true");
                            if (S(z, "gang") == "rennen")
                                s.Append(", run = true");
                            if (Zahl(z, "pause") > 0)
                                s.Append(", pause = " + Zahl(z, "pause"));
                        }
                        if (S(z, "name") != "")
                            s.Append(", name = " + Lua.Str(S(z, "name")));
                        if (art == "figur" && S(z, "spruch") != "")
                            s.Append(",\n    says = " + Lua.Str(S(z, "spruch")));
                        zeilen.Add(s + "},    -- " + Lua.Kommentar(b.KreaturName(S(z, "kreatur"))));
                    }
                    b.E["figuren"] = string.Join("\n", zeilen);
                    b.Wenn("gegner", l.Any(z => S(z, "art") == "gegner"));
                    b.Wenn("weg", l.Any(z => Weg(S(z, "weg")).Count > 0));
                    b.Wenn("staerke", l.Any(z => S(z, "art") == "gegner" && Kraft.ContainsKey(S(z, "staerke"))));
                    b.E["tschuess"] = Lua.Str(b.X("Leb wohl", "Farewell"));
                    b.E["kopf"] =
                        b.X("Aufgestellt: ", "Placed: ")
                        + b.X(l.Count == 1 ? "eine Figur" : l.Count + " Figuren", l.Count == 1 ? "one figure" : l.Count + " figures");
                    b.Dateien["schnellladen.lua"] = Beigabe("schnellladen.lua");
                    b.Dateien["leben.lua"] = Beigabe("leben.lua");
                },
            };

        public static Ort Anfang(Werte w)
        {
            var o = w.Listen.TryGetValue(Liste, out var l) && l.Count > 0 && l[0].TryGetValue("ort", out var s) ? Ort.Lies(s) : null;
            if (o != null)
            {
                o.X += 130;
                o.Y += 130;
            }
            return o;
        }

        public static List<string> Kennungen(List<Dictionary<string, string>> l)
        {
            var r = new List<string>();
            var da = new HashSet<string>();
            int n = 0;
            foreach (var z in l)
            {
                var s = z.TryGetValue("id", out var i) ? i ?? "" : "";
                if (!GuteKennung(s) || da.Contains(s))
                    do s = "h" + ++n;
                    while (da.Contains(s) || l.Any(x => x.TryGetValue("id", out var y) && y == s));
                da.Add(s);
                r.Add(s);
            }
            return r;
        }

        public static bool GuteKennung(string s) =>
            s.Length > 0
            && s.Length <= 12
            && s.All(c => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_' || c == '-');

        static readonly Dictionary<string, string> Kraft = new Dictionary<string, string>
        {
            ["schwach"] = "weak",
            ["stark"] = "strong",
            ["riese"] = "mighty",
        };
        public const int Punkte = 12;
        public static readonly string[] Staerken = { "schwach", "normal", "stark", "riese" };

        public static List<int[]> Weg(string s) =>
            (s ?? "")
                .Split(',')
                .Select(p => p.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                .Where(p =>
                    p.Length == 2
                    && int.TryParse(p[0], out int x)
                    && int.TryParse(p[1], out int y)
                    && x > 0
                    && y > 0
                    && x <= 400000
                    && y <= 400000
                )
                .Select(p => new[] { int.Parse(p[0]), int.Parse(p[1]) })
                .Take(Punkte)
                .ToList();

        public static string Weg(IEnumerable<int[]> w) => string.Join(", ", w.Select(p => p[0] + " " + p[1]));

        public static void AusAlt(Werte w)
        {
            var u = Neu().Felder[0].Unterfelder;
            foreach (var z in w.Liste(Liste))
            foreach (var f in u)
                if (!z.ContainsKey(f.Id))
                    z[f.Id] = f.Vorgabe;
        }

        static string Beigabe(string name)
        {
            using (var s = typeof(Platzvorlage).Assembly.GetManifestResourceStream("baukasten/" + name))
            using (var r = new StreamReader(s, Encoding.UTF8))
                return r.ReadToEnd().Replace("\r\n", "\n");
        }

        internal static string Schnellladen() => Beigabe("schnellladen.lua");
    }
}
