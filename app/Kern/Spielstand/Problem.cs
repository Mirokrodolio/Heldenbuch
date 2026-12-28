using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Spielstand
{
    public sealed class Problem
    {
        public string Id = "",
            Beleg = "",
            Bugfix = "nein";
        public string Sicher = "";
        public string TitelDe,
            TitelEn,
            WasDe,
            WasEn,
            RatDe,
            RatEn,
            FixDe,
            FixEn,
            TippDe,
            TippEn,
            WoherDe,
            WoherEn;
        public readonly List<KeyValuePair<int, int>> Bereiche = new List<KeyValuePair<int, int>>();
        public string Titel => T.X(TitelDe, TitelEn);
        public string Was => T.X(WasDe, WasEn);
        public string Rat => T.X(RatDe, RatEn);
        public string Fixtext => T.X(FixDe, FixEn);
        public string Tipp => T.X(TippDe, TippEn);
        public string Bugfixtext =>
            Bugfix == "ja" ? T.X("Das Bugfix-Paket hilft", "The bugfix package helps")
            : Bugfix == "teils"
                ? T.X(
                    "Das Bugfix-Paket enthält eine Reparatur, sie ist aber noch wenig erprobt",
                    "The bugfix package contains a repair, but it has seen little testing"
                )
            : T.X("Das Bugfix-Paket hilft nicht", "The bugfix package does not help");
        public string Sicherheit =>
            WoherDe.Length > 0 ? T.X(WoherDe, WoherEn)
            : Sicher == "belegt" ? T.X("im Spiel nachgewiesen", "proven in the game")
            : Sicher == "code" ? T.X("beim Lesen des Spielcodes gefunden", "found by reading the game's code")
            : T.X("Berichte von Spielern, Ursache unbekannt", "reports by players, cause unknown");

        static List<Problem> quests,
            allgemein;
        public static List<Problem> Quests
        {
            get
            {
                Laden();
                return quests;
            }
        }

        public static Problem Allgemein(string id)
        {
            Laden();
            return allgemein.FirstOrDefault(p => p.Id == id);
        }

        static void Laden()
        {
            if (quests != null)
                return;
            using (var s = typeof(Problem).Assembly.GetManifestResourceStream("Ancaria.problemquests.json"))
            {
                if (s == null)
                {
                    allgemein = new List<Problem>();
                    quests = new List<Problem>();
                    return;
                }
                var d =
                    (Dictionary<string, object>)
                        new JavaScriptSerializer().DeserializeObject(new StreamReader(s, Encoding.UTF8).ReadToEnd());
                allgemein = Liste(d["allgemein"]);
                quests = Liste(d["probleme"]);
            }
        }

        static List<Problem> Liste(object o) => ((IEnumerable)o).Cast<Dictionary<string, object>>().Select(Lesen).ToList();

        static Problem Lesen(Dictionary<string, object> d)
        {
            string S(string n) => d.TryGetValue(n, out var v) ? v as string ?? "" : "";
            string P(string n, string s) =>
                d.TryGetValue(n, out var v) && v is Dictionary<string, object> k && k.TryGetValue(s, out var t) ? t as string ?? "" : "";
            var p = new Problem
            {
                Id = S("id"),
                Beleg = S("beleg"),
                Bugfix = S("bugfix"),
                Sicher = S("sicher"),
                TitelDe = P("titel", "de"),
                TitelEn = P("titel", "en"),
                WasDe = P("was", "de"),
                WasEn = P("was", "en"),
                RatDe = P("rat", "de"),
                RatEn = P("rat", "en"),
                FixDe = P("bugfixtext", "de"),
                FixEn = P("bugfixtext", "en"),
                TippDe = P("tipp", "de"),
                TippEn = P("tipp", "en"),
                WoherDe = P("woher", "de"),
                WoherEn = P("woher", "en"),
            };
            if (d.TryGetValue("quests", out var q))
                foreach (var n in (IEnumerable)q)
                    p.Bereiche.Add(new KeyValuePair<int, int>((int)n, (int)n));
            if (d.TryGetValue("bereiche", out var b))
                foreach (var r in (IEnumerable)b)
                {
                    var z = ((IEnumerable)r).Cast<object>().Select(Convert.ToInt32).ToArray();
                    p.Bereiche.Add(new KeyValuePair<int, int>(z[0], z[1]));
                }
            return p;
        }

        internal static void Zuordnen(Questbuch b)
        {
            foreach (var q in b.Quests)
            {
                var p = q.Problem = Quests.FirstOrDefault(x => (!q.FremderTitel || x.Id == "wuestenbuch") && Trifft(x, q.Nummer))
                    ?? Quests.FirstOrDefault(x => Trifft(x, q.Nummer));
                if (p?.Id == "wuestenbuch" && !q.ImBuch)
                    p = q.Problem = null;
                bool laeuft = q.Lage == Lage.Laeuft,
                    fertig = q.Lage == Lage.Erledigt || q.Lage == Lage.Gescheitert;
                if (p?.Id == "wuestenraetsel")
                {
                    var frei = b.Variable("FillEnabled_10260");
                    if (laeuft && frei == 0)
                    {
                        q.Befund = T.X(
                            "In diesem Spielstand hast du die richtige Vase schon gefunden. Bring dem Auftraggeber, was darin war.",
                            "In this save you have already found the right vase. Take what was in it to the person who gave you the task."
                        );
                        q.Rat = T.X(
                            "Hebe einen Spielstand von vor dem Rätsel auf, falls du einen hast. Der Schlüssel kann andere Quests blockieren, die stehen unter „Achtung“.",
                            "Keep a save from before the riddle if you have one. The key can block other quests, you find them under “Watch out”."
                        );
                    }
                    else if (laeuft && frei == 1)
                        q.Befund = T.X(
                            "In diesem Spielstand ist noch alles offen, du kannst das Rätsel lösen.",
                            "In this save everything is still open, you can solve the riddle."
                        );
                    else if (q.Lage == Lage.Gescheitert)
                    {
                        q.Befund = T.X("In diesem Spielstand ist die Quest verloren.", "In this save the quest is lost.");
                        q.Rat = T.X(
                            "Willst du es noch einmal versuchen, lade einen Spielstand von vor dem Rätsel.",
                            "If you want to try again, load a save from before the riddle."
                        );
                    }
                }
                else if (p?.Id == "schluessel" && !fertig)
                {
                    var r = b.Nr(10260);
                    bool geoeffnet =
                        r != null && (r.Lage == Lage.Erledigt || r.Lage == Lage.Laeuft && b.Variable("FillEnabled_10260") == 0);
                    if (geoeffnet)
                    {
                        q.Befund = T.X(
                            "In diesem Spielstand hast du den Schlüssel aus der Vase schon bekommen. Ohne Bugfix-Paket kann diese Quest deshalb hängen.",
                            "In this save you already have the key from the vase. Without the bugfix package this quest can therefore get stuck."
                        );
                        q.Ernst = q.Lage == Lage.Laeuft || q.Lage == Lage.Wartet;
                        q.Rat = T.X(
                            "Probier es mit dem Bugfix-Paket. Ohne das Paket hilft nur ein Spielstand, den du vor dem Rätsel in der Wüste gespeichert hast.",
                            "Try the bugfix package. Without it only a save from before you solved the desert riddle helps."
                        );
                    }
                    else if (laeuft)
                        q.Befund = T.X(
                            "In diesem Spielstand hast du die richtige Vase noch nicht geöffnet. Mach erst diese Quest fertig.",
                            "In this save you have not opened the right vase yet. Finish this quest first."
                        );
                }
                else if (p?.Id == "arena" && !fertig && b.Variable("2002") == 1 << 30 && (b.Variable("2002a") ?? 0) == 0)
                {
                    q.Befund = T.X(
                        "In diesem Spielstand ist es passiert: Der Kampf hat ohne die Quest begonnen.",
                        "It has happened in this save: the fight has started without the quest."
                    );
                    q.Ernst = true;
                    q.Rat = T.X(
                        "Probier es mit dem Bugfix-Paket, oder lade einen Spielstand von vor dem Kampf und sprich zuerst mit Vladimir.",
                        "Try the bugfix package, or load a save from before the fight and talk to Vladimir first."
                    );
                }
                else if (p?.Id == "gegnerpaar" && laeuft)
                {
                    int i = p.Bereiche.FindIndex(x => x.Key == q.Nummer);
                    var partner = b.Nr(p.Bereiche[i ^ 1].Key);
                    if (partner?.Lage == Lage.Laeuft)
                    {
                        q.Befund = T.X(
                            "In diesem Spielstand läuft auch „"
                                + partner.Titel
                                + "“. Es kann sein, dass nur eine der beiden Quests ihre Beute bekommt.",
                            "In this save “" + partner.Titel + "” is running too. Only one of the two quests may get its loot."
                        );
                        q.Ernst = true;
                        q.Rat = T.X(
                            "Speichere vor dem Kampf auf einen eigenen Platz. Fehlt danach die Beute, lade diesen Stand.",
                            "Save to a separate slot before the fight. If the loot is missing afterwards, load that save."
                        );
                    }
                }
                else if (p?.Id == "elemente" && laeuft && q.BuchVoll)
                {
                    q.Befund = T.X(
                        "Das Buch ist hier voll. Neue Hinweise erscheinen nicht mehr.",
                        "The book is full here. New hints no longer appear."
                    );
                    q.Ernst = true;
                }
                else if (p?.Id == "wuestenbuch" && q.FremderTitel)
                {
                    q.Befund = T.X(
                        "In diesem Spielstand ist es passiert: Der Eintrag trägt den Titel eines anderen Auftrags.",
                        "It has happened in this save: the entry carries the title of another task."
                    );
                    q.Ernst = true;
                }
                else if (p == null && q.BuchVoll && laeuft)
                    q.Befund = T.X(
                        "Der Eintrag im Questbuch ist voll. Neue Hinweise erscheinen dort nicht mehr.",
                        "The entry in the quest book is full. New hints no longer appear there."
                    );
            }
        }

        static bool Trifft(Problem p, int nr) => p.Bereiche.Any(r => nr >= r.Key && nr <= r.Value);

        public static bool Wichtig(Quest q) =>
            q.Problem != null
            && (
                q.Ernst
                || q.Lage == Lage.Laeuft
                    && q.Problem.Id != "leerezeile"
                    && q.Problem.Id != "wuestenbuch"
                    && q.Problem.Id != "gegnerpaar"
                    && q.Problem.Id != "zufallskette"
            );
    }
}
