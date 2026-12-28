using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Chronik
{
    public sealed class Heldenbuch
    {
        public string Held,
            Klasse,
            Titel,
            Datum,
            Schluss;
        public DateTime Stand;
        public int Kapitel;
        public string LetztesKapitel,
            LetzterAbsatz;
        public string Json;
    }

    public static class Chronikbuch
    {
        public static string Ordner(string spiel) => Path.Combine(spiel, "mods", "ancaria-chronik");

        public static string Seite(string spiel) => Path.Combine(Ordner(spiel), "Chronik.html");

        static string Datendatei(string spiel) => Path.Combine(Ordner(spiel), "chronik-daten.txt");

        public static bool Installiert(string spiel) => spiel != null && File.Exists(Seite(spiel));

        public static List<Heldenbuch> Lesen(string spiel)
        {
            var r = new List<Heldenbuch>();
            if (spiel == null || !File.Exists(Datendatei(spiel)))
                return r;
            var js = new JavaScriptSerializer { MaxJsonLength = 64 << 20 };
            foreach (var z in File.ReadAllLines(Datendatei(spiel), Encoding.UTF8))
            {
                var m = Regex.Match(z, "^CHRONIKEN\\[\"(?:[^\"\\\\]|\\\\.)*\"\\] = (\\{.*\\});$");
                if (!m.Success)
                    continue;
                Dictionary<string, object> d;
                try
                {
                    d = js.DeserializeObject(m.Groups[1].Value) as Dictionary<string, object>;
                }
                catch (ArgumentException)
                {
                    continue;
                }
                if (d == null)
                    continue;
                string S(IDictionary<string, object> q, string k) => q.TryGetValue(k, out var w) ? w as string ?? "" : "";
                var kap = (d.TryGetValue("kapitel", out var kw) ? kw as object[] : null)?.OfType<Dictionary<string, object>>().ToList()
                    ?? new List<Dictionary<string, object>>();
                var letztes = kap.LastOrDefault();
                var abs = letztes != null && letztes.TryGetValue("absaetze", out var aw) ? aw as object[] : null;
                double t =
                    d.TryGetValue("stand", out var st) && st != null
                        ? Convert.ToDouble(st, System.Globalization.CultureInfo.InvariantCulture)
                        : 0;
                r.Add(
                    new Heldenbuch
                    {
                        Held = S(d, "held"),
                        Klasse = S(d, "klasse"),
                        Titel = S(d, "titel"),
                        Datum = S(d, "datum"),
                        Schluss = S(d, "schluss"),
                        Stand = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(t).ToLocalTime(),
                        Kapitel = kap.Count,
                        LetztesKapitel = letztes == null ? "" : S(letztes, "name"),
                        LetzterAbsatz = abs == null || abs.Length == 0 ? "" : abs[abs.Length - 1] as string ?? "",
                        Json = m.Groups[1].Value,
                    }
                );
            }
            return r.OrderByDescending(b => b.Stand).ToList();
        }

        public static string Einzeln(string spiel, Heldenbuch b)
        {
            const string marke = "<script src=\"chronik-daten.txt\" charset=\"utf-8\"></script>";
            var html = File.ReadAllText(Seite(spiel), Encoding.UTF8);
            int i = html.IndexOf(marke, StringComparison.Ordinal);
            if (i < 0)
                throw new InvalidDataException(
                    T.X(
                        "Die Vorlage Chronik.html ist verändert. Bitte den Mod „Heldenchronik“ neu einspielen.",
                        "The template Chronik.html was changed. Please install the mod \"Hero's Chronicle\" again."
                    )
                );

            var daten =
                "<script>window.EINZELN = true; CHRONIKEN.held = "
                + b.Json.Replace("<", "\\u003c").Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029")
                + ";</script>";
            return html.Substring(0, i) + daten + html.Substring(i + marke.Length);
        }

        public static string Dateiname(Heldenbuch b)
        {
            var n = new string((b.Titel ?? "Chronik").Where(c => Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0).ToArray()).Trim(
                ' ',
                '.'
            );
            return (n.Length == 0 ? "Chronik" : n) + ".html";
        }

        public static void Schreiben(string spiel, Heldenbuch b, string ziel) =>
            File.WriteAllText(ziel, Einzeln(spiel, b), new UTF8Encoding(false));
    }

    public sealed class ChronikBefehl : IBefehl
    {
        public string Name => "chronik";
        public string Hilfe =>
            T.X(
                "Heldenchroniken auflisten oder als einzelne Webseite schreiben: chronik SPIELORDNER [HELD ZIEL.html]",
                "List hero's chronicles or write one as a single web page: chronik GAMEFOLDER [HERO TARGET.html]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            if (a.Length != 1 && a.Length != 3)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (!Chronikbuch.Installiert(a[0]))
            {
                aus.WriteLine(
                    T.X(
                        "In diesem Ordner ist der Mod „Heldenchronik“ nicht installiert.",
                        "The mod \"Hero's Chronicle\" is not installed in this folder."
                    )
                );
                return 1;
            }
            var alle = Chronikbuch.Lesen(a[0]);
            if (a.Length == 1)
            {
                foreach (var b in alle)
                    aus.WriteLine(
                        b.Held
                            + " ("
                            + b.Klasse
                            + "), "
                            + b.Kapitel
                            + T.X(" Kapitel, zuletzt: ", b.Kapitel == 1 ? " chapter, latest: " : " chapters, latest: ")
                            + b.LetztesKapitel
                    );
                if (alle.Count == 0)
                    aus.WriteLine(
                        T.X(
                            "Noch keine Chronik. Sie entsteht beim ersten Speichern im Spiel.",
                            "No chronicle yet. It is written with the first save in the game."
                        )
                    );
                return 0;
            }
            var h = alle.FirstOrDefault(b => string.Equals(b.Held, a[1], StringComparison.CurrentCultureIgnoreCase));
            if (h == null)
            {
                aus.WriteLine(T.X("Diesen Helden gibt es in keiner Chronik: ", "No chronicle has this hero: ") + a[1]);
                return 1;
            }
            Chronikbuch.Schreiben(a[0], h, a[2]);
            aus.WriteLine(T.X("Geschrieben: ", "Written: ") + a[2]);
            return 0;
        }
    }
}
