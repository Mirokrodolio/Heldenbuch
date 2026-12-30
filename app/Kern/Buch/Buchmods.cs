using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;
using Eintrag = Ancaria.Kern.Installer.Eintrag;

namespace Ancaria.Kern.Buch
{
    public sealed partial class Buchdienst
    {
        bool gesucht;
        Katalog katalog;
        List<Neuheit> neues = new List<Neuheit>();
        string netzwarum;
        Fund fund;
        List<PaketTeil> teile = new List<PaketTeil>();
        readonly HashSet<string> gescheitert = new HashSet<string>();
        readonly SemaphoreSlim leitung = new SemaphoreSlim(4);
        Katalog Kat => katalog ?? (katalog = Katalog.Laden());

        static bool Normal(Exception e) => e is HinweisFehler || e is IOException || e is UnauthorizedAccessException;

        void Modwerkzeuge()
        {
            werkzeuge["holen"] = d =>
            {
                Vergleichen(O);
                return Holen(O);
            };
            werkzeuge["holensuchen"] = d =>
                Gang(
                    T.X("Ich sehe nach neuen Mods …", "Looking for new mods …"),
                    g =>
                    {
                        Nachsehen(g, O);
                        return Holen(O);
                    },
                    false
                );
            werkzeuge["holenwacht"] = d =>
            {
                var jetzt = d.ContainsKey("jetzt");
                return Gang("", g => Wacht(g, jetzt), false);
            };
            werkzeuge["holendetail"] = d => Einzelheiten(O, S(d, "id"));
            werkzeuge["holenneues"] = d => Gang("", g => Neuigkeiten(g, S(d, "id")), false);
            werkzeuge["holenein"] = d =>
            {
                var ids = L(d, "ids").Select(x => x as string).ToList();
                return Gang(T.X("Einen Moment …", "One moment …"), g =>
                {
                    var o = O;
                    var w = Gewuenscht(g, o, ids);
                    return Einbauen(g, o, w, S(d, "version")) ? Danach(o) : null;
                });
            };
            werkzeuge["holenalle"] = d => Gang(T.X("Einen Moment …", "One moment …"), AlleNeuen);
            werkzeuge["holenzurueck"] = d => Gang(T.X("Einen Moment …", "One moment …"), g => Zuruecknehmen(g, S(d, "id")));
            werkzeuge["holenweg"] = d => Gang(T.X("Einen Moment …", "One moment …"), g =>
                {
                    var o = O;
                    return Wegnehmen(g, o, S(d, "id")) ? Danach(o) : null;
                });
            werkzeuge["holenregel"] = d =>
            {
                var o = O;
                if (!Enum.TryParse(S(d, "regel"), true, out Regel r))
                    throw new HinweisFehler("?");
                var e = Kat.Suche(S(d, "id"));
                Einstellung.Aendern(y => y.Setzen(o, S(d, "id"), e != null && r == y.QuellenRegel(e.Quelle.Eingabe) ? (Regel?)null : r));
                Vergleichen(o);
                return Holen(o);
            };
            werkzeuge["holenset"] = d =>
            {
                Einstellung.Aendern(y =>
                {
                    if (S(d, "feld") == "gleichan")
                        y.GleichAn = B(d, "wert");
                    else if (S(d, "feld") == "beimstart")
                        y.BeimStart = B(d, "wert");
                });
                return Holen(O);
            };
            werkzeuge["eigenansehen"] = d =>
            {
                var was = S(d, "was");
                if (S(d, "art") == "datei")
                    was = DateiFragen(
                        T.X("Mod-Paket auswählen", "Select a mod package"),
                        T.X("Mod-Pakete", "Mod packages")
                            + "|*.zip;*.7z;*.rar;*.tar;*.gz;*.tgz|"
                            + T.X("Alle Dateien", "All files")
                            + "|*.*",
                        null
                    );
                else if (S(d, "art") == "ordner")
                    was = OrdnerSuchen(T.X("Ordner mit dem Mod auswählen", "Select the folder with the mod"));
                var g0 = EigeneMods.Fuer(O).FirstOrDefault(x => Schluessel(x) == S(d, "quelle"));
                if (g0 != null)
                    was = g0.Eingabe;
                return was == null
                    ? null
                    : Gang(T.X("Ich sehe nach, was das ist …", "Checking what this is …"), g => Ansehen(g, was, g0), false);
            };
            werkzeuge["eigendatei"] = d =>
            {
                var f = fund ?? throw new HinweisFehler("?");
                var p = S(d, "pfad")
                    ?? DateiFragen(
                        T.X("Heruntergeladene Datei auswählen", "Select the downloaded file"),
                        T.X("Alle Dateien", "All files") + "|*.*",
                        null
                    );
                return p == null
                    ? null
                    : Gang(
                        T.X("Ich sehe in die Datei …", "Looking inside the file …"),
                        g =>
                        {
                            EigeneMods.Annehmen(f, p, g.Halt.Token);
                            if (
                                f.Annahme.Urteil == Urteil.Andere
                                && !g.Frage(
                                    T.X("Passt diese Datei?", "Is this the right file?"),
                                    f.Annahme.Text + T.X("\n\nDu kannst sie trotzdem ansehen.", "\n\nYou can look at it anyway."),
                                    T.X("Trotzdem ansehen", "Look anyway"),
                                    T.X("Andere Datei nehmen", "Take another file")
                                )
                            )
                                return Browserblatt();
                            return Vorschau(g);
                        },
                        false
                    );
            };
            werkzeuge["eigenteil"] = d =>
            {
                var f = fund ?? throw new HinweisFehler("?");
                var t = f.Befund.Teile[Z(d, "nr", 0)];
                if (B(d, "an"))
                {
                    if (!teile.Contains(t))
                        teile.Add(t);
                }
                else
                    teile.Remove(t);
                return Vorschaublatt();
            };
            werkzeuge["eigenein"] = d =>
                Gang(T.X("Das Paket wird vorbereitet …", "Preparing the package …"), g => EigenesEinbauen(g, B(d, "achten")));
            werkzeuge["eigenmerken"] = d =>
            {
                var g = EigeneMods.Beobachten(fund ?? throw new HinweisFehler("?"));
                FundWeg();
                return Holen(O);
            };
            werkzeuge["eigenzu"] = d =>
            {
                FundWeg();
                return Holen(O);
            };
            werkzeuge["eigenquelle"] = d => Gang(T.X("Einen Moment …", "One moment …"), g => QuelleAendern(g, S(d, "quelle"), S(d, "was")));
            aufraeumen.Add(FundWeg);
        }

        static string Schluessel(GemerkteQuelle g) => g.Eingabe + "|" + g.Wahl;

        Dictionary<string, Stueck> Eingebaut(string o)
        {
            var r = new Dictionary<string, Stueck>();
            try
            {
                foreach (var s in Bestand.Lesen(o).Alles(o, Mods()))
                    if (!r.ContainsKey(s.Id))
                        r[s.Id] = s;
            }
            catch (Exception e) when (Normal(e)) { }
            return r;
        }

        void Vergleichen(string o)
        {
            try
            {
                neues = Updates.Suchen(o, Kat);
            }
            catch (Exception e) when (Normal(e))
            {
                neues = new List<Neuheit>();
            }
        }

        string[] geprueft = new string[0];

        object Danach(string o)
        {
            Vergleichen(o);
            var h = (Dictionary<string, object>)Holen(o);
            h["pruefen"] = geprueft;
            geprueft = new string[0];
            return h;
        }

        string Knopf(Eintrag e, Stueck s, Neuheit n, bool sacra)
        {
            if (n?.Eigen != null)
                return "eigen";
            if (s != null && n == null || n?.Sperre != null || s == null && e.Id == Bestand.Bild && sacra)
                return "";
            if (e.Angebot.PaketUrl == null && e.Ordner == null && !Paketlager.Da(e.Angebot))
                return e.Angebot.Seite == null ? "" : "seite";
            return s != null ? "neu" : "holen";
        }

        object Holen(string o)
        {
            var da = Eingebaut(o);
            var e = Einstellung.Lesen();
            var gr = new[] { "basis" }.Concat(ModTexte.Gruppen).ToList();
            bool sacra = SacraStand.Lesen(o).Eingebaut;
            Dictionary<string, object> Zeile(Eintrag x)
            {
                da.TryGetValue(x.Id, out var s);
                var n = neues.FirstOrDefault(y => y.Id == x.Id);
                return T1(
                    "i",
                    x.Id,
                    "n",
                    x.Name,
                    "wer",
                    Wer(x.Id, string.IsNullOrEmpty(x.Angebot.Autor) ? s?.Autor : x.Angebot.Autor),
                    "k",
                    x.Kurz,
                    "g",
                    x.Gruppe,
                    "v",
                    x.Angebot.Version,
                    "da",
                    s?.Version,
                    "neu",
                    n?.Auf,
                    "still",
                    n?.Regel == Regel.Behalten,
                    "sperre",
                    n?.Sperre,
                    "wartet",
                    n?.Wartet == true,
                    "knopf",
                    Knopf(x, s, n, sacra)
                );
            }
            var liste = Kat
                .Beste.OrderBy(x => gr.IndexOf(x.Gruppe))
                .ThenBy(x => x.Id == Bestand.Bild ? 0 : 1)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Take(900)
                .ToList();
            return T1(
                "liste",
                liste.Select(Zeile).ToArray(),
                "neues",
                neues.Where(n => !n.Wartet).Select(n => Zeile(n.Eintrag)).ToArray(),
                "geladen",
                Kat.Alle.Any(x => x.Quelle.Eingabe != Quelle.Beilage),
                "warum",
                netzwarum,
                "gesucht",
                gesucht,
                "zuletzt",
                Kat.Quellen.Where(q => q.Gelesen != null).Select(q => (object)Ms(q.Gelesen.Value)).DefaultIfEmpty(null).Max(),
                "gleichan",
                e.GleichAn,
                "beimstart",
                e.BeimStart,
                "quellen",
                Quellenliste(o, da),
                "listen",
                e.Quellen.Select(q =>
                    {
                        var k = Kat.Quellen.FirstOrDefault(y => y.Eingabe == q);
                        return T1("e", q, "n", k?.Titel ?? q, "her", EigeneMods.Herkunft(q), "fehler", k?.Fehler);
                    })
                    .ToArray()
            );
        }

        object[] Quellenliste(string o, Dictionary<string, Stueck> da)
        {
            var alle = EigeneMods.Fuer(o);
            return alle.OrderBy(g => g.Anzeige, StringComparer.CurrentCultureIgnoreCase)
                .Select(g =>
                {
                    var t = EigeneMods.Eingebaute(g, alle, da.Values);
                    bool ordner = g.Quelle == "ordner",
                        datei = ordner && g.Dateien == null,
                        an = ordner ? g.Verbunden : !g.Pause;
                    var neu = neues.FirstOrDefault(n => n.Eigen != null && Schluessel(n.Eigen) == Schluessel(g));
                    string s = "gut",
                        lage;
                    if (g.Fehler != null && an)
                    {
                        lage = g.Fehler;
                        s = "stopp";
                    }
                    else if (neu != null)
                    {
                        lage =
                            (g.Beobachten ? T.X("Neue Version auf der Seite: ", "New version on the page: ") : T.X("Neu: ", "New: "))
                            + neu.Auf;
                        s = "achtung";
                    }
                    else if (datei)
                        lage = T.X(
                            "Eine einzelne Datei. Neue Fassungen wählst du selbst aus.",
                            "A single file. You pick new versions yourself."
                        );
                    else if (!an)
                        lage = ordner
                            ? T.X(
                                "Nicht verbunden. Änderungen im Ordner melde ich nicht.",
                                "Not connected. I do not report changes in the folder."
                            )
                            : T.X("Pausiert. Ich sehe dort nicht nach.", "Paused. I do not check there.");
                    else
                        lage =
                            g.Beobachten ? T.X("Nichts Neues.", "Nothing new.")
                            : t.Count == 0 ? T.X("Gerade nicht eingebaut.", "Not installed right now.")
                            : T.X("Aktuell.", "Up to date.");
                    return (object)T1(
                        "q",
                        Schluessel(g),
                        "n",
                        g.Anzeige,
                        "her",
                        EigeneMods.Herkunft(g.Eingabe),
                        "drin",
                        g.Beobachten ? T.X("nur gemerkt", "only watched")
                            : t.Count == 1 ? "Version " + t[0].Version
                            : t.Count > 1 ? t.Count + T.X(" Teile eingebaut", " parts installed")
                            : "",
                        "lage",
                        lage,
                        "s",
                        s,
                        "an",
                        an,
                        "datei",
                        datei,
                        "ordner",
                        ordner,
                        "holen",
                        !g.Beobachten && (neu != null || t.Count == 0)
                            ? t.Count == 0
                                ? "ein"
                                : "neu"
                            : "",
                        "gesehen",
                        neu != null && g.Beobachten,
                        "teil",
                        t.Count == 1 ? t[0].Id : null
                    );
                })
                .ToArray();
        }

        object Einzelheiten(string o, string id)
        {
            var da = Eingebaut(o);
            da.TryGetValue(id, out var s);
            var n = neues.FirstOrDefault(x => x.Id == id);
            var eigene = EigeneMods.Fuer(o);
            var eigen = n?.Eigen ?? (s == null ? null : EigeneMods.Zu(eigene, s));
            var e = n?.Eintrag
                ?? (eigen != null ? EigeneMods.AlsEintrag(eigen, s, false) : null)
                ?? (s != null ? Kat.Update(s) : null)
                ?? Kat.Suche(id);
            if (e == null && s == null)
                throw new HinweisFehler(T.X("Diesen Mod finde ich nicht mehr.", "I cannot find this mod any more."));
            var a = e?.Angebot;
            bool sacra = SacraStand.Lesen(o).Eingebaut && id == Bestand.Bild;
            string[] Namen(IEnumerable<string> l) =>
                l.Select(Bedarf.Von)
                    .Where(b => b != null)
                    .Select(b =>
                        (Kat.Suche(b.Id)?.Name ?? Bestand.Klarname(b.Id))
                        + (b.Mindestens != null ? T.X(" ab ", " from ") + b.Mindestens : "")
                    )
                    .ToArray();
            var kurz = e?.Kurz ?? s.Mod?.Kurz ?? "";
            return T1(
                "i",
                id,
                "n",
                e?.Name ?? s.Name,
                "k",
                kurz,
                "wer",
                Werzeile(id, string.IsNullOrEmpty(a?.Autor) ? s?.Autor : a.Autor),
                "da",
                s?.Version,
                "herkunft",
                s?.Herkunft,
                "v",
                a?.Version,
                "neu",
                n?.Auf,
                "sperre",
                n?.Sperre,
                "wartet",
                n?.Wartet == true,
                "knopf",
                e == null ? "" : Knopf(e, s, n, sacra),
                "quelle",
                eigen != null ? Schluessel(eigen) : null,
                "seite",
                Schild(Modseite(id, eigen)),
                "zurueck",
                s == null || sacra ? null : Einbau.ZurueckZu(o, id),
                "weg",
                s != null && !sacra,
                "regel",
                s != null && a != null && (eigen == null || !eigen.Pause)
                    ? Einstellung.Lesen().Fuer(o, id, e.Quelle.Eingabe).ToString()
                    : null,
                "allein",
                eigen == null || EigeneMods.VonAlleinMoeglich(eigen),
                "aeltere",
                a == null || sacra
                    ? new object[0]
                    : a.Aeltere.Where(x => x.Version != s?.Version && x.PaketUrl != null).Take(25).Select(x => (object)x.Version).ToArray(),
                "braucht",
                a == null ? new string[0] : Namen(a.Braucht),
                "empfohlen",
                a == null ? new string[0] : Namen(a.Empfohlen),
                "streit",
                a == null ? new string[0] : Namen(a.Unvertraeglich),
                "text",
                a != null && a.Beschreibung != kurz && !id.StartsWith("ancaria-") ? a.Beschreibung : null,
                "von",
                e?.Quelle.Titel,
                "dateien",
                s != null && s.Art != PaketArt.GearMod && s.Gilt != null && id != Bestand.Bild && id != Bestand.Gear
                    ? s.Gilt.Dateien.Keys.OrderBy(f => f).Take(30).ToArray()
                    : new string[0]
            );
        }

        object Neuigkeiten(Arbeitsgang g, string id)
        {
            var n = neues.FirstOrDefault(x => x.Id == id);
            var e = n?.Eintrag ?? Kat.Suche(id);
            if (e == null)
                return new object[0];
            using (var c = CancellationTokenSource.CreateLinkedTokenSource(g.Halt.Token))
            {
                c.CancelAfter(15000);
                return Katalog
                    .Neues(e, n?.Von, e.Angebot.Version, new Holer(), c.Token)
                    .GetAwaiter()
                    .GetResult()
                    .Take(12)
                    .Select(x => T1("v", x.Version, "d", x.Datum, "p", x.Punkte.Take(20).ToArray()))
                    .ToArray();
            }
        }

        Dictionary<string, object> fremdbilder;

        string Fremdbild(string id)
        {
            if (fremdbilder == null)
            {
                var p = Buchordner == null ? null : Path.Combine(Buchordner, "fremdbilder.json");
                try
                {
                    fremdbilder = p != null && File.Exists(p) ? Js.Lesen(File.ReadAllText(p)) : new Dictionary<string, object>();
                }
                catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException)
                {
                    fremdbilder = new Dictionary<string, object>();
                }
            }
            return id != null && fremdbilder.TryGetValue(id, out var u) ? u as string : null;
        }

        object Modbild(string id)
        {
            var u = Kat.Suche(id)?.Angebot.BildUrl ?? Fremdbild(id);
            if (u == null)
                return null;
            var p = Katalog.Bild(u);
            if (p == null)
            {
                leitung.Wait();
                try
                {
                    using (var c = new CancellationTokenSource(20000))
                        p = Katalog.BildHolen(u, new Holer(), c.Token).GetAwaiter().GetResult();
                }
                catch (Exception e) when (Normal(e) || e is OperationCanceledException) { }
                finally
                {
                    leitung.Release();
                }
            }
            if (p == null)
                return null;
            var b = File.ReadAllBytes(p);
            if (b.Length < 12 || b.Length > 6 << 20)
                return null;
            var art =
                b[0] == 0x89 ? "png"
                : b[0] == 0xFF ? "jpeg"
                : b[0] == 'G' ? "gif"
                : b[8] == 'W' ? "webp"
                : null;
            return art == null ? null : "data:image/" + art + ";base64," + Convert.ToBase64String(b);
        }

        List<Eintrag> Gewuenscht(Arbeitsgang g, string o, List<string> ids)
        {
            List<Eintrag> Da() =>
                ids.Select(i => neues.FirstOrDefault(n => n.Id == i && n.Eigen == null)?.Eintrag ?? Kat.Suche(i))
                    .Where(x => x != null)
                    .ToList();
            var w = Da();
            if (w.Count == ids.Count)
                return w;
            if (!gesucht || netzwarum != null)
            {
                g.Text = T.X("Ich sehe im Internet nach …", "Looking on the internet …");
                g.Fest = false;
                Nachsehen(g, o);
                g.Fest = true;
                w = Da();
                if (w.Count == 0 && netzwarum != null && Kat.Quellen.All(q => q.Eingabe == Quelle.Beilage || q.Fehler != null))
                    throw new HinweisFehler(netzwarum);
            }
            return w.Count > 0
                ? w
                : throw new HinweisFehler(
                    T.X("Diesen Mod finde ich nicht mehr.", "I cannot find this mod any more.")
                        + (netzwarum == null ? "" : "\n\n" + netzwarum)
                );
        }

        void Nachsehen(Arbeitsgang g, string o)
        {
            using (var c = CancellationTokenSource.CreateLinkedTokenSource(g.Halt.Token))
            {
                c.CancelAfter(60000);
                var h = new Holer();
                var k = Kat;
                bool gut = false;
                var e = Task.Run(() => EigeneMods.Nachsehen(o, h, c.Token));
                try
                {
                    gut = k.Aktualisieren(h, c.Token).GetAwaiter().GetResult();
                }
                catch (OperationCanceledException) { }
                try
                {
                    e.GetAwaiter().GetResult();
                }
                catch (Exception x) when (Normal(x) || x is OperationCanceledException) { }
                g.Halt.Token.ThrowIfCancellationRequested();
                netzwarum = k.Quellen.Where(q => !q.Neben).Select(q => q.Fehler).FirstOrDefault(f => f != null)
                    ?? (gut ? null : T.X("Die Suche hat zu lange gedauert.", "The search took too long."));
                if (gut)
                    gesucht = true;
            }
            Vergleichen(o);
        }

        object Wacht(Arbeitsgang g, bool jetzt)
        {
            var o = O;
            string satz = null;
            try
            {
                satz = Einbau.Erholen(o);
                if (!Geschuetzt())
                    Abschliessen(o);
            }
            catch (Exception e) when (Normal(e))
            {
                satz = e.Message;
            }
            Vergleichen(o);
            satz = satz ?? Frischsatz();
            if (!jetzt && !Einstellung.Lesen().BeimStart)
                return T1("satz", satz, "neu", Offen.Count(), "buch", buchneu?.Version);
            Selbstnetz(jetzt);
            Nachsehen(g, o);
            var l = new List<Neuheit>();
            var sacra = SacraStand.Lesen(o);
            if (sacra.Eingebaut)
                SacraNetz(jetzt);
            if (!Spiel.Laeuft(o) && neues.Any(n => n.VonAllein && !gescheitert.Contains(n.Id + "|" + n.Auf)))
            {
                var eigene = neues.Where(n => n.Eigen != null && !gescheitert.Contains(n.Id + "|" + n.Auf)).ToList();
                foreach (var n in neues.Where(n => n.VonAllein))
                    gescheitert.Add(n.Id + "|" + n.Auf);
                try
                {
                    l = Updates.Automatisch(o, Kat, new Holer(), g.Halt.Token, out _).ToList();
                    l.AddRange(EigeneMods.Automatisch(o, Kat, new Holer(), g.Halt.Token, eigene));
                }
                catch (Exception e) when (Normal(e))
                {
                    satz = T.X("Von allein ging es nicht: ", "It did not work on its own: ") + e.Message;
                }
                Vergleichen(o);
            }
            if (l.Count > 0)
                satz = T.X("Erneuert: ", "Updated: ") + string.Join(", ", l.Select(n => n.Eintrag.Name + " " + n.Auf)) + ".";
            return T1(
                "satz",
                satz,
                "neu",
                Offen.Count(),
                "buch",
                buchneu?.Version,
                "geaendert",
                l.Count > 0,
                "sacra",
                SacraNeu(sacra),
                "warum",
                netzwarum ?? (sacra.Eingebaut ? netzfehler : null)
            );
        }

        IEnumerable<Neuheit> Offen => neues.Where(n => n.Regel != Regel.Behalten && !n.Wartet);

        static string Liste1(IEnumerable<string> l) => string.Join("\n", l.Select(x => "•  " + x));

        static string Satz(Eintrag e) => e.Name + " " + e.Angebot.Version + (e.Kurz.Length > 0 && e.Kurz.Length < 130 ? ": " + e.Kurz : "");

        bool Einbauen(Arbeitsgang g, string o, List<Eintrag> w, string version = null, Action danach = null, bool gesehen = false)
        {
            probe?.Cancel();
            geprueft = new string[0];
            if (Spiel.Laeuft(o))
                throw new HinweisFehler(
                    T.X(
                        "Beende erst Sacred, dann baue ich die Mods ein. Geändert ist noch nichts.",
                        "Quit Sacred first, then I install the mods. Nothing has been changed yet."
                    )
                );
            var k = Kat;
            bool an = Einstellung.Lesen().GleichAn;
            var ohne = new List<string>();
            Plan p;
            g.Text = T.X("Einen Moment …", "One moment …");
            void Planen()
            {
                p = Einbau.Planen(o, k, w, version);
                if (p.GehtNicht.Count == 0 || w.Count < 2)
                    return;
                ohne.Clear();
                var gut = new List<Eintrag>();
                foreach (var e in w)
                {
                    var q = Einbau.Planen(o, k, new[] { e });
                    if (q.GehtNicht.Count == 0)
                        gut.Add(e);
                    else
                        ohne.Add(e.Name + ": " + q.GehtNicht[0]);
                }
                if (gut.Count > 0 && gut.Count < w.Count)
                {
                    w = gut;
                    p = Einbau.Planen(o, k, w);
                }
            }
            p = null;
            Planen();
            void Geht()
            {
                if (p.GehtNicht.Count > 0)
                    throw new HinweisFehler(string.Join(" ", p.GehtNicht.Distinct()));
            }
            Geht();
            var name = w.Count == 1 ? w[0].Name : w.Count + T.X(" Mods", " mods");
            var dazu = p.Dazu.ToList();
            var text = "";
            if (ohne.Count > 0)
                text += T.X("Diese lasse ich aus:\n", "I leave these out:\n") + Liste1(ohne) + "\n\n";
            if (dazu.Count > 0)
                text +=
                    T.X("Das wird auch gebraucht und kommt mit:\n", "This is needed too and comes along:\n")
                    + Liste1(dazu.Select(x => x.Vorher != null ? x.Name + " " + x.Vorher + " → " + x.Version : Satz(x.Eintrag)))
                    + "\n\n";
            if (p.Empfohlen.Count > 0)
                text += T.X("Der Autor empfiehlt dazu:\n", "The author also recommends:\n") + Liste1(p.Empfohlen.Select(Satz)) + "\n\n";
            if (text.Length > 0)
            {
                text += T.X("Deine Spielstände werden vorher gesichert.", "Your saves are backed up first.");
                var t = name + T.X(" holen?", ": get it?");
                int n =
                    p.Empfohlen.Count > 0
                        ? g.Auswahl(
                            t,
                            text,
                            T.X("Abbrechen", "Cancel"),
                            T.X("Ohne Empfohlenes", "Without recommended"),
                            T.X("Mit Empfohlenem", "With recommended")
                        )
                        : g.Auswahl(t, text, T.X("Abbrechen", "Cancel"), T.X("Holen", "Get"));
                if (n == 0)
                    return false;
                if (n == 2)
                {
                    w = w.Concat(p.Empfohlen).ToList();
                    Planen();
                    Geht();
                }
            }
            foreach (var x in p.Streit.GroupBy(x => x.Key).ToList())
            {
                int n = g.Auswahl(
                    T.X("Das verträgt sich nicht", "These do not go together"),
                    x.Key.Name
                        + T.X(" läuft nicht zusammen mit: ", " does not run together with: ")
                        + string.Join(", ", x.Select(y => y.Value.Anzeigename))
                        + T.X(".\n\nBeide können da sein, aber nur einer darf an sein.", ".\n\nBoth can be there, but only one may be on."),
                    T.X("Abbrechen", "Cancel"),
                    T.X("Neuen auslassen", "Keep the new one off"),
                    T.X("Bisherigen ausschalten", "Turn the old one off")
                );
                if (n == 0)
                    return false;
                if (n == 1)
                    x.Key.An = false;
                else
                    foreach (var y in x)
                        p.Ausschalten.Add(y.Value.Id);
            }
            if (gesehen)
                foreach (var x in p.Posten)
                    x.DarfUeberdecken = true;
            else
                foreach (var u in p.Ueberdeckt.GroupBy(x => x.Id).ToList())
                {
                    var x = p.Posten.First(y => y.Id == u.Key);
                    if (
                        !g.Frage(
                            T.X("Dieselben Dateien", "The same files"),
                            string.Join(", ", u.Select(y => y.Wem).Distinct())
                                + T.X(" hat schon ersetzt:\n", " already replaced:\n")
                                + Liste1(u.Select(y => y.Datei).Take(8))
                                + T.X("\n\nIm Spiel gilt dann die Fassung von ", "\n\nThe game then uses the version from ")
                                + x.Name
                                + T.X(
                                    ". Du kannst später jeden einzeln entfernen, der andere bleibt heil.",
                                    ". Later you can remove either one on its own, the other stays intact."
                                ),
                            T.X("Holen", "Get")
                        )
                    )
                        return false;
                    x.DarfUeberdecken = true;
                }
            foreach (var x in p.Posten)
            {
                if (Schutz.Frage(x) is Tuple<string, string> q && !g.Frage(q.Item1, q.Item2, Schutz.Vertraue))
                    return false;
                x.FremdesErlaubt = true;
            }
            if (!an)
                foreach (var x in p.Posten.Where(x => x.Vorher == null))
                    x.An = false;
            g.Text = name + T.X(" wird vorbereitet …", ": preparing …");
            g.Fest = false;
            Ergebnis r;
            try
            {
                r = Einbau.Ausfuehren(
                    o,
                    p,
                    new Holer(),
                    (t, a) =>
                    {
                        g.Text = t;
                        g.Anteil = a;
                    },
                    g.Halt.Token
                );
            }
            catch (OperationCanceledException)
            {
                g.Meldung(T.X("Abgebrochen. Am Spiel ist nichts verändert.", "Canceled. Nothing in the game was changed."));
                throw;
            }
            g.Fest = true;
            g.Anteil = -1;
            if (danach != null)
                try
                {
                    danach();
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    r.Hinweise.Add(
                        T.X(
                            "Eingebaut ist alles, aber die Quelle konnte ich mir nicht merken: ",
                            "Everything is installed, but I could not remember the source: "
                        ) + e.Message
                    );
                }
            geprueft = p.Posten.Where(x => x.Vorher != null).Select(x => x.Id).ToArray();
            bool neu = p.Posten.Any(x => x.Vorher == null && x.Angebot.Art == PaketArt.GearMod);
            g.Meldung(
                (
                    p.Posten.Count == 1
                        ? p.Posten[0].Name + " " + p.Posten[0].Version + T.X(" ist da", " is installed")
                        : p.Posten.Count + T.X(" Mods sind da", " mods are installed")
                )
                    + (
                        neu
                            ? p.Posten.All(x => x.An)
                                ? T.X(" und an.", " and on.")
                                : T.X(", aber noch aus.", " but still off.")
                            : "."
                    )
            );
            if (r.Hinweise.Count > 0)
                g.Hinweis(T.X("Fertig, mit einem Hinweis", "Done, with a note"), string.Join("\n\n", r.Hinweise));
            return true;
        }

        object AlleNeuen(Arbeitsgang g)
        {
            var o = O;
            var alle = Offen.Where(n => n.Sperre == null).ToList();
            var fest = alle.Where(n => n.Eigen == null).Select(n => n.Eintrag).ToList();
            if (fest.Count > 0 && !Einbauen(g, o, fest))
                return null;
            var eigene = alle.Where(n => n.Eigen != null).ToList();
            var fertig = new List<Neuheit>();
            if (eigene.Any(n => EigeneMods.VonAlleinMoeglich(n.Eigen)))
            {
                Spiel.MussAusSein(o);
                g.Text = T.X("Deine eigenen Mods werden erneuert …", "Updating your own mods …");
                fertig = EigeneMods.Automatisch(o, Kat, new Holer(), g.Halt.Token, eigene, true);
            }
            var rest = eigene.Where(n => !n.Eigen.Beobachten && fertig.All(x => x.Id != n.Id)).ToList();
            if (rest.Count > 0)
                g.Hinweis(
                    T.X("Diese siehst du dir bitte einzeln an", "Please look at these one by one"),
                    Liste1(rest.Select(n => n.Eintrag.Name))
                        + T.X(
                            "\n\nSie kommen aus deinen eigenen Quellen und ändern mehr als nur Mods, oder es gibt sie nur im Browser.",
                            "\n\nThey come from your own sources and change more than mods, or are only available in the browser."
                        )
                );
            return Danach(o);
        }

        object Zuruecknehmen(Arbeitsgang g, string id)
        {
            var o = O;
            Spiel.MussAusSein(o);
            if (!Eingebaut(o).TryGetValue(id, out var s))
                throw new HinweisFehler("?");
            var auf = Einbau.ZurueckZu(o, id);
            if (
                auf == null
                || !g.Frage(
                    T.X("Zurück zur vorigen Fassung?", "Back to the previous version?"),
                    s.Name
                        + ": "
                        + s.Version
                        + " → "
                        + auf
                        + T.X(
                            "\n\nWas du mit dem Mod gesammelt hast, bleibt. Danach bleibt diese Fassung, bis du sie selbst erneuerst.",
                            "\n\nWhat you collected with the mod stays. After that this version stays until you update it yourself."
                        ),
                    T.X("Zurückholen", "Bring back")
                )
            )
                return null;
            g.Text = T.X("Die vorige Fassung wird zurückgeholt …", "Bringing back the previous version …");
            var r = Einbau.Zurueck(o, id);
            g.Meldung(s.Name + T.X(" ist wieder auf Fassung ", " is back on version ") + r.Version + ".");
            if (r.Hinweise.Count > 0)
                g.Hinweis(T.X("Fertig, mit einem Hinweis", "Done, with a note"), string.Join("\n\n", r.Hinweise));
            return Danach(o);
        }

        bool Wegnehmen(Arbeitsgang g, string o, string id, HashSet<string> projekt = null)
        {
            Spiel.MussAusSein(o);
            if (!Eingebaut(o).TryGetValue(id, out var s))
                throw new HinweisFehler(T.X("Das ist nicht mehr eingebaut.", "This is no longer installed."));
            var text =
                s.Name
                + " "
                + s.Version
                + T.X(
                    " kommt aus dem Spiel in den Ordner „Ancaria-Rueckweg“.",
                    " moves out of the game into the folder “Ancaria-Rueckweg”."
                );
            text +=
                Kat.Suche(id) != null || id == Bestand.Bild || id == Bestand.Gear
                    ? T.X(
                        " Holst du ihn später wieder, ist alles noch da, was du damit gesammelt hast.",
                        " If you get it again later, everything you collected with it is still there."
                    )
                : Baukasten.Bauer.Projekte(Baukasten.Bauer.Ziel).Any(p => p.Id == id)
                    ? T.X(
                        " Unter „Deine Mods“ bleibt er stehen, und von dort kannst du ihn jederzeit wieder ins Spiel legen.",
                        " It stays under “Your mods”, and from there you can put it back into the game at any time."
                    )
                : T.X(
                    " Willst du ihn zurück, leg ihn von dort wieder in den Ordner „mods“ und nenn ihn dort wieder „",
                    " If you want it back, move it from there into the folder “mods” again and rename it to “"
                )
                    + s.Ordner
                    + T.X("“.", "”.");
            var stuecke = Baukasten.Stueckschutz.ImSpiel(o).Any(x => x.Mod == id);
            if (stuecke)
                text += Stuecksatz;
            var ab = new List<ModInfo>();
            if (id == Bestand.Bild || id == Bestand.Gear)
                text +=
                    T.X("\n\nAchtung: Ohne ", "\n\nCareful: without ")
                    + s.Name
                    + T.X(" laufen deine Mods nicht mehr.", " your mods no longer run.");
            else
            {
                var da = Mods();
                HashSet<string> an;
                try
                {
                    an = GearZustand.Lesen(o).Angeschaltet(da);
                }
                catch (HinweisFehler)
                {
                    an = new HashSet<string>();
                }
                ab = ModListe.Abhaengige(id, da, an);
                if (ab.Count > 0)
                    text +=
                        T.X("\n\nDiese Mods brauchen ihn und laufen dann nicht mehr: ", "\n\nThese mods need it and will no longer run: ")
                        + string.Join(", ", ab.Select(x => x.Anzeigename))
                        + ".";
            }
            if (s.Vermerk != null && s.Art != PaketArt.GearMod && s.Vermerk.Originale.Count > 0)
                text +=
                    T.X(
                        "\n\nDie Dateien, die vorher da waren, kommen genau so zurück: ",
                        "\n\nThe files that were there before come back exactly as they were: "
                    )
                    + PaketPruefung.Liste(s.Vermerk.Originale, 5)
                    + ".";
            if (projekt == null)
            {
                int n =
                    ab.Count > 0
                        ? g.Auswahl(
                            s.Name + T.X(" entfernen?", ": remove?"),
                            text,
                            T.X("Abbrechen", "Cancel"),
                            T.X("Nur entfernen", "Remove only this"),
                            ab.Count == 1
                                ? T.X("Entfernen und den anderen ausschalten", "Remove and turn the other off")
                                : T.X("Entfernen und die anderen ausschalten", "Remove and turn the others off")
                        )
                    : g.Frage(s.Name + T.X(" entfernen?", ": remove?"), text, T.X("Entfernen", "Remove")) ? 1
                    : 0;
                if (n == 0)
                    return false;
                if (n == 1)
                    ab.Clear();
            }
            else
                ab.RemoveAll(x => !projekt.Contains(x.Id));
            g.Text = T.X("Wird entfernt …", "Removing …");
            var r = Einbau.Entfernen(o, id);
            if (ab.Count > 0)
                try
                {
                    var da = Mods();
                    var z = GearZustand.Lesen(o);
                    var an = z.Angeschaltet(da);
                    an.ExceptWith(ab.Select(x => x.Id));
                    z.Setzen(da, an);
                    z.Schreiben(o);
                }
                catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                {
                    ab.Clear();
                    r.Hinweise.Add(
                        T.X("Die anderen Mods konnte ich nicht ausschalten: ", "I could not turn the other mods off: ") + e.Message
                    );
                }
            var satz = Nachgleichen(o, out var hinweis);
            if (hinweis != null)
                r.Hinweise.Add(hinweis);
            if (projekt == null)
                g.Meldung(
                    s.Name
                        + T.X(" ist aus dem Spiel genommen.", " was taken out of the game.")
                        + (ab.Count > 0 ? T.X(" Auch aus: ", " Also off: ") + string.Join(", ", ab.Select(x => x.Anzeigename)) + "." : "")
                        + (satz != null ? " " + satz : "")
                );
            if (r.Hinweise.Count > 0)
                g.Hinweis(T.X("Fertig, mit einem Hinweis", "Done, with a note"), string.Join("\n\n", r.Hinweise));
            return true;
        }

        void FundWeg()
        {
            var f = fund;
            fund = null;
            teile = new List<PaketTeil>();
            f?.Dispose();
        }

        object Ansehen(Arbeitsgang g, string was, GemerkteQuelle gemerkt)
        {
            var o = O;
            FundWeg();
            was = QuellenWahl.Bereinigen(was);
            if (was == "")
                throw new HinweisFehler(T.X("Füg zuerst einen Link ein.", "Paste a link first."));
            if (QuellenWahl.Fuer(was) == null)
                throw new HinweisFehler(
                    T.X(
                        "Das kenne ich nicht. Es gehen Links zu GitHub, Nexus Mods und ModDB.",
                        "I do not know this. Links to GitHub, Nexus Mods and ModDB work."
                    )
                );
            var h = new Holer();
            var ct = g.Halt.Token;
            var f = fund = (gemerkt != null ? EigeneMods.Neueste(gemerkt, o, h, ct) : EigeneMods.Lesen(was, o, h, ct))
                .GetAwaiter()
                .GetResult();
            if (f.Liste != null)
                return ListeAufnehmen(g, o, f);
            if (f.Lokal)
                return Vorschau(g);
            if (f.Stand.Angebote.Count == 0)
                throw new HinweisFehler(f.Stand.Hinweis ?? T.X("Dort gibt es nichts zum Einbauen.", "There is nothing to install there."));
            if (f.Angebot == null)
            {
                int n = g.Waehlen(
                    f.Gemerkt?.Anzeige ?? f.Stand.Titel ?? EigeneMods.Herkunft(f.Eingabe),
                    f.Gemerkt != null
                        ? T.X(
                            "Die Datei von damals gibt es dort nicht mehr. Welche soll es jetzt sein?",
                            "The file from back then is no longer there. Which one should it be now?"
                        )
                        : T.X("Hier gibt es mehrere Dateien. Welche soll es sein?", "There are several files here. Which one do you want?"),
                    f.Stand.Angebote.Take(40)
                        .Select(a =>
                            new[]
                            {
                                a.Name,
                                string.Join(
                                    ", ",
                                    new[]
                                    {
                                        a.Version,
                                        a.Datum?.ToLocalTime().ToString("d.M.yyyy"),
                                        a.DateiGroesse > 0 ? Dateien.Groesse(a.DateiGroesse) : null,
                                    }.Where(x => !string.IsNullOrWhiteSpace(x))
                                ),
                            }
                        )
                );
                if (n < 0)
                {
                    FundWeg();
                    return Holen(o);
                }
                f.Angebot = f.Stand.Angebote[n];
            }
            if (f.Angebot.PaketUrl == null)
            {
                if (f.Stand.Hinweis != null && f.Quelle.Id == "github")
                    throw new HinweisFehler(f.Stand.Hinweis);
                return Browserblatt();
            }
            g.Text = T.X("Ich lade ", "Downloading ") + f.Angebot.Name + T.X(" und sehe hinein …", " and looking inside …");
            EigeneMods.Holen(f, h, (n, soll) => g.Anteil = soll > 0 ? (double)n / soll : -1, ct);
            return Vorschau(g);
        }

        object ListeAufnehmen(Arbeitsgang g, string o, Fund f)
        {
            bool da =
                f.Liste == GearListe.Bild
                || f.Liste == GearListe.Mods
                || Kat.Quellen.Any(q => q.Eingabe.Equals(f.Liste, StringComparison.OrdinalIgnoreCase));
            var n = f.Stand.Angebote;
            var titel = f.Stand.Titel ?? EigeneMods.Herkunft(f.Eingabe);
            if (da)
            {
                FundWeg();
                g.Hinweis(
                    titel,
                    T.X(
                        "Diese Liste kenne ich schon. Ihre Mods stehen unter „Entdecken“.",
                        "I already know this list. Its mods are under “Discover”."
                    )
                );
                return Holen(o);
            }
            bool ja = g.Frage(
                titel,
                (
                    n.Count == 1
                        ? T.X("Hier gibt es einen Mod: ", "There is one mod here: ")
                        : T.X("Das ist eine ganze Liste mit ", "This is a whole list of ") + n.Count + T.X(" Mods: ", " mods: ")
                )
                    + string.Join(", ", n.Take(12).Select(a => a.Name))
                    + (n.Count > 12 ? " …" : "")
                    + (
                        n.Count == 1
                            ? T.X(
                                "\n\nIch kann ihn unter „Entdecken“ dazustellen, und was dort noch dazukommt. Nimm nur Listen von Leuten auf, denen du vertraust.",
                                "\n\nI can add it under “Discover”, along with whatever is added there later. Only add lists from people you trust."
                            )
                            : T.X(
                                "\n\nIch kann sie unter „Entdecken“ dazustellen. Nimm nur Listen von Leuten auf, denen du vertraust.",
                                "\n\nI can add it under “Discover”. Only add lists from people you trust."
                            )
                    ),
                T.X("Liste aufnehmen", "Add list")
            );
            var liste = f.Liste;
            FundWeg();
            if (ja)
            {
                Einstellung.Aendern(e =>
                {
                    if (!e.Quellen.Contains(liste))
                        e.Quellen.Add(liste);
                });
                katalog = null;
                Nachsehen(g, o);
                g.Meldung(T.X("Die Liste ist dabei.", "The list is added."));
            }
            return Holen(o);
        }

        object Browserblatt()
        {
            var a = fund.Angebot;
            return T1(
                "blatt",
                "browser",
                "n",
                fund.Gemerkt?.Anzeige ?? a.Name,
                "her",
                EigeneMods.Herkunft(fund.Eingabe),
                "v",
                a.Version,
                "datei",
                a.DateiName,
                "text",
                a.Beschreibung,
                "gemerkt",
                fund.Gemerkt != null
            );
        }

        object Vorschau(Arbeitsgang g)
        {
            var f = fund;
            if (f.Befund.Teile.Count == 0)
            {
                var t = f.Befund.Hindernis + (f.Befund.Warnungen.Count > 0 ? "\n\n" + string.Join("\n\n", f.Befund.Warnungen) : "");
                if (
                    !f.Lokal
                    && f.Angebot != null
                    && g.Auswahl(
                        f.Titel,
                        t
                            + T.X(
                                "\n\nIch kann mir die Seite merken und Bescheid sagen, wenn es dort etwas Neues gibt.",
                                "\n\nI can remember the page and tell you when there is something new."
                            ),
                        T.X("Nein danke", "No thanks"),
                        T.X("Seite merken", "Remember page")
                    ) == 1
                )
                    EigeneMods.Beobachten(f);
                else if (f.Lokal || f.Angebot == null)
                    g.Hinweis(f.Titel, t);
                FundWeg();
                return Holen(O);
            }
            teile = EigeneMods.Vorauswahl(f);
            return EigeneMods.Unbedenklich(f, teile) ? EigenesEinbauen(g, true) : Vorschaublatt();
        }

        object Vorschaublatt()
        {
            var f = fund;
            var b = f.Befund;
            var eins = b.Teile.Count == 1 ? b.Teile[0] : null;
            var v = !string.IsNullOrEmpty(eins?.Version) ? eins.Version : f.Fassung?.Version ?? f.Angebot?.Version;
            var autor = !string.IsNullOrEmpty(eins?.Autor) ? eins.Autor : f.Angebot?.Autor;
            return T1(
                "blatt",
                "vorschau",
                "n",
                f.Titel,
                "v",
                v,
                "wer",
                Werzeile("", autor),
                "her",
                EigeneMods.Herkunft(f.Eingabe),
                "neuer",
                f.Gemerkt != null,
                "sperre",
                EigeneMods.Sperre(f, teile),
                "warnungen",
                EigeneMods.Warnungen(f, teile).Select(x => T1("t", x.Text, "ernst", x.Ernst)).ToArray(),
                "seite",
                Schild(f.Angebot?.Seite ?? (f.Lokal ? null : f.Eingabe)),
                "achten",
                !f.Lokal ? "netz"
                    : f.IstOrdner ? "ordner"
                    : null,
                "teile",
                b.Teile.Select(
                        (t, i) =>
                        {
                            var z = EigeneMods.Ziele(f, t, b.Teile.Count);
                            var e = z.Where(x => x.Art == Zielart.Ersetzt).Select(x => x.Nach).ToList();
                            var u = z.Where(x => x.Art == Zielart.Ueber).GroupBy(x => x.Wem).Select(x => x.Key).ToList();
                            var s = new List<string>
                            {
                                t.Art == PaketArt.GearMod ? T.X("Ein Mod für Sacred Gear", "A mod for Sacred Gear")
                                : EigeneMods.HatDll(t) ? T.X("Bringt eigenen Programmcode mit", "Brings its own program code")
                                : T.X("Tauscht Spieldateien aus", "Replaces game files"),
                            };
                            if (e.Count > 0)
                                s.Add(T.X("ersetzt ", "replaces ") + PaketPruefung.Liste(e, 4));
                            if (u.Count > 0)
                                s.Add(T.X("liegt dann über ", "then lies on top of ") + string.Join(", ", u));
                            s.Add(
                                t.Dateien.Count
                                    + T.X(t.Dateien.Count == 1 ? " Datei, " : " Dateien, ", t.Dateien.Count == 1 ? " file, " : " files, ")
                                    + Dateien.Groesse(t.Groesse)
                            );
                            return T1(
                                "n",
                                t.Name,
                                "v",
                                t.Version,
                                "t",
                                t.Beschreibung,
                                "s",
                                string.Join(", ", s) + ".",
                                "an",
                                teile.Contains(t)
                            );
                        }
                    )
                    .ToArray(),
                "neues",
                f.Gemerkt != null && !string.IsNullOrWhiteSpace(f.Angebot?.Aenderungen)
                    ? f.Angebot.Aenderungen.Length > 1500
                        ? f.Angebot.Aenderungen.Substring(0, 1500) + "…"
                        : f.Angebot.Aenderungen
                    : null
            );
        }

        object EigenesEinbauen(Arbeitsgang g, bool achten)
        {
            var o = O;
            var f = fund ?? throw new HinweisFehler("?");
            if (EigeneMods.Sperre(f, teile) is string s)
                throw new HinweisFehler(s);
            Spiel.MussAusSein(o);
            var t = teile.ToList();
            var w = EigeneMods.Vorbereiten(f, t, a => g.Anteil = a, CancellationToken.None);
            g.Anteil = -1;
            if (!Einbauen(g, o, w, null, () => EigeneMods.Eingebaut(f, t, w, achten), true))
                return Vorschaublatt();
            FundWeg();
            return Danach(o);
        }

        object QuelleAendern(Arbeitsgang g, string schluessel, string was)
        {
            var o = O;
            if (was == "liste")
            {
                var k = Kat.Quellen.FirstOrDefault(y => y.Eingabe == schluessel);
                if (
                    !g.Frage(
                        T.X("Liste entfernen?", "Remove list?"),
                        (k?.Titel ?? schluessel)
                            + T.X(
                                "\n\nIhre Mods verschwinden aus „Entdecken“. Was du schon geholt hast, bleibt, bekommt aber nichts Neues mehr.",
                                "\n\nIts mods disappear from “Discover”. What you already installed stays but gets no more updates."
                            ),
                        T.X("Entfernen", "Remove")
                    )
                )
                    return null;
                Einstellung.Aendern(e => e.Quellen.Remove(schluessel));
                katalog = null;
                return Danach(o);
            }
            var alle = EigeneMods.Fuer(o);
            var q = alle.FirstOrDefault(x => Schluessel(x) == schluessel)
                ?? throw new HinweisFehler(T.X("Diese Quelle gibt es nicht mehr.", "This source no longer exists."));
            switch (was)
            {
                case "schalten":
                    EigeneMods.Aendern(q, y =>
                    {
                        if (y.Quelle == "ordner")
                            y.Verbunden = !y.Verbunden;
                        else
                            y.Pause = !y.Pause;
                    });
                    if (q.Quelle == "ordner" ? !q.Verbunden : q.Pause)
                        Nachsehen(g, o);
                    break;
                case "gesehen":
                    EigeneMods.Aendern(q, y => y.Da = y.Letzte);
                    break;
                case "auf":
                    if (q.Quelle == "ordner")
                    {
                        if (!Directory.Exists(q.Eingabe))
                            throw new HinweisFehler(T.X("Diesen Ordner gibt es nicht mehr.", "This folder no longer exists."));
                        Oeffnen(q.Eingabe);
                    }
                    else
                        Hinaus(q.Seite ?? q.Eingabe, g);
                    return null;
                case "name":
                {
                    var n = g.Eingabe(
                        T.X("Umbenennen", "Rename"),
                        T.X("Unter welchem Namen soll das hier stehen?", "Which name should be shown here?"),
                        q.Anzeige,
                        T.X("Umbenennen", "Rename")
                    );
                    if (n == null)
                        return null;
                    EigeneMods.Aendern(q, y => y.Rufname = n == y.Vorgabe ? null : n);
                    break;
                }
                case "weg":
                {
                    var t = EigeneMods.Eingebaute(q, alle, Eingebaut(o).Values);
                    int n =
                        t.Count == 0
                            ? (
                                g.Frage(
                                    T.X("Quelle entfernen?", "Remove source?"),
                                    q.Anzeige
                                        + T.X(
                                            " verschwindet aus der Liste, und ich sehe dort nicht mehr nach.",
                                            " disappears from the list and I no longer check there."
                                        ),
                                    T.X("Entfernen", "Remove")
                                )
                                    ? 1
                                    : 0
                            )
                            : g.Auswahl(
                                T.X("Quelle entfernen?", "Remove source?"),
                                T.X("Im Spiel ist daraus: ", "In the game from it: ")
                                    + string.Join(", ", t.Select(x => x.Name + " " + x.Version))
                                    + T.X(
                                        ".\n\nSoll das bleiben? Ohne Quelle gibt es dafür nichts Neues mehr.",
                                        ".\n\nShould it stay? Without the source it gets no more updates."
                                    ),
                                T.X("Abbrechen", "Cancel"),
                                T.X("Im Spiel lassen", "Keep in the game"),
                                T.X("Auch aus dem Spiel nehmen", "Take it out of the game too")
                            );
                    if (n == 0)
                        return null;
                    if (n == 2)
                        foreach (var x in t)
                            if (!Wegnehmen(g, o, x.Id))
                                return null;
                    EigeneMods.Vergessen(q);
                    g.Meldung(T.X("Die Quelle ist entfernt.", "The source is removed."));
                    break;
                }
                default:
                    throw new HinweisFehler("?");
            }
            return Danach(o);
        }
    }
}
