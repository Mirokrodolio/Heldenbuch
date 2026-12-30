using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class SicherungInfo
    {
        public int Fassung { get; set; } = 1;
        public string Art { get; set; }
        public string Notiz { get; set; } = "";
        public DateTime Zeit { get; set; }
        public string Spielordner { get; set; }
        public string Spielweise { get; set; } = "";
        public string Fingerabdruck { get; set; }
        public List<ModEintrag> Mods { get; set; } = new List<ModEintrag>();
        public List<StandEintrag> Staende { get; set; } = new List<StandEintrag>();
        public List<DateiEintrag> Dateien { get; set; } = new List<DateiEintrag>();

        public sealed class ModEintrag
        {
            public string Id { get; set; }
            public string Version { get; set; }
            public string Name { get; set; }
        }

        public sealed class StandEintrag
        {
            public string Ort { get; set; }

            [System.Web.Script.Serialization.ScriptIgnore]
            public string Art => string.IsNullOrEmpty(Ort) ? Spielart.Alt : Ort;

            [System.Web.Script.Serialization.ScriptIgnore]
            public string Schluessel => Art == Spielart.Alt ? Datei : Spielart.Pfad(Art, Datei);
            public string Datei { get; set; }
            public string Name { get; set; }
            public string Held { get; set; }
            public int Klasse { get; set; }
            public int Stufe { get; set; }
            public DateTime Zeit { get; set; }
            public long Groesse { get; set; }
            public bool IstHeld { get; set; }
        }

        [System.Web.Script.Serialization.ScriptIgnore]
        public Dictionary<string, int> Modstaende =>
            Dateien
                .Where(d => !Staende.Any(s => s.Schluessel.Equals(d.Pfad, StringComparison.OrdinalIgnoreCase)))
                .Select(d => Modstand.Match(d.Pfad))
                .Where(m => m.Success)
                .GroupBy(m => m.Groups[1].Value)
                .ToDictionary(g => g.Key, g => g.Count());
        public static readonly Regex Modstand = new Regex(@"\Amods/([^/]+)/.+/(GAME\d+\.PAK|HERO\d+\.PAX)\z", RegexOptions.IgnoreCase);

        public sealed class DateiEintrag
        {
            public string Pfad { get; set; }
            public long Groesse { get; set; }
            public string Sha { get; set; }
            public long Zeit { get; set; }
        }
    }

    public sealed class Sicherung
    {
        public string Datei;
        public SicherungInfo Info;
        public long Groesse;
        public string Fehler;
        public string ArtText =>
            Info == null ? T.X("nicht lesbar", "cannot be read")
            : Info.Art == "start" ? T.X("vor dem Spielen", "before playing")
            : Info.Art == "vorher" ? T.X("vor dem Zurückholen", "before restoring")
            : Info.Art == "loeschen" ? T.X("vor dem Löschen", "before deleting")
            : Info.Art == "aendern" || AlteNotiz.IsMatch(Info.Notiz ?? "") ? T.X("automatisch", "automatic")
            : T.X("von dir", "made by you");

        static readonly Regex AlteNotiz = new Regex(@"\A(Vor dem (Ändern|Löschen) von|Before (changing|deleting)) ");
    }

    public static class Sicherungen
    {
        const string InfoName = "ancaria-sicherung.json";
        static readonly object Riegel = new object();
        public static string Ordner => Ablage.Sicherungen;

        public const string Truhe = "mods/shared-stash/stash.json";

        static List<KeyValuePair<string, string>> Quellen(string spiel)
        {
            var l = new List<KeyValuePair<string, string>>();
            foreach (var a in Spielart.Vorhandene(spiel))
                l.AddRange(Dateien.Alle(Path.Combine(spiel, Spielart.Rel(a)), Spielart.Pfad(a, "")));
            bool Unten(KeyValuePair<string, string> d) => Spielart.ArtVon(d.Key) == null;
            if (l.Where(Unten).Sum(d => new FileInfo(d.Value).Length) > 50 << 20)
                l.RemoveAll(Unten);
            var mods = Path.Combine(spiel, "mods");
            if (!Directory.Exists(mods))
                return l;
            foreach (var o in Directory.GetDirectories(mods))
            {
                var v = "mods/" + Path.GetFileName(o) + "/";
                l.AddRange(Dateien.Alle(Path.Combine(o, "saves"), v + "saves/"));
                l.AddRange(Dateien.Alle(Path.Combine(o, "save"), v + "save/"));
                var eigen = ModInfo.SpeicherVon(o);
                if (
                    eigen != null
                    && !Regex.IsMatch(eigen, @"\Asaves?(\\|\z)", RegexOptions.IgnoreCase)
                    && !Verknuepfung.Ist(Path.Combine(o, eigen))
                )
                    l.AddRange(Dateien.Alle(Path.Combine(o, eigen), v + eigen.Replace('\\', '/') + "/"));
                if (Verknuepfung.Ist(o))
                    continue;
                foreach (var f in Directory.GetFiles(o, "*.json"))
                    if (new FileInfo(f).Length < 8 << 20)
                        l.Add(new KeyValuePair<string, string>(v + Path.GetFileName(f), f));
            }
            foreach (var f in Directory.GetFiles(mods, "gear_*.json"))
                l.Add(new KeyValuePair<string, string>("mods/" + Path.GetFileName(f), f));
            l.RemoveAll(d => d.Key.EndsWith(Dateien.Neu));
            return l;
        }

        static bool IstStand(KeyValuePair<string, string> q) => Spielart.ArtVon(q.Key) != null;

        static bool Lohnt(KeyValuePair<string, string> q) => IstStand(q) || SicherungInfo.Modstand.IsMatch(q.Key);

        public static Sicherung Anlegen(string spiel, string art, string notiz = "", string spielweise = "")
        {
            lock (Riegel)
            {
                spiel = Dateien.Normal(spiel);
                var quellen = Quellen(spiel);
                if (!quellen.Any(Lohnt))
                {
                    if (art != "hand")
                        return null;
                    throw new HinweisFehler(T.X("Es gibt noch keine Spielstände zum Sichern.", "There are no saves to back up yet."));
                }
                var info = new SicherungInfo
                {
                    Art = art,
                    Notiz = notiz ?? "",
                    Zeit = DateTime.Now,
                    Spielordner = spiel,
                    Spielweise = spielweise ?? "",
                };
                var inhalt = new List<KeyValuePair<string, byte[]>>();
                foreach (var q in quellen)
                {
                    var d = Dateien.Lesen(q.Value);
                    inhalt.Add(new KeyValuePair<string, byte[]>(q.Key, d));
                    info.Dateien.Add(
                        new SicherungInfo.DateiEintrag
                        {
                            Pfad = q.Key,
                            Groesse = d.Length,
                            Sha = Dateien.Sha(d),
                            Zeit = File.GetLastWriteTimeUtc(q.Value).Ticks,
                        }
                    );
                    if (IstStand(q) && StandInfo.Passt(q.Key))
                    {
                        var ort = Spielart.ArtVon(q.Key);
                        var s = StandInfo.Lesen(d, Path.GetFileName(q.Value), File.GetLastWriteTime(q.Value));
                        info.Staende.Add(
                            new SicherungInfo.StandEintrag
                            {
                                Ort = ort == Spielart.Alt ? null : ort,
                                Datei = s.Datei,
                                Name = s.EigenerName,
                                Held = s.Held,
                                Klasse = s.Klasse,
                                Stufe = s.Stufe,
                                Zeit = s.Zeit,
                                Groesse = s.Groesse,
                                IstHeld = s.IstHeld,
                            }
                        );
                    }
                }
                info.Fingerabdruck = Fingerabdruck(info.Dateien);
                if (art == "start")
                {
                    var l = Alle().FirstOrDefault(s => s.Info != null && Dateien.Gleich(s.Info.Spielordner, spiel));
                    if (l != null && l.Info.Fingerabdruck == info.Fingerabdruck && Heil(l.Datei) == null)
                        return null;
                }
                try
                {
                    var da = ModListe.VomSpiel(spiel);
                    var an = GearZustand.Lesen(spiel).Angeschaltet(da);
                    info.Mods = da.Where(m => an.Contains(m.Id))
                        .Select(m => new SicherungInfo.ModEintrag
                        {
                            Id = m.Id,
                            Version = m.Version,
                            Name = m.Name,
                        })
                        .ToList();
                }
                catch (HinweisFehler) { }

                Directory.CreateDirectory(Ordner);
                var frei = new DriveInfo(Path.GetPathRoot(Ordner));
                long bedarf = info.Dateien.Sum(d => d.Groesse) + (20 << 20);
                try
                {
                    if (frei.AvailableFreeSpace < bedarf)
                        throw new HinweisFehler(
                            T.X("Für die Sicherung ist zu wenig Platz auf Laufwerk ", "Not enough free space for the backup on drive ")
                                + frei.Name
                        );
                }
                catch (IOException) { }
                var ziel = Path.Combine(Ordner, info.Zeit.ToString("yyyy-MM-dd_HH-mm-ss") + "_" + art + ".zip");
                for (int n = 2; File.Exists(ziel); n++)
                    ziel = Path.Combine(Ordner, info.Zeit.ToString("yyyy-MM-dd_HH-mm-ss") + "_" + art + "-" + n + ".zip");
                var tmp = ziel + Dateien.Neu;
                try
                {
                    Dateien.Schritt?.Invoke("sichern");
                    using (var f = new FileStream(tmp, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    {
                        using (var z = new ZipArchive(f, ZipArchiveMode.Create, true))
                        {
                            Rein(z, InfoName, System.Text.Encoding.UTF8.GetBytes(Js.Schreiben(Dto(info))), info.Zeit);
                            foreach (var d in inhalt)
                                Rein(
                                    z,
                                    d.Key,
                                    d.Value,
                                    new DateTime(info.Dateien.First(x => x.Pfad == d.Key).Zeit, DateTimeKind.Utc).ToLocalTime()
                                );
                        }
                        f.Flush(true);
                    }
                    var kaputt = Heil(tmp);
                    if (kaputt != null)
                        throw new IOException(kaputt);
                    File.Move(tmp, ziel);
                }
                catch
                {
                    try
                    {
                        File.Delete(tmp);
                    }
                    catch { }
                    throw;
                }
                return new Sicherung
                {
                    Datei = ziel,
                    Info = info,
                    Groesse = new FileInfo(ziel).Length,
                };
            }
        }

        static string Fingerabdruck(IEnumerable<SicherungInfo.DateiEintrag> d) =>
            Dateien.Sha(
                System.Text.Encoding.UTF8.GetBytes(
                    string.Join(
                        "\n",
                        d.Where(x => !Regex.IsMatch(x.Pfad, @"\Amods/[^/]+\z"))
                            .OrderBy(x => x.Pfad, StringComparer.Ordinal)
                            .Select(x => x.Pfad + "|" + x.Sha)
                    )
                )
            );

        static void Rein(ZipArchive z, string name, byte[] d, DateTime zeit)
        {
            var e = z.CreateEntry(name, CompressionLevel.Fastest);
            if (zeit.Year >= 1980 && zeit.Year < 2107)
                e.LastWriteTime = zeit;
            using (var s = e.Open())
                s.Write(d, 0, d.Length);
        }

        static Dictionary<string, object> Dto(SicherungInfo i) =>
            new Dictionary<string, object>
            {
                ["Fassung"] = i.Fassung,
                ["Art"] = i.Art,
                ["Notiz"] = i.Notiz,
                ["Zeit"] = i.Zeit.ToString("o"),
                ["Spielordner"] = i.Spielordner,
                ["Spielweise"] = i.Spielweise,
                ["Fingerabdruck"] = i.Fingerabdruck,
                ["Mods"] = i.Mods,
                ["Staende"] = i
                    .Staende.Select(s => new Dictionary<string, object>
                    {
                        ["Ort"] = s.Ort,
                        ["Datei"] = s.Datei,
                        ["Name"] = s.Name,
                        ["Held"] = s.Held,
                        ["Klasse"] = s.Klasse,
                        ["Stufe"] = s.Stufe,
                        ["Zeit"] = s.Zeit.ToString("o"),
                        ["Groesse"] = s.Groesse,
                        ["IstHeld"] = s.IstHeld,
                    })
                    .ToList(),
                ["Dateien"] = i.Dateien,
            };

        static byte[] Raus(ZipArchiveEntry e)
        {
            using (var s = e.Open())
            using (var m = new MemoryStream())
            {
                s.CopyTo(m);
                return m.ToArray();
            }
        }

        static SicherungInfo InfoLesen(ZipArchive z)
        {
            var e = z.GetEntry(InfoName);
            if (e == null)
                return null;
            var i = Js.Als<SicherungInfo>(System.Text.Encoding.UTF8.GetString(Raus(e)));
            if (i.Zeit.Kind == DateTimeKind.Utc)
                i.Zeit = i.Zeit.ToLocalTime();
            foreach (var s in i.Staende)
                if (s.Zeit.Kind == DateTimeKind.Utc)
                    s.Zeit = s.Zeit.ToLocalTime();
            return i;
        }

        public static string Heil(string datei)
        {
            try
            {
                using (var f = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                {
                    var i = InfoLesen(z);
                    if (i == null)
                        return T.X("Das ist keine Sicherung der Zentrale.", "This is not a backup made by this program.");
                    foreach (var d in i.Dateien)
                    {
                        var e = z.GetEntry(d.Pfad);
                        if (e == null || Dateien.Sha(Raus(e)) != d.Sha)
                            return T.X("In der Sicherung ist beschädigt: ", "Damaged inside the backup: ") + d.Pfad;
                    }
                    return null;
                }
            }
            catch (Exception e)
                when (e is IOException
                    || e is InvalidDataException
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is UnauthorizedAccessException
                )
            {
                return T.X("Die Sicherung ist nicht lesbar: ", "The backup cannot be read: ") + e.Message;
            }
        }

        public static List<Sicherung> Alle()
        {
            var l = new List<Sicherung>();
            if (!Directory.Exists(Ordner))
                return l;
            foreach (var d in Directory.GetFiles(Ordner, "*.zip"))
            {
                var s = new Sicherung { Datei = d, Groesse = new FileInfo(d).Length };
                try
                {
                    using (var f = new FileStream(d, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                        s.Info = InfoLesen(z);
                }
                catch (Exception e)
                    when (e is IOException
                        || e is InvalidDataException
                        || e is ArgumentException
                        || e is InvalidOperationException
                        || e is UnauthorizedAccessException
                    )
                {
                    s.Fehler = e.Message;
                }
                if (s.Info != null || s.Fehler != null)
                    l.Add(s);
            }
            return l.OrderByDescending(s => s.Info?.Zeit ?? File.GetLastWriteTime(s.Datei)).ToList();
        }

        public static StandInfo StandLesen(Sicherung s, string datei)
        {
            var d = Inhalt(s, Voll(datei));
            return d == null ? null : StandInfo.Lesen(d, Path.GetFileName(datei), s.Info?.Zeit ?? DateTime.MinValue);
        }

        public static byte[] Inhalt(Sicherung s, string pfad)
        {
            try
            {
                using (var f = new FileStream(s.Datei, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                {
                    var e = z.GetEntry(pfad);
                    return e == null ? null : Raus(e);
                }
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public sealed class Offen
        {
            public string Spielordner { get; set; }
            public string Datei { get; set; }
            public List<string> Staende { get; set; }
        }

        static string OffenPfad(string spiel) =>
            Path.Combine(Ablage.Einstellungen, "zurueckholen-offen_" + Ablage.Kennung(spiel) + ".json");

        public static Offen Unterbrochen(string spiel)
        {
            if (spiel == null)
                return null;
            try
            {
                var p = OffenPfad(spiel);
                var o = File.Exists(p) ? Js.Als<Offen>(Dateien.TextLesen(p)) : null;
                return o?.Datei != null && o.Staende != null ? o : null;
            }
            catch (Exception e)
                when (e is IOException || e is ArgumentException || e is InvalidOperationException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static void OffenLassen(string spiel) => OffenWeg(spiel);

        static void OffenWeg(string spiel)
        {
            try
            {
                File.Delete(OffenPfad(spiel));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public static Sicherung ZuEndeBringen(string spiel)
        {
            var o = Unterbrochen(spiel);
            if (o == null)
                return null;
            var s = Alle().FirstOrDefault(x => x.Info != null && Dateien.Gleich(x.Datei, o.Datei));
            if (s == null)
            {
                OffenWeg(spiel);
                throw new HinweisFehler(
                    T.X(
                        "Die Sicherung von damals gibt es nicht mehr. Hol dir auf der Seite Spielstände eine andere zurück.",
                        "That backup no longer exists. Restore another one on the Saves page."
                    )
                );
            }
            return Zurueckholen(s, spiel, o.Staende);
        }

        static void Reste(string spiel)
        {
            var o = Spielart.Alle(spiel).Select(a => Path.Combine(spiel, Spielart.Rel(a))).ToList();
            var alle = Path.Combine(spiel, "mods");
            o.Add(alle);
            try
            {
                if (Directory.Exists(alle))
                    foreach (var m in Directory.GetDirectories(alle))
                    {
                        if (!Verknuepfung.Ist(m))
                            o.Add(m);
                        var s = Path.Combine(m, "saves");
                        if (Directory.Exists(s))
                            o.AddRange(Directory.GetDirectories(s));
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            foreach (var x in o)
                try
                {
                    if (Directory.Exists(x))
                        foreach (var f in Directory.GetFiles(x, "*" + Dateien.Neu))
                            File.Delete(f);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public static Sicherung Zurueckholen(Sicherung s, string spiel, ICollection<string> staende)
        {
            lock (Riegel)
            {
                spiel = Dateien.Normal(spiel);
                if (!Spiel.Ordner(spiel))
                    throw new HinweisFehler(T.X("Kein Spielordner gewählt.", "No game folder selected."));
                Spiel.MussAusSein(spiel);
                if (staende.Count == 0)
                    throw new HinweisFehler(T.X("Kein Spielstand angehakt.", "No save ticked."));
                var vorhin = Unterbrochen(spiel);
                var kaputt = Heil(s.Datei);
                if (kaputt != null)
                    throw new HinweisFehler(kaputt);
                Sicherung vorher = null;
                Reste(spiel);
                if (Quellen(spiel).Any(Lohnt))
                    vorher = Anlegen(spiel, "vorher");
                var bereich = new HashSet<string>(
                    staende.Where(x => x != Truhe).Select(x => Spielart.Kennung(spiel, Spielart.ArtVon(Voll(x)) ?? Spielart.Alt, x)),
                    StringComparer.OrdinalIgnoreCase
                );
                var pfade = new HashSet<string>(staende.Where(x => x != Truhe).Select(Voll), StringComparer.OrdinalIgnoreCase);
                var ziele = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var x in pfade)
                {
                    var z = Ziel(spiel, x);
                    var art = Spielart.ArtVon(x);
                    if (Spielart.VomMod(art))
                    {
                        if (!File.Exists(Path.Combine(spiel, art.Replace('/', '\\'), "mod.lua")))
                            throw new HinweisFehler(
                                T.X(
                                    "Diese Spielstände gehören zu einem Mod, der nicht mehr da ist: ",
                                    "These saves belong to a mod that is no longer there: "
                                )
                                    + Spielart.Modname(art)
                                    + T.X(
                                        ". Hol ihn erst wieder, dann kannst du sie zurückholen.",
                                        ". Get it again first, then you can restore them."
                                    )
                            );
                    }
                    else if (!Directory.Exists(Path.GetDirectoryName(z)) && Spielart.ArtVon(x) != Spielart.Alt)
                        throw new HinweisFehler(
                            T.X(
                                "Diese Spielstände gehören zu Sacra Ancaria mit neuen Tieren. Bau es erst wieder ein, dann kannst du sie zurückholen.",
                                "These saves belong to Sacra Ancaria with the new animals. Install it again first, then you can restore them."
                            )
                        );
                    if (!ziele.Add(z))
                        throw new HinweisFehler(
                            T.X("Zwei der Spielstände kämen auf denselben Platz: ", "Two of these saves would go to the same slot: ")
                                + Path.GetFileName(x)
                                + T.X(". Nimm nur einen davon.", ". Take only one of them.")
                        );
                }
                bool Dabei(string p)
                {
                    if (p == Truhe)
                        return staende.Contains(Truhe) && Directory.Exists(Path.Combine(spiel, "mods", "shared-stash"));
                    if (Spielart.ArtVon(p) != null)
                        return pfade.Contains(p);
                    var t = p.Split('/');
                    return t.Length > 4
                        && t[0] == "mods"
                        && t[2] == "saves"
                        && bereich.Contains(t[3])
                        && Directory.Exists(Path.Combine(spiel, "mods", t[1]));
                }
                using (var f = new FileStream(s.Datei, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                {
                    var plan = s.Info.Dateien.Where(d => Dabei(d.Pfad) && Sicher(d.Pfad)).ToList();
                    if (!staende.All(x => plan.Any(p => p.Pfad.Equals(x == Truhe ? x : Voll(x), StringComparison.OrdinalIgnoreCase))))
                        throw new HinweisFehler(T.X("Diese Stände sind nicht in der Sicherung.", "These saves are not in the backup."));
                    var fertig = new List<Ersetzt>();
                    var neu = new List<string>();
                    try
                    {
                        foreach (var d in plan)
                        {
                            var ziel = Ziel(spiel, d.Pfad);
                            Directory.CreateDirectory(Path.GetDirectoryName(ziel));
                            var tmp = ziel + Dateien.Neu;
                            neu.Add(tmp);
                            var roh = Raus(z.GetEntry(d.Pfad));
                            Dateien.Daneben(tmp, roh);
                            File.SetLastWriteTimeUtc(tmp, new DateTime(d.Zeit, DateTimeKind.Utc));
                        }
                        Spiel.MussAusSein(spiel);
                        Dateien.Schreiben(
                            OffenPfad(spiel),
                            Js.Schreiben(
                                new Offen
                                {
                                    Spielordner = spiel,
                                    Datei = s.Datei,
                                    Staende = staende.ToList(),
                                }
                            )
                        );
                        foreach (var d in plan)
                        {
                            var ziel = Ziel(spiel, d.Pfad);
                            var alt = new Ersetzt(ziel);
                            Dateien.Einsetzen(ziel + Dateien.Neu, ziel);
                            fertig.Add(alt);
                        }

                        var mods = Path.Combine(spiel, "mods");
                        if (Directory.Exists(mods))
                            foreach (var o in Directory.GetDirectories(mods))
                            foreach (var b in bereich)
                            {
                                var q = Path.Combine(o, "saves", b);
                                if (!Directory.Exists(q))
                                    continue;
                                foreach (var x in Dateien.Alle(q).ToList())
                                {
                                    var p = "mods/" + Path.GetFileName(o) + "/saves/" + b + "/" + x.Key;
                                    if (plan.All(d => !d.Pfad.Equals(p, StringComparison.OrdinalIgnoreCase)))
                                    {
                                        var alt = new Ersetzt(x.Value);
                                        Dateien.Schritt?.Invoke("loeschen");
                                        File.Delete(x.Value);
                                        fertig.Add(alt);
                                    }
                                }
                            }
                    }
                    catch (Exception e)
                    {
                        var offen = new List<string>();
                        foreach (var r in Enumerable.Reverse(fertig))
                            try
                            {
                                r.Zurueck();
                            }
                            catch (Exception)
                            {
                                offen.Add(Path.GetFileName(r.Pfad));
                            }
                        if (offen.Count == 0)
                        {
                            OffenWeg(spiel);
                            if (vorhin != null)
                                try
                                {
                                    Dateien.Schreiben(OffenPfad(spiel), Js.Schreiben(vorhin));
                                }
                                catch (Exception f1) when (f1 is IOException || f1 is UnauthorizedAccessException) { }
                        }
                        if (e is HinweisFehler)
                            throw;
                        throw new HinweisFehler(
                            T.X("Das Zurückholen hat nicht geklappt: ", "Restoring failed: ")
                                + e.Message
                                + "\n\n"
                                + (
                                    offen.Count == 0
                                        ? T.X("Deine Stände sind wieder so wie vorher.", "Your saves are back to how they were.")
                                        : T.X(
                                            "Bitte hol die Sicherung „vor dem Zurückholen“ zurück. Betroffen: ",
                                            "Please restore the backup “before restoring”. Affected: "
                                        ) + string.Join(", ", offen)
                                ),
                            e
                        );
                    }
                    finally
                    {
                        foreach (var t in neu)
                            try
                            {
                                File.Delete(t);
                            }
                            catch (Exception) { }
                    }
                }
                OffenWeg(spiel);
                return vorher;
            }
        }

        sealed class Ersetzt
        {
            public readonly string Pfad;
            readonly byte[] alt;
            readonly DateTime zeit;

            public Ersetzt(string p)
            {
                Pfad = p;
                if (File.Exists(p))
                {
                    alt = File.ReadAllBytes(p);
                    zeit = File.GetLastWriteTimeUtc(p);
                }
            }

            public void Zurueck()
            {
                if (alt == null)
                {
                    File.Delete(Pfad);
                    return;
                }
                Dateien.Schreiben(Pfad, alt);
                File.SetLastWriteTimeUtc(Pfad, zeit);
            }
        }

        static string Voll(string x) => x.Contains("/") ? x : "save/" + x;

        static string Ziel(string spiel, string pfad)
        {
            var a = Spielart.ArtVon(pfad);
            if (a == Spielart.AltMods && (Spielart.Gleich(spiel, a, Spielart.Alt) || !Spielart.Offen(Path.Combine(spiel, Spielart.Rel(a)))))
                pfad = Spielart.Pfad(Spielart.Alt, Path.GetFileName(pfad));
            return Path.Combine(spiel, pfad.Replace('/', '\\'));
        }

        static bool Sicher(string p) => !p.Contains("..") && !p.Contains(":") && !p.StartsWith("/") && !p.Contains("\\");

        public const long Deckel = 2L << 30;

        public static List<Sicherung> Ueberzaehlig(IEnumerable<Sicherung> alle, string spiel, DateTime jetzt)
        {
            var weg = new List<Sicherung>();
            var meine = alle.Where(s => s.Info != null && Dateien.Gleich(s.Info.Spielordner, spiel))
                .OrderByDescending(s => s.Info.Zeit)
                .ToList();
            weg.AddRange(meine.Where(s => s.Info.Art == "vorher").Skip(20));
            foreach (var art in new[] { new { n = "aendern", letzte = 20 }, new { n = "loeschen", letzte = 10 } })
            {
                var l = meine.Where(s => s.Info.Art == art.n).ToList();
                var erste = new HashSet<Sicherung>(
                    l.Where(s => (jetzt - s.Info.Zeit).TotalDays <= 30).GroupBy(s => s.Info.Zeit.Date).Select(g => g.Last())
                );
                weg.AddRange(l.Skip(art.letzte).Where(s => !erste.Contains(s)));
            }
            var auto = meine.Where(s => s.Info.Art == "start").ToList();
            var bleibt = new HashSet<Sicherung>(auto.Take(12));
            foreach (var g in auto.Where(s => (jetzt - s.Info.Zeit).TotalDays <= 14).GroupBy(s => s.Info.Zeit.Date))
                bleibt.Add(g.First());
            foreach (
                var g in auto.Where(s => (jetzt - s.Info.Zeit).TotalDays <= 84)
                    .GroupBy(s => (int)Math.Floor((s.Info.Zeit.Date - new DateTime(2000, 1, 3)).TotalDays / 7))
            )
                bleibt.Add(g.First());
            foreach (var g in auto.GroupBy(s => s.Info.Zeit.Year * 12 + s.Info.Zeit.Month))
                bleibt.Add(g.First());
            weg.AddRange(auto.Where(s => !bleibt.Contains(s)));
            var rest = meine
                .Where(s => (s.Info.Art == "start" || s.Info.Art == "vorher" || s.Info.Art == "aendern") && !weg.Contains(s))
                .ToList();
            long summe = rest.Sum(s => s.Groesse);
            var fest = new HashSet<Sicherung>(rest.GroupBy(s => s.Info.Art).SelectMany(g => g.Take(5)));
            foreach (var s in Enumerable.Reverse(rest))
            {
                if (summe <= Deckel)
                    break;
                if (fest.Contains(s))
                    continue;
                weg.Add(s);
                summe -= s.Groesse;
            }
            return weg;
        }

        public static int Aufraeumen(string spiel)
        {
            lock (Riegel)
            {
                Reste(spiel);
                int n = 0;
                foreach (var s in Ueberzaehlig(Alle(), spiel, DateTime.Now))
                    try
                    {
                        File.Delete(s.Datei);
                        n++;
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                if (Directory.Exists(Ordner))
                    foreach (var t in Directory.GetFiles(Ordner, "*" + Dateien.Neu))
                        if (File.GetLastWriteTimeUtc(t) < DateTime.UtcNow.AddHours(-1))
                            try
                            {
                                File.Delete(t);
                            }
                            catch (IOException) { }
                return n;
            }
        }
    }
}
