using System;
using System.IO;
using System.Linq;
using System.Threading;

namespace Ancaria.Kern.Netz
{
    public sealed class EinladenBefehl : IBefehl
    {
        public string Name => "einladen";
        public string Hilfe => "Freunde zur Koop-Kampagne einladen: einladen [--spiel ORDNER] [--anzahl 1-3]";

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            Sprache(a);
            if (!int.TryParse(Wert(a, "--anzahl") ?? "1", out int n) || n < 1 || n > Sitzung.MaxFreunde)
            {
                aus.WriteLine(T.X("--anzahl: 1, 2 oder 3 Freunde.", "--anzahl: 1, 2 or 3 friends."));
                return 2;
            }
            if (!OrdnerStimmt(a, aus))
                return 2;
            using (var s = Sitzung.AlsGastgeber(NetzUmgebung.AusArgumenten(a), Steckbrief.Lesen(Wert(a, "--spiel"))))
            {
                if (a.Contains("--verlauf"))
                    s.Protokoll += t =>
                    {
                        lock (aus)
                            aus.WriteLine("# " + t);
                    };
                Folgen(s, aus, a);
                for (int i = 0; i < n; i++)
                    s.Einladen();
                s.Starten();
                return Eingaben(s, aus, z =>
                {
                    var u = Sitzung.Pruefen(z);
                    lock (aus)
                        aus.WriteLine(
                            u != Sitzung.CodeUrteil.Antwort ? Texte.Urteil(u, true)
                            : s.AntwortEingeben(z) ? T.X("Antwort angenommen.", "Answer accepted.")
                            : Texte.AntwortPasstNicht
                        );
                });
            }
        }

        internal static void Sprache(string[] a)
        {
            if (a.Contains("--deutsch"))
                T.Deutsch = true;
            if (a.Contains("--english"))
                T.Deutsch = false;
        }

        internal static bool OrdnerStimmt(string[] a, TextWriter aus)
        {
            var o = Wert(a, "--spiel");
            if (o == null || File.Exists(Path.Combine(o, "sacred.exe")))
                return true;
            aus.WriteLine(T.X("In diesem Ordner liegt keine sacred.exe: ", "There is no sacred.exe in this folder: ") + o);
            return false;
        }

        internal static string Wert(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        internal static int Eingaben(Sitzung s, TextWriter aus, Action<string> f)
        {
            Console.CancelKeyPress += (o, e) =>
            {
                e.Cancel = true;
                s.Beenden(5000);
                Environment.Exit(0);
            };
            string z;
            while ((z = Console.In.ReadLine()) != null)
            {
                z = z.Trim();
                if (z == "ende" || z == "quit" || s.Stand.Kaputt)
                    break;
                if (z != "")
                    f(z);
            }
            return s.Stand.Kaputt ? 1 : 0;
        }

        internal static void Folgen(Sitzung s, TextWriter aus, string[] a)
        {
            var vor = new System.Collections.Generic.Dictionary<string, string>();
            bool trotzdem = a.Contains("--trotzdem");
            Action<string, string> wenn = (k, t) =>
            {
                if (vor.TryGetValue(k, out var x) ? x != t : t != "")
                {
                    vor[k] = t;
                    if (t != "")
                        lock (aus)
                        {
                            aus.WriteLine(t);
                            aus.Flush();
                        }
                }
            };
            s.Geaendert += () =>
            {
                var b = s.Stand;
                if (b.Kaputt)
                {
                    wenn("k", Texte.Kaputt);
                    return;
                }
                foreach (var p in b.Plaetze)
                {
                    string v = s.Gast ? "" : "[" + p.Nr + "] ";
                    wenn("l" + p.Nr, v + Texte.Kurz(p, s.Gast) + ": " + Texte.Lang(p, s.Gast));
                    wenn("c" + p.Nr, p.Code == "" ? "" : v + "CODE " + p.Code);
                    wenn("a" + p.Nr, p.Antwort == "" ? "" : v + "ANTWORT " + p.Antwort);
                    if (p.Anderer == null)
                        continue;
                    var g = Abgleich.Vergleichen(s.Eigener, p.Anderer, !s.Gast);
                    wenn(
                        "v" + p.Nr,
                        v
                            + "AMPEL "
                            + g.Farbe
                            + ": "
                            + Texte.AmpelKurz(g.Farbe)
                            + string.Concat(
                                g.Punkte.Select(q =>
                                    "\n    "
                                    + q.Farbe
                                    + "  "
                                    + q.Titel
                                    + ": "
                                    + q.Text
                                    + (q.Schritt == "" ? "" : "\n        -> " + q.Schritt)
                                    + string.Concat(
                                        q.Einzeln.Select(e => "\n        " + e.Farbe + "  " + e.Name + ": " + e.Text + ". " + e.Schritt)
                                    )
                                )
                            )
                    );
                    if (s.Gast && !s.Freigegeben)
                    {
                        if (g.Farbe == Ampel.Gruen || trotzdem)
                            s.Freigeben();
                        else
                            wenn("f", T.X("Trotzdem weiter? Tippe ja.", "Continue anyway? Type yes."));
                    }
                }
                wenn(
                    "s",
                    b.Spiel == null
                        ? b.ServerOhneMeldung
                            ? T.X(
                                "Dein Spielserver läuft, aber SacredBild meldet ihn nicht.",
                                "Your game server is running, but SacredBild does not announce it."
                            )
                            : T.X("Noch keine Partie offen.", "No game open yet.")
                        : "PARTIE " + b.Spiel.Name + " (" + b.Spiel.Spieler + "/" + b.Spiel.Hoechstens + ")"
                );
                if (s.Gast)
                    wenn("t", b.InDerListe ? "LISTE " + b.Tuer : "");
            };
        }
    }

    public sealed class BeitretenBefehl : IBefehl
    {
        public string Name => "beitreten";
        public string Hilfe => "Einem Freund beitreten: beitreten CODE [--spiel ORDNER] [--trotzdem]";

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            EinladenBefehl.Sprache(a);
            if (!EinladenBefehl.OrdnerStimmt(a, aus))
                return 2;
            var code = a.Length > 0 ? a[0] : "";
            var u = Sitzung.Pruefen(code);
            if (u != Sitzung.CodeUrteil.Einladung)
            {
                aus.WriteLine(Texte.Urteil(u, false));
                return 2;
            }
            using (var s = Sitzung.AlsGast(NetzUmgebung.AusArgumenten(a), code, Steckbrief.Lesen(EinladenBefehl.Wert(a, "--spiel"))))
            {
                if (a.Contains("--verlauf"))
                    s.Protokoll += t =>
                    {
                        lock (aus)
                            aus.WriteLine("# " + t);
                    };
                EinladenBefehl.Folgen(s, aus, a);
                s.Starten();
                return EinladenBefehl.Eingaben(s, aus, z =>
                {
                    if (z == "ja" || z == "yes")
                        s.Freigeben();
                });
            }
        }
    }

    public sealed class AbgleichBefehl : IBefehl
    {
        public string Name => "abgleich";
        public string Hilfe => "Zwei Spielordner vergleichen wie beim Einladen: abgleich ORDNER1 ORDNER2";

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            EinladenBefehl.Sprache(a);
            if (a.Length < 2)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            foreach (var o in a.Take(2))
                if (!File.Exists(Path.Combine(o, "sacred.exe")))
                {
                    aus.WriteLine(T.X("In diesem Ordner liegt keine sacred.exe: ", "There is no sacred.exe in this folder: ") + o);
                    return 2;
                }
            var g = Abgleich.Vergleichen(Steckbrief.Lesen(a[0]), Steckbrief.Lesen(a[1]), true);
            aus.WriteLine(g.Farbe + ": " + Texte.AmpelKurz(g.Farbe));
            foreach (var p in g.Punkte)
            {
                aus.WriteLine("  " + p.Farbe + "  " + p.Titel + ": " + p.Text);
                if (p.Schritt != "")
                    aus.WriteLine("      -> " + p.Schritt);
                foreach (var e in p.Einzeln)
                    aus.WriteLine("      " + e.Farbe + "  " + e.Name + ": " + e.Text + ". " + e.Schritt);
            }
            return g.Farbe == Ampel.Rot ? 1 : 0;
        }
    }
}
