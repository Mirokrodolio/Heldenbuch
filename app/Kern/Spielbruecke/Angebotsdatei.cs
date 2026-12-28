using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbruecke
{
    public sealed class Zweisprachig
    {
        public string De,
            En;

        public static Zweisprachig Aus(Func<string> f) => new Zweisprachig { De = T.In(true, f), En = T.In(false, f) };

        public Dictionary<string, object> Json(int max) =>
            new Dictionary<string, object> { ["de"] = Kuerzen(De, max), ["en"] = Kuerzen(En, max) };

        public static string Kuerzen(string s, int max)
        {
            s = Regex.Replace(s ?? "", @"[\x00-\x08\x0B-\x1F]", "").Trim();
            if (s.Length <= max)
                return s;
            int n = char.IsHighSurrogate(s[max - 2]) ? max - 2 : max - 1;
            return s.Substring(0, n) + "…";
        }
    }

    public sealed class Ergebnis
    {
        public DateTime Zeit;
        public bool Gut;
        public Zweisprachig Text;
    }

    public static class Angebotsdatei
    {
        public const string Name = "angebot.json";
        public const int Version = 1,
            HoechstensMods = 500,
            HoechstensWeisen = 60;

        public static string Pfad(string modOrdner) => Path.Combine(modOrdner, Name);

        internal static readonly DateTime Null = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long Unix(DateTime t) => (long)(t.ToUniversalTime() - Null).TotalSeconds;

        public static Dictionary<string, object> Bauen(Lage l, DateTime jetzt, Ergebnis e = null)
        {
            var mods = new List<object>();
            foreach (var id in l.Da.Select(m => m.Id).Union(l.Holbar.Keys).OrderBy(x => x, StringComparer.Ordinal))
            {
                var m = l.Da.FirstOrDefault(x => x.Id == id);
                if ((m ?? new ModInfo { Id = id }).Test)
                    continue;
                var h = l.Holen(id);
                var neuer = m == null || m.Kaputt ? h : l.Neuer(m);
                if (!ModInfo.IdGut(id))
                    continue;
                var schein = m
                    ?? new ModInfo
                    {
                        Id = id,
                        Name = h.Name ?? id,
                        Text = h.Beschreibung ?? "",
                    };
                var x1 = new Dictionary<string, object>
                {
                    ["id"] = id,
                    ["name"] = Zweisprachig.Aus(() => schein.Anzeigename).Json(80),
                    ["text"] = Zweisprachig.Aus(() => schein.Kurz).Json(600),
                    ["gruppe"] = ModTexte.Gruppe(id),
                    ["autor"] = Zweisprachig.Kuerzen(m?.Autor ?? h.Autor, 80),
                    ["da"] = m != null,
                };
                if (m != null)
                    x1["version"] = Zweisprachig.Kuerzen(m.Version, 40);
                if (m != null && m.Kaputt)
                    x1["kaputt"] = true;
                if (neuer != null)
                {
                    x1["neu"] = Zweisprachig.Kuerzen(neuer.Version, 40);
                    if (!string.IsNullOrWhiteSpace(neuer.Aenderungen))
                        x1["neues"] = Zweisprachig.Kuerzen(neuer.Aenderungen, 1500);
                }
                var b = (neuer?.Braucht ?? m?.Braucht ?? new List<string>()).Where(ModInfo.IdGut).Take(20).ToArray();
                if (b.Length > 0)
                    x1["braucht"] = b;
                mods.Add(x1);
                if (mods.Count >= HoechstensMods)
                    break;
            }
            var weisen = new List<object>();
            var de = Zweisprachig.Aus(() => string.Join("\0", l.Weisen().Select(w => w.Name + "\u0001" + w.Text)));
            string[] d = de.De.Split('\0'),
                en = de.En.Split('\0');
            int i = 0;
            foreach (var w in l.Weisen())
            {
                string[] p = d[i].Split('\u0001'),
                    q = en[i].Split('\u0001');
                i++;
                if (!ModInfo.IdGut(w.Id) || weisen.Count >= HoechstensWeisen)
                    continue;
                weisen.Add(
                    new Dictionary<string, object>
                    {
                        ["id"] = w.Id,
                        ["name"] = new Zweisprachig { De = p[0], En = q[0] }.Json(80),
                        ["text"] = new Zweisprachig { De = p[1], En = q[1] }.Json(300),
                        ["fest"] = w.Fest,
                        ["aktiv"] = w.Id == l.Aktiv,
                        ["mods"] = Spielweisen.Ziel(w, l.Da).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                        ["fehlt"] = Fehlt(w, l).ToArray(),
                    }
                );
            }
            var r = new Dictionary<string, object>
            {
                ["art"] = "ancaria-angebot",
                ["version"] = Version,
                ["zeit"] = Unix(jetzt),
                ["mods"] = mods,
                ["spielweisen"] = weisen,
            };
            if (e != null)
                r["ergebnis"] = new Dictionary<string, object>
                {
                    ["zeit"] = Unix(e.Zeit),
                    ["gut"] = e.Gut,
                    ["text"] = e.Text.Json(600),
                };
            return r;
        }

        public static List<string> Fehlt(Spielweise w, Lage l) =>
            Spielweisen
                .Fehlend(w, l.Da)
                .Where(id => ModInfo.IdGut(id) && (!w.Fest || !id.StartsWith("ancaria-") || l.Holbar.ContainsKey(id)))
                .ToList();

        public static void Schreiben(string modOrdner, Dictionary<string, object> inhalt)
        {
            var p = Pfad(modOrdner);
            if (!inhalt.ContainsKey("ergebnis") && File.Exists(p))
                try
                {
                    if (Js.Lesen(Dateien.TextLesen(p)).Tafel("ergebnis") is Dictionary<string, object> alt)
                        inhalt["ergebnis"] = alt;
                }
                catch (Exception e)
                    when (e is IOException
                        || e is UnauthorizedAccessException
                        || e is ArgumentException
                        || e is FormatException
                        || e is InvalidOperationException
                    ) { }
            Dateien.Schreiben(p, Js.Schreiben(inhalt));
        }
    }
}
