using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class GearListe : IQuelle
    {
        public const string Bild = "https://raw.githubusercontent.com/kirides/sacred-bild/main/mod-index.json",
            Mods = "https://raw.githubusercontent.com/kirides/sacred-gear-mods/main/mod-index.json",
            Reborn = "https://raw.githubusercontent.com/kirides/sacred-gear-reborn-decomp/HEAD/mod-index.json";
        public string Id => "gear-liste";
        public int Reihenfolge => 10;
        const long Groesse = 4 << 20;
        const int Listen = 12,
            Tiefe = 4,
            Hoechstens = 2000;

        public static string Adresse(string s)
        {
            s = (s ?? "").Trim().Trim('<', '>', '"');
            var g = Regex.Match(
                s,
                @"\A(?:https?://)?(?:www\.)?github\.com/kirides/(sacred-bild|sacred-gear-mods)(?:[/?#].*)?\z",
                RegexOptions.IgnoreCase
            );
            if (g.Success)
                return g.Groups[1].Value.ToLowerInvariant() == "sacred-bild" ? Bild : Mods;
            var b = Regex.Match(s, @"\Ahttps://github\.com/([\w.-]+)/([\w.-]+)/(?:blob|raw)/([^?#]+\.json)\z");
            if (b.Success)
                s = "https://raw.githubusercontent.com/" + b.Groups[1].Value + "/" + b.Groups[2].Value + "/" + b.Groups[3].Value;
            return Holer.Gut(s) && Regex.IsMatch(new Uri(s).AbsolutePath, @"/[^/]*mod-index[^/]*\.json\z", RegexOptions.IgnoreCase)
                ? s
                : null;
        }

        public bool Erkennt(string eingabe) => Adresse(eingabe) != null;

        public async Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct)
        {
            var adresse = Adresse(eingabe)
                ?? throw new HinweisFehler(T.X("Das ist keine Mod-Liste: ", "This is not a mod list: ") + eingabe);
            var a = await holer.Holen(adresse, etag, Groesse, ct).ConfigureAwait(false);
            if (a.Status == 304)
                return new Quellenstand { Etag = etag, Unveraendert = true };
            var r = Deuten(Dateien.Klartext(a.Daten), a.EndUrl ?? adresse, out var weitere);
            r.Etag = a.Etag;

            if (adresse == Bild || adresse == Mods || weitere.Count == 0)
                return r;
            r.Etag = null;
            var gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { adresse };
            var offen = new Queue<Tuple<string, int>>(weitere.Select(w => Tuple.Create(w, 1)));
            int fehlt = 0;
            while (offen.Count > 0 && gesehen.Count < Listen)
            {
                var o = offen.Dequeue();
                if (!gesehen.Add(o.Item1))
                    continue;
                try
                {
                    var u = Deuten(
                        Dateien.Klartext((await holer.Holen(o.Item1, null, Groesse, ct).ConfigureAwait(false)).Daten),
                        o.Item1,
                        out var mehr
                    );
                    foreach (var x in u.Angebote)
                        if (r.Angebote.All(y => y.Id != x.Id))
                            r.Angebote.Add(x);
                    if (o.Item2 < Tiefe)
                        foreach (var m in mehr)
                            offen.Enqueue(Tuple.Create(m, o.Item2 + 1));
                }
                catch (HinweisFehler)
                {
                    fehlt++;
                }
            }
            if (fehlt > 0)
                r.Hinweis = (
                    (r.Hinweis ?? "")
                    + " "
                    + T.X("Eine weitere Liste, auf die sie verweist, war nicht zu lesen.", "Another list it points to could not be read.")
                ).Trim();
            return r;
        }

        public static Quellenstand Deuten(string text, string adresse, out List<string> weitere)
        {
            Dictionary<string, object> w;
            try
            {
                w = Js.Lesen(text);
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                throw new HinweisFehler(
                    T.X("Die Mod-Liste ist beschädigt oder keine Mod-Liste.", "The mod list is damaged or not a mod list."),
                    e
                );
            }
            if (
                !w.TryGetValue("schema", out var sch)
                || !(sch is int nr)
                || w.Liste("mods").Any() == false && w.Liste("indexes").Any() == false
            )
                throw new HinweisFehler(T.X("Das ist keine Mod-Liste.", "This is not a mod list."));
            if (nr != 1)
                throw new HinweisFehler(
                    T.X(
                        "Diese Mod-Liste hat ein neueres Format. Dafür brauchst du eine neuere Zentrale.",
                        "This mod list has a newer format. You need a newer version of this program."
                    )
                );
            var r = new Quellenstand { Titel = Kurz(S(w, "name"), 80) ?? T.X("Mod-Liste", "Mod list") };
            var basis = new Uri(adresse);
            int aus = 0;
            weitere = new List<string>();
            foreach (var i in w.Liste("indexes").OfType<Dictionary<string, object>>())
            {
                var u = Voll(basis, S(i, "url"));
                if (u != null)
                    weitere.Add(u);
            }
            var alle = w.Tafel("download");
            var seite = Voll(basis, S(w, "homepage"));
            foreach (var m in w.Liste("mods").OfType<Dictionary<string, object>>().Take(Hoechstens))
            {
                var a = Einer(m, alle, basis, seite);
                if (a == null)
                {
                    aus++;
                    continue;
                }
                if (r.Angebote.All(x => x.Id != a.Id))
                    r.Angebote.Add(a);
            }
            if (aus > 0)
                r.Hinweis =
                    aus == 1
                        ? T.X(
                            "Ein Eintrag der Liste lässt sich hier nicht einbauen und fehlt deshalb.",
                            "One entry of the list cannot be installed here and is left out."
                        )
                        : aus
                            + T.X(
                                " Einträge der Liste lassen sich hier nicht einbauen und fehlen deshalb.",
                                " entries of the list cannot be installed here and are left out."
                            );
            return r;
        }

        static Angebot Einer(Dictionary<string, object> m, Dictionary<string, object> alle, Uri basis, string seite)
        {
            var id = S(m, "id");
            var art = (S(m, "kind") ?? "mod").ToLowerInvariant();
            if (!ModInfo.IdGut(id) || art != "mod" && art != "plugin")
                return null;
            var pl = Texte(m, "platforms");
            if (pl.Count > 0 && !pl.Any(p => p.StartsWith("win", StringComparison.OrdinalIgnoreCase)))
                return null;
            var pfad = Pfad(S(m, "path") ?? "");
            if (pfad == null || art == "mod" && pfad == "")
                return null;
            var a = new Angebot
            {
                Id = id,
                Name = Kurz(S(m, "name"), 80) ?? id,
                Version = Kurz(S(m, "version"), 40) ?? "",
                Autor = Kurz(S(m, "author"), 80) ?? "",
                Beschreibung = Kurz(S(m, "description"), 1500) ?? "",
                Seite = seite,
                Art = art == "mod" ? PaketArt.GearMod : PaketArt.Erweiterung,
                PfadImPaket = pfad,
                Braucht = Bedarfe(m, "requires"),
                Unvertraeglich = Texte(m, "incompatible").Where(x => ModInfo.IdGut(x) && x != id).ToList(),
            };
            a.Empfohlen = Bedarfe(m, "recommended")
                .Where(x =>
                    Bedarf.Von(x).Id != id
                    && a.Braucht.All(b => Bedarf.Von(b).Id != Bedarf.Von(x).Id)
                    && !a.Unvertraeglich.Contains(Bedarf.Von(x).Id)
                )
                .ToList();
            if (art == "mod" && a.Braucht.All(b => Bedarf.Von(b).Id != "sacred-gear"))
                a.Braucht.Add("sacred-gear");
            if (!Paket(a, m.Tafel("download") ?? alle, basis))
                return null;
            if (art == "plugin")
            {
                a.Dateien = Ziele(m.Tafel("install"));
                if (a.Dateien == null)
                    return null;
            }
            var bild = S(m, "thumbnail") ?? Texte(m, "images").FirstOrDefault();
            a.BildUrl = Holer.Gut(bild) ? bild : null;
            a.Aenderungen = Verlauf(S(m, "changelog"), a.PaketUrl);
            foreach (var v in m.Liste("versions").OfType<Dictionary<string, object>>().Take(50))
            {
                var alt = new Angebot
                {
                    Id = id,
                    Name = a.Name,
                    Version = Kurz(S(v, "version"), 40),
                    Autor = a.Autor,
                    Beschreibung = a.Beschreibung,
                    BildUrl = a.BildUrl,
                    Seite = seite,
                    Art = a.Art,
                    Aenderungen = a.Aenderungen,
                    Dateien = a.Dateien,
                    Empfohlen = a.Empfohlen,
                    Unvertraeglich = a.Unvertraeglich,
                    PfadImPaket = v.ContainsKey("path") ? Pfad(S(v, "path")) : pfad,
                    Braucht = v.ContainsKey("requires") ? Bedarfe(v, "requires") : a.Braucht,
                };
                if (!string.IsNullOrEmpty(alt.Version) && alt.PfadImPaket != null && Paket(alt, v.Tafel("download"), basis))
                    a.Aeltere.Add(alt);
            }
            return a;
        }

        static bool Paket(Angebot a, Dictionary<string, object> d, Uri basis)
        {
            if (d == null || d.ContainsKey("inner"))
                return false;
            a.PaketUrl = Voll(basis, S(d, "url"));
            var s = (S(d, "sha256") ?? "").Trim().ToLowerInvariant();
            a.Sha256 = Regex.IsMatch(s, @"\A[0-9a-f]{64}\z") ? s : null;
            return a.PaketUrl != null && (s == "" || a.Sha256 != null);
        }

        static List<PaketDatei> Ziele(Dictionary<string, object> i)
        {
            if (i == null)
                return null;
            var zu = Pfad(S(i, "to") ?? "");
            var l = new List<PaketDatei>();
            if (zu == null)
                return null;
            foreach (var f in i.Liste("files"))
            {
                string von,
                    nach;
                if (f is string s)
                    von = nach = s;
                else if (f is Dictionary<string, object> d && !d.ContainsKey("url"))
                {
                    von = S(d, "from");
                    nach = S(d, "to") ?? von;
                }
                else
                    return null;
                von = Pfad(von);
                nach = Pfad(nach);
                if (string.IsNullOrEmpty(von) || string.IsNullOrEmpty(nach) || (von + nach).IndexOfAny(new[] { '*', '?' }) >= 0)
                    return null;
                l.Add(new PaketDatei { Von = von, Nach = zu == "" ? nach : zu + "/" + nach });
            }
            return l.Count == 0 || l.Count > 200 ? null : l;
        }

        static string Verlauf(string s, string paket)
        {
            if (Holer.Gut(s))
                return s;
            s = Pfad(s ?? "");
            if (string.IsNullOrEmpty(s) || !s.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                return null;
            var g = Regex.Match(paket ?? "", @"\Ahttps://github\.com/([\w.-]+)/([\w.-]+)/releases/download/([\w.-]+)/");
            return g.Success && s.StartsWith("mods/")
                ? "https://raw.githubusercontent.com/"
                    + g.Groups[1].Value
                    + "/"
                    + g.Groups[2].Value
                    + "/"
                    + g.Groups[3].Value
                    + "/src/"
                    + s.Substring(5)
                : null;
        }

        static string S(Dictionary<string, object> d, string n) => d != null && d.TryGetValue(n, out var v) ? v as string : null;

        static List<string> Texte(Dictionary<string, object> d, string n) =>
            d.Liste(n).OfType<string>().Select(x => x.Trim()).Where(x => x.Length > 0).Take(100).ToList();

        static List<string> Bedarfe(Dictionary<string, object> d, string n) => Texte(d, n).Where(x => Bedarf.Von(x) != null).ToList();

        static string Kurz(string s, int max)
        {
            if (string.IsNullOrWhiteSpace(s))
                return null;
            s = Regex.Replace(s, @"[\s\p{C}]+", " ").Trim();
            return s.Length <= max ? s : s.Substring(0, max) + "…";
        }

        static string Voll(Uri basis, string s)
        {
            if (string.IsNullOrWhiteSpace(s) || !Uri.TryCreate(basis, s.Trim(), out var u))
                return null;
            return Holer.Gut(u.AbsoluteUri) ? u.AbsoluteUri : null;
        }

        static string Pfad(string s)
        {
            if (s == null)
                return null;
            s = s.Replace('\\', '/').Trim('/');
            if (s.StartsWith("./"))
                s = s.Substring(2);
            return s == "" ? ""
                : s.Contains(":") || s.Split('/').Any(t => t == "" || t == "." || t == "..") ? null
                : s;
        }
    }

    public sealed class Bedarf
    {
        public string Id,
            Mindestens;

        public static Bedarf Von(string s)
        {
            var m = Regex.Match(s ?? "", @"\A\s*([A-Za-z0-9_-]{1,64})\s*(?:>=\s*([A-Za-z0-9][\w.+-]{0,63})\s*)?\z");
            return m.Success ? new Bedarf { Id = m.Groups[1].Value, Mindestens = m.Groups[2].Success ? m.Groups[2].Value : null } : null;
        }

        public bool Erfuellt(string version) =>
            Mindestens == null || string.IsNullOrWhiteSpace(version) || version == "?" || ModListe.Vergleiche(version, Mindestens) >= 0;
    }
}
