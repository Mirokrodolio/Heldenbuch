using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace Ancaria.Kern.Packer
{
    public sealed class Packauftrag
    {
        public string Original;
        public string[] Geaendert;
        public Modangaben Mod = new Modangaben();

        public string Ziel;

        public string ModsOrdner;
        public bool NummernUmziehen = true,
            Zip = true,
            Gegenprobe = true;

        public CancellationToken Abbruch;
    }

    public sealed class Packergebnis
    {
        public Aenderung Inhalt;
        public Zuordnung Nummern;
        public string Ordner,
            Zip;
        public bool Geschrieben;
        public bool? Stimmt;
        public List<string> Fehlt = new List<string>();
        public List<Nummernblock> Register = new List<Nummernblock>();
    }

    public static class Paket
    {
        public const string Version = "0.1.0";

        public static Packergebnis Packe(Packauftrag p, Action<string> melden = null)
        {
            var temp = Path.Combine(Path.GetTempPath(), "ancaria-packer-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Action<string> stand = t =>
            {
                p.Abbruch.ThrowIfCancellationRequested();
                melden?.Invoke(t);
            };
            try
            {
                return Packe(p, stand, temp);
            }
            finally
            {
                if (Directory.Exists(temp))
                    Directory.Delete(temp, true);
            }
        }

        static Packergebnis Packe(Packauftrag p, Action<string> stand, string temp)
        {
            if (string.IsNullOrWhiteSpace(p.Mod.Name))
                p.Mod.Name = p.Mod.Kennung;
            if (!Modangaben.KennungGueltig(p.Mod.Kennung))
                throw new ArgumentException(
                    T.X(
                        "Die Kennung darf nur Buchstaben, Ziffern, - und _ enthalten. Namen, die Windows selbst benutzt (con, aux, nul ...), gehen nicht.",
                        "The id may only contain letters, digits, - and _. Names that Windows uses itself (con, aux, nul ...) do not work."
                    )
                );
            if (p.Original == null || !File.Exists(Path.Combine(p.Original, "PAK\\Weapon.pak")))
                throw new InvalidDataException(
                    T.X(
                        "Im Originalordner fehlen die Spieldateien (PAK\\Weapon.pak): ",
                        "The original folder does not contain the game files (PAK\\Weapon.pak): "
                    ) + p.Original
                );

            bool selbst =
                p.Geaendert.Length == 1
                && Directory.Exists(p.Geaendert[0])
                && string.Equals(
                    Path.GetFullPath(p.Geaendert[0]).TrimEnd('\\'),
                    Path.GetFullPath(p.Original).TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase
                );

            var hinweise = new Aenderung();
            var modordner = new List<string>();
            var pfade = p
                .Geaendert.Select(
                    (x, i) =>
                    {
                        var m = Modeingabe.Finde(x, Path.Combine(temp, "eingabe" + i));
                        if (m != null)
                            modordner.Add(m);
                        return m ?? x;
                    }
                )
                .ToArray();
            using (var alt = Quelle.Oeffnen(true, p.Original))
            using (var neu0 = Quelle.Oeffnen(pfade))
            using (var neu = Modeingabe.Ausbreiten(alt, neu0, modordner, Path.Combine(temp, "ausgebreitet"), hinweise))
            {
                if (selbst && alt.AusBak == 0)
                    throw new InvalidDataException(
                        T.X(
                            "In diesem Spielordner liegen keine Sicherungen (.bak) des Karteneditors. Ohne das Original kann ich nichts vergleichen. Wähle ein unverändertes Spiel als Original.",
                            "This game folder has no backups (.bak) of the map editor. Without the original there is nothing to compare with. Choose an unchanged game as the original."
                        )
                    );
                if (!selbst && alt.AusBak > 0)
                    hinweise.Melde(
                        Stufe.Hinweis,
                        "In deinem Original hat ein Editor gespeichert. Verglichen wird mit seinen Sicherungen (.bak), also mit dem Stand davor.",
                        "An editor saved into your original. It is compared with the backups (.bak), that is with the files from before."
                    );
                if (neu.Anzahl == 0)
                    throw new InvalidDataException(
                        p.Geaendert.Any(x => Regex.IsMatch(x, @"\.(7z|rar|tar|gz)$", RegexOptions.IgnoreCase))
                            ? T.X(
                                "Dieses Archiv kann ich nicht öffnen, nur ZIP. Entpacke es zuerst und nimm dann den Ordner.",
                                "I cannot open this archive, only ZIP. Unpack it first and then take the folder."
                            )
                            : T.X("In der Eingabe ist keine Spieldatei zu finden.", "The input contains no game files.")
                    );
                var a = Vergleich.Berechne(alt, neu, stand);
                a.Meldungen.InsertRange(0, hinweise.Meldungen);
                var r = new Packergebnis { Inhalt = a, Nummern = new Zuordnung() };
                if (a.Leer)
                {
                    a.Melde(
                        Stufe.Hinweis,
                        "Es gibt keinen Unterschied, den ein Mod mitbringen könnte.",
                        "There is no difference a mod could carry."
                    );
                    return r;
                }
                var unsicher = Ausloeser.Unsicher(a);
                if (unsicher.Count > 0)
                    a.Melde(
                        Stufe.Warnung,
                        "Stellen, die beim Betreten etwas auslösen, klappen hier nur, solange kein anderer Mod mit eigenen Skripten installiert ist: "
                            + string.Join(", ", unsicher.Take(5)),
                        "Spots that trigger something when entered only work here while no other mod with scripts of its own is installed: "
                            + string.Join(", ", unsicher.Take(5))
                    );
                if (p.Gegenprobe)
                {
                    stand(T.X("Gegenprobe", "cross-check"));
                    var m = Path.Combine(temp, "mod");
                    Modordner.Schreibe(a, p.Mod, m, null);
                    var rest = Rundlauf(alt, neu, new[] { m }, Path.Combine(temp, "spiel"), t => p.Abbruch.ThrowIfCancellationRequested());
                    r.Stimmt = rest.Leer;
                    r.Fehlt = rest.Zusammenfassung();
                    if (r.Stimmt == true)
                        a.Melde(
                            Stufe.Gut,
                            "Gegenprobe bestanden: Original und Mod zusammen ergeben genau deine Dateien.",
                            "Cross-check passed: the original and the mod together give exactly your files."
                        );
                    else
                        a.Melde(
                            Stufe.Warnung,
                            "Gegenprobe: Nicht alles ließ sich übernehmen (" + string.Join(", ", r.Fehlt) + ").",
                            "Cross-check: not everything could be carried over (" + string.Join(", ", r.Fehlt) + ")."
                        );
                }
                var ordner = Path.Combine(p.Ziel, p.Mod.Kennung);
                if (p.NummernUmziehen || a.Zusatzpaks.Keys.Any(Vergleich.IstNeuesPak))
                {
                    stand(T.X("Nummern", "numbers"));
                    var andere = new List<KeyValuePair<string, Aenderung>>();
                    if (p.ModsOrdner != null && Directory.Exists(p.ModsOrdner))
                        foreach (var d in Directory.GetDirectories(p.ModsOrdner))
                            if (!Path.GetFileName(d).Equals(p.Mod.Kennung, StringComparison.OrdinalIgnoreCase))
                            {
                                var x = Modordner.Lies(d);
                                if (!x.Leer)
                                    andere.Add(new KeyValuePair<string, Aenderung>(Path.GetFileName(d), x));
                            }
                    var frueher = Path.Combine(ordner, Modordner.Paketdatei);
                    if (!File.Exists(frueher) && p.ModsOrdner != null)
                        frueher = Path.Combine(p.ModsOrdner, p.Mod.Kennung, Modordner.Paketdatei);
                    r.Nummern = Nummernumzug.Anwenden(
                        a,
                        new Spieldaten(alt),
                        p.Mod.Kennung,
                        Nummernregister.Lade(),
                        andere,
                        Zuordnung.AusPaket(frueher),
                        !p.NummernUmziehen
                    );
                }
                var spiel = new Spieldaten(alt);
                foreach (int q in a.Quests().Where(q => !spiel.Quests.ContainsKey(q)))
                    r.Register.Add(Block("quest", q, p.Mod.Kennung));
                foreach (var w in a.Waffen.Keys.Where(k => !spiel.Waffen.TryGetValue(k, out var o) || Nummernumzug.FreierPlatz(k, o)))
                    r.Register.Add(Block("item", (int)w, p.Mod.Kennung));
                foreach (var z in a.Zusatzpaks.Keys)
                    r.Register.Add(Block("pak", int.Parse(Vergleich.Zusatzpak.Match(z).Groups[2].Value), p.Mod.Kennung));
                var j = new Dictionary<string, object>
                {
                    { "format", 1 },
                    { "werkzeug", "Ancaria-Packer " + Version },
                    { "kennung", p.Mod.Kennung },
                    { "quelle", neu.IstW77Export ? "W77" : "Dateien" },
                    { "inhalt", a.Zusammenfassung() },
                    { "nummern", r.Nummern.AlsJson() },
                    {
                        "register",
                        r
                            .Register.Select(x =>
                                (object)
                                    new Dictionary<string, object>
                                    {
                                        { "art", x.art },
                                        { "von", x.von },
                                        { "bis", x.bis },
                                        { "mod", x.mod },
                                        { "kontakt", p.Mod.Autor },
                                    }
                            )
                            .ToList()
                    },
                    { "hinweise", a.Meldungen.Where(m => m.Stufe != Stufe.Gut).Select(m => m.Text).ToList() },
                };
                Modordner.Schreibe(a, p.Mod, ordner, j);
                r.Ordner = ordner = Path.GetFullPath(ordner);
                r.Geschrieben = true;
                if (p.Zip)
                    r.Zip = Modordner.Zip(ordner, Path.Combine(p.Ziel, p.Mod.Kennung + "-" + p.Mod.Dateiversion + ".zip"));
                return r;
            }
        }

        static Nummernblock Block(string art, int nr, string mod) =>
            new Nummernblock
            {
                art = art,
                von = nr,
                bis = nr,
                mod = mod,
            };

        public static Aenderung Rundlauf(string original, string[] geaendert, string[] modordner, string temp, Action<string> stand = null)
        {
            using (var alt = Quelle.Oeffnen(true, original))
            using (var neu = Quelle.Oeffnen(geaendert))
                return Rundlauf(alt, neu, modordner, temp, stand);
        }

        static Aenderung Rundlauf(Quelle alt, Quelle neu, string[] modordner, string temp, Action<string> stand)
        {
            Directory.CreateDirectory(temp);
            Mischer.Mische(alt, modordner.Select(Modordner.Lies).ToList(), temp, stand);
            foreach (var m in modordner)
                Mischer.Flicken(alt, m, temp);
            using (var misch = alt.Darueber(temp))
                return Vergleich.Berechne(misch, neu, stand);
        }

        public static Aenderung Rest(string original, string gemischt, string[] modordner, string[] geaendert, string temp)
        {
            using (var alt = Quelle.Oeffnen(true, original))
            {
                Directory.CreateDirectory(temp);
                var nur = modordner
                    .Select(Modordner.Lies)
                    .Select(m =>
                    {
                        var x = new Aenderung { Zusatzpaks = m.Zusatzpaks, Paknamen = m.Paknamen };
                        foreach (var k in m.Skripte.Where(k => k.Value.InLua.Length > 0))
                            x.Skripte[k.Key] = new Skriptaenderung { Ordner = k.Value.Ordner, Start = k.Value.InLua };
                        return x;
                    })
                    .ToList();
                using (var a = alt.Darueber(gemischt))
                {
                    Mischer.Mische(a, nur, temp);
                    foreach (var m in modordner)
                        Mischer.Flicken(alt, m, temp);
                }
                using (var a = alt.Darueber(gemischt))
                using (var b = a.Darueber(temp))
                using (var neu = Quelle.Oeffnen(geaendert))
                    return Vergleich.Berechne(b, neu);
            }
        }
    }
}
