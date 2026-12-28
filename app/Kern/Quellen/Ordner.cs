using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Quellen
{
    public sealed class OrdnerWechsel
    {
        public List<string> Neu = new List<string>(),
            Geaendert = new List<string>(),
            Weg = new List<string>();
        public bool Gleich => Neu.Count + Geaendert.Count + Weg.Count == 0;
        public string Text =>
            Gleich
                ? T.X("Nichts geändert.", "Nothing changed.")
                : string.Join(
                    ", ",
                    new[]
                    {
                        Neu.Count > 0 ? Neu.Count + T.X(" neu", " new") : null,
                        Geaendert.Count > 0 ? Geaendert.Count + T.X(" geändert", " changed") : null,
                        Weg.Count > 0 ? Weg.Count + T.X(" gelöscht", " deleted") : null,
                    }.Where(x => x != null)
                );
    }

    public sealed class Ordner : IQuelle
    {
        public string Id => "ordner";
        public int Reihenfolge => 90;

        static string AlsPfad(string e)
        {
            if (string.IsNullOrWhiteSpace(e))
                return null;
            e = e.Trim().Trim('"').Trim();
            if (Regex.IsMatch(e, @"\Afile:", RegexOptions.IgnoreCase))
            {
                if (!Uri.TryCreate(e, UriKind.Absolute, out var u) || !u.IsFile || u.IsUnc)
                    return null;
                e = u.LocalPath;
            }
            if (
                e.StartsWith(@"\\?\")
                || e.StartsWith(@"\\.\")
                || !Regex.IsMatch(e, @"\A([A-Za-z]:[\\/]|\\\\[^\\/]+[\\/])")
                || e.Substring(2).Contains(":")
            )
                return null;
            try
            {
                return Path.GetFullPath(e);
            }
            catch (Exception x) when (x is ArgumentException || x is NotSupportedException || x is PathTooLongException)
            {
                return null;
            }
        }

        public bool Erkennt(string eingabe) => AlsPfad(eingabe) != null;

        public static string Pfad(string eingabe)
        {
            var p = AlsPfad(eingabe);
            return p != null && (Directory.Exists(p) || File.Exists(p))
                ? p
                : throw new HinweisFehler(T.X("Das gibt es nicht (mehr): ", "Not found: ") + (p ?? eingabe));
        }

        public static Dictionary<string, string> Stand(string ordner)
        {
            using (var p = new OrdnerInhalt(ordner))
                return p
                    .Eintraege.OrderBy(e => e.Name, StringComparer.Ordinal)
                    .ToDictionary(e => e.Name, e => e.Groesse + "|" + File.GetLastWriteTimeUtc(e.Pfad).Ticks);
        }

        public static string Kennzeichen(Dictionary<string, string> stand) =>
            "ordner:"
            + Netz.Kennung(string.Join("\n", stand.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + "|" + x.Value)));

        public static OrdnerWechsel Vergleichen(Dictionary<string, string> alt, Dictionary<string, string> neu) =>
            new OrdnerWechsel
            {
                Neu = neu.Keys.Where(k => !alt.ContainsKey(k)).ToList(),
                Weg = alt.Keys.Where(k => !neu.ContainsKey(k)).ToList(),
                Geaendert = neu.Where(x => alt.TryGetValue(x.Key, out var v) && v != x.Value).Select(x => x.Key).ToList(),
            };

        public static void MussTaugen(string ordner, string spiel)
        {
            var o = Dateien.Normal(ordner) + "\\";
            if (Path.GetPathRoot(o).TrimEnd('\\') == o.TrimEnd('\\'))
                throw new HinweisFehler(
                    T.X("Das ist ein ganzes Laufwerk. Nimm den Ordner mit dem Mod.", "This is a whole drive. Use the folder with the mod.")
                );
            var s = spiel == null ? null : Dateien.Normal(spiel) + "\\";
            if (File.Exists(o + "sacred.exe") || s != null && s.StartsWith(o, StringComparison.OrdinalIgnoreCase))
                throw new HinweisFehler(
                    T.X(
                        "Das ist der Spielordner selbst. Nimm den Ordner mit dem Mod.",
                        "This is the game folder itself. Use the folder with the mod."
                    )
                );
            if (s != null && o.StartsWith(s, StringComparison.OrdinalIgnoreCase))
                throw new HinweisFehler(
                    T.X(
                        "Dieser Ordner liegt schon im Spiel. Nimm einen Ordner außerhalb.",
                        "This folder is already inside the game. Use one outside it."
                    )
                );
        }

        public Task<Quellenstand> Lesen(string eingabe, string etag, IHoler holer, CancellationToken ct) =>
            MitSpiel(eingabe, etag, null, ct);

        public static Task<Quellenstand> MitSpiel(string eingabe, string etag, string spiel, CancellationToken ct) =>
            Task.Run(
                () =>
                {
                    var p = AlsPfad(eingabe);
                    bool ordner = Directory.Exists(p);
                    if (!ordner && !File.Exists(p))
                        throw new HinweisFehler(T.X("Das gibt es nicht (mehr): ", "Not found: ") + p);
                    if (ordner)
                        MussTaugen(p, spiel);
                    var zeit = ordner ? DateTime.MinValue : File.GetLastWriteTimeUtc(p);
                    string marke;
                    if (ordner)
                    {
                        var st = Stand(p);
                        marke = Kennzeichen(st);
                        foreach (var v in st.Values)
                        {
                            var z = new DateTime(long.Parse(v.Substring(v.IndexOf('|') + 1)), DateTimeKind.Utc);
                            if (z > zeit)
                                zeit = z;
                        }
                        if (st.Count == 0)
                            throw new HinweisFehler(T.X("Der Ordner ist leer.", "The folder is empty."));
                    }
                    else
                        marke = "datei:" + new FileInfo(p).Length + "|" + zeit.Ticks;
                    if (etag == marke)
                        return new Quellenstand
                        {
                            Etag = etag,
                            Unveraendert = true,
                            Titel = Path.GetFileName(p),
                        };
                    var b = PaketPruefung.Pruefen(p, spiel, ct);
                    var s = new Quellenstand
                    {
                        Titel = Path.GetFileName(p),
                        Etag = marke,
                        Hinweis = b.Hindernis
                            ?? (
                                b.Auswahl
                                    ? T.X("Mehrere Fassungen gefunden. Such dir eine aus.", "Several versions found. Pick one.")
                                    : null
                            ),
                    };
                    foreach (var t in b.Teile)
                    {
                        var a = t.AlsAngebot();
                        a.Lokal = p;
                        a.Datum = zeit;
                        a.DateiName = Path.GetFileName(p);
                        a.DateiGroesse = t.Groesse;
                        s.Angebote.Add(a);
                    }
                    return s;
                },
                ct
            );
    }
}
