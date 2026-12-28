using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Ancaria.Kern.Baukasten;
using Ancaria.Kern.Startzentrale;
using Bkspiel = Ancaria.Kern.Baukasten.Spiel;
using Spiel = Ancaria.Kern.Startzentrale.Spiel;
using Spieldaten = Ancaria.Kern.Baukasten.Spieldaten;

namespace Ancaria.Kern.Buch
{
    public sealed class Platzfigur
    {
        public string Id,
            Art,
            Name = "",
            Spruch = "",
            Staerke = "normal";
        public int Kreatur,
            X,
            Y,
            Ebene,
            Richtung,
            Stufe,
            Wieder,
            Pause;
        public bool Jagt,
            Rueck,
            Rennen;
        public List<int[]> Weg = new List<int[]>();
    }

    public sealed class Platzfund
    {
        public string Nummer = "",
            Auftrag = "",
            Projekt = "";
        public int Stand;
        public DateTime Zeit;
        public bool Neu;
        public int Fertig;
        public List<Platzfigur> Figuren = new List<Platzfigur>();

        public static Platzfund Lies(byte[] daten, Func<int, bool> gibtEs)
        {
            if (daten.Length == 0 || daten.Length > 1 << 20)
                throw new FormatException("Groesse");
            Dictionary<string, object> j;
            try
            {
                j = Js.Lesen(new UTF8Encoding(false, true).GetString(daten));
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                throw new FormatException(e.Message, e);
            }
            string S(IDictionary<string, object> d, string k) => d.TryGetValue(k, out var v) ? v as string ?? "" : "";
            int I(IDictionary<string, object> d, string k, int von, int bis)
            {
                if (!d.TryGetValue(k, out var v) || !(v is int || v is long || v is decimal || v is double))
                    throw new FormatException(k);
                var z = Convert.ToDouble(v);
                if (z != Math.Floor(z) || z < von || z > bis)
                    throw new FormatException(k);
                return (int)z;
            }
            if (I(j, "format", 1, 1) != 1 || S(j, "ende") != "ganz" || S(j, "nummer") == "")
                throw new FormatException("unvollstaendig");
            var f = new Platzfund
            {
                Nummer = S(j, "nummer"),
                Auftrag = S(j, "auftrag"),
                Projekt = S(j, "projekt"),
                Stand = I(j, "stand", 0, int.MaxValue),
                Neu = j.ContainsKey("felder") && I(j, "felder", 1, 1000) >= 2,
                Fertig = j.ContainsKey("fertig") ? I(j, "fertig", 0, int.MaxValue) : 0,
            };
            int Oder(IDictionary<string, object> d, string k, int bis) => d.ContainsKey(k) ? I(d, k, 0, bis) : 0;
            bool Ja(IDictionary<string, object> d, string k) => d.TryGetValue(k, out var v) && v is bool b && b;
            var da = new HashSet<string>();
            foreach (var o in j.Liste("figuren"))
            {
                if (!(o is Dictionary<string, object> d))
                    throw new FormatException("Figur");
                var p = new Platzfigur
                {
                    Id = S(d, "id"),
                    Art = S(d, "art"),
                    Name = S(d, "name"),
                    Kreatur = I(d, "kreatur", 1, 0x7FFF),
                    X = I(d, "x", 1, 400000),
                    Y = I(d, "y", 1, 400000),
                    Ebene = I(d, "ebene", 0, 40),
                    Richtung = I(d, "richtung", 0, 7),
                    Spruch = S(d, "spruch"),
                    Stufe = Oder(d, "stufe", 250),
                    Wieder = Oder(d, "wieder", 600),
                    Pause = Oder(d, "pause", 60),
                    Jagt = Ja(d, "jagt"),
                    Rueck = Ja(d, "rueck"),
                    Rennen = Ja(d, "rennen"),
                };
                if (S(d, "staerke") != "")
                    p.Staerke = S(d, "staerke");
                foreach (var w in d.Liste("weg"))
                {
                    var q = (w as System.Collections.IEnumerable)?.Cast<object>().ToArray();
                    if (q == null || w is string || q.Length != 2)
                        throw new FormatException("Weg");
                    var z = new Dictionary<string, object> { ["x"] = q[0], ["y"] = q[1] };
                    p.Weg.Add(new[] { I(z, "x", 1, 400000), I(z, "y", 1, 400000) });
                }
                if (p.Weg.Count > Platzvorlage.Punkte || p.Spruch.Length > 400 || !Platzvorlage.Staerken.Contains(p.Staerke))
                    throw new FormatException("Figur " + p.Id);
                if (
                    !Platzvorlage.GuteKennung(p.Id)
                    || !da.Add(p.Id)
                    || !Platzvorlage.Arten.Contains(p.Art)
                    || p.Name.Length > 40
                    || !gibtEs(p.Kreatur)
                )
                    throw new FormatException("Figur " + p.Id);
                f.Figuren.Add(p);
            }
            if (f.Figuren.Count != I(j, "anzahl", 0, Platzvorlage.Hoechstens))
                throw new FormatException("Anzahl");
            return f;
        }

        public static Dictionary<string, string> Zeile(Platzfigur p) =>
            new Dictionary<string, string>
            {
                ["id"] = p.Id,
                ["art"] = p.Art,
                ["kreatur"] = p.Kreatur.ToString(),
                ["name"] = p.Name,
                ["ort"] = p.X + ", " + p.Y + ", " + p.Ebene,
                ["richtung"] = p.Richtung.ToString(),
                ["spruch"] = p.Spruch,
                ["stufe"] = p.Stufe.ToString(),
                ["staerke"] = p.Staerke,
                ["verhalten"] = p.Jagt ? "jagt" : "wacht",
                ["wieder"] = p.Wieder.ToString(),
                ["weg"] = Platzvorlage.Weg(p.Weg),
                ["wegart"] = p.Rueck ? "rueck" : "kreis",
                ["gang"] = p.Rennen ? "rennen" : "gehen",
                ["pause"] = p.Pause.ToString(),
            };

        static readonly string[] Eingestellt =
        {
            "name",
            "spruch",
            "stufe",
            "staerke",
            "verhalten",
            "wieder",
            "weg",
            "wegart",
            "gang",
            "pause",
        };

        public static Dictionary<string, object> Figur(Dictionary<string, string> z)
        {
            string S(string k) => z.TryGetValue(k, out var s) ? (s ?? "").Trim() : "";
            int I(string k) => int.TryParse(S(k), out int n) ? n : 0;
            var o = Ort.Lies(S("ort"));
            if (o == null || I("kreatur") == 0)
                return null;
            var f = new Dictionary<string, object>
            {
                ["id"] = S("id"),
                ["art"] = S("art"),
                ["kreatur"] = I("kreatur"),
                ["x"] = o.X,
                ["y"] = o.Y,
                ["ebene"] = o.Ebene,
                ["richtung"] = I("richtung") % 8,
            };
            void T(string k, string w)
            {
                if (w != "")
                    f[k] = w;
            }
            void N(string k)
            {
                if (I(k) > 0)
                    f[k] = I(k);
            }
            void J(string k, bool an)
            {
                if (an)
                    f[k] = true;
            }
            T("name", S("name"));
            if (S("art") == "figur")
                T("spruch", S("spruch"));
            var weg = Platzvorlage.Weg(S("weg"));
            if (weg.Count > 0)
            {
                f["weg"] = weg;
                J("rueck", S("wegart") == "rueck");
                J("rennen", S("gang") == "rennen");
                N("pause");
            }
            if (S("art") == "gegner")
            {
                N("stufe");
                N("wieder");
                J("jagt", S("verhalten") == "jagt");
                if (S("staerke") != "normal")
                    T("staerke", S("staerke"));
            }
            return f;
        }

        public static List<Dictionary<string, string>> Mische(
            List<Dictionary<string, string>> alt,
            List<Platzfigur> neu,
            bool ersetzen,
            bool kennt = false
        )
        {
            var ids = Platzvorlage.Kennungen(alt);
            var r = new List<Dictionary<string, string>>();
            for (int i = 0; i < alt.Count; i++)
            {
                var z = new Dictionary<string, string>(alt[i]) { ["id"] = ids[i] };
                r.Add(z);
            }
            if (!ersetzen)
            {
                foreach (var p in neu)
                {
                    var z = Zeile(p);
                    for (int n = 1; r.Any(x => x["id"] == z["id"]); n++)
                        z["id"] = "g" + n;
                    r.Add(z);
                }
                return r;
            }
            var da = r.ToDictionary(z => z["id"]);
            r.Clear();
            foreach (var p in neu)
            {
                var z = Zeile(p);
                if (!kennt && da.TryGetValue(p.Id, out var a))
                {
                    foreach (var k in Eingestellt)
                        if (a.TryGetValue(k, out var v))
                            z[k] = v;
                }
                r.Add(z);
            }
            return r;
        }
    }

    public sealed partial class Buchdienst
    {
        internal const string PlatzId = "ancaria-platzieren";
        long platznummer;

        public string Buchordner;

        string Platzort1() => Path.Combine(O, "mods", PlatzId);

        Platzfund Platz(out string fehler)
        {
            fehler = null;
            var p = Path.Combine(Platzort1(), "platziert.json");
            if (!File.Exists(p))
                return null;
            var s = Baudaten();
            Platzfund f;
            try
            {
                f = Platzfund.Lies(Dateien.Lesen(p), n => s == null || s.Kreatur(n) != null);
                f.Zeit = File.GetLastWriteTime(p);
                if (f.Fertig > 0 && f.Fertig >= f.Stand)
                    return null;
            }
            catch (FormatException)
            {
                fehler = "kaputt";
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                fehler = "zu";
                return null;
            }
            var d = Platzzettel("erledigt.json");
            return d != null && S(d, "nummer") == f.Nummer && Z(d, "stand", -1) >= f.Stand ? null : f;
        }

        Dictionary<string, object> Platzzettel(string name)
        {
            var p = Path.Combine(Platzort1(), name);
            try
            {
                return File.Exists(p) ? Js.Lesen(Encoding.UTF8.GetString(Dateien.Lesen(p))) : null;
            }
            catch (Exception e)
                when (e is IOException
                    || e is UnauthorizedAccessException
                    || e is ArgumentException
                    || e is InvalidOperationException
                    || e is FormatException
                )
            {
                return null;
            }
        }

        static List<Bauer.Projekt> Platzprojekte() => Bauer.Projekte(Bauer.Ziel).Where(p => p.Vorlage == Platzvorlage.Id).ToList();

        Dictionary<string, object> Platzentwurf(Platzfund f)
        {
            var a = f.Auftrag == "" ? null : Platzzettel("auftrag.json");
            return a != null && S(a, "nr") == f.Auftrag && a.Tafel("werte") != null ? a : null;
        }

        void Platzwerkzeuge()
        {
            platzuhr = new Timer(_ => Platzwacht(), null, 1000, 1000);
            aufraeumen.Add(() => platzuhr.Dispose());
            werkzeuge["platz"] = d =>
            {
                if (!Spieldaten.IstSpielordner(Spielordner))
                    return T1("spiel", false);
                var o = O;
                var ziel = Platzort1();
                bool da = File.Exists(Path.Combine(ziel, "mod.lua"));
                var f = Platz(out var fehler);
                var s = f == null ? null : Baudaten();
                var e = f == null ? null : Platzentwurf(f);
                var l = Platzprojekte();
                var pr = f == null || f.Projekt == "" ? null : l.FirstOrDefault(p => p.Id == f.Projekt);
                return T1(
                    "spiel",
                    true,
                    "gear",
                    Bkspiel.HatGear(o),
                    "bei",
                    da || Beigelegt(PlatzId) != null,
                    "da",
                    da,
                    "an",
                    da && AnIst(PlatzId),
                    "laeuft",
                    Spiel.Laeuft(o),
                    "fehler",
                    fehler,
                    "nummer",
                    f?.Nummer,
                    "stand",
                    f?.Stand ?? 0,
                    "zeit",
                    f == null ? null : (object)Ms(f.Zeit),
                    "figuren",
                    (f?.Figuren ?? new List<Platzfigur>())
                        .Select(p =>
                            T1(
                                "id",
                                p.Id,
                                "k",
                                p.Kreatur,
                                "n",
                                p.Name != "" ? p.Name : s?.Kreatur(p.Kreatur)?.Name ?? p.Kreatur.ToString(),
                                "a",
                                p.Art,
                                "o",
                                Ortsname(
                                    new Ort
                                    {
                                        X = p.X,
                                        Y = p.Y,
                                        Ebene = p.Ebene,
                                    }
                                ),
                                "weg",
                                p.Weg.Count
                            )
                        )
                        .ToArray(),
                    "in",
                    pr != null ? pr.Ordner : null,
                    "inname",
                    pr?.Name,
                    "entwurf",
                    e != null && pr == null,
                    "projekte",
                    l.Select(p => T1("ordner", p.Ordner, "n", p.Name, "zahl", p.Werte.Liste(Platzvorlage.Liste).Count, "zeit", Ms(p.Zeit)))
                        .ToArray()
                );
            };

            werkzeuge["platzstart"] = d =>
            {
                var a = T1("art", "oeffnen");
                Ort ort = null;
                if (d != null && d.ContainsKey("werte"))
                {
                    d["vorlage"] = Platzvorlage.Id;
                    var w = Werte2(d, out var v);
                    var o = Bauordner(d);
                    var l = w.Liste(Platzvorlage.Liste);
                    var ids = Platzvorlage.Kennungen(l);
                    var fig = new List<object>();
                    for (int i = 0; i < l.Count; i++)
                    {
                        l[i]["id"] = ids[i];
                        var q = Platzfund.Figur(l[i]);
                        if (q == null)
                            continue;
                        ort = ort ?? Ort.Lies(l[i]["ort"]);
                        fig.Add(q);
                    }
                    a = T1(
                        "art",
                        "aufstellen",
                        "projekt",
                        o == null ? "" : Path.GetFileName(o),
                        "name",
                        Bauer.Modname(v, w),
                        "figuren",
                        fig.ToArray(),
                        "werte",
                        Werte1(w),
                        "ordner",
                        o ?? "",
                        "deutsch",
                        !d.ContainsKey("deutsch") || B(d, "deutsch")
                    );
                }
                return Platzstart(a, ort, d);
            };
            werkzeuge["platzort"] = d =>
                Platzstart(
                    T1("art", "ort", "name", S(d, "name") ?? "", "kreatur", int.TryParse(S(d, "kreatur"), out int k) ? k : 640),
                    Ort.Lies(S(d, "ort") ?? ""),
                    d
                );
            werkzeuge["platzortda"] = d =>
            {
                var j = Platzzettel("ort.json");
                if (j == null || S(j, "nr") != S(d, "nr") || S(j, "ende") != "ganz")
                    return null;
                int x = Z(j, "x", 0),
                    y = Z(j, "y", 0),
                    e = Z(j, "ebene", -1);
                return x < 1 || y < 1 || x > 400000 || y > 400000 || e < 0 || e > 40
                    ? null
                    : T1("stand", Z(j, "stand", 0), "ort", x + ", " + y + ", " + e);
            };

            werkzeuge["platzholen"] = d =>
            {
                var f = Platz(out _)
                    ?? throw new HinweisFehler(T.X("Im Spiel steht nichts Neues mehr.", "There is nothing new in the game any more."));
                var v = Bauer.Vorlage(Platzvorlage.Id);
                var e = Platzentwurf(f);
                var ordner = Bauordner(d);
                Werte w;
                bool ersetzen = false,
                    eigen = false,
                    deutsch = true;
                if (B(d, "entwurf") && e != null)
                {
                    e["vorlage"] = v.Id;
                    w = Werte2(e, out _);
                    ersetzen = eigen = true;
                    deutsch = B(e, "deutsch");
                }
                else if (ordner != null)
                {
                    var p = Bauer.Lies(ordner)
                        ?? throw new HinweisFehler(T.X("Dieser Mod lässt sich nicht mehr lesen.", "This mod can no longer be read."));
                    if (p.Vorlage != v.Id)
                        throw new HinweisFehler("?");
                    ersetzen = f.Projekt == p.Id;
                    w = p.Werte;
                    deutsch = p.Deutsch;
                    if (ersetzen && e != null)
                    {
                        e["vorlage"] = v.Id;
                        w = Werte2(e, out _);
                        eigen = true;
                    }
                    foreach (var q in v.AlleFelder())
                        if (q.Art != Feldart.Liste && !w.Einzeln.ContainsKey(q.Id))
                            w[q.Id] = q.Vorgabe;
                }
                else
                    w = Bauer.Vorgaben(v);
                var neu = Platzfund.Mische(w.Liste(Platzvorlage.Liste), f.Figuren, ersetzen, f.Neu);
                if (neu.Count > Platzvorlage.Hoechstens)
                    throw new HinweisFehler(
                        T.X(
                            "Zusammen wären das "
                                + neu.Count
                                + " Figuren. Mehr als "
                                + Platzvorlage.Hoechstens
                                + " passen nicht in einen Mod. Mach einen neuen Mod daraus.",
                            "Together that would be "
                                + neu.Count
                                + " figures. A mod holds "
                                + Platzvorlage.Hoechstens
                                + " at most. Make a new mod of them."
                        )
                    );
                w.Listen[Platzvorlage.Liste] = neu;
                return T1(
                    "vorlage",
                    v.Id,
                    "werte",
                    Werte1(w),
                    "ordner",
                    ordner,
                    "deutsch",
                    deutsch,
                    "eigen",
                    eigen,
                    "quelle",
                    T1("nummer", f.Nummer, "stand", f.Stand)
                );
            };

            werkzeuge["platzfertig"] = d =>
            {
                var f = Platz(out _);
                if (f == null || f.Nummer != S(d, "nummer") || f.Stand != Z(d, "stand", -1))
                    return false;
                Dateien.Schreiben(Path.Combine(Platzort1(), "erledigt.json"), Js.Schreiben(T1("nummer", f.Nummer, "stand", f.Stand)));
                return true;
            };

            werkzeuge["platzweg"] = d =>
            {
                var p = Path.Combine(Platzort1(), "platziert.json");
                if (File.Exists(p))
                {
                    Platz(out var fehler);
                    if (fehler == "kaputt")
                        File.Move(
                            p,
                            Path.Combine(Platzort1(), "platziert-kaputt " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".txt")
                        );
                }
                return null;
            };
        }

        Timer platzuhr;
        int platzarbeit;
        string platzwunsch;

        void Platzwacht()
        {
            if (Interlocked.Exchange(ref platzarbeit, 1) == 1)
                return;
            try
            {
                if (!Spieldaten.IstSpielordner(Spielordner))
                    return;
                var w = Platzzettel("wunsch.json");
                var nr = S(w, "nr");
                if (nr == null || nr == platzwunsch || S(w, "ende") != "ganz")
                    return;
                platzwunsch = nr;
                if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - Z(w, "zeit", 0)) > 15)
                    return;
                var ziel = Path.Combine(Platzort1(), "gebaut.json");
                var zuletzt = File.Exists(ziel) ? File.GetLastWriteTime(ziel) : (DateTime?)null;
                void Sag(Dictionary<string, object> t)
                {
                    for (int i = 0; ; i++)
                        try
                        {
                            Dateien.Schreiben(ziel, Js.Schreiben(t));
                            return;
                        }
                        catch (IOException) when (i < 30)
                        {
                            Thread.Sleep(100);
                        }
                }
                Sag(T1("nr", nr, "arbeitet", true, "ende", "ganz"));
                Dictionary<string, object> a;
                try
                {
                    a = Platzbaue(w, zuletzt);
                    Nachricht(T1("ereignis", "start", "text", T.X("Aus dem Spiel gespeichert: ", "Saved from the game: ") + S(a, "name")));
                }
                catch (Exception e)
                    when (e is HinweisFehler
                        || e is InvalidOperationException
                        || e is IOException
                        || e is UnauthorizedAccessException
                        || e is FormatException
                    )
                {
                    a = T1(
                        "ok",
                        false,
                        "text",
                        e is FormatException
                            ? T.X(
                                "Die Liste war gerade nicht lesbar. Versuch es noch einmal.",
                                "The list could not be read just now. Try again."
                            )
                            : e.Message
                    );
                }
                a["nr"] = nr;
                a["ende"] = "ganz";
                Sag(a);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
            finally
            {
                Interlocked.Exchange(ref platzarbeit, 0);
            }
        }

        Dictionary<string, object> Platzbaue(Dictionary<string, object> d, DateTime? zuletzt)
        {
            var o = O;
            var s = Baudaten();
            var f = Platzfund.Lies(Dateien.Lesen(Path.Combine(Platzort1(), "platziert.json")), n => s == null || s.Kreatur(n) != null);
            if (f.Nummer != S(d, "nummer") || f.Stand != Z(d, "stand", -1))
                throw new FormatException();
            if (f.Figuren.Count == 0)
                throw new HinweisFehler(T.X("Es steht noch nichts da.", "Nothing is placed yet."));
            var v = Bauer.Vorlage(Platzvorlage.Id);
            var p = f.Projekt == "" ? null : Platzprojekte().FirstOrDefault(x => x.Id == f.Projekt);
            var e = p != null && f.Fertig > 0 ? null : Platzentwurf(f);
            var w = Bauer.Vorgaben(v);
            bool de = p?.Deutsch ?? T.Deutsch;
            if (p != null)
            {
                var von = Path.Combine(Platzort1(), "auftrag.json");
                if (f.Fertig == 0)
                    zuletzt = File.Exists(von) ? File.GetLastWriteTime(von) : (DateTime?)null;
                if (zuletzt != null && p.Zeit > zuletzt.Value.AddSeconds(3))
                    throw new HinweisFehler(
                        T.X(
                            "Du hast „" + p.Name + "“ inzwischen im Buch geändert. Öffne ihn dort und drück „Im Spiel ändern“.",
                            "You changed “" + p.Name + "” in the book meanwhile. Open it there and press “Change in the game”."
                        )
                    );
                foreach (var x in p.Werte.Einzeln)
                    w[x.Key] = x.Value;
            }
            if (e != null)
            {
                e["vorlage"] = v.Id;
                w = Werte2(e, out _);
                de = !e.ContainsKey("deutsch") || B(e, "deutsch");
            }
            if (w["modname"].Trim() == "")
                w["modname"] = (S(d, "name") ?? "").Trim();
            if (w["modname"].Length > 40)
                w["modname"] = w["modname"].Substring(0, 40);
            w.Listen[Platzvorlage.Liste] = Platzfund.Mische(
                p != null && e == null ? p.Werte.Liste(Platzvorlage.Liste) : w.Liste(Platzvorlage.Liste),
                f.Figuren,
                true,
                f.Neu
            );
            Platzvorlage.AusAlt(w);
            var h = Bauer.Pruefe(v, w, s);
            if (h.Count > 0)
                throw new HinweisFehler(h[0].Text);
            var id = p?.Id ?? Bauer.FreieKennung(Bauer.Ziel, Bauer.Modname(v, w), o);
            if (p != null)
                Platzsichern(p.Ordner);
            string ordner = null;
            bool neu = !B(d, "kennt");
            Bauweg(() =>
            {
                ordner = Bauer.Schreibe(Bauer.Ziel, v, w, Bauer.Erzeuge(v, w, s, de, id), de);
                Bkspiel.Kopiere(ordner, o);
            });

            var helfer = Path.Combine(o, "mods", Ancaria.Kern.Werkbank.Beobachter.HelferId);
            if (!neu && File.Exists(Path.Combine(helfer, "mod.lua")) && AnIst(Ancaria.Kern.Werkbank.Beobachter.HelferId))
            {
                long nr = Math.Max(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), baunummer + 1);
                baunummer = nr;
                Dateien.Schreiben(
                    Path.Combine(helfer, "auftrag.json"),
                    Js.Schreiben(T1("nr", nr.ToString(), "id", id, "zeit", DateTimeOffset.UtcNow.ToUnixTimeSeconds(), "start", false))
                );
            }
            return T1("ok", true, "projekt", id, "name", Bauer.Modname(v, w), "nummer", f.Nummer, "stand", f.Stand, "neu", neu);
        }

        void Platzveraltet(string id)
        {
            try
            {
                var p = Path.Combine(Platzort1(), "platziert.json");
                if (!File.Exists(p))
                    return;
                var f = Platzfund.Lies(Dateien.Lesen(p), n => true);
                if (f.Projekt == id && f.Fertig > 0 && f.Fertig >= f.Stand)
                    Dateien.Schreiben(Path.Combine(Platzort1(), "erledigt.json"), Js.Schreiben(T1("nummer", f.Nummer, "stand", f.Stand)));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException || e is HinweisFehler)
            { }
        }

        object Platzstart(Dictionary<string, object> a, Ort ort, Dictionary<string, object> d)
        {
            var o = O;
            if (!Bkspiel.HatGear(o))
                throw new HinweisFehler(
                    T.X(
                        "In deinem Spielordner fehlt Sacred Gear. Ohne das lädt das Spiel keine Mods.",
                        "Your game folder lacks Sacred Gear. Without it the game loads no mods."
                    )
                );
            bool laeuft = Spiel.Laeuft(o);
            var ziel = Platzort1();
            var bei = Beigelegt(PlatzId);
            bool da = File.Exists(Path.Combine(ziel, "mod.lua")),
                an = da && AnIst(PlatzId);
            if (laeuft && !an)
                return T1("laeuft", true, "nichtda", true);
            if (!laeuft && bei != null && (!an || ModListe.Vergleiche(bei.Version, ModListe.Einer(ziel).Version) > 0))
                Beilegen(PlatzId);
            else if (!an)
                throw new HinweisFehler(
                    T.X(
                        "Dieser Mod liegt dem Programm nicht bei. Entpack die ZIP-Datei des Programms noch einmal.",
                        "This mod does not come with the program. Unzip the program's ZIP file again."
                    )
                );
            var helfer = Ancaria.Kern.Werkbank.Beobachter.HelferId;
            if (!laeuft && !AnIst(helfer) && Beigelegt(helfer) != null)
                Beilegen(helfer);
            var bilder = Buchordner == null ? null : Path.Combine(Buchordner, "platzbilder");
            if (bilder != null && Directory.Exists(bilder))
            {
                var z = Path.Combine(ziel, "bilder");
                Directory.CreateDirectory(z);
                foreach (var b in Directory.GetFiles(bilder, "*.jpg"))
                {
                    var q = Path.Combine(z, Path.GetFileName(b));
                    if (!File.Exists(q) || new FileInfo(q).Length != new FileInfo(b).Length)
                        File.Copy(b, q, true);
                }
            }
            platznummer = Math.Max(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), platznummer + 1);
            var nr = platznummer.ToString();
            a["format"] = 1;
            a["nr"] = nr;
            a["zeit"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            a["start"] = !laeuft;
            if (ort != null)
                a["ort"] = new[] { ort.X, ort.Y, ort.Ebene };
            var zettel = Path.Combine(ziel, "auftrag.json");
            Dateien.Schreiben(zettel, Js.Schreiben(a));
            if (laeuft)
                return T1("laeuft", true, "nr", nr);
            if (Environment.GetEnvironmentVariable("ANCARIA_OHNE_START") == "1")
                return T1("laeuft", false, "nr", nr);
            void Zettelweg()
            {
                try
                {
                    File.Delete(zettel);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            object w;
            try
            {
                w = Start(
                    T1(
                        "weise",
                        "jetzt",
                        "stand",
                        Z(d, "stand", -1),
                        "quests",
                        new object[0],
                        "gerichtet",
                        true,
                        "ohnesichern",
                        B(d, "ohnesichern")
                    )
                );
            }
            catch
            {
                Zettelweg();
                throw;
            }
            if (w is IDictionary<string, object> f && f.ContainsKey("frage"))
            {
                Zettelweg();
                return w;
            }
            return T1("laeuft", false, "nr", nr, "mods", w);
        }

        static void Platzsichern(string ordner)
        {
            var m = Path.Combine(ordner, Bauer.Merkzettel);
            if (!File.Exists(m))
                return;
            File.Copy(m, m + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".alt", true);
            foreach (
                var x in Directory.GetFiles(ordner, Bauer.Merkzettel + ".*.alt").OrderByDescending(x => x, StringComparer.Ordinal).Skip(5)
            )
                try
                {
                    File.Delete(x);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
