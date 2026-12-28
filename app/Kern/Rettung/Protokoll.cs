using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Rettung
{
    public enum FehlerArt
    {
        Laden,
        Abgeschaltet,
        Fehler,
        Bedarf,
    }

    public sealed class ModFehler
    {
        public string Id { get; set; }
        public FehlerArt Art { get; set; }
        public int Zahl { get; set; }
        public string Roh { get; set; } = "";

        public bool Schwer => Art != FehlerArt.Fehler;

        public string Satz(string name) =>
            Art == FehlerArt.Laden ? T.X("„" + name + "“ lässt sich nicht starten.", "“" + name + "” does not start.")
            : Art == FehlerArt.Bedarf
                ? T.X(
                    "„" + name + "“ startet nicht, weil ein anderer Mod fehlt.",
                    "“" + name + "” does not start because another mod is missing."
                )
            : Art == FehlerArt.Abgeschaltet
                ? T.X(
                    "„" + name + "“ machte so viele Fehler, dass er abgeschaltet wurde.",
                    "“" + name + "” made so many errors that it was switched off."
                )
            : Zahl == 1 ? T.X("„" + name + "“ meldete einen Fehler.", "“" + name + "” reported an error.")
            : T.X("„" + name + "“ meldete " + Zahl + " Fehler.", "“" + name + "” reported " + Zahl + " errors.");
    }

    public static class Protokoll
    {
        static readonly Regex Zeit = new Regex(@"^\d\d:\d\d:\d\d\.\d{3} \[\s*\d+\] ");

        public static List<ModFehler> Fehler(string text)
        {
            var l = new List<ModFehler>();
            void Dazu(string id, FehlerArt art, string roh)
            {
                if (id == "gear-mods" || id == "ancaria-probelauf")
                    return;
                var f = l.FirstOrDefault(x => x.Id == id);
                if (f == null)
                    l.Add(
                        f = new ModFehler
                        {
                            Id = id,
                            Art = art,
                            Roh = roh,
                        }
                    );
                f.Zahl++;
                if (art < f.Art)
                    f.Art = art;
                if (f.Roh.Length == 0)
                    f.Roh = roh;
            }
            foreach (var roh in (text ?? "").Split('\n'))
            {
                if (!Zeit.IsMatch(roh))
                    continue;
                var z = Zeit.Replace(roh.TrimEnd('\r'), "");
                Match m;
                if ((m = Regex.Match(z, @"^\[([\w-]+)\] error in ([^:]+): (.*)$")).Success)
                    Dazu(m.Groups[1].Value, FehlerArt.Fehler, m.Groups[3].Value);
                else if ((m = Regex.Match(z, @"^\[([\w-]+)\] \d+ errors: the mod is switched off")).Success)
                {
                    Dazu(m.Groups[1].Value, FehlerArt.Abgeschaltet, "");
                    l.First(f => f.Id == m.Groups[1].Value).Zahl--;
                }
                else if ((m = Regex.Match(z, @"^mod ([\w-]+): main\.lua failed")).Success)
                {
                    Dazu(m.Groups[1].Value, FehlerArt.Laden, "");
                    l.First(f => f.Id == m.Groups[1].Value).Zahl--;
                }
                else if ((m = Regex.Match(z, @"^mod ([\w-]+) requires ([\w-]+), which is not installed")).Success)
                    Dazu(m.Groups[1].Value, FehlerArt.Bedarf, m.Groups[2].Value);
                else if (
                    (
                        m = Regex.Match(
                            z,
                            @"^mod ([\w-]+): (?!not in -gear-mods|requirement |circular|config\.lua ignored)(.*:\d+: .*|cannot .*|no source.*)$"
                        )
                    ).Success
                )
                    Dazu(m.Groups[1].Value, FehlerArt.Laden, m.Groups[2].Value);
                else if ((m = Regex.Match(z, @"^mods\\([^\\:]+): (.*)$")).Success)
                    Dazu(m.Groups[1].Value, FehlerArt.Laden, m.Groups[2].Value);
            }
            return l.OrderBy(f => f.Art).ThenByDescending(f => f.Zahl).ToList();
        }

        public static List<string> Geladen(string text) =>
            Regex
                .Matches(text ?? "", @"(?m)\] mod ([\w-]+) \S+ loaded \(mods\\")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .Where(x => x != "gear-mods" && x != "ancaria-probelauf")
                .ToList();

        public static string Absturz(string text)
        {
            var m = Regex.Match(text ?? "", @"CRASH: exception ([0-9a-f]{8}) at (\S+)");
            return m.Success ? m.Groups[2].Value : null;
        }

        public static string Lesen(string pfad)
        {
            try
            {
                return File.Exists(pfad) ? Dateien.TextLesen(pfad) : "";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "";
            }
        }

        public static string Kurz(string roh, int n = 160)
        {
            roh = Regex.Replace(roh ?? "", @"\s+", " ").Trim();
            return roh.Length <= n ? roh : roh.Substring(0, n) + "…";
        }
    }
}
