using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Held;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Spielstand;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        public string Spielordner;
        public Func<string> OrdnerFragen = () => null;
        public Action<string> Werkzeug = s => { };
        public Action<Dictionary<string, object>> Nachricht = d => { };
        public Action<string> Oeffnen = s => { };
        readonly object riegel = new object();
        Spieltexte texte;
        string textordner;
        string wegordner,
            gefunden;

        public Buchdienst(string spiel)
        {
            var g = Gemerkt.Lesen();
            Spielordner = Spiel.Gilt(spiel, g, out wegordner);
            if (
                Spielordner != null
                && string.IsNullOrWhiteSpace(spiel)
                && string.IsNullOrWhiteSpace(g.Spielordner)
                && g.Wort("zuletzt", null) != Spielordner
            )
                try
                {
                    Merken("zuletzt", Spielordner);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            Direktstart.Geloest += pid =>
                Nachricht(
                    T1(
                        "ereignis",
                        "hinweis",
                        "text",
                        T.X(
                            "Sacred ist offen, liegt aber hinter einem anderen Fenster. Klick es unten in der Taskleiste an.",
                            "Sacred is open but behind another window. Click it in the taskbar."
                        )
                    )
                );
            Kleine();
        }

        static Dictionary<string, object> T1(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2)
                d[(string)kv[i]] = kv[i + 1];
            return d;
        }

        static string S(Dictionary<string, object> d, string n) => d != null && d.TryGetValue(n, out var v) ? v as string : null;

        static int Z(Dictionary<string, object> d, string n, int sonst) =>
            d != null && d.TryGetValue(n, out var v) && v != null ? Convert.ToInt32(v) : sonst;

        static bool B(Dictionary<string, object> d, string n) => d != null && d.TryGetValue(n, out var v) && v is bool b && b;

        static IEnumerable<object> L(Dictionary<string, object> d, string n) =>
            d != null && d.TryGetValue(n, out var v) && v is System.Collections.IEnumerable e && !(v is string)
                ? e.Cast<object>()
                : new object[0];

        static long Ms(DateTime t) => (long)(t.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;

        string O =>
            Spiel.Ordner(Spielordner)
                ? Spielordner
                : throw new HinweisFehler(
                    T.X("Ich finde Sacred nicht. Bitte wähle den Spielordner aus.", "I cannot find Sacred. Please choose the game folder.")
                );

        public Dictionary<string, object> Machen(string tu, Dictionary<string, object> d)
        {
            try
            {
                if (Sofort(tu, d, out var w))
                    return T1("ok", true, "wert", w);
                if (tu == "sacranetz")
                    SacraNetz();
                lock (riegel)
                    return T1("ok", true, "wert", Auftrag(tu, d ?? new Dictionary<string, object>()));
            }
            catch (Exception e) when (e is HinweisFehler || e is LeseFehler)
            {
                return T1("ok", false, "text", e.Message);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return T1("ok", false, "text", Dateigrund(e));
            }
            catch (Exception e)
            {
                return T1("ok", false, "text", T.X("Das hat nicht geklappt: ", "That did not work: ") + e.Message);
            }
        }

        string Dateigrund(Exception e)
        {
            int c = e.HResult & 0xFFFF;
            if (c == 112 || c == 39)
                return T.X("Auf dem Laufwerk ist kein Platz mehr.", "There is no space left on the drive.");
            if (e is UnauthorizedAccessException && Geschuetzt())
                return Vorgang.Geschuetzt;
            return c == 32 || c == 33 || e is UnauthorizedAccessException
                ? T.X(
                    "Eine Datei ist gerade in Benutzung oder gesperrt. Schließ andere Programme, die auf das Spiel zugreifen, und versuch es noch einmal.",
                    "A file is in use or locked. Close other programs that use the game and try again."
                )
                : T.X("Das hat nicht geklappt: ", "That did not work: ") + e.Message;
        }

        string schutzordner;
        bool schutz;

        bool Geschuetzt()
        {
            if (!Spiel.Ordner(Spielordner))
                return false;
            if (schutzordner != Spielordner)
            {
                schutz = !SacraPruefung.Schreibbar(Spielordner);
                schutzordner = Spielordner;
            }
            return schutz;
        }

        object Auftrag(string tu, Dictionary<string, object> d)
        {
            Artwache(d);
            switch (tu)
            {
                case "lage":
                    return Lage();
                case "staende":
                    return Staende();
                case "held":
                {
                    var h = Heldenamt.Lesen(O, S(d, "datei"));
                    h["nach"] = NachladenLesen(O, S(d, "datei"));
                    return h;
                }
                case "quests":
                    return Quests(S(d, "datei"));
                case "speichern":
                {
                    if (Laufstand(S(d, "datei")))
                        Laufwache(O);
                    var h = Heldenamt.Speichern(O, S(d, "datei"), Js.Als<Heldwunsch>(Js.Schreiben(d["wunsch"])), Laufstand(S(d, "datei")));
                    h["nach"] = NachladenLesen(O, S(d, "datei"));
                    return h;
                }
                case "mod":
                    return ModSchalten(S(d, "id"), B(d, "an"), B(d, "ja"));
                case "allesaus":
                {
                    var o = O;
                    var da = Mods();
                    var g = Gemerkt.Lesen();
                    Spielweisen.Aufheben(g, o, ModListe.VomSpiel(o));
                    g.AktivSetzen(o, null);
                    g.Schreiben();
                    var z = GearZustand.Lesen(o);
                    var vorher = z.Angeschaltet(da).Where(x => x != Bote).ToArray();
                    z.Setzen(da, new HashSet<string>());
                    z.Schreiben(o);
                    var st = Beides(Nachgleichen(o, out var hinweis), Kaputtsatz(o));
                    return T1("mods", ModListe1(), "vorher", vorher, "stuecke", st, "hinweis", hinweis);
                }
                case "alleszurueck":
                {
                    var o = O;
                    var da = Mods();
                    var z = GearZustand.Lesen(o);
                    var an = new HashSet<string>(L(d, "ids").Select(x => x.ToString()).Where(x => da.Any(m => m.Id == x && !m.Kaputt)));
                    if (z.Angeschaltet(da).Contains(Bote))
                        an.Add(Bote);
                    z.Setzen(da, an);
                    z.Schreiben(o);
                    var st = Nachgleichen(o, out var hinweis);
                    return T1("mods", ModListe1(), "stuecke", st, "hinweis", hinweis);
                }
                case "alsadmin":
                    AlsAdmin();
                    return null;
                case "grafik":
                    return Grafik();
                case "grafikwechsel":
                    if (!Enum.TryParse(S(d, "art"), out Bildart ziel))
                        throw new HinweisFehler("?");
                    Umschalten(O, ziel, B(d, "fremdweg"));
                    return Grafik();
                case "bild":
                    BildEinstellungen.Aendern(O, e => BildSetzen(e, S(d, "feld"), d["wert"]));
                    return Grafik();
                case "sacra":
                case "sacranetz":
                    return Sacra();
                case "sacramenge":
                    return SacraMenge(S(d, "was"));
                case "sacratun":
                    return SacraTun(S(d, "was"));
                case "sacrahalt":
                    SacraLauf.Von(O)?.Anhalten();
                    return Sacra();
                case "sacraok":
                    SacraLauf.Vergessen(O);
                    return Sacra();
                case "sacrafenster":
                    return SacraFenster();
                case "sicherungen":
                    return Sicherungsliste();
                case "sichern":
                    Sicherungen.Anlegen(O, "hand", S(d, "notiz") ?? "");
                    return Sicherungsliste();
                case "zurueckholen":
                {
                    var s = Sicherungen.Alle().FirstOrDefault(x => Path.GetFileName(x.Datei) == S(d, "datei"))
                        ?? throw new HinweisFehler(T.X("Diese Sicherung gibt es nicht mehr.", "This backup no longer exists."));
                    Sicherungen.Zurueckholen(s, O, L(d, "staende").Select(x => x.ToString()).ToList());
                    return Staende();
                }
                case "start":
                    return Start(d);
                case "ordner":
                {
                    var neu = OrdnerFragen();
                    if (neu == null)
                        return null;
                    if (!Spiel.Ordner(neu))
                        throw new HinweisFehler(T.X("In diesem Ordner liegt keine sacred.exe.", "There is no sacred.exe in this folder."));
                    return Nehmen(neu);
                }
                case "ordnernehmen":
                    return Nehmen(
                        Spiel.Ordner(gefunden)
                            ? gefunden
                            : throw new HinweisFehler(
                                T.X(
                                    "Dort liegt kein Sacred mehr. Wähl den Ordner bitte selbst aus.",
                                    "There is no Sacred there any more. Please choose the folder yourself."
                                )
                            )
                    );
                case "vorgemerkt":
                {
                    var l = Spielbruecke.Lage.Lesen(O, Gemerkt.Lesen());
                    var mod = Spielbruecke.Lage.ModOrdner(l.Da);
                    if (mod == null)
                        return null;
                    try
                    {
                        Spielbruecke.Angebotsdatei.Schreiben(mod, Spielbruecke.Angebotsdatei.Bauen(l, DateTime.UtcNow, null));
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                    var w = Spielbruecke.Wunsch.Lesen(mod, DateTime.UtcNow, out var grund);
                    if (w == null)
                    {
                        if (grund != null)
                            Spielbruecke.Wunsch.Loeschen(mod);
                        return null;
                    }
                    var p = Spielbruecke.Plan.Machen(w, l);
                    if (p.Leer)
                    {
                        Spielbruecke.Wunsch.Loeschen(mod);
                        return null;
                    }
                    return p.Zeilen().ToArray();
                }
                case "vormerktun":
                {
                    var g = Gemerkt.Lesen();
                    var l = Spielbruecke.Lage.Lesen(O, g);
                    var mod = Spielbruecke.Lage.ModOrdner(l.Da);
                    if (mod == null)
                        return null;
                    if (!B(d, "ja"))
                    {
                        Spielbruecke.Wunsch.Loeschen(mod);
                        return T1("text", T.X("Die Vormerkungen sind gelöscht.", "The marks are deleted."));
                    }
                    var w = Spielbruecke.Wunsch.Lesen(mod, DateTime.UtcNow, out _);
                    if (w == null)
                        return null;
                    var p = Spielbruecke.Plan.Machen(w, l);
                    var f = p.Ausfuehren(g, s => { });
                    Spielbruecke.Wunsch.Loeschen(mod);
                    var b = p.Bericht(f, DateTime.UtcNow);
                    Spielbruecke.Angebotsdatei.Schreiben(
                        mod,
                        Spielbruecke.Angebotsdatei.Bauen(Spielbruecke.Lage.Lesen(O, g), DateTime.UtcNow, b)
                    );
                    var st = Nachgleichen(O, out var hinweis);
                    return T1("text", (T.Deutsch ? b.Text.De : b.Text.En) + (st != null ? " " + st : ""), "hinweis", hinweis);
                }
                case "werkzeug":
                    Werkzeug(S(d, "seite"));
                    return null;
                case "oeffnen":
                {
                    var w = S(d, "was");
                    Oeffnen(
                        w == "spiel" ? O
                        : w == "mods" ? Path.Combine(O, "mods")
                        : w == "sicherungen" ? Sicherungen.Ordner
                        : w == "sacra" ? SacraQuelle.Seite
                        : w == "sacralog" ? SacraLauf.Von(O)?.Protokoll ?? throw new HinweisFehler("?")
                        : throw new HinweisFehler("?")
                    );
                    return null;
                }
            }
            if (werkzeuge.TryGetValue(tu, out var wt))
                return wt(d);
            throw new HinweisFehler("Unbekannter Auftrag: " + tu);
        }

        public Action<string> Adminstart = a =>
            Process
                .Start(
                    new ProcessStartInfo(System.Reflection.Assembly.GetEntryAssembly().Location, a)
                    {
                        Verb = "runas",
                        UseShellExecute = true,
                    }
                )
                ?.Dispose();

        void AlsAdmin()
        {
            var a = Environment
                .GetCommandLineArgs()
                .Skip(1)
                .Where(x => x != "--neustart")
                .Concat(new[] { "--neustart" })
                .Select(x => "\"" + x.TrimEnd('\\') + "\"");
            try
            {
                Adminstart(string.Join(" ", a));
            }
            catch (System.ComponentModel.Win32Exception)
            {
                throw new HinweisFehler(
                    T.X(
                        "Ohne die Erlaubnis kann ich in diesem Ordner nichts ändern.",
                        "Without the permission I cannot change anything in this folder."
                    )
                );
            }
            Zumachen();
        }

        object Nehmen(string ordner)
        {
            var weg = Spiel.Ordner(Spielordner) ? null : Spielordner ?? wegordner;
            Spielordner = Dateien.Normal(ordner);
            wegordner = gefunden = null;
            var g = Gemerkt.Lesen();
            g.Spielordner = Spielordner;
            if (weg != null)
                g.Programm["statt"] = weg;
            g.Schreiben();
            return Lage();
        }

        object Ohnespiel()
        {
            var weg = Spielordner ?? wegordner;
            if (weg != null && !Spiel.Ordner(gefunden))
                gefunden = Spiel.Finden(Gemerkt.Lesen().Spielordner).FirstOrDefault();
            return T1(
                "spiel",
                null,
                "einst",
                Einst1(),
                "wegordner",
                weg,
                "wegda",
                weg != null && Directory.Exists(weg),
                "gefunden",
                weg == null ? null : gefunden
            );
        }

        List<ModInfo> Mods() => ModListe.VomSpiel(O).Where(m => !m.Test && m.Id != "hello").ToList();

        object Lage()
        {
            if (Spielordner == null && Spiel.Ordner(wegordner))
                Spielordner = wegordner;
            if (!Spiel.Ordner(Spielordner))
                return Ohnespiel();
            var o = O;
            Rebornweg(o);
            Artabgleich(o);
            var i = Spiel.Info(o);
            var g = Gemerkt.Lesen();
            var da = Mods();
            Spielweisen.Beschriften(g);
            var weisen = Spielweisen
                .Feste(da)
                .Concat(g.Spielweisen.Where(w => !Spielweisen.Automatisch(w)))
                .Select(w =>
                    T1(
                        "id",
                        w.Id,
                        "n",
                        w.Name,
                        "t",
                        w.Text,
                        "b",
                        w.Bild,
                        "mods",
                        Spielweisen.Ziel(w, da).ToArray(),
                        "fehlt",
                        Spielweisen.Fehlend(w, da).Select(x => ModTexte.Name(x) ?? x).ToArray()
                    )
                )
                .ToArray();
            var off = Offen1(o);
            return T1(
                "spiel",
                o,
                "version",
                i.Version,
                "sprache",
                i.SpracheText,
                "bild",
                i.Bild,
                "gear",
                i.Gear,
                "laeuft",
                i.Laeuft,
                "weise",
                g.AktivIn(o),
                "weisen",
                weisen,
                "mods",
                i.ModsMoeglich || da.Count > 0 ? ModListe1() : new object[0],
                "staende",
                Staende(),
                "spielart",
                Spielart1(),
                "grafik",
                Grafik(),
                "modkaputt",
                ListeKaputt(),
                "modsaus",
                i.ModsMoeglich ? null
                    : i.Bild == null && !i.Original ? "bild"
                    : "gear",
                "schutz",
                Geschuetzt(),
                "einrichten",
                off.Any(p => p.Kann),
                "fehlt",
                off.FirstOrDefault(p => p.Neu && p.Kann)?.Titel,
                "weiter",
                Startzettel.Lesen(o) is Startzettel sz && sz.SollWeiter ? sz.Wohin ?? "seite" : null,
                "vorsorge",
                Vorsorge1(),
                "einst",
                Einst1(),
                "zurueckoffen",
                Zurueckoffen(o),
                "eigenreborn",
                Rebornstart.Da(o),
                "buchneu",
                buchneu?.Version
            );
        }

        string ListeKaputt()
        {
            try
            {
                GearZustand.Lesen(O);
                return null;
            }
            catch (HinweisFehler e)
            {
                return e.Message;
            }
        }

        object ModListe1()
        {
            var da = Mods();
            GearZustand z;
            try
            {
                z = GearZustand.Lesen(O);
            }
            catch (HinweisFehler)
            {
                z = GearZustand.AusText("");
            }
            var an = z.Angeschaltet(da);
            var eigen = Eigenquellen(O);
            bool original = Umschalter.Lesen(O).Aktiv == Bildart.Original;
            var reborn = da.Any(m => m.Id == Reborn.Id) ? Reborn.Hinweis(O, Spiel.Info(O).Sprache) : null;
            string[] Fehlt(ModInfo m) => m.Braucht.Where(x => !da.Any(y => y.Id == x && !y.Kaputt)).ToArray();
            return da.Select(m =>
                    T1(
                        "fest",
                        m.Id == Bote,
                        "fehlt",
                        Fehlt(m),
                        "fehltn",
                        Fehlt(m).Select(Bestand.Klarname).ToArray(),
                        "i",
                        m.Id,
                        "n",
                        m.Anzeigename,
                        "t",
                        m.Kurz,
                        "g",
                        ModTexte.Gruppe(m.Id),
                        "v",
                        m.Version,
                        "an",
                        an.Contains(m.Id),
                        "kaputt",
                        m.Fehler,
                        "wer",
                        Wer(m.Id, m.Autor),
                        "werzeile",
                        Werzeile(m.Id, m.Autor),
                        "seite",
                        Schild(Modseite(m.Id, eigen(m.Id))),
                        "braucht",
                        m.Braucht.Select(x => ModTexte.Name(x) ?? x).ToArray(),
                        "dreht",
                        m.Einstellungsarten.Count,
                        "drehtmehr",
                        m.EinstellungenUnklar,
                        "original",
                        m.Id == Reborn.Id ? reborn
                            : original ? ModTexte.ImOriginal(m.Id)
                            : null,
                        "eigenstaende",
                        Staendeart(m)
                    )
                )
                .ToArray();
        }

        static string Staendeart(ModInfo m) =>
            m.Speicher == null ? null
            : m.Speicher.Equals("save", StringComparison.OrdinalIgnoreCase) ? "buch"
            : "spiel";

        object ModSchalten(string id, bool an, bool ja)
        {
            var da = Mods();
            var m = da.FirstOrDefault(x => x.Id == id)
                ?? throw new HinweisFehler(T.X("Diesen Mod gibt es nicht mehr.", "This mod no longer exists."));
            if (an && m.Kaputt)
                throw new HinweisFehler(m.Fehler);
            var z = GearZustand.Lesen(O);
            var artvor = Spielart.Geltend(O);
            var vorher = z.Angeschaltet(da);
            var nachher = new HashSet<string>(vorher);
            var fehlt = new List<string>();
            string Namen(IEnumerable<ModInfo> l) => string.Join(", ", l.Select(x => x.Anzeigename));
            if (an)
            {
                var soll = ModListe.MitBedarf(new[] { id }, da.Where(x => !x.Kaputt), fehlt);
                if (fehlt.Count > 0)
                    throw new HinweisFehler(
                        T.X("Dafür fehlt noch: ", "This still needs: ") + string.Join(", ", fehlt.Select(x => ModTexte.Name(x) ?? x))
                    );
                var streit = da.Where(x => soll.Contains(x.Id))
                    .Select(x => new
                    {
                        x,
                        mit = da.Where(y => vorher.Contains(y.Id) && !soll.Contains(y.Id) && !ModListe.Vertragen(x, y)).ToList(),
                    })
                    .Where(x => x.mit.Count > 0)
                    .ToList();
                var aus = streit.SelectMany(x => x.mit).Distinct().ToList();
                var auch = aus.SelectMany(x => ModListe.Abhaengige(x.Id, da, vorher)).Distinct().Except(aus).ToList();
                if (aus.Count > 0 && !ja)
                    return T1(
                        "frage",
                        T.X("Das verträgt sich nicht", "These do not go together"),
                        "text",
                        string.Join(
                            "\n",
                            streit.Select(x =>
                                x.x.Anzeigename + T.X(" läuft nicht zusammen mit: ", " does not run together with: ") + Namen(x.mit) + "."
                            )
                        )
                            + (
                                auch.Count > 0
                                    ? T.X(
                                        "\n\nDiese brauchen einen davon und gehen dann mit aus: ",
                                        "\n\nThese need one of them and go off too: "
                                    )
                                        + Namen(auch)
                                        + "."
                                    : ""
                            )
                            + T.X(
                                "\n\nIm Spiel liegen dürfen sie alle, aber nicht zugleich an sein.",
                                "\n\nThey may all be in the game, but not on at the same time."
                            ),
                        "ja",
                        aus.Count + auch.Count > 1
                            ? T.X("Bisherige ausschalten", "Turn the old ones off")
                            : T.X("Bisherigen ausschalten", "Turn the old one off")
                    );
                nachher.UnionWith(soll);
                nachher.ExceptWith(aus.Concat(auch).Select(x => x.Id));
            }
            else
            {
                var auch = ModListe.Abhaengige(id, da, vorher);
                if (auch.Count > 0 && !ja)
                    return T1(
                        "frage",
                        m.Anzeigename + T.X(" ausschalten?", ": turn off?"),
                        "text",
                        T.X("Ohne ihn laufen diese Mods nicht: ", "These mods do not run without it: ")
                            + Namen(auch)
                            + T.X(".\n\nIch schalte sie gleich mit aus.", ".\n\nI turn them off along with it."),
                        "ja",
                        T.X("Alle ausschalten", "Turn all off")
                    );
                foreach (var x in auch)
                    nachher.Remove(x.Id);
                nachher.Remove(id);
            }
            z.Setzen(da, nachher);
            z.Schreiben(O);
            var g = Gemerkt.Lesen();
            g.AktivSetzen(O, null);
            g.Schreiben();
            var stuecke = Beides(Nachgleichen(O, out var hinweis), Kaputtsatz(O));
            string[] Klar(IEnumerable<string> l) => l.Where(x => x != id).Select(x => ModTexte.Name(x) ?? x).ToArray();
            return T1(
                "mods",
                ModListe1(),
                "stuecke",
                stuecke,
                "eigenstaende",
                da.Where(x => nachher.Contains(x.Id) && !vorher.Contains(x.Id)).Select(Staendeart).FirstOrDefault(x => x != null),
                "artneu",
                Spielart.Geltend(O) != artvor,
                "hinweis",
                hinweis,
                "auch",
                Klar(an ? nachher.Except(vorher) : vorher.Except(nachher)),
                "weg",
                Klar(an ? vorher.Except(nachher) : new string[0])
            );
        }

        object[] Staende() =>
            Stand
                .Alle(O)
                .Select(s =>
                    (object)T1(
                        "datei",
                        s.Datei,
                        "nr",
                        s.Nummer,
                        "titel",
                        s.Titel,
                        "eigen",
                        s.EigenerName,
                        "held",
                        s.IstHeld,
                        "netz",
                        s.Netz,
                        "name",
                        s.Held.Name,
                        "klasse",
                        s.Held.Klasse,
                        "stufe",
                        s.Held.Stufe,
                        "gold",
                        s.Held.Gold,
                        "zeit",
                        Ms(s.Zeit),
                        "spielzeit",
                        s.Spielzeit,
                        "fehler",
                        s.Fehler ?? (s.IstHeld ? Heldenamt.Schaden(O, s.Datei) : null),
                        "warnung",
                        s.Warnung,
                        "bild",
                        Bmp(s.Bild)
                    )
                )
                .ToArray();

        static string Bmp(ushort[] p)
        {
            if (p == null)
                return null;
            const int b = Stand.BildBreite,
                h = Stand.BildHoehe;
            var d = new byte[54 + b * h * 3];
            void I(int q, int v) => BitConverter.GetBytes(v).CopyTo(d, q);
            d[0] = (byte)'B';
            d[1] = (byte)'M';
            I(2, d.Length);
            I(10, 54);
            I(14, 40);
            I(18, b);
            I(22, h);
            d[26] = 1;
            d[28] = 24;
            I(34, b * h * 3);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < b; x++)
            {
                int v = p[y * b + x],
                    q = 54 + ((h - 1 - y) * b + x) * 3;
                d[q] = (byte)((v & 15) * 17);
                d[q + 1] = (byte)((v >> 4 & 15) * 17);
                d[q + 2] = (byte)((v >> 8 & 15) * 17);
            }
            return "data:image/bmp;base64," + Convert.ToBase64String(d);
        }

        object Quests(string datei)
        {
            var s = Stand.Kurz(Heldenamt.Pfad(O, datei));
            if (s.Fehler != null)
                throw new LeseFehler(s.Fehler);
            if (s.IstHeld)
                return new object[0];
            if (texte == null || textordner != O)
            {
                texte = new Spieltexte(O);
                textordner = O;
            }
            return s.QuestsLesen(texte)
                .Quests.Where(q => q.Lage != Spielstand.Lage.Fern && q.Lage != Spielstand.Lage.Zufall)
                .Select(q =>
                    T1(
                        "nr",
                        q.Nummer,
                        "lage",
                        q.Lage.ToString().ToLowerInvariant(),
                        "n",
                        q.Titel,
                        "z",
                        q.Ziel,
                        "haupt",
                        q.Haupt,
                        "buch",
                        q.ImBuch,
                        "x",
                        q.KarteX,
                        "y",
                        q.KarteY,
                        "rat",
                        q.Problem != null ? q.Rat : null,
                        "text",
                        q.Buch.Take(3).ToArray()
                    )
                )
                .ToArray();
        }

        object Grafik()
        {
            var l = Umschalter.Lesen(O);
            var e = BildEinstellungen.Lesen(O);
            var a = BildEinstellungen.Moeglich(out int takt);
            return T1(
                "aktiv",
                l.Aktiv?.ToString(),
                "fremd",
                l.Fremd,
                "bildDa",
                l.SacredBildDa,
                "bildVersion",
                l.SacredBildVersion,
                "sacraDa",
                l.Sacra.Eingebaut || l.Sacra.VonHand,
                "sacraFehlt",
                l.SacraFehlt,
                "lader",
                l.NurLader && l.Aktiv == Bildart.SacraAncaria && Spielart.EigeneStaende(O),
                "sacraVersion",
                l.Sacra.Version,
                "sacraNeu",
                SacraNeu(l.Sacra),
                "halb",
                l.Sacra.Halb,
                "lauf",
                SacraLauf.Von(O) is SacraLauf q && q.Laeuft ? (object)q.Anteil : null,
                "breite",
                e.Breite,
                "hoehe",
                e.Hoehe,
                "fenster",
                e.Fenster.ToString(),
                "rate",
                e.Bildrate,
                "vsync",
                e.VSync,
                "schaerfe",
                e.Schaerfe,
                "kanten",
                e.Kanten,
                "nah",
                e.Naehe,
                "fragen",
                e.Nachfragen,
                "vollbild",
                e.KannVollbild,
                "takt",
                takt,
                "aufl",
                a.Select(x => new[] { x.Item1, x.Item2 }).ToArray()
            );
        }

        static void BildSetzen(BildEinstellungen e, string feld, object wert)
        {
            int Zahl() => Convert.ToInt32(wert);
            switch (feld)
            {
                case "aufl":
                {
                    var t = ((string)wert).Split('x');
                    e.Aufloesung(int.Parse(t[0]), int.Parse(t[1]));
                    break;
                }
                case "fenster":
                    e.Fenster = (Fensterart)Enum.Parse(typeof(Fensterart), (string)wert);
                    break;
                case "rate":
                    e.Bildrate = Math.Max(0, Math.Min(1000, Zahl()));
                    break;
                case "vsync":
                    e.VSync = (bool)wert;
                    break;
                case "schaerfe":
                    e.Schaerfe = (string)wert;
                    break;
                case "kanten":
                    e.Kanten = (string)wert;
                    break;
                case "nah":
                    e.Naehe = (string)wert;
                    break;
                case "fragen":
                    e.Nachfragen = (bool)wert;
                    break;
                default:
                    throw new HinweisFehler("?");
            }
        }

        static bool Gleich1(SicherungInfo i, SicherungInfo.StandEintrag a, SicherungInfo.StandEintrag b)
        {
            string S1(SicherungInfo.StandEintrag x) => i.Dateien.FirstOrDefault(d => d.Pfad == Spielart.Pfad(x.Art, x.Datei))?.Sha;
            return S1(a) == S1(b);
        }

        object Sicherungsliste()
        {
            var o = O;
            var hier = Spielart.Geltend(o);
            var t = Path.Combine(o, Sicherungen.Truhe.Replace('/', '\\'));
            var truhe =
                !Directory.Exists(Path.GetDirectoryName(t)) ? null
                : File.Exists(t) ? Dateien.Sha(Dateien.Lesen(t))
                : "";
            string Fremd(SicherungInfo i) => i.Spielordner == null || Dateien.Gleich(i.Spielordner, o) ? null : i.Spielordner;
            return Sicherungen
                .Alle()
                .Where(s => s.Info != null)
                .OrderByDescending(s => s.Info.Zeit)
                .Select(s =>
                    T1(
                        "fremd",
                        Fremd(s.Info),
                        "truhe",
                        truhe != null && s.Info.Dateien.Any(d => d.Pfad == Sicherungen.Truhe && d.Sha != truhe),
                        "datei",
                        Path.GetFileName(s.Datei),
                        "art",
                        s.ArtText,
                        "notiz",
                        s.Info.Notiz,
                        "zeit",
                        Ms(s.Info.Zeit),
                        "staende",
                        s.Info.Staende.Where(x =>
                                x.Art != Spielart.AltMods
                                || !s.Info.Staende.Any(y => y.Art == Spielart.Alt && y.Datei == x.Datei && Gleich1(s.Info, x, y))
                            )
                            .OrderBy(x => x.Art == hier ? 0 : 1)
                            .Select(x =>
                                T1(
                                    "id",
                                    x.Schluessel,
                                    "wo",
                                    s.Info.Staende.Any(y => y.Art != x.Art && y.Art != Spielart.AltMods) ? Spielart.Wo(o, x.Art) : null,
                                    "art",
                                    x.Art,
                                    "datei",
                                    x.Datei,
                                    "held",
                                    x.Held,
                                    "stufe",
                                    x.Stufe,
                                    "name",
                                    x.Name
                                )
                            )
                            .ToArray(),
                        "modstaende",
                        s.Info.Modstaende.Select(x =>
                                T1("n", s.Info.Mods.FirstOrDefault(m => m.Id == x.Key)?.Name ?? ModTexte.Name(x.Key) ?? x.Key, "z", x.Value)
                            )
                            .ToArray()
                    )
                )
                .ToArray();
        }

        void Begleiten(string o, int pid, int nr, string name, bool nochmal, DateTime logvorher, string exe = "sacred.exe")
        {
            string f = null;
            var log = Path.Combine(o, "SacredBild.log");
            var ab = new CancellationTokenSource();
            bool schwarz = false;
            var wache = new Thread(() =>
            {
                for (int i = 0; i < 24 && !schwarz; i++)
                {
                    Thread.Sleep(500);
                    try
                    {
                        if (File.GetLastWriteTimeUtc(log) == logvorher)
                            continue;
                        using (
                            var s = new StreamReader(
                                new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
                            )
                        )
                            schwarz = i > 0 && s.ReadToEnd().Contains(SchwarzText);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                if (schwarz)
                    ab.Cancel();
            })
            {
                IsBackground = true,
            };
            wache.Start();
            if (nr >= 0)
            {
                Nachricht(
                    T1(
                        "ereignis",
                        "start",
                        "text",
                        T.X("Sacred startet, dein Spielstand wird geladen.", "Sacred is starting, your save is loading.")
                    )
                );
                try
                {
                    using (var q = Process.GetProcessById(pid))
                        f = Direktstart.Laden(q, nr, 180, ab.Token);
                }
                catch (Exception e)
                    when (e is ArgumentException || e is InvalidOperationException || e is System.ComponentModel.Win32Exception)
                {
                    f = T.X("Das Spiel wurde beendet.", "The game was closed.");
                }
            }
            if (!schwarz)
                Nachricht(T1("ereignis", f == null ? "imspiel" : "hinweis", "text", f));
            wache.Join();
            if (!schwarz && f == null && Spiel.Laeuft(o))
            {
                var nach = Gemerkt.Lesen().Wort("nachstart", "offen");
                if (nach != "offen")
                    Fenster(nach);
            }
            if (schwarz)
            {
                if (!nochmal)
                {
                    Nachricht(
                        T1(
                            "ereignis",
                            "hinweis",
                            "text",
                            T.X(
                                "Sacred zeigt kein Bild. Bitte beende es mit Alt+F4 und starte den Rechner einmal neu.",
                                "Sacred shows no picture. Please close it with Alt+F4 and restart the computer once."
                            )
                        )
                    );
                }
                else
                {
                    Nachricht(
                        T1(
                            "ereignis",
                            "start",
                            "text",
                            T.X(
                                "Das Bild blieb schwarz. Ich starte Sacred noch einmal.",
                                "The picture stayed black. Starting Sacred once more."
                            )
                        )
                    );
                    startet = true;
                    try
                    {
                        Spiel.Beenden(pid, 5000);
                    }
                    catch (System.ComponentModel.Win32Exception) { }
                    Thread.Sleep(800);
                    try
                    {
                        if (nr >= 0)
                            Direktstart.Zettel(o, nr);
                        var vorher = File.GetLastWriteTimeUtc(log);
                        var p = Spiel.Starten(o, nr >= 0 || Gemerkt.Lesen().Ja("film", false) ? "-nomovie" : "", exe);
                        int neu = p.Id;
                        startet = false;
                        Ancaria.Kern.Rettung.Rueckblick.Gestartet(o, name, p);
                        Begleiten(o, neu, nr, name, false, vorher, exe);
                        return;
                    }
                    catch (HinweisFehler e)
                    {
                        startet = false;
                        Nachricht(T1("ereignis", "hinweis", "text", e.Message));
                    }
                }
            }
            while (Spiel.Laeuft(o))
                Thread.Sleep(1500);
            Rebornweg(o);
            Nachricht(T1("ereignis", "zurueck"));
        }

        void Rebornweg(string o)
        {
            if (startet)
                return;
            try
            {
                Rebornstart.Zurueck(o);
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException) { }
        }

        volatile bool startet;

        void Rebornhin(string o, bool mods)
        {
            var l = Rebornstart.Vorbereiten(o, mods);
            if (l.Count > 0)
                Nachricht(
                    T1(
                        "ereignis",
                        "start",
                        "bleibt",
                        true,
                        "text",
                        T.X("Für ReBorn HD aus: ", "Off for ReBorn HD: ")
                            + string.Join(", ", l)
                            + T.X(". Danach ist alles wieder an.", ". Everything is on again afterwards.")
                    )
                );
        }

        public static string SchwarzText = "presenting failed";

        void Verbinden(string o)
        {
            const string b = Bote;
            try
            {
                var bei = Beigelegt(b);
                var da = ModListe.VomSpiel(o);
                var alt = da.FirstOrDefault(m => m.Id == b);
                if (bei != null && (alt == null || alt.Kaputt || ModListe.Vergleiche(bei.Version, alt.Version) > 0))
                {
                    Spielartwerk.Loslassen(o);
                    Beilegen(b);
                    return;
                }
                if (alt == null || alt.Kaputt)
                    return;
                var z = GearZustand.Lesen(o);
                var an = z.Angeschaltet(da);
                if (an.Add(b))
                {
                    z.Setzen(da, an);
                    z.Schreiben(o);
                }
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException) { }
        }

        object Start(Dictionary<string, object> d)
        {
            try
            {
                return Start1(d);
            }
            finally
            {
                startet = false;
            }
        }

        object Start1(Dictionary<string, object> d)
        {
            var o = O;
            Spiel.MussAusSein(o);
            Rebornweg(o);
            startet = true;
            bool reborn = S(d, "exe") == "reborn";
            if (reborn && !Rebornstart.Da(o))
                throw new HinweisFehler(
                    T.X(
                        "Die SacredReborn.exe liegt nicht mehr in deinem Spielordner.",
                        "SacredReborn.exe is no longer in your game folder."
                    )
                );
            if (reborn && Umschalter.Lesen(o).Aktiv == Bildart.SacraAncaria)
                throw new HinweisFehler(
                    T.X(
                        "Das eigenständige ReBorn HD startet das Buch nur mit SacredBild oder der alten Grafik. Stell sie zuerst unter Grafik um.",
                        "The book starts the standalone ReBorn HD only with SacredBild or the old graphics. Change it under Graphics first."
                    )
                );
            if (!Geschuetzt())
                try
                {
                    Abschliessen(o);
                }
                catch (Exception e) when (Normal(e)) { }
            var erst = Startfrage(o, d);
            if (erst != null)
                return erst;
            SucheWeicht();
            Einbau.VorDemStart(o);
            var info = Spiel.Info(o);
            var id = S(d, "weise") ?? "jetzt";
            int nr = Z(d, "stand", -1);
            var da = ModListe.VomSpiel(o);
            var g = Gemerkt.Lesen();
            Spielweisen.Beschriften(g);
            var w =
                id == "jetzt" ? null
                : id == "fest-ohne-mods" ? new Spielweise { Id = id, Name = T.X("Ohne Mods", "Without mods") }
                : Spielweisen.Feste(da).Concat(g.Spielweisen).FirstOrDefault(x => x.Id == id)
                    ?? throw new HinweisFehler(T.X("Diese Mod-Auswahl gibt es nicht mehr.", "This mod selection no longer exists."));
            if (g.Ja("sichern", true) && !B(d, "ohnesichern"))
                try
                {
                    Sicherungen.Anlegen(o, "start", "", w?.Name ?? "");
                    Sicherungen.Aufraeumen(o);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler)
                {
                    return T1("frage", "sichern", "text", e is HinweisFehler ? e.Message : Dateigrund(e));
                }
            if (!B(d, "so"))
                VorsorgeVorStart(o, g);
            var film = nr >= 0 || g.Ja("film", false) ? "-nomovie" : "";
            if (info.ModsMoeglich)
            {
                if (L(d, "aus").Any())
                    Ancaria.Kern.Rettung.Eingriff.Ausschalten(o, L(d, "aus").Select(x => x.ToString()));
                if (w != null)
                    Spielweisen.Umstellen(g, w, o, da);
                if (reborn)
                    Rebornhin(o, true);

                if (id != "fest-ohne-mods" && !L(d, "aus").Any(x => x.ToString() == Bote))
                    Verbinden(o);
                try
                {
                    var jetzt = ModListe.VomSpiel(o);
                    var laeuft = GearZustand.Lesen(o).Angeschaltet(jetzt);
                    Questsatz.Bauen(o, jetzt.Where(m => laeuft.Contains(m.Id)));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
                nr = Artstart(o, nr);
                if (nr >= 0)
                    Direktstart.Zettel(o, nr);
            }
            else
            {
                if (reborn)
                    Rebornhin(o, false);
                Artbereit(o);
            }
            var stuecke = StueckeAbgleichen(o, g.Ja("sichern", true), B(d, "ohnesichern"));
            if (stuecke != null)
                Nachricht(T1("ereignis", "start", "text", stuecke));
            var zettel = Kaputtsatz(o);
            if (zettel != null)
                Nachricht(T1("ereignis", "hinweis", "text", zettel));
            var ohnemods = Modlader.Abgleichen(o);
            if (ohnemods != null)
                Nachricht(
                    T1(
                        "ereignis",
                        "hinweis",
                        "text",
                        ohnemods + T.X(" Sacred startet deshalb ohne Mods.", " So Sacred starts without mods.")
                    )
                );
            var logvorher = File.GetLastWriteTimeUtc(Path.Combine(o, "SacredBild.log"));
            var p = Spiel.Starten(o, film, reborn ? Reborn.Eigenexe : "sacred.exe");
            int pid = p.Id;
            laufart = null;
            Laufart(true);
            Ancaria.Kern.Rettung.Rueckblick.Gestartet(o, w?.Name ?? "", p);
            Startwache(pid);
            new Thread(() => Begleiten(o, pid, nr, w?.Name ?? "", true, logvorher, reborn ? Reborn.Eigenexe : "sacred.exe"))
            {
                IsBackground = true,
            }.Start();
            return ModListe1();
        }
    }

    public sealed class BuchBefehl : IBefehl
    {
        public string Name => "buch";
        public string Hilfe =>
            T.X(
                "buch --spiel ORDNER --buch ORDNER --port N [--daten ORDNER]  Heldenbuch zum Prüfen ausliefern (nur dieser PC)",
                "buch --spiel FOLDER --buch FOLDER --port N [--daten FOLDER]  serve the hero book for testing (this PC only)"
            );

        static void Stoeren(string was, TextWriter aus)
        {
            var t = was.Split(':');
            int nr = int.Parse(t[1]),
                n = 0;
            Dateien.Schritt = x =>
            {
                int k = Interlocked.Increment(ref n);
                aus.WriteLine("Schritt " + k + " " + x);
                aus.Flush();
                if (k != nr)
                    return;
                if (t[0] == "tot")
                {
                    System.Diagnostics.Process.GetCurrentProcess().Kill();
                    Thread.Sleep(5000);
                }
                if (t[0] == "voll")
                    throw new IOException("Es ist nicht genug Speicherplatz auf dem Datentraeger verfuegbar.", unchecked((int)0x80070070));
            };
        }

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            var ordner = N("--buch");
            if (ordner == null || N("--spiel") == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (N("--daten") != null)
                Ablage.Setzen(N("--daten"));
            T.Deutsch = (N("--sprache") ?? Gemerkt.Lesen().Sprache) != "en";
            if (N("--schwarz") != null)
                Buchdienst.SchwarzText = N("--schwarz");
            Kompat.Ablage = new Dateikompat(N("--kompat") ?? Path.Combine(Ablage.Einstellungen, "kompat-probe.txt"));
            if (N("--haengt") != null)
                Buchdienst.HaengtNach = double.Parse(N("--haengt"));
            Umleitung.WurzelFuerTest = N("--virtual") ?? Path.Combine(Ablage.Einstellungen, "virtual-probe");
            if (N("--stoerung") != null)
                Stoeren(N("--stoerung"), aus);
            if (N("--schirme") != null)
                Startklar.SchirmeFuerTest = int.Parse(N("--schirme"));
            if (N("--schirm") != null)
                Rebornstart.SchirmFuerTest = N("--schirm").Split('x').Select(int.Parse).ToArray();
            if (N("--startzusatz") != null)
                Spiel.StartZusatz = N("--startzusatz");
            if (N("--testnetz") != null)
                Quellen.Holer.Testserver = N("--testnetz");
            if (N("--programm") != null)
                Selbst.Aufraeumen(N("--programm"));
            string ablage = N("--ablage");
            var dienst = new Buchdienst(N("--spiel"))
            {
                Buchordner = Path.GetFullPath(ordner),
                Seiten = N("--paket") == null ? null : new Spielbilder.Buchseiten(N("--paket"), Path.GetFullPath(ordner)),
                OrdnerFragen = () => N("--ordner"),
                Programmordner = N("--programm") ?? AppDomain.CurrentDomain.BaseDirectory,
                Neustarten = x => aus.WriteLine("Neustart: " + x),
                Zumachen = () => aus.WriteLine("Zumachen"),
                DateiFragen = (t, f, v) => N("--datei"),
                OrdnerSuchen = t => N("--ordner"),
                DateienFragen = (t, f) => N("--datei") == null ? null : new[] { N("--datei") },
                Modwerk = Ancaria.Kern.Baukasten.Bauer.Ziel = N("--modwerk") ?? Path.Combine(Path.GetTempPath(), "Ancaria-Mods"),
                AblageSetzen = t =>
                {
                    ablage = t;
                    return true;
                },
                AblageLesen = () => ablage,
                Adminstart = x => aus.WriteLine("AlsAdmin: " + x),
                Oeffnen = p =>
                {
                    aus.WriteLine("Oeffnen: " + p);
                    aus.WriteLine("Zeigt: " + Zeigen.Probe(p));
                },
                Werkzeug = s => aus.WriteLine("Werkzeug: " + s),
                Nachricht = d =>
                {
                    aus.WriteLine(DateTime.Now.ToString("mm:ss.f ") + Js.Schreiben(d));
                    aus.Flush();
                },
            };
            var schluessel = Guid.NewGuid().ToString("N");
            var l = new HttpListener();
            var wurzel = "http://127.0.0.1:" + (N("--port") ?? "8793") + "/";
            l.Prefixes.Add(wurzel);
            l.Start();
            aus.WriteLine(wurzel + Buchdienst.Startseite + "?k=" + schluessel);
            aus.Flush();
            var voll = Path.GetFullPath(ordner);
            var paket = N("--paket") == null ? null : Path.GetFullPath(N("--paket"));
            if (paket != null && !dienst.Seiten.Fertig())
                aus.WriteLine(wurzel + "einrichten.html?k=" + schluessel);
            aus.Flush();
            while (true)
            {
                var c = l.GetContext();
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        byte[] r;
                        var pfad = Uri.UnescapeDataString(c.Request.Url.AbsolutePath.TrimStart('/'));
                        if (c.Request.Headers["Host"] != wurzel.Substring(7).TrimEnd('/'))
                        {
                            c.Response.StatusCode = 403;
                            r = new byte[0];
                        }
                        else if (pfad == "ruf")
                        {
                            if (c.Request.Headers["X-Buch"] != schluessel || c.Request.HttpMethod != "POST")
                            {
                                c.Response.StatusCode = 403;
                                r = new byte[0];
                            }
                            else
                            {
                                string t;
                                using (var s = new StreamReader(c.Request.InputStream, Encoding.UTF8))
                                    t = s.ReadToEnd();
                                var j = Js.Lesen(t);
                                r = Encoding.UTF8.GetBytes(
                                    Js.Schreiben(
                                        dienst.Machen(
                                            j["tu"] as string,
                                            j.TryGetValue("d", out var dd) ? dd as Dictionary<string, object> : null
                                        )
                                    )
                                );
                                c.Response.ContentType = "application/json";
                            }
                        }
                        else
                        {
                            var p = Path.GetFullPath(Path.Combine(voll, pfad));
                            if (paket != null && !File.Exists(p) && File.Exists(Path.Combine(paket, pfad)))
                                p = Path.GetFullPath(Path.Combine(paket, pfad));
                            if (
                                !p.StartsWith(voll, StringComparison.OrdinalIgnoreCase)
                                    && !(paket != null && p.StartsWith(paket, StringComparison.OrdinalIgnoreCase))
                                || !File.Exists(p)
                            )
                            {
                                c.Response.StatusCode = 404;
                                r = new byte[0];
                            }
                            else
                            {
                                r = File.ReadAllBytes(p);
                                var e = Path.GetExtension(p);
                                c.Response.ContentType =
                                    e == ".html" ? "text/html; charset=utf-8"
                                    : e == ".js" ? "text/javascript; charset=utf-8"
                                    : e == ".css" ? "text/css; charset=utf-8"
                                    : e == ".json" ? "application/json"
                                    : e == ".webp" ? "image/webp"
                                    : e == ".woff2" ? "font/woff2"
                                    : "application/octet-stream";
                            }
                        }
                        c.Response.OutputStream.Write(r, 0, r.Length);
                    }
                    catch (Exception e) when (e is HttpListenerException || e is IOException) { }
                    catch (Exception)
                    {
                        try
                        {
                            c.Response.StatusCode = 400;
                        }
                        catch (Exception) { }
                    }
                    finally
                    {
                        try
                        {
                            c.Response.Close();
                        }
                        catch (Exception) { }
                    }
                });
            }
        }
    }
}
