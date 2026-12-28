using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Installer
{
    public sealed class SacraAncaria
    {
        public const string Seite = "https://github.com/byBardur/sacra-ancaria",
            Feed = Seite + "/releases.atom",
            Id = "sacra-ancaria";
        public bool Eingebaut,
            Unfertig;
        public string Version,
            Neueste,
            Titel,
            Einrichter;
        public DateTime? Datum;
        public List<string> Neues = new List<string>();
        public bool Update => Version != null && Neueste != null && ModListe.Vergleiche(Neueste, Version) > 0;

        public static Func<string> Zuhause = () =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sacra Ancaria", "Sacra Ancaria.exe");

        public static SacraAncaria ImSpiel(string spiel)
        {
            var s = new SacraAncaria();
            var e = Zuhause();
            if (File.Exists(e))
                s.Einrichter = e;
            if (spiel != null)
            {
                var o = Path.Combine(spiel, "Sacra Ancaria - backup");
                var p = Path.Combine(o, "state.json");
                if (File.Exists(p))
                {
                    s.Eingebaut = true;
                    try
                    {
                        var j = Js.Lesen(Dateien.TextLesen(p));
                        s.Version = Rein(j.TryGetValue("version", out var v) ? v as string : null);
                        s.Unfertig = (j.TryGetValue("phase", out var f) ? f as string : null) != "installed";
                    }
                    catch (Exception x)
                        when (x is IOException
                            || x is ArgumentException
                            || x is FormatException
                            || x is InvalidOperationException
                            || x is UnauthorizedAccessException
                        )
                    {
                        s.Unfertig = true;
                    }
                }
                else if (Directory.Exists(o) || File.Exists(Path.Combine(spiel, "remaster", "sacred_motore.ini")))
                    s.Eingebaut = true;
            }
            s.AusSpeicher();
            return s;
        }

        static string Rein(string v)
        {
            var m = Regex.Match(v ?? "", @"\d+(?:\.\d+)+");
            return m.Success ? m.Value : null;
        }

        static string Speicher => Path.Combine(Ablage.Einstellungen, "Katalog", "sacra-ancaria.json");

        sealed class Merk
        {
            public string Neueste { get; set; }
            public string Titel { get; set; }
            public string Datum { get; set; }
            public List<string> Neues { get; set; }
        }

        void AusSpeicher()
        {
            try
            {
                if (!File.Exists(Speicher))
                    return;
                var m = Js.Als<Merk>(Dateien.TextLesen(Speicher));
                if (m == null)
                    return;
                Neueste = m.Neueste;
                Titel = m.Titel;
                Neues = m.Neues ?? new List<string>();
                if (
                    DateTime.TryParse(
                        m.Datum,
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.RoundtripKind,
                        out var d
                    )
                )
                    Datum = d.ToLocalTime();
            }
            catch (Exception e)
                when (e is IOException
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is FormatException
                    || e is UnauthorizedAccessException
                ) { }
        }

        public static async Task Nachsehen(IHoler holer, CancellationToken ct)
        {
            var a = await holer.Holen(Feed, null, 2 << 20, ct).ConfigureAwait(false);
            if (a.Daten == null)
                return;
            var m = Deuten(a.Daten);
            if (m != null)
                Dateien.Schreiben(Speicher, Js.Schreiben(m));
        }

        static Merk Deuten(byte[] d)
        {
            var x = new XmlDocument { XmlResolver = null };
            try
            {
                using (
                    var r = XmlReader.Create(
                        new MemoryStream(d),
                        new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }
                    )
                )
                    x.Load(r);
            }
            catch (XmlException)
            {
                return null;
            }
            Merk beste = null;
            foreach (var e in x.GetElementsByTagName("entry").OfType<XmlElement>())
            {
                string K(string n) => e.GetElementsByTagName(n).OfType<XmlElement>().FirstOrDefault()?.InnerText ?? "";
                var v = Rein(K("id").Split('/').Last());
                if (v == null || beste != null && ModListe.Vergleiche(v, beste.Neueste) <= 0)
                    continue;
                beste = new Merk
                {
                    Neueste = v,
                    Titel = Eben(K("title")),
                    Datum = K("updated"),
                    Neues = Punkte(K("content")),
                };
            }
            return beste;
        }

        static List<string> Punkte(string html)
        {
            var t = Regex.Match(html, @"<h\d[^>]*>\s*New in.*?</h\d>(.*?)(?:<h\d|\z)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            return Regex
                .Matches(t.Success ? t.Groups[1].Value : html, @"<li>(.*?)</li>", RegexOptions.Singleline)
                .Cast<Match>()
                .Select(m => Eben(m.Groups[1].Value))
                .Where(s => s.Length > 0)
                .Take(12)
                .ToList();
        }

        static string Eben(string s)
        {
            s = Regex.Replace(System.Web.HttpUtility.HtmlDecode(Regex.Replace(s, @"<[^>]+>", "")), @"[\s\p{C}]+", " ").Trim();
            return s.Length > 400 ? s.Substring(0, 400) + "…" : s;
        }

        public static string Sperre =>
            T.X(
                "In deinem Spiel steckt das Grafik-Remaster Sacra Ancaria. Es bringt seine eigene Fassung von SacredBild mit (ddraw.dll). Würde ich sie ersetzen, wäre das Remaster kaputt. SacredBild bekommst du dort mit den Updates von Sacra Ancaria.",
                "Your game contains the graphics remaster Sacra Ancaria. It brings its own build of SacredBild (ddraw.dll). If I replaced it, the remaster would break. There you get SacredBild with the updates of Sacra Ancaria."
            );
    }
}
