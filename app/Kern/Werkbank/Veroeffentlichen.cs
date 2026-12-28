using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Werkbank
{
    public sealed class Auftrag
    {
        public string Ordner,
            Ziel,
            Netz,
            Sammlung,
            NeuDe,
            NeuEn,
            TextDe,
            TextEn,
            Spiel;
        public bool Ersetzen,
            Releases;
    }

    public sealed class Ausgabe
    {
        public ModPaket Paket;
        public string Zip,
            Sha256,
            Index,
            Anleitung,
            TextDe,
            TextEn,
            Link,
            Hochladen;
        public long Groesse;
        public int Versionen;
        public bool Erste;
        public List<string> Dateien = new List<string>();
    }

    public static class Veroeffentlicher
    {
        public const string IndexName = "mod-index.json";
        public static string Heim => Path.Combine(Path.GetDirectoryName(Ablage.Sicherungen), "Veroeffentlichen");
        public static string StandardZiel => Path.Combine(Heim, "Hochladen");

        public static string ListenAdresse(string netz)
        {
            var n = Netz(netz);
            if (n == null)
                return null;
            var g = GitHub(n);
            return g != null ? "https://raw.githubusercontent.com/" + g + "/HEAD/" + IndexName
                : n.EndsWith("/" + IndexName, StringComparison.OrdinalIgnoreCase) ? n
                : n + "/" + IndexName;
        }

        public static string Netz(string t)
        {
            t = (t ?? "").Trim().Trim('"').TrimEnd('/');
            if (t.Length == 0)
                return null;
            if (Regex.IsMatch(t, @"^[\w.\-]+/[\w.\-]+$") && !Regex.IsMatch(t, @"^(www\.)?github\.com/"))
                t = "github.com/" + t;
            if (!t.Contains("://"))
                t = "https://" + t;
            if (
                !Uri.TryCreate(t, UriKind.Absolute, out var u)
                || u.Scheme != "https" && !(u.Scheme == "http" && u.IsLoopback)
                || u.UserInfo.Length > 0
                || !u.IsLoopback && !u.Host.Contains(".")
            )
                return null;
            var g = GitHub(t);
            if (g != null)
                return "https://github.com/" + g;
            return u.Host.EndsWith("github.com", StringComparison.OrdinalIgnoreCase) ? null : t;
        }

        static string GitHub(string t)
        {
            var m = Regex.Match(t, @"^https://(?:www\.)?github\.com/([A-Za-z0-9_.\-]+)/([A-Za-z0-9_.\-]+)", RegexOptions.IgnoreCase);
            if (m.Success)
                return m.Groups[1].Value + "/" + Regex.Replace(m.Groups[2].Value, @"\.git$", "");
            m = Regex.Match(t, @"^https://raw\.githubusercontent\.com/([A-Za-z0-9_.\-]+)/([A-Za-z0-9_.\-]+)/", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value + "/" + m.Groups[2].Value : null;
        }

        public static Dictionary<string, object> Liste(string ziel)
        {
            var p = Path.Combine(ziel, IndexName);
            if (!File.Exists(p))
                return null;
            Dictionary<string, object> d;
            try
            {
                d = Js.Lesen(Dateien.TextLesen(p));
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                throw new HinweisFehler(
                    T.X(
                        "Die Liste mod-index.json in diesem Ordner ist beschädigt. Ich fasse sie nicht an. Hol dir die Fassung aus deinem Repo: ",
                        "The list mod-index.json in this folder is damaged. I will not touch it. Get the version from your repo: "
                    ) + p,
                    e
                );
            }
            if (d.TryGetValue("schema", out var s) && Convert.ToString(s, CultureInfo.InvariantCulture) != "1")
                throw new HinweisFehler(
                    T.X("Diese Liste hat ein neueres Format, das ich nicht kenne: ", "This list has a newer format that I do not know: ")
                        + p
                );
            return d;
        }

        static Dictionary<string, object> Eintrag(Dictionary<string, object> liste, string id) =>
            liste
                .Liste("mods")
                .OfType<Dictionary<string, object>>()
                .FirstOrDefault(m => m.TryGetValue("id", out var i) && (i as string) == id);

        public static string LetzteVersion(string ziel, string id)
        {
            var l = Liste(ziel);
            var e = l == null ? null : Eintrag(l, id);
            return e != null && e.TryGetValue("version", out var v) ? v as string : null;
        }

        public static string Heimat(string ziel)
        {
            var l = Liste(ziel);
            return l != null && l.TryGetValue("homepage", out var h) ? h as string : null;
        }

        public static ModPaket Pruefen(string ordner, string ziel, string spiel, bool ersetzen = false)
        {
            var m = ModPruefung.Einlesen(ordner).Mod;
            var l = Liste(ziel);
            var letzte = LetzteVersion(ziel, m.Id);
            if (ersetzen && letzte != null && letzte == m.Version)
                letzte =
                    l == null
                        ? null
                        : Aeltere(Eintrag(l, m.Id)).Select(x => x.TryGetValue("version", out var v) ? v as string : null).FirstOrDefault();
            return ModPruefung.Pruefen(
                ordner,
                spiel,
                letzte,
                l == null
                    ? null
                    : l.Liste("mods").OfType<Dictionary<string, object>>().Select(x => x.TryGetValue("id", out var i) ? i as string : null)
            );
        }

        static List<Dictionary<string, object>> Aeltere(Dictionary<string, object> e) =>
            e.Liste("versions").OfType<Dictionary<string, object>>().ToList();

        public static Ausgabe Bauen(Auftrag a)
        {
            var ziel = Dateien.Normal(a.Ziel ?? StandardZiel);
            if (
                (Dateien.Normal(a.Ordner) + "\\").StartsWith(ziel + "\\", StringComparison.OrdinalIgnoreCase)
                || (ziel + "\\").StartsWith(Dateien.Normal(a.Ordner) + "\\", StringComparison.OrdinalIgnoreCase)
            )
                throw new HinweisFehler(
                    T.X(
                        "Der Zielordner darf nicht im Mod-Ordner liegen und umgekehrt.",
                        "The target folder must not be inside the mod folder, or the other way round."
                    )
                );
            var p = Pruefen(a.Ordner, ziel, a.Spiel, a.Ersetzen);
            if (!p.Geht)
                throw new HinweisFehler(
                    T.X("So geht es noch nicht: ", "Not yet: ")
                        + string.Join("; ", p.Befunde.Where(b => b.Stufe == Stufe.Fehler).Select(b => b.Titel))
                );
            var m = p.Mod;
            var l = Liste(ziel);
            bool neu = l == null;
            var e = neu ? null : Eintrag(l, m.Id);
            bool erste = e == null || a.Ersetzen && Aeltere(e).Count == 0 && (e["version"] as string) == m.Version;
            string netz = null;
            if (!string.IsNullOrWhiteSpace(a.Netz))
                netz = Netz(a.Netz)
                    ?? throw new HinweisFehler(
                        T.X(
                            "Mit dieser Adresse kann ich nichts anfangen. Sie sieht so aus: https://github.com/dein-name/dein-repo",
                            "I cannot use this address. It looks like this: https://github.com/your-name/your-repo"
                        )
                    );
            netz = netz ?? Netz(neu || !l.TryGetValue("homepage", out var h0) ? null : h0 as string);
            var g = netz == null ? null : GitHub(netz);
            if (a.Releases && g == null)
                throw new HinweisFehler(
                    T.X("Für GitHub-Releases brauche ich die Adresse deines Repos.", "For GitHub releases I need the address of your repo.")
                );
            var basis = Regex.Replace(m.Id + "-" + m.Version, @"[^A-Za-z0-9._\-]", "_");
            var zipName = basis + ".zip";
            var zipPfad = Path.Combine(ziel, a.Releases ? "releases" : "pakete", zipName);
            if (!a.Ersetzen && File.Exists(zipPfad) && e == null)
                throw new HinweisFehler(
                    T.X(
                        "Dieses Paket gibt es schon, aber es steht nicht in der Liste: ",
                        "This package exists already, but it is not in the list: "
                    ) + zipPfad
                );

            var eigene = p
                .Drin.Where(x => Regex.IsMatch(x.Key, @"^(changelog|history|aenderungen|änderungen)\.md$", RegexOptions.IgnoreCase))
                .Select(x => x.Key)
                .FirstOrDefault();
            var merk = Path.Combine(ziel, "aenderungen", m.Id + ".md");
            var alt =
                eigene != null ? Dateien.TextLesen(p.Drin.First(x => x.Key == eigene).Value)
                : File.Exists(merk) ? Dateien.TextLesen(merk)
                : "";
            var punkte = Zeilen(a.NeuDe)
                .Select(x => "- " + x)
                .Concat(
                    Zeilen(a.NeuEn)
                        .Where(x => !Zeilen(a.NeuDe).Contains(x))
                        .Select(x => "- " + (Zeilen(a.NeuDe).Count > 0 ? "EN: " : "") + x)
                )
                .ToList();
            var liste = Aenderungen(alt, m.Version, punkte, erste, a.Ersetzen);
            if (liste == null)
                throw new HinweisFehler(
                    T.X(
                        "Schreib noch in einem Satz, was in dieser Version neu ist.",
                        "Please say in one sentence what is new in this version."
                    )
                );
            var listeImZip = eigene ?? "CHANGELOG.md";
            var pfadImZip = "mods/" + m.Id;

            var zip = Packen(p, pfadImZip, listeImZip, liste);
            var sha = Dateien.Sha(zip);
            if (!a.Releases && zip.Length > 100L << 20)
                throw new HinweisFehler(
                    T.X(
                        "Das Paket ist über 100 MB groß. So große Dateien nimmt GitHub nur unter „Releases“ an.",
                        "The package is larger than 100 MB. GitHub only takes files that large under “Releases”."
                    )
                );

            if (neu)
                l = new Dictionary<string, object>
                {
                    ["schema"] = 1,
                    ["name"] = Leer(a.Sammlung) ?? (m.Autor.Length > 0 ? "Mods: " + m.Autor : "Sacred Gold Mods"),
                    ["author"] = m.Autor.Length > 0 ? m.Autor : "?",
                };
            else if (Leer(a.Sammlung) != null)
                l["name"] = a.Sammlung.Trim();
            if (netz != null)
                l["homepage"] = netz;
            var mods = l.Liste("mods").ToList();
            var download = new Dictionary<string, object>
            {
                ["url"] = a.Releases ? "https://github.com/" + g + "/releases/download/" + basis + "/" + zipName : "pakete/" + zipName,
                ["version"] = m.Version,
                ["sha256"] = sha,
            };
            var fruehere = e == null ? new List<Dictionary<string, object>>() : Aeltere(e);
            if (e == null)
            {
                e = new Dictionary<string, object> { ["id"] = m.Id };
                mods.Add(e);
            }
            else if ((e["version"] as string) != m.Version)
            {
                var d = e.Tafel("download") ?? l.Tafel("download");
                var url = d != null && d.TryGetValue("url", out var u) ? u as string : null;
                if (url != null && url.IndexOf("/latest/", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    var x = new Dictionary<string, object> { ["version"] = e["version"], ["download"] = d };
                    if (e.TryGetValue("path", out var ap))
                        x["path"] = ap;
                    if (e.TryGetValue("requires", out var ar))
                        x["requires"] = ar;
                    fruehere.Insert(0, x);
                }
            }
            string deT = Leer(a.TextDe) ?? Haelfte(m.Text, true),
                enT = Leer(a.TextEn) ?? Haelfte(m.Text, false);
            void S(string k, object w)
            {
                if (w == null || w is string s && s.Length == 0 || w is ICollection c && c.Count == 0)
                    e.Remove(k);
                else
                    e[k] = w;
            }
            S("path", pfadImZip);
            S("name", m.Name);
            S("version", m.Version);
            S("author", m.Autor);
            S(
                "description",
                deT == enT || enT == null ? deT
                    : deT == null ? enT
                    : deT + " / " + enT
            );
            var bild = p
                .Drin.Select(x => x.Key)
                .FirstOrDefault(x => Regex.IsMatch(x, @"^(thumbnail|vorschau|preview)\.(png|jpe?g|webp)$", RegexOptions.IgnoreCase));
            if (bild != null)
                e["thumbnail"] = pfadImZip + "/" + bild;
            e["changelog"] = pfadImZip + "/" + listeImZip;
            S("requires", MitGrenzen(m.Braucht, e, "requires"));
            S("recommended", MitGrenzen(p.Tafel.Texte("recommended"), e, "recommended"));
            S("incompatible", m.VertraegtNicht.ToArray());
            S("defaultEnabled", m.VonSichAusAn ? null : (object)false);
            e["download"] = download;
            e.Remove("versions");
            fruehere = fruehere.Where(x => (x["version"] as string) != m.Version).Take(50).ToList();
            if (fruehere.Count > 0)
                e["versions"] = fruehere.ToArray();
            l["mods"] = mods.ToArray();

            var r = new Ausgabe
            {
                Paket = p,
                Zip = zipPfad,
                Sha256 = sha,
                Groesse = zip.Length,
                Index = Path.Combine(ziel, IndexName),
                Link = netz == null ? null : ListenAdresse(netz),
                Erste = neu,
                Versionen = fruehere.Count + 1,
                Hochladen = ziel,
            };
            Dateien.Schreiben(zipPfad, zip);
            Dateien.Schreiben(merk, liste);
            Dateien.Schreiben(r.Index, Json.Schoen(l) + "\n");
            if (!a.Releases)
                r.Dateien.Add("pakete/" + zipName);
            r.Dateien.Add("aenderungen/" + m.Id + ".md");
            r.Dateien.Add(IndexName);
            if (Readme(ziel, l, r.Link))
                r.Dateien.Add("README.md");
            Gegenprobe(r, m, pfadImZip);
            var news = Abschnitt(liste, m.Version);
            r.TextDe = Path.Combine(Heim, "Texte", m.Id + " Deutsch.txt");
            r.TextEn = Path.Combine(Heim, "Texte", m.Id + " English.txt");
            Dateien.Schreiben(r.TextDe, Beschreibung(true, m, deT ?? enT, news, r));
            Dateien.Schreiben(r.TextEn, Beschreibung(false, m, enT ?? deT, news, r));
            r.Anleitung = Path.Combine(Heim, T.X("Anleitung.txt", "Guide.txt"));
            Dateien.Schreiben(
                r.Anleitung,
                string.Join("\r\n", Schritte(r, a.Releases ? basis : null).Select((x, i) => (i + 1) + ". " + x)) + "\r\n"
            );
            return r;
        }

        static string Leer(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        static List<string> Zeilen(string s) =>
            (s ?? "").Split('\n').Select(x => x.Trim().TrimStart('-', '*', '•').Trim()).Where(x => x.Length > 0).ToList();

        public static string Haelfte(string s, bool deutsch)
        {
            if (string.IsNullOrWhiteSpace(s))
                return null;
            int i = s.IndexOf(" / ", StringComparison.Ordinal);
            return i < 0 ? s.Trim() : (deutsch ? s.Substring(0, i) : s.Substring(i + 3)).Trim();
        }

        static string[] MitGrenzen(List<string> ids, Dictionary<string, object> e, string feld)
        {
            var alt = e.Liste(feld).OfType<string>().ToList();
            string Id(string s) => Regex.Replace(s, @"\s*>=.*$", "").Trim();
            return ids.Select(i => alt.FirstOrDefault(x => Id(x) == Id(i) && x.Contains(">=")) ?? i)
                .Concat(
                    feld == "requires" ? alt.Where(x => Id(x) == "sacred-gear" && !ids.Any(i => Id(i) == "sacred-gear")) : new string[0]
                )
                .ToArray();
        }

        static byte[] Packen(ModPaket p, string vor, string listeName, string liste)
        {
            using (var ms = new MemoryStream())
            {
                using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true, Encoding.UTF8))
                {
                    foreach (var x in p.Drin.Where(x => x.Key != listeName))
                    {
                        var i = z.CreateEntry(vor + "/" + x.Key, CompressionLevel.Optimal);
                        var t = File.GetLastWriteTime(x.Value);
                        i.LastWriteTime = t.Year < 1981 || t.Year > 2100 ? new DateTime(2000, 1, 1) : t;
                        var d = Dateien.Lesen(x.Value);
                        using (var s = i.Open())
                            s.Write(d, 0, d.Length);
                    }
                    var c = z.CreateEntry(vor + "/" + listeName, CompressionLevel.Optimal);
                    c.LastWriteTime = new DateTime(2000, 1, 1);
                    var b = new UTF8Encoding(false).GetBytes(liste);
                    using (var s = c.Open())
                        s.Write(b, 0, b.Length);
                }
                return ms.ToArray();
            }
        }

        static void Gegenprobe(Ausgabe r, ModInfo m, string vor)
        {
            var d = File.ReadAllBytes(r.Zip);
            if (Dateien.Sha(d) != r.Sha256)
                throw new HinweisFehler(
                    T.X(
                        "Das Paket wurde nicht richtig geschrieben. Ist die Platte voll?",
                        "The package was not written correctly. Is the disk full?"
                    )
                );
            var e = Eintrag(Liste(Path.GetDirectoryName(r.Index)), m.Id);
            if ((e.Tafel("download")["sha256"] as string) != r.Sha256)
                throw new HinweisFehler("mod-index.json");
            using (var z = new ZipArchive(new MemoryStream(d), ZipArchiveMode.Read))
            using (var s = new StreamReader(z.GetEntry(vor + "/mod.lua").Open(), Encoding.UTF8))
                if (LuaTafel.Lesen(s.ReadToEnd()).Text("version") != m.Version)
                    throw new HinweisFehler("mod.lua");
        }

        static string Aenderungen(string alt, string version, List<string> punkte, bool erste, bool ersetzen)
        {
            alt = (alt ?? "").Replace("\r\n", "\n").Trim('\n', ' ', '\uFEFF');
            bool da = Abschnitt(alt, version).Count > 0;
            if (da && !(ersetzen && punkte.Count > 0))
                return alt + "\n";
            if (punkte.Count == 0)
            {
                if (!erste)
                    return null;
                punkte = new List<string> { "- Erste Fassung", "- EN: First release" };
            }
            if (da)
            {
                var z = alt.Split('\n').ToList();
                int i = z.FindIndex(x => Kopf(x) == version),
                    j = z.FindIndex(i + 1, x => x.StartsWith("## "));
                z.RemoveRange(i, (j < 0 ? z.Count : j) - i);
                alt = string.Join("\n", z).Trim('\n');
            }
            var neu =
                "## v"
                + version
                + " ("
                + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                + ")\n\n"
                + string.Join("\n", punkte)
                + "\n";
            int k = alt.StartsWith("## ") ? 0 : alt.IndexOf("\n## ", StringComparison.Ordinal) + 1;
            if (alt.Length > 0 && k == 0 && !alt.StartsWith("## "))
                return alt + "\n\n" + neu;
            return (k > 0 ? alt.Substring(0, k) : "") + neu + (alt.Length > k ? "\n" + alt.Substring(k) + "\n" : "");
        }

        static string Kopf(string z)
        {
            var m = Regex.Match(z, @"^## +v?([^\s(]+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : null;
        }

        static List<string> Abschnitt(string t, string version)
        {
            var l = new List<string>();
            bool an = false;
            foreach (var z in t.Replace("\r", "").Split('\n'))
            {
                if (z.StartsWith("## "))
                {
                    an = Kopf(z) == version;
                    continue;
                }
                if (an && z.Trim().Length > 0)
                    l.Add(z.Trim());
            }
            return l;
        }

        static string Beschreibung(bool de, ModInfo m, string text, List<string> news, Ausgabe r)
        {
            string X(string a, string b) => de ? a : b;
            var link = r.Link ?? X("<hier kommt deine Adresse hin>", "<your address goes here>");
            bool zwei = news.Any(x => x.StartsWith("- EN: "));
            var n = news.Where(x => !zwei || x.StartsWith("- EN: ") != de).Select(x => x.Replace("- EN: ", "- ")).ToList();
            var z = new List<string>
            {
                m.Name + " " + m.Version,
                X("Mod für Sacred Gold 2.28 mit SacredBild und Sacred Gear", "Mod for Sacred Gold 2.28 with SacredBild and Sacred Gear"),
                "",
            };
            if (text != null)
            {
                z.Add(text);
                z.Add("");
            }
            if (n.Count > 0)
            {
                z.Add(X("Neu in dieser Version:", "New in this version:"));
                z.AddRange(n);
                z.Add("");
            }
            z.Add(X("So baust du ihn ein:", "How to install:"));
            z.Add(
                X(
                    "Füge diese Adresse in der Ancaria-Zentrale oder im Gear Mod Manager (unter Sources) als Quelle hinzu:",
                    "Add this address as a source in Ancaria-Zentrale or in the Gear Mod Manager (under Sources):"
                )
            );
            z.Add(link);
            z.Add(
                X(
                    "Danach steht der Mod in der Liste, und neue Versionen werden dir dort angezeigt.",
                    "The mod then appears in the list, and new versions are shown to you there."
                )
            );
            z.Add("");
            z.Add(
                X(
                    "Von Hand: ZIP herunterladen und den Ordner „mods“ daraus in deinen Sacred-Ordner kopieren.",
                    "By hand: download the ZIP and copy its “mods” folder into your Sacred folder."
                )
            );
            if (m.Braucht.Count > 0)
                z.Add(X("Braucht außerdem: ", "Also needs: ") + string.Join(", ", m.Braucht));
            z.Add(X("Im Spiel schaltest du Mods mit F11 an und aus.", "In the game, press F11 to switch mods on and off."));
            if (m.Autor.Length > 0)
            {
                z.Add("");
                z.Add(X("Von ", "By ") + m.Autor);
            }
            return string.Join("\r\n", z) + "\r\n";
        }

        public static List<string> Schritte(Ausgabe r, string release = null)
        {
            var s = new List<string>();
            var g = r.Link == null ? null : GitHub(r.Link);
            if (g == null)
                s.Add(
                    T.X(
                        "Öffne github.com/new und melde dich an (kostenlos). Gib dem Repo einen Namen, zum Beispiel sacred-mods, wähl „Public“ und klick „Create repository“.",
                        "Open github.com/new and sign in (free). Give the repo a name, for example sacred-mods, choose “Public” and click “Create repository”."
                    )
                );
            else
                s.Add(T.X("Öffne dein Repo: ", "Open your repo: ") + "https://github.com/" + g);
            if (release != null)
                s.Add(
                    T.X(
                        "Klick rechts auf „Releases“, dann „Draft a new release“. Tippe als Tag genau ",
                        "Click “Releases” on the right, then “Draft a new release”. As the tag type exactly "
                    )
                        + release
                        + T.X(" ein, zieh ", ", drag ")
                        + Path.GetFileName(r.Zip)
                        + T.X(
                            " aus dem Ordner releases hinein und klick „Publish release“.",
                            " from the releases folder into it and click “Publish release”."
                        )
                );
            s.Add(
                T.X(
                    "Klick „Add file“, dann „Upload files“. Bei einem ganz leeren Repo heißt der Link „uploading an existing file“.",
                    "Click “Add file”, then “Upload files”. In an empty repo the link is called “uploading an existing file”."
                )
            );
            s.Add(
                T.X("Zieh diese Dateien und Ordner aus dem Ordner „", "Drag these files and folders from the folder “")
                    + Path.GetFileName(r.Hochladen)
                    + T.X("“ in das Browserfenster: ", "” into the browser window: ")
                    + string.Join(", ", r.Dateien.Select(x => x.Split('/')[0]).Distinct())
                    + T.X(". Klick unten auf „Commit changes“.", ". Click “Commit changes” at the bottom.")
            );
            s.Add(
                r.Link == null
                    ? T.X(
                        "Kopiere die Adresse deines Repos aus dem Browser und trag sie hier ein. Dann bekommst du den fertigen Link für Spieler.",
                        "Copy the address of your repo from the browser and enter it here. You then get the finished link for players."
                    )
                    : T.X("Gib Spielern diesen Link. Er bleibt für immer gleich: ", "Give players this link. It stays the same forever: ")
                        + r.Link
            );
            s.Add(
                T.X(
                    "Beim nächsten Mal: Version erhöhen, hier neu bauen, dieselben Dateien wieder hochladen. Nach ein paar Minuten sehen Spieler die neue Version.",
                    "Next time: raise the version, build again here, upload the same files again. After a few minutes players see the new version."
                )
            );
            return s;
        }

        const string Anfang = "<!-- ancaria-liste -->",
            Ende = "<!-- /ancaria-liste -->";

        static bool Readme(string ziel, Dictionary<string, object> l, string link)
        {
            var p = Path.Combine(ziel, "README.md");
            var alt = File.Exists(p) ? Dateien.TextLesen(p) : null;
            int i = alt?.IndexOf(Anfang, StringComparison.Ordinal) ?? -1,
                j = alt?.IndexOf(Ende, StringComparison.Ordinal) ?? -1;
            if (alt != null && (i < 0 || j < i))
                return false;
            string W(Dictionary<string, object> d, string k) =>
                d.TryGetValue(k, out var v) ? (v as string ?? "").Replace("|", "/").Replace("\n", " ").Replace("<", "&lt;") : "";
            var z = new StringBuilder(Anfang + "\n| Mod | Version | |\n|---|---|---|\n");
            foreach (var m in l.Liste("mods").OfType<Dictionary<string, object>>())
                z.Append("| **" + W(m, "name") + "** | " + W(m, "version") + " | " + W(m, "description") + " |\n");
            z.Append(
                "\n**Einbauen:** Diese Adresse in der Ancaria-Zentrale oder im Gear Mod Manager (Sources) als Quelle hinzufügen.  \n**Install:** Add this address as a source in Ancaria-Zentrale or in the Gear Mod Manager (Sources).\n\n```\n"
                    + (link ?? "https://github.com/…")
                    + "\n```\n"
                    + Ende
            );
            var neu =
                alt == null
                    ? "# "
                        + W(l, "name")
                        + "\n\nMods für Sacred Gold 2.28 mit SacredBild und Sacred Gear. / Mods for Sacred Gold 2.28 with SacredBild and Sacred Gear.\n\n"
                        + z
                        + "\n"
                    : alt.Substring(0, i) + z + alt.Substring(j + Ende.Length);
            if (neu == alt)
                return false;
            Dateien.Schreiben(p, neu);
            return true;
        }
    }

    public static class Json
    {
        public static string Schoen(object o)
        {
            var s = new StringBuilder();
            W(s, o, 0);
            return s.ToString();
        }

        static void W(StringBuilder s, object o, int t)
        {
            void Zeile(int n)
            {
                s.Append('\n').Append(' ', n * 2);
            }
            if (o == null)
                s.Append("null");
            else if (o is string x)
                Text(s, x);
            else if (o is bool b)
                s.Append(b ? "true" : "false");
            else if (o is IDictionary<string, object> d)
            {
                if (d.Count == 0)
                {
                    s.Append("{}");
                    return;
                }
                s.Append('{');
                int i = 0;
                foreach (var p in d)
                {
                    if (i++ > 0)
                        s.Append(',');
                    Zeile(t + 1);
                    Text(s, p.Key);
                    s.Append(": ");
                    W(s, p.Value, t + 1);
                }
                Zeile(t);
                s.Append('}');
            }
            else if (o is IEnumerable l)
            {
                var k = l.Cast<object>().ToList();
                if (k.Count == 0)
                {
                    s.Append("[]");
                    return;
                }
                bool kurz = k.All(e => e is string y && y.Length < 40) && k.Count < 7;
                s.Append('[');
                for (int i = 0; i < k.Count; i++)
                {
                    if (i > 0)
                        s.Append(kurz ? ", " : ",");
                    if (!kurz)
                        Zeile(t + 1);
                    W(s, k[i], t + 1);
                }
                if (!kurz)
                    Zeile(t);
                s.Append(']');
            }
            else
                s.Append(Convert.ToString(o, CultureInfo.InvariantCulture));
        }

        static void Text(StringBuilder s, string x)
        {
            s.Append('"');
            foreach (char c in x)
            {
                if (c == '"' || c == '\\')
                    s.Append('\\').Append(c);
                else if (c == '\n')
                    s.Append("\\n");
                else if (c == '\r')
                    s.Append("\\r");
                else if (c == '\t')
                    s.Append("\\t");
                else if (c < 32)
                    s.Append("\\u").Append(((int)c).ToString("x4"));
                else
                    s.Append(c);
            }
            s.Append('"');
        }
    }
}
