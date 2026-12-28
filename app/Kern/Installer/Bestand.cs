using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class Vermerk
    {
        public string Id { get; set; }
        public string Art { get; set; }
        public string Name { get; set; }
        public string Version { get; set; }
        public string AngebotVersion { get; set; }
        public string Quelle { get; set; }
        public string PaketUrl { get; set; }
        public string PaketSha { get; set; }
        public string Zeit { get; set; }
        public string Ordner { get; set; }
        public string Autor { get; set; }

        public Dictionary<string, string> Dateien { get; set; } = Neu();

        public List<string> Originale { get; set; } = new List<string>();

        public Dictionary<string, string> Unter { get; set; } = Neu();

        public static Dictionary<string, string> Neu(IDictionary<string, string> von = null)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (von != null)
                foreach (var x in von)
                    d[x.Key] = x.Value;
            return d;
        }

        [System.Web.Script.Serialization.ScriptIgnore]
        public PaketArt PaketArt => Enum.TryParse(Art, out PaketArt a) ? a : PaketArt.Unbekannt;
    }

    public sealed class Stueck
    {
        public string Id,
            Name,
            Version,
            Ordner,
            Autor = "";
        public PaketArt Art;
        public ModInfo Mod;

        public Vermerk Vermerk;

        public Vermerk Verwalter;
        public Vermerk Gilt => Vermerk ?? Verwalter;

        public string Vergleich => Vermerk?.AngebotVersion ?? Version;
        public string Herkunft =>
            Vermerk != null ? T.X("von der Zentrale eingebaut", "installed by this program")
            : Verwalter != null ? T.X("vom Gear Mod Manager eingebaut", "installed by Gear Mod Manager")
            : T.X("von Hand eingebaut", "installed by hand");
    }

    public sealed class DeutscheTexte
    {
        public const string Gear = "_gear";
        readonly Dictionary<string, KeyValuePair<string, string>> d = new Dictionary<string, KeyValuePair<string, string>>(
            StringComparer.OrdinalIgnoreCase
        );
        readonly string ort;

        DeutscheTexte(string spiel)
        {
            ort = Vorgang.Ort(spiel, "Ancaria-Werkstatt/sprache");
        }

        public static DeutscheTexte Lesen(string spiel)
        {
            var r = new DeutscheTexte(spiel);
            var p = Path.Combine(r.ort, "stand.json");
            if (File.Exists(p))
                try
                {
                    foreach (
                        var x in new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 64 << 20 }.Deserialize<
                            List<Dictionary<string, object>>
                        >(Dateien.TextLesen(p)) ?? new List<Dictionary<string, object>>()
                    )
                        if (
                            x.TryGetValue("Mod", out var m)
                            && x.TryGetValue("Name", out var n)
                            && x.TryGetValue("Vorher", out var v)
                            && x.TryGetValue("Nachher", out var h)
                            && m is string
                            && n is string
                            && v is string
                            && h is string
                        )
                            r.d[m + "/" + n] = new KeyValuePair<string, string>(
                                ((string)v).ToLowerInvariant(),
                                ((string)h).ToLowerInvariant()
                            );
                }
                catch (Exception e)
                    when (e is IOException || e is ArgumentException || e is InvalidOperationException || e is UnauthorizedAccessException)
                { }
            return r;
        }

        public string Eigentlich(string ordner, string datei, string sha) =>
            d.TryGetValue(ordner + "/" + datei, out var x) && x.Value == sha ? x.Key : sha;

        public string Original(string ordner, string datei, string sha)
        {
            if (!d.TryGetValue(ordner + "/" + datei, out var x) || x.Value != sha)
                return null;
            var p = Path.Combine(ort, "sicherung", ordner, datei.Replace('/', '\\'));
            return File.Exists(p) && Bestand.Sha(p) == x.Key ? p : null;
        }

        public bool Aktiv(string spiel, string ordner) =>
            d.Any(x =>
                x.Key.StartsWith(ordner + "/", StringComparison.OrdinalIgnoreCase)
                && Bestand.Sha(ordner == Gear ? Path.Combine(spiel, "SacredGear.dll") : Vorgang.Ort(spiel, "mods/" + x.Key))
                    == x.Value.Value
            );
    }

    public sealed class Bestand
    {
        public int Fassung { get; set; } = 1;
        public Dictionary<string, Vermerk> Eintraege { get; set; } = new Dictionary<string, Vermerk>();

        public Dictionary<string, Vermerk> Alte { get; set; } = new Dictionary<string, Vermerk>();

        public static string Klarname(string id) =>
            id == Bild ? "SacredBild"
            : id == Gear ? "Sacred Gear"
            : ModTexte.Name(id) ?? id;

        public const string Datei = "Ancaria-Werkstatt/installer/stand.json",
            Zweitdatei = "Ancaria-Rueckweg/stand.json",
            Verwalterdatei = "mods/sacred-mod-manager.json",
            Bild = "sacred-bild",
            Gear = "sacred-gear";

        public static Bestand Lesen(string spiel)
        {
            foreach (var d in new[] { Datei, Zweitdatei })
            {
                var p = Vorgang.Ort(spiel, d);
                if (!File.Exists(p))
                    continue;
                try
                {
                    var b = Js.Als<Bestand>(Dateien.TextLesen(p));
                    if (b != null)
                    {
                        b.Eintraege = Rein(b.Eintraege);
                        b.Alte = Rein(b.Alte);
                        return b;
                    }
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is FormatException)
                {
                    try
                    {
                        if (Directory.GetFiles(Path.GetDirectoryName(p), Path.GetFileName(p) + ".kaputt-*").Length == 0)
                            File.Copy(p, p + ".kaputt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                    }
                    catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
                }
            }
            return new Bestand();
        }

        static Dictionary<string, Vermerk> Rein(Dictionary<string, Vermerk> d)
        {
            d = d ?? new Dictionary<string, Vermerk>();
            foreach (var k in d.Where(x => x.Value?.Id == null).Select(x => x.Key).ToList())
                d.Remove(k);
            foreach (var v in d.Values)
            {
                v.Dateien = Vermerk.Neu(v.Dateien);
                v.Unter = Vermerk.Neu(v.Unter);
                v.Originale = v.Originale ?? new List<string>();
            }
            return d;
        }

        public List<Stueck> Alles(string spiel, IEnumerable<ModInfo> mods = null)
        {
            var l = new List<Stueck>();
            var vw = VerwalterLesen(spiel);
            foreach (var m in mods ?? ModListe.VomSpiel(spiel))
            {
                var s = new Stueck
                {
                    Id = m.Id,
                    Name = m.Anzeigename,
                    Version = m.Version,
                    Ordner = m.Ordner,
                    Art = PaketArt.GearMod,
                    Mod = m,
                    Autor = m.Autor,
                };
                if (
                    Eintraege.TryGetValue(m.Id, out var e)
                    && e.PaketArt == PaketArt.GearMod
                    && e.Version == m.Version
                    && string.Equals(e.Ordner, m.Ordner, StringComparison.OrdinalIgnoreCase)
                )
                    s.Vermerk = e;
                if (
                    vw.TryGetValue(m.Id, out var v)
                    && v.PaketArt == PaketArt.GearMod
                    && v.Version == m.Version
                    && string.Equals(v.Ordner, m.Ordner, StringComparison.OrdinalIgnoreCase)
                )
                    s.Verwalter = v;
                l.Add(s);
            }
            var i = Spiel.Info(spiel);
            void Dll(string id, string name, string version)
            {
                if (version == null)
                    return;
                var s = new Stueck
                {
                    Id = id,
                    Name = name,
                    Version = version,
                    Art = PaketArt.Erweiterung,
                    Autor = "kirides",
                };
                if (Eintraege.TryGetValue(id, out var e) && ModListe.Vergleiche(e.Version, version) == 0)
                    s.Vermerk = e;
                if (vw.TryGetValue(id, out var v) && ModListe.Vergleiche(v.Version, version) == 0)
                    s.Verwalter = v;
                l.Add(s);
            }
            Dll(Bild, "SacredBild", i.Bild);
            Dll(Gear, "Sacred Gear", i.Gear);
            foreach (
                var e in Eintraege.Values.Where(e =>
                    e.PaketArt != PaketArt.GearMod
                    && e.Id != Bild
                    && e.Id != Gear
                    && e.Dateien.Keys.Any(d => File.Exists(Vorgang.Ort(spiel, d)))
                )
            )
                l.Add(
                    new Stueck
                    {
                        Id = e.Id,
                        Name = e.Name ?? e.Id,
                        Version = e.Version,
                        Art = e.PaketArt,
                        Autor = e.Autor ?? "",
                        Vermerk = e,
                    }
                );
            return l;
        }

        public static Dictionary<string, Vermerk> VerwalterLesen(string spiel)
        {
            var r = new Dictionary<string, Vermerk>();
            var w = VerwalterRoh(spiel);
            foreach (var x in w.Tafel("mods") ?? new Dictionary<string, object>())
                if (x.Value is Dictionary<string, object> e)
                {
                    string S(string n) => e.TryGetValue(n, out var v) ? v as string : null;
                    var art = (S("kind") ?? "mod").ToLowerInvariant();
                    if (art == "tool")
                        continue;
                    var o = S("folder") ?? x.Key;
                    r[x.Key] = new Vermerk
                    {
                        Id = x.Key,
                        Art = (art == "plugin" ? PaketArt.Erweiterung : PaketArt.GearMod).ToString(),
                        Version = S("version") ?? "",
                        Quelle = S("indexUrl"),
                        PaketUrl = S("packageUrl"),
                        Zeit = S("installedAt"),
                        Ordner = o,
                        Dateien = (e.Tafel("files") ?? new Dictionary<string, object>())
                            .Where(f => f.Value is string)
                            .GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
                            .ToDictionary(f => f.Key, f => ((string)f.First().Value).ToLowerInvariant(), StringComparer.OrdinalIgnoreCase),
                        Originale = e.Liste("replaced").OfType<string>().ToList(),
                    };
                }
            return r;
        }

        static Dictionary<string, object> VerwalterRoh(string spiel)
        {
            var p = Vorgang.Ort(spiel, Verwalterdatei);
            if (File.Exists(p))
                try
                {
                    return Js.Lesen(Dateien.TextLesen(p));
                }
                catch (Exception e)
                    when (e is IOException
                        || e is ArgumentException
                        || e is FormatException
                        || e is InvalidOperationException
                        || e is UnauthorizedAccessException
                    ) { }
            return null;
        }

        public static string VerwalterText(string spiel, IDictionary<string, Vermerk> neu)
        {
            var w = VerwalterRoh(spiel);
            var m = w.Tafel("mods");
            bool etwas = false;
            if (m == null)
                return null;
            foreach (var x in neu)
            {
                if (!(m.TryGetValue(x.Key, out var o) && o is Dictionary<string, object> e))
                    continue;
                etwas = true;
                if (x.Value == null)
                {
                    m.Remove(x.Key);
                    continue;
                }
                e["version"] = x.Value.Version;
                if (x.Value.PaketUrl != null)
                    e["packageUrl"] = x.Value.PaketUrl;
                e["installedAt"] = DateTime.UtcNow.ToString("o");
                e["files"] = x.Value.Dateien.ToDictionary(f => f.Key, f => (object)f.Value);
            }
            return etwas ? Huebsch(Js.Schreiben(w)) : null;
        }

        public static Func<string, string, string> VerwalterOriginal = (id, datei) =>
        {
            var h = Environment.GetEnvironmentVariable("SACRED_MODMANAGER_HOME");
            return Path.Combine(
                string.IsNullOrWhiteSpace(h)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SacredModManager")
                    : Path.Combine(h, "data"),
                "backups",
                "items",
                id,
                "originals",
                datei.Replace('/', '\\')
            );
        };

        public string AlsText() => Huebsch(Js.Schreiben(this));

        static string Huebsch(string j)
        {
            var s = new System.Text.StringBuilder(j.Length * 2);
            int t = 0;
            bool text = false;
            for (int i = 0; i < j.Length; i++)
            {
                char c = j[i];
                if (text)
                {
                    s.Append(c);
                    if (c == '\\')
                        s.Append(j[++i]);
                    else if (c == '"')
                        text = false;
                    continue;
                }
                if (c == '"')
                {
                    text = true;
                    s.Append(c);
                }
                else if (c == '{' || c == '[')
                {
                    if (i + 1 < j.Length && (j[i + 1] == '}' || j[i + 1] == ']'))
                    {
                        s.Append(c).Append(j[++i]);
                        continue;
                    }
                    t++;
                    s.Append(c).Append('\n').Append(' ', t * 2);
                }
                else if (c == '}' || c == ']')
                {
                    t--;
                    s.Append('\n').Append(' ', t * 2).Append(c);
                }
                else if (c == ',')
                    s.Append(",\n").Append(' ', t * 2);
                else if (c == ':')
                    s.Append(": ");
                else
                    s.Append(c);
            }
            return s.Append('\n').ToString();
        }

        public static string Sha(string datei)
        {
            if (!File.Exists(datei))
                return "";
            using (var f = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var s = System.Security.Cryptography.SHA256.Create())
                return string.Concat(s.ComputeHash(f).Select(b => b.ToString("x2")));
        }

        public static bool IstEigenes(string p) =>
            p.StartsWith("saves/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("save/", StringComparison.OrdinalIgnoreCase)
            || p.Equals("config.lua", StringComparison.OrdinalIgnoreCase)
            || !p.Contains("/") && p.EndsWith(".json", StringComparison.OrdinalIgnoreCase);

        public static bool IstCode(string p) =>
            !p.Equals("config.lua", StringComparison.OrdinalIgnoreCase)
            && Regex.IsMatch(p, @"\.(lua|rml|rcss|md|tga|png|jpg|dds|ttf|otf|gpak|wav|ogg)\z", RegexOptions.IgnoreCase);

        static string Name(string s) => string.Concat((s ?? "x").Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_'));

        public static string Platz(string spiel, string id, string version)
        {
            for (var t = DateTime.Now; ; t = t.AddSeconds(1))
            {
                var p =
                    Vorgang.Rueckweg
                    + "/"
                    + (version == null ? "entfernt " + id + " " : id + " " + (Name(version) is var n && n.Length > 0 ? n : "x") + " ")
                    + t.ToString("yyyy-MM-dd_HH-mm-ss");
                if (!Directory.Exists(Vorgang.Ort(spiel, p)))
                    return p;
            }
        }
    }
}
