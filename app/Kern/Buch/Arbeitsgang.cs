using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Ancaria.Kern.Spielstand;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Buch
{
    public sealed class Arbeitsgang
    {
        public readonly string Nr = Guid.NewGuid().ToString("N");
        public readonly CancellationTokenSource Halt = new CancellationTokenSource();
        public volatile string Text;
        public double Anteil = -1;
        internal Func<Exception, string> Grund;
        public volatile bool Fest = true;
        public volatile object[] Schritte;
        readonly object riegel = new object();
        readonly List<object> meldungen = new List<object>();
        Dictionary<string, object> frage;
        int nummer;
        bool beantwortet,
            fertig;
        int knopf;
        string eingabe,
            fehler;
        object wert;

        internal void Los(Func<Arbeitsgang, object> tu) =>
            new Thread(() =>
            {
                object w = null;
                string f = null;
                try
                {
                    w = tu(this);
                }
                catch (OperationCanceledException)
                {
                    f = "";
                }
                catch (Exception e) when (e is HinweisFehler || e is LeseFehler)
                {
                    f = e.Message;
                }
                catch (Exception e) when (Grund != null && (e is System.IO.IOException || e is UnauthorizedAccessException))
                {
                    f = Grund(e);
                }
                catch (Exception e)
                {
                    f = T.X("Das hat nicht geklappt: ", "That did not work: ") + e.Message;
                }
                lock (riegel)
                {
                    wert = w;
                    fehler = f;
                    fertig = true;
                    ende = DateTime.UtcNow;
                }
            })
            {
                IsBackground = true,
                Name = "Buch: " + Text,
            }.Start();

        int Warten(Dictionary<string, object> f, out string text)
        {
            lock (riegel)
            {
                f["nr"] = ++nummer;
                frage = f;
                beantwortet = false;
                knopf = 0;
                eingabe = null;
                while (!beantwortet && !Halt.IsCancellationRequested)
                    Monitor.Wait(riegel, 300);
                frage = null;
                text = eingabe;
                return beantwortet ? knopf : 0;
            }
        }

        static Dictionary<string, object> F(string titel, string text, string[] knoepfe) =>
            new Dictionary<string, object>
            {
                ["titel"] = titel,
                ["text"] = text,
                ["knoepfe"] = knoepfe,
            };

        public int Auswahl(string titel, string text, params string[] knoepfe) => Warten(F(titel, text, knoepfe), out _);

        public bool Frage(string titel, string text, string ja, string nein = null) =>
            Auswahl(titel, text, nein ?? T.X("Abbrechen", "Cancel"), ja) == 1;

        public void Hinweis(string titel, string text) => Auswahl(titel, text, T.X("Alles klar", "All right"));

        public string Eingabe(string titel, string text, string vorgabe, string ja, bool leer = false)
        {
            var f = F(titel, text, new[] { T.X("Abbrechen", "Cancel"), ja });
            f["eingabe"] = vorgabe ?? "";
            return Warten(f, out var t) == 1 && (leer || !string.IsNullOrWhiteSpace(t)) ? (t ?? "").Trim() : null;
        }

        public int Waehlen(string titel, string text, IEnumerable<string[]> liste)
        {
            var f = F(titel, text, new[] { T.X("Abbrechen", "Cancel") });
            f["liste"] = liste.ToArray();
            return Warten(f, out _) - 1;
        }

        public void Meldung(string text, bool schlecht = false)
        {
            lock (riegel)
                meldungen.Add(new Dictionary<string, object> { ["text"] = text, ["schlecht"] = schlecht });
        }

        internal Dictionary<string, object> Stand()
        {
            lock (riegel)
            {
                if (fertig)
                    abgeholt = true;
                var m = meldungen.ToArray();
                meldungen.Clear();
                return new Dictionary<string, object>
                {
                    ["text"] = Halt.IsCancellationRequested && !fertig ? T.X("Wird abgebrochen …", "Cancelling …") : Text,
                    ["anteil"] = Anteil,
                    ["fest"] = Fest,
                    ["schritte"] = Schritte,
                    ["frage"] = frage,
                    ["meldungen"] = m,
                    ["fertig"] = fertig,
                    ["fehler"] = fehler,
                    ["wert"] = fertig ? wert : null,
                };
            }
        }

        internal void Antwort(int nr, int k, string text)
        {
            lock (riegel)
            {
                if (frage == null || nr != nummer)
                    return;
                knopf = k;
                eingabe = text;
                beantwortet = true;
                Monitor.PulseAll(riegel);
            }
        }

        internal bool Vorbei
        {
            get
            {
                lock (riegel)
                    return fertig && (abgeholt || (DateTime.UtcNow - ende).TotalMinutes > 5);
            }
        }
        bool abgeholt;
        DateTime ende;
        internal bool Fertig
        {
            get
            {
                lock (riegel)
                    return fertig;
            }
        }
    }

    public sealed partial class Buchdienst
    {
        public Func<string, string, string, string> DateiFragen = (titel, filter, vorschlag) => null;
        public Func<string, string> OrdnerSuchen = titel => null;
        public Func<string, bool> AblageSetzen = t => false;
        public Func<string> AblageLesen = () => null;
        readonly Dictionary<string, Arbeitsgang> gaenge = new Dictionary<string, Arbeitsgang>();
        readonly Dictionary<string, Func<Dictionary<string, object>, object>> werkzeuge =
            new Dictionary<string, Func<Dictionary<string, object>, object>>();
        readonly List<Action> aufraeumen = new List<Action>();

        object Gang(string text, Func<Arbeitsgang, object> tu, bool fest = true)
        {
            var g = new Arbeitsgang
            {
                Text = text,
                Fest = fest,
                Grund = Dateigrund,
            };
            lock (gaenge)
            {
                foreach (var x in gaenge.Where(x => x.Value.Vorbei).Select(x => x.Key).ToList())
                    gaenge.Remove(x);
                gaenge[g.Nr] = g;
            }
            g.Los(tu);
            return T1("gang", g.Nr);
        }

        bool Sofort(string tu, Dictionary<string, object> d, out object wert)
        {
            wert = null;
            if (tu == "holenbild")
            {
                wert = Modbild(S(d, "id"));
                return true;
            }
            if (tu.StartsWith("einricht", StringComparison.Ordinal))
            {
                wert = Einrichten(tu, d);
                return true;
            }
            if (tu != "gang" && tu != "gangtun" && tu != "gangweg")
                return false;
            if (tu == "gangweg")
            {
                lock (gaenge)
                    foreach (var x in gaenge.Values)
                        if (!x.Fertig && !x.Fest)
                            x.Halt.Cancel();
                return true;
            }
            Arbeitsgang g;
            lock (gaenge)
                if (!gaenge.TryGetValue(S(d, "nr") ?? "", out g))
                    throw new HinweisFehler(T.X("Diese Arbeit gibt es nicht mehr.", "This job no longer exists."));
            if (tu == "gangtun")
            {
                if (B(d, "halt"))
                {
                    if (!g.Fest)
                        g.Halt.Cancel();
                }
                else
                    g.Antwort(Z(d, "frage", 0), Z(d, "knopf", 0), S(d, "text"));
                return true;
            }
            wert = g.Stand();
            if (g.Vorbei)
                lock (gaenge)
                    gaenge.Remove(g.Nr);
            return true;
        }

        public void Schliessen()
        {
            lock (gaenge)
                foreach (var x in gaenge.Values)
                    x.Halt.Cancel();
            foreach (var a in aufraeumen)
                try
                {
                    a();
                }
                catch (Exception e) when (e is IOException || e is InvalidOperationException) { }
        }
    }
}
