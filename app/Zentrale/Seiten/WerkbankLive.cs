using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;
using Ancaria.Kern.Werkbank;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class WerkbankLive : DockPanel
    {
        readonly IAppMehr app;
        readonly DispatcherTimer uhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        string ordner;
        Beobachter b;
        bool laeuft;
        readonly StackPanel zeilen = new StackPanel();
        readonly List<LiveZeile> da = new List<LiveZeile>();
        Ellipse punkt;
        TextBlock satz;
        Button start;
        CheckBox kopieren,
            laden;

        public static string LogStatt;

        public WerkbankLive(IAppMehr app, string ordner)
        {
            this.app = app;
            LastChildFill = true;
            Background = Brushes.Transparent;
            WbTeile.Ziehen(this, app, Nimm);
            uhr.Tick += async (o, e) => await Takt();
            Loaded += (o, e) =>
            {
                if (b != null)
                    uhr.Start();
            };
            Unloaded += (o, e) => uhr.Stop();
            if (ordner != null && File.Exists(System.IO.Path.Combine(ordner, "mod.lua")))
                Nimm(ordner);
            else
                Waehlen();
        }

        void Waehlen()
        {
            uhr.Stop();
            b = null;
            Children.Clear();
            var s = new StackPanel();
            s.Children.Add(
                Bau.Text(T.X("An welchem Mod bastelst du?", "Which mod are you working on?"), "Zwischentitel", new Thickness(0, 0, 0, 4))
            );
            s.Children.Add(
                Bau.Text(
                    T.X(
                        "Die Live-Werkstatt schaut deinem Ordner und dem Spiel zu. Nach dem Speichern siehst du hier, ob dein Mod läuft und wo es hakt.",
                        "The live workshop watches your folder and the game. After saving you see here whether your mod runs and where it gets stuck."
                    ),
                    "LeiserText",
                    new Thickness(0, 0, 0, 14)
                )
            );
            if (app.Spielordner == null)
            {
                var k = Bau.Knopf(T.X("Spielordner suchen", "Find game folder"), app.SpielordnerWaehlen);
                k.HorizontalAlignment = HorizontalAlignment.Left;
                s.Children.Add(Bau.Text(T.X("Zeig mir zuerst, wo Sacred Gold liegt.", "First show me where Sacred Gold is."), "Text", 10));
                s.Children.Add(k);
            }
            else
                s.Children.Add(WbTeile.Wahl(app, ordner, Nimm));
            Children.Add(Bau.Rollen(s));
        }

        void Nimm(string p)
        {
            if (app.Spielordner == null)
            {
                Waehlen();
                return;
            }
            try
            {
                b = new Beobachter(p, app.Spielordner, LogStatt);
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(e.Message, true);
                return;
            }
            ordner = p;
            WerkbankMerkzettel.Lesen().Benutzt(p);
            da.Clear();
            zeilen.Children.Clear();
            Aufbau();
            if (IsLoaded)
                uhr.Start();
        }

        void Aufbau()
        {
            Children.Clear();
            var o = new StackPanel();
            SetDock(o, Dock.Top);
            Children.Add(o);
            o.Margin = new Thickness(0, 0, 10, 0);
            var m = ModListe.Einer(ordner);
            o.Children.Add(WbTeile.ModKopf(m.Name, ordner, Waehlen));
            var d = new DockPanel();
            punkt = new Ellipse
            {
                Width = 12,
                Height = 12,
                Margin = new Thickness(0, 2, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Fill = Bau.Farbe("Leise"),
            };
            d.Children.Add(punkt);
            start = Bau.Knopf(
                T.X("Spiel starten", "Start the game"),
                Starten,
                T.X(
                    "Sichert deine Spielstände, schaltet deinen Mod ein und startet Sacred.",
                    "Backs up your saves, switches your mod on and starts Sacred."
                ),
                "spielen",
                "Hauptknopf"
            );
            start.Margin = new Thickness(16, 0, 0, 0);
            start.VerticalAlignment = VerticalAlignment.Center;
            start.Visibility = Visibility.Collapsed;
            SetDock(start, Dock.Right);
            d.Children.Add(start);
            satz = Bau.Text("…");
            satz.FontSize = 16;
            satz.VerticalAlignment = VerticalAlignment.Center;
            AutomationProperties.SetLiveSetting(satz, AutomationLiveSetting.Polite);
            d.Children.Add(satz);
            o.Children.Add(WbTeile.Kasten(d));

            var s = new StackPanel { Margin = new Thickness(2, 0, 0, 12) };
            CheckBox S(string t, string h, bool an, Action<bool> tu)
            {
                var c = new CheckBox
                {
                    Style = (Style)Bau.Q("Schalter"),
                    Content = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap },
                    IsChecked = an,
                    Margin = new Thickness(0, 0, 0, 7),
                    HorizontalAlignment = HorizontalAlignment.Left,
                };
                AutomationProperties.SetName(c, t);
                c.Mit(h);
                c.Click += (x, e) => tu(c.IsChecked == true);
                s.Children.Add(c);
                return c;
            }
            if (b.Direkt)
                s.Children.Add(
                    Bau.Text(
                        T.X(
                            "Du arbeitest direkt im Ordner des Spiels. Kopieren ist nicht nötig.",
                            "You are working right in the game's folder. No copying needed."
                        ),
                        "KleinerText",
                        8
                    )
                );
            else
                kopieren = S(
                    T.X("Änderungen sofort ins Spiel kopieren", "Copy changes into the game right away"),
                    T.X("Kopiert nach jedem Speichern nach ", "After every save, copies to ")
                        + b.Ziel
                        + T.X(". Eine andere Fassung dort wird vorher aufgehoben.", ". A different version there is kept first."),
                    b.Einspielen,
                    x =>
                    {
                        b.Einspielen = x;
                        Zeigen();
                    }
                );
            laden = S(
                T.X("Danach im laufenden Spiel neu laden", "Then reload it in the running game"),
                T.X(
                    "Der Mod „Live-Helfer“ schaltet deinen Mod im Spiel aus und wieder an. Sonst machst du das selbst mit F11.",
                    "The mod “Live helper” switches your mod off and on in the game. Otherwise you do that yourself with F11."
                ),
                b.NeuLaden,
                x =>
                {
                    if (x)
                        Helfer();
                    else
                        b.NeuLaden = false;
                    Zeigen();
                }
            );
            if (Directory.EnumerateFiles(ordner, "*.rml", SearchOption.AllDirectories).Any())
                S(
                    T.X("Fenster-Dateien (.rml, .rcss) ohne Neuladen zeigen", "Show window files (.rml, .rcss) without reloading"),
                    T.X(
                        "Ein Schalter für Modder im Spiel. Gilt für alle Mods, ab dem nächsten Spielstart. Was dein Skript ins Fenster geschrieben hat, muss es danach neu eintragen (on_reload).",
                        "A switch for modders in the game. Applies to all mods from the next start. What your script wrote into the window must be filled in again (on_reload)."
                    ),
                    Beobachter.FensterSofort(b.Spielordner),
                    x =>
                    {
                        try
                        {
                            Beobachter.FensterSofortSetzen(b.Spielordner, x);
                            app.Meldung(
                                x
                                    ? T.X("Gilt ab dem nächsten Spielstart.", "Applies from the next game start.")
                                    : T.X("Ausgeschaltet.", "Switched off.")
                            );
                        }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                        {
                            app.Meldung(e.Message, true);
                        }
                    }
                );
            o.Children.Add(s);
            Children.Add(Bau.Rollen(zeilen));
            Leer();
            Zeigen();
        }

        void Leer()
        {
            if (da.Count == 0)
            {
                zeilen.Children.Clear();
                zeilen.Children.Add(
                    Bau.Text(
                        T.X(
                            "Noch keine Meldungen. Was dein Mod mit print(…) schreibt und jeder Fehler erscheinen hier, das Neueste oben.",
                            "No messages yet. What your mod writes with print(…) and every error appear here, newest first."
                        ),
                        "LeiserText",
                        new Thickness(2, 4, 0, 0)
                    )
                );
            }
        }

        async Task Takt()
        {
            if (laeuft || b == null)
                return;
            laeuft = true;
            var x = b;
            List<LiveZeile> neu = null;
            try
            {
                neu = await Task.Run(() => x.Takt());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(e.Message, true);
            }
            finally
            {
                laeuft = false;
            }
            if (neu == null || x != b)
                return;

            if (neu.Any(z => z.Frueher))
            {
                int i = neu.FindLastIndex(z => z.Art == LogArt.Entladen || z.Art == LogArt.Geladen);
                int f = i < 0 ? 0 : neu.FindLastIndex(i, z => z.Art == LogArt.Entladen || z.Art == LogArt.NeuerStart) + 1;
                neu = neu.Skip(Math.Max(f, neu.Count - 60)).ToList();
            }
            foreach (var z in neu)
                Dazu(z);
            Zeigen();
        }

        readonly Dictionary<LiveZeile, int> male = new Dictionary<LiveZeile, int>();

        void Dazu(LiveZeile z)
        {
            if (da.Count == 0)
                zeilen.Children.Clear();
            var gleich = z.Kopie
                ? -1
                : da.Take(4)
                    .ToList()
                    .FindIndex(y => y.Art == z.Art && y.Text == z.Text && y.Datei == z.Datei && y.Nummer == z.Nummer && !y.Kopie);
            if (gleich >= 0 && (z.Art == LogArt.Fehler || gleich == 0))
            {
                int n = male.TryGetValue(da[gleich], out var w) ? w : 1;
                male.Remove(da[gleich]);
                da.RemoveAt(gleich);
                zeilen.Children.RemoveAt(gleich);
                male[z] = n + 1;
            }
            da.Insert(0, z);
            zeilen.Children.Insert(0, Zeile(z));
            while (da.Count > 200)
            {
                male.Remove(da[da.Count - 1]);
                da.RemoveAt(da.Count - 1);
                zeilen.Children.RemoveAt(zeilen.Children.Count - 1);
            }
        }

        FrameworkElement Zeile(LiveZeile z)
        {
            var zeit = new TextBlock
            {
                Text = z.Zeit,
                Width = 66,
                FontSize = 13,
                Foreground = Bau.Farbe("Leise"),
                Margin = new Thickness(0, 2, 0, 0),
            };
            var d = new DockPanel();
            d.Children.Add(zeit);
            string mal = male.TryGetValue(z, out var n) ? "  ×" + n : "";
            if (z.Art != LogArt.Fehler)
            {
                var t = Bau.Text(z.Text + mal, "Text");
                t.FontSize = 14;
                t.Foreground = Bau.Farbe(
                    z.Kopie ? "Tuerkis"
                    : z.Art == LogArt.Geladen ? "Gut"
                    : z.Art == LogArt.Ausgabe ? "Schrift"
                    : "Leise"
                );
                d.Children.Add(t);
                return new Border { Padding = new Thickness(12, 5, 8, 5), Child = d };
            }
            var s = new StackPanel();
            var wo = z.Datei == null ? null : z.Datei + T.X(", Zeile ", ", line ") + z.Nummer;
            if (wo != null)
            {
                var w = Bau.Text(wo + mal, "Text");
                w.FontSize = 14;
                w.Foreground = Bau.Farbe("Warnung");
                s.Children.Add(w);
            }
            s.Children.Add(Bau.Text(z.Klartext ?? z.Text + (wo == null ? mal : "")));
            if (z.Quelltext != null)
                s.Children.Add(
                    new Border
                    {
                        Background = Bau.Farbe("Tief"),
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(9, 4, 9, 5),
                        Margin = new Thickness(0, 6, 0, 0),
                        Child = new TextBlock
                        {
                            Text = z.Quelltext,
                            FontFamily = new FontFamily("Consolas"),
                            FontSize = 13,
                            Foreground = Bau.Farbe("Schrift"),
                            TextWrapping = TextWrapping.Wrap,
                        },
                    }
                );
            if (z.Klartext != null)
                s.Children.Add(Bau.Text(T.X("Original: ", "Original: ") + z.Text, "KleinerText", new Thickness(0, 5, 0, 0)));
            var auf = Bau.Text(T.X("Ordner öffnen", "Open folder"), "KleinerText");
            auf.Foreground = Bau.Farbe("Tuerkis");
            auf.Margin = new Thickness(14, 1, 0, 0);
            SetDock(auf, Dock.Right);
            d.Children.Insert(1, auf);
            d.Children.Add(s);
            var pfad =
                z.Datei == null ? ordner : System.IO.Path.GetDirectoryName(System.IO.Path.Combine(ordner, z.Datei.Replace('/', '\\')));
            if (!Directory.Exists(pfad))
                pfad = ordner;
            var k = new Button
            {
                Content = d,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(11, 9, 12, 10),
                Margin = new Thickness(0, 3, 0, 5),
                Background = Bau.Farbe("Glas"),
                BorderBrush = Bau.Farbe("Warnung"),
            };
            AutomationProperties.SetName(k, T.X("Fehler: ", "Error: ") + (wo ?? z.Text));
            k.Mit(T.X("Öffnet den Ordner ", "Opens the folder ") + pfad);
            k.Click += (o, e) => app.Oeffnen(pfad);
            return k;
        }

        void Zeigen()
        {
            if (b == null || satz == null)
                return;
            satz.Text = b.WasJetzt();
            bool gut = b.Laeuft && b.Geladen != null && !b.Veraltet && !b.Neustart && b.Offen == 0 && b.Problem == null;
            punkt.Fill = Bau.Farbe(
                b.Problem != null || b.Laeuft && b.FehlerSeitLaden > 0 && !b.Veraltet ? "Warnung"
                : gut ? "Gut"
                : b.Laeuft ? "Gold"
                : "Leise"
            );
            start.Visibility =
                !b.Laeuft && b.ImSpiel && b.Offen == 0 && app.Info?.ModsMoeglich == true ? Visibility.Visible : Visibility.Collapsed;
            if (kopieren != null)
                kopieren.IsChecked = b.Einspielen;
            laden.IsChecked = b.NeuLaden;
        }

        async void Helfer()
        {
            if (b.HelferDa)
            {
                b.NeuLaden = true;
                if (b.Laeuft && !b.HelferLaeuft)
                    app.Meldung(
                        T.X(
                            "Der Live-Helfer ist im Spiel noch aus. Schalte ihn dort mit F11 ein.",
                            "The live helper is still off in the game. Switch it on there with F11."
                        ),
                        true
                    );
                return;
            }
            var m = Holen.Beilagen().FirstOrDefault(x => x.Id == Beobachter.HelferId);
            if (m == null)
            {
                app.Hinweis(
                    T.X("Der Live-Helfer fehlt", "The live helper is missing"),
                    T.X(
                        "Er liegt nicht im Ordner Ancaria-Mods neben der Zentrale. Entpack die ZIP-Datei der Zentrale noch einmal. Bis dahin: im Spiel F11, Mod aus und wieder an.",
                        "It is not in the folder Ancaria-Mods next to this program. Unzip the program's ZIP file again. Until then: press F11 in the game and switch the mod off and on."
                    )
                );
                return;
            }
            if (b.Laeuft)
            {
                app.Hinweis(
                    T.X("Erst das Spiel beenden", "Quit the game first"),
                    T.X(
                        "Dafür kommt ein kleiner Mod ins Spiel. Das geht nur, wenn Sacred nicht läuft.",
                        "This needs a small mod in the game. It can only be installed while Sacred is not running."
                    )
                );
                return;
            }
            if (
                !app.Frage(
                    T.X("Live-Helfer einbauen?", "Install the live helper?"),
                    T.X(
                        "Ein kleiner Mod, der deinen Mod im laufenden Spiel neu lädt. Nur im Einzelspieler. Du wirst ihn auf der Seite Mods jederzeit wieder los.",
                        "A small mod that reloads your mod in the running game. Single player only. You can remove it on the Mods page at any time."
                    ),
                    T.X("Einbauen", "Install"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            var x0 = b;
            if (await WerkbankAnsicht.Einbauen(app, m) && x0 == b)
            {
                b.NeuLaden = true;
                app.Meldung(T.X("Der Live-Helfer ist eingebaut und an.", "The live helper is installed and on."));
            }
            Zeigen();
        }

        async void Starten()
        {
            var o = app.Spielordner;
            var id = b.Id;
            start.IsEnabled = false;
            try
            {
                if (!await app.Arbeite(T.X("Spielstände werden gesichert …", "Backing up saves …"), () =>
                    {
                        Sicherungen.Anlegen(o, "start", "", T.X("Live-Werkstatt", "Live workshop"));
                        Sicherungen.Aufraeumen(o);
                        var l = ModListe.VomSpiel(o);
                        var z = GearZustand.Lesen(o);
                        var an = z.Angeschaltet(l);
                        if (an.Add(id))
                        {
                            z.Setzen(l, ModListe.MitBedarf(an, l.Where(x => !x.Kaputt)));
                            z.Schreiben(o);
                        }
                    }) || app.WirdGeschlossen)
                    return;
                try
                {
                    Spiel.Starten(o)?.Dispose();
                    app.Meldung(
                        T.X(
                            "Sacred startet. Lade einen Spielstand, dann lädt auch dein Mod.",
                            "Sacred is starting. Load a save, then your mod loads too."
                        )
                    );
                }
                catch (HinweisFehler e)
                {
                    app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), e.Message);
                }
            }
            finally
            {
                start.IsEnabled = true;
            }
        }
    }
}
