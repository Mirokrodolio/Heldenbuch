using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Baukasten
{
    public static class Herkunft
    {
        public const string Vorsilbe = "_teil",
            Id = "_teilid",
            Von = "_teilvon",
            Ideen = "_teilideen",
            Abdruck = "_teilabdruck";

        public static bool Fremd(Werte w) => w[Abdruck] != "";

        public static List<string> IdeenVon(Werte w) =>
            w[Ideen].Split('\n').Select(Teilcode.Name).Where(n => n != "").Take(Teilcode.HoechstensNamen).ToList();

        public static string Reihe(IEnumerable<string> l, bool deutsch)
        {
            var a = l.ToArray();
            return a.Length < 2
                ? string.Concat(a)
                : string.Join(", ", a.Take(a.Length - 1)) + (deutsch ? " und " : " and ") + a[a.Length - 1];
        }

        public static string Ideenzeile(ICollection<string> ideen, bool deutsch) =>
            ideen.Count == 0 ? "" : (deutsch ? "nach einer Idee von " : "based on an idea by ") + Reihe(ideen, deutsch);

        public static string Autorzeile(Werte w, bool deutsch)
        {
            var n = w["autor"].Trim();
            if (n == "")
                n = deutsch ? "Unbekannt" : "Unknown";
            var i = Ideenzeile(IdeenVon(w), deutsch);
            return i == "" ? n : n + ", " + i;
        }

        public static Teilstueck Stueck(Bauer.Projekt p, params string[] orte)
        {
            var s = new Teilstueck
            {
                V = Bauer.Vorlage(p.Vorlage),
                W = p.Werte,
                Deutsch = p.Deutsch,
                Id = p.Werte[Id],
                Von = p.Werte["autor"],
                Ideen = IdeenVon(p.Werte),
            };
            foreach (var f in s.V.AlleFelder())
                if (f.Art != Feldart.Liste)
                {
                    if (!s.W.Einzeln.ContainsKey(f.Id))
                        s.W[f.Id] = f.Vorgabe;
                }
                else
                    foreach (var z in s.W.Liste(f.Id))
                    foreach (var u in f.Unterfelder)
                        if (!z.ContainsKey(u.Id))
                            z[u.Id] = u.Vorgabe;
            if (p.Vorlage == "gegenstand")
                return s;
            var nummern = Teilcode
                .Dinge(s)
                .Select(x => int.TryParse(x.Item2(null), out int n) && Eigenstueck.Eigen(n) ? n : 0)
                .Where(n => n > 0)
                .Distinct()
                .ToList();
            if (nummern.Count == 0)
                return s;
            var da = orte.Where(o => !string.IsNullOrEmpty(o)).SelectMany(Bauer.Projekte).Where(x => x.Vorlage == "gegenstand").ToList();
            foreach (var n in nummern)
                if (!s.Dabei.Any(x => Hat(x.W, n)) && da.FirstOrDefault(x => Hat(x.Werte, n)) is Bauer.Projekt q)
                {
                    var t = Stueck(q);
                    t.Ordner = q.Ordner;
                    s.Dabei.Add(t);
                }
            return s;
        }

        static bool Hat(Werte w, int nr) => w.Liste("teile").Any(z => z.TryGetValue("nr", out var s) && s == nr.ToString());

        public static bool Geaendert(Teilstueck s, Spieldaten d) => Fremd(s.W) && Teilcode.Abdruck(s, d) != s.W[Abdruck];

        public static bool BrauchtNamen(Teilstueck s, Spieldaten d) =>
            Fremd(s.W) ? Geaendert(s, d) : s.W["autor"].Trim() == "" || s.W[Id] == "" && Teilcode.Name(s.W["autor"]) == "";

        public static bool Vorbereiten(Teilstueck s, string ich, Spieldaten d)
        {
            var w = s.W;
            bool neu = false;
            ich = Teilcode.Name(ich);
            if (Fremd(w))
            {
                if (Geaendert(s, d))
                {
                    var ideen = IdeenVon(w);
                    ideen.Remove(ich);
                    if (w[Von] != "" && w[Von] != ich)
                    {
                        ideen.Remove(w[Von]);
                        ideen.Add(w[Von]);
                    }
                    while (ideen.Count > Teilcode.HoechstensNamen)
                        ideen.RemoveAt(1);
                    w[Ideen] = string.Join("\n", ideen);
                    w[Id] = Teilcode.NeueId();
                    w[Von] = "";
                    w[Abdruck] = "";
                    w["autor"] = ich;
                    neu = true;
                }
            }
            else
            {
                if (w[Id] == "")
                {
                    w[Id] = Teilcode.NeueId();
                    neu = true;
                }
                if (w["autor"].Trim() == "" && ich != "")
                {
                    w["autor"] = ich;
                    neu = true;
                }
            }
            s.Id = w[Id];
            s.Von = Teilcode.Name(Fremd(w) ? w[Von] : w["autor"]);
            s.Ideen = IdeenVon(w);
            return neu;
        }

        public static void Eintragen(Teilstueck s, Spieldaten d)
        {
            var w = s.W;
            w["autor"] = s.Von;
            w[Id] = s.Id;
            w[Von] = s.Von;
            w[Ideen] = string.Join("\n", s.Ideen);
            w[Abdruck] = Teilcode.Abdruck(s, d);
        }
    }
}
