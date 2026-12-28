using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ancaria.Kern;
using Ancaria.Kern.Rettung;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class RettungSeite : ISeite
    {
        static RettungSeite()
        {
            if (Application.Current != null && !Application.Current.Resources.Contains("S.rettung"))
                Application.Current.Resources["S.rettung"] = Geometry.Parse(
                    "M12,3 A9,9 0 1 1 11.99,3 Z M12,8.2 A3.8,3.8 0 1 1 11.99,8.2 Z M5.7,5.7 L9.3,9.3 M18.3,5.7 L14.7,9.3 M5.7,18.3 L9.3,14.7 M18.3,18.3 L14.7,14.7"
                );
        }

        public string Id => "rettung";
        public int Reihenfolge => 88;
        public string Titel => T.X("Mein Spiel spinnt", "Fix my game");
        public string Untertitel => T.X("Findet heraus, welcher Mod dein Spiel stört.", "Finds out which mod breaks your game.");

        public FrameworkElement Erzeugen(IApp app) => new RettungAnsicht((IAppMehr)app);
    }

    public sealed class Suchlauf
    {
        public static Suchlauf Jetzt;
        public static event Action Geaendert;
        public string Ordner;
        public Suchstand Stand;
        public Fund Ergebnis;
        public string Fehler;
        public bool Laeuft;
        public Suchwunsch Wunsch;
        public readonly Dictionary<Fund, List<string>> Aus = new Dictionary<Fund, List<string>>();
        public Dictionary<string, string> Namen = new Dictionary<string, string>();
        readonly CancellationTokenSource halt = new CancellationTokenSource();
        Task aufgabe;
        string warum;

        public static void Starten(IAppMehr app, Suchwunsch w)
        {
            if (Jetzt?.Laeuft == true)
                return;
            var s = new Suchlauf
            {
                Ordner = app.Spielordner,
                Wunsch = w,
                Laeuft = true,
                Stand = new Suchstand { Text = T.X("Einen Moment …", "One moment …") },
            };
            Jetzt = s;
            s.Namen = ModListe.VomSpiel(s.Ordner).ToDictionary(m => m.Id, m => m.Anzeigename);
            var p = new Progress<Suchstand>(x =>
            {
                if (s.Laeuft)
                {
                    s.Stand = x;
                    Geaendert?.Invoke();
                }
            });
            var faden = TaskScheduler.FromCurrentSynchronizationContext();
            System.ComponentModel.CancelEventHandler zu = (o, e) =>
            {
                if (!s.Laeuft)
                    return;
                s.halt.Cancel();
                try
                {
                    s.aufgabe.Wait(9000);
                }
                catch (AggregateException) { }
            };
            app.Fenster.Closing += zu;
            Action spielt = () =>
            {
                if (s.Laeuft && app.Info?.Laeuft == true)
                    s.Anhalten(
                        T.X("Du spielst gerade, deshalb habe ich die Suche angehalten.", "You are playing, so I stopped the search.")
                    );
            };
            app.InfoGeaendert += spielt;
            s.aufgabe = Task.Run(() =>
            {
                try
                {
                    s.Ergebnis = Schuldsuche.Suchen(s.Ordner, w, p, s.halt.Token);
                }
                catch (Exception e)
                {
                    s.Fehler = e.Message;
                }
            });
            s.aufgabe.ContinueWith(
                t =>
                {
                    s.Laeuft = false;
                    app.Fenster.Closing -= zu;
                    app.InfoGeaendert -= spielt;
                    if (s.Ergebnis?.Art == FundArt.Abgebrochen)
                    {
                        if (s.warum == null)
                            Jetzt = null;
                        else
                            s.Ergebnis.Grund = s.warum;
                    }
                    else if (s.Ergebnis != null)
                        app.Meldung(T.X("Suche fertig: ", "Search done: ") + s.Ergebnis.Titel);
                    Geaendert?.Invoke();
                },
                faden
            );
            Geaendert?.Invoke();
        }

        public void Anhalten(string grund = null)
        {
            warum = grund;
            Stand.Text = T.X("Ich räume auf …", "Cleaning up …");
            halt.Cancel();
            Geaendert?.Invoke();
        }

        public static void Verwerfen()
        {
            if (Jetzt?.Laeuft != true)
            {
                Jetzt = null;
                Geaendert?.Invoke();
            }
        }

        public static void Vorfuehren(Suchlauf s)
        {
            Jetzt = s;
            Geaendert?.Invoke();
        }
    }

    public static class Rettungstat
    {
        public static async Task Spielen(IAppMehr app, string name, Action<string> einstellen)
        {
            var o = app.Spielordner;
            if (o == null)
                return;
            if (Spiel.Laeuft(o))
            {
                app.Meldung(T.X("Das Spiel läuft schon.", "The game is already running."), true);
                app.SpielNeuLesen();
                return;
            }
            if (Suchlauf.Jetzt?.Laeuft == true)
                Suchlauf.Jetzt.Anhalten(
                    T.X("Du spielst gerade, deshalb habe ich die Suche angehalten.", "You are playing, so I stopped the search.")
                );
            Exception f = null;
            await app.Arbeite(T.X("Spielstände werden gesichert …", "Backing up saves …"), () =>
            {
                try
                {
                    Sicherungen.Anlegen(o, "start", "", name);
                    Sicherungen.Aufraeumen(o);
                }
                catch (Exception e)
                {
                    f = e;
                }
            });
            if (app.WirdGeschlossen)
                return;
            if (
                f != null
                && !app.Frage(
                    T.X("Die Sicherung hat nicht geklappt", "The backup did not work"),
                    f.Message + "\n\n" + T.X("Trotzdem spielen?", "Play anyway?"),
                    T.X("Ja, weiter", "Yes, continue"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            if (
                einstellen != null && !await app.Arbeite(T.X("Mods werden eingestellt …", "Setting up mods …"), () => einstellen(o))
                || app.WirdGeschlossen
            )
                return;
            try
            {
                Rueckblick.Gestartet(o, name, Spiel.Starten(o));
                app.Meldung(T.X("Spielstände gesichert. Sacred startet: ", "Saves backed up. Sacred is starting: ") + name);
            }
            catch (HinweisFehler e)
            {
                app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), e.Message);
            }
            await Task.Delay(300);
            app.SpielNeuLesen();
        }

        public static string OhneText(IEnumerable<string> namen)
        {
            var l = namen.ToList();
            return l.Count == 1
                ? T.X("Ohne „" + Kurz(l[0]) + "“ spielen", "Play without “" + Kurz(l[0]) + "”")
                : T.X("Ohne die " + l.Count + " neuen Mods spielen", "Play without the " + l.Count + " new mods");
        }

        public static string Kurz(string n) => n.Length <= 26 ? n : n.Substring(0, 25).TrimEnd() + "…";

        public static Task Ohne(IAppMehr app, List<string> ids, List<string> namen) =>
            Spielen(app, namen.Count == 1 ? T.X("ohne ", "without ") + namen[0] : T.X("ohne neue Mods", "without new mods"), o =>
                Eingriff.Ausschalten(o, ids)
            );

        public static Task OhneMods(IAppMehr app) =>
            Spielen(app, T.X("Ohne Mods", "Without mods"), o =>
                Spielweisen.Umstellen(
                    app.Gemerkt,
                    new Spielweise { Id = "fest-ohne-mods", Name = T.X("Ohne Mods", "Without mods") },
                    o,
                    ModListe.VomSpiel(o)
                )
            );

        public static void Sprechstunde(IAppMehr app)
        {
            var s = HilfeSeite.Sprechstunde();
            if (s != null)
                app.Oeffnen(s);
            else
                app.Zeige("hilfe");
        }

        public static Button Klein(Button b)
        {
            b.Margin = new Thickness(0, 0, 8, 6);
            b.Padding = new Thickness(12, 5, 12, 6);
            b.FontSize = 14;
            return b;
        }
    }

    public static class RettungMeldung
    {
        static string lagerOrdner;
        static Vorfall lager;
        public static Vorfall Vorfuehren;

        public static FrameworkElement Fuer(IAppMehr app)
        {
            var r = new ContentControl { Focusable = false, Visibility = Visibility.Collapsed };
            var o = app.Spielordner;
            if (o == null)
                return r;
            if (Vorfuehren != null)
            {
                Zeigen(app, r, Vorfuehren);
                return r;
            }
            if (lagerOrdner == o && lager != null && app.Info?.Laeuft != true)
                Zeigen(app, r, lager);
            Laden(app, r, o);
            return r;
        }

        static async void Laden(IAppMehr app, ContentControl r, string o)
        {
            Vorfall v = null;
            try
            {
                v = await Task.Run(() =>
                {
                    Probeschloss.Aufraeumen(o);
                    return Rueckblick.Letzter(o);
                });
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler) { }
            lagerOrdner = o;
            lager = v;
            if (app.Spielordner == o)
                Zeigen(app, r, v);
        }

        static void Zeigen(IAppMehr app, ContentControl r, Vorfall v)
        {
            r.Visibility = v == null ? Visibility.Collapsed : Visibility.Visible;
            r.Content =
                v == null
                    ? null
                    : Karte(
                        app,
                        v,
                        () =>
                        {
                            lager = null;
                            r.Visibility = Visibility.Collapsed;
                        },
                        true
                    );
        }

        public static Border Karte(IAppMehr app, Vorfall v, Action weg, bool start)
        {
            void Fertig()
            {
                Rueckblick.Erledigen(v);
                weg();
            }
            var k = Bau.Umbruch();
            k.Margin = new Thickness(0, 9, 0, -6);
            void K(Button b) => k.Children.Add(Rettungstat.Klein(b));
            if (v.Art == VorfallArt.ModFehler)
            {
                var ids = v.Fehler.Where(f => f.Schwer).Select(f => f.Id).DefaultIfEmpty(v.Fehler[0].Id).ToList();
                K(
                    Bau.Knopf(
                        ids.Count == 1
                            ? T.X("Diesen Mod ausschalten", "Switch this mod off")
                            : T.X("Diese " + ids.Count + " Mods ausschalten", "Switch these " + ids.Count + " mods off"),
                        async () =>
                        {
                            var o = app.Spielordner;
                            List<string> aus = null;
                            if (await app.Arbeite(T.X("Wird ausgeschaltet …", "Switching off …"), () => aus = Eingriff.Ausschalten(o, ids)))
                            {
                                app.Meldung(T.X("Ausgeschaltet: ", "Switched off: ") + string.Join(", ", aus.Select(v.Name)));
                                Fertig();
                                app.SpielNeuLesen();
                            }
                        },
                        T.X(
                            "Schaltet ihn in der Mod-Liste aus. Auf der Seite Mods geht er wieder an.",
                            "Switches it off in the mod list. You can switch it on again on the Mods page."
                        )
                    )
                );
            }
            else if (!v.OhneMods)
            {
                var o = app.Spielordner;
                List<string> neu;
                try
                {
                    var da = ModListe.VomSpiel(o);
                    neu = Rueckblick.ZuletztGeaendert(o, da, GearZustand.Lesen(o).Angeschaltet(da));
                }
                catch (HinweisFehler)
                {
                    neu = new List<string>();
                }
                if (neu.Count > 0)
                    K(
                        Bau.Knopf(
                            Rettungstat.OhneText(neu.Select(v.Name)),
                            async () =>
                            {
                                Fertig();
                                await Rettungstat.Ohne(app, neu, neu.Select(v.Name).ToList());
                            },
                            T.X("Zuletzt neu oder geändert: ", "Most recently new or changed: ")
                                + string.Join(", ", neu.Select(v.Name))
                                + T.X(". Wird ausgeschaltet, dann startet Sacred.", ". Gets switched off, then Sacred starts.")
                        )
                    );
                K(
                    Bau.Knopf(
                        T.X("Ohne Mods spielen", "Play without mods"),
                        async () =>
                        {
                            Fertig();
                            await Rettungstat.OhneMods(app);
                        },
                        T.X(
                            "Schaltet alle Mods aus und startet Sacred. Deine Auswahl bleibt als Karte auf der Startseite.",
                            "Switches all mods off and starts Sacred. Your selection stays as a card on the start page."
                        )
                    )
                );
                if (start)
                    K(
                        Bau.Knopf(
                            T.X("Schuldigen suchen", "Find the culprit"),
                            () => app.Zeige("rettung", "suchen"),
                            T.X(
                                "Findet mit kurzen, unsichtbaren Probestarts heraus, welcher Mod stört.",
                                "Finds out with short, invisible test starts which mod is to blame."
                            ),
                            "suche"
                        )
                    );
            }
            K(
                Bau.Knopf(
                    T.X("Fehler-Sprechstunde", "Error check"),
                    () => Rettungstat.Sprechstunde(app),
                    T.X(
                        "Öffnet eine Seite, die dein Protokoll in normalen Worten erklärt.",
                        "Opens a page that explains your log in plain words."
                    )
                )
            );
            var x = Bau.Knopf(
                T.X("Erledigt", "Dismiss"),
                Fertig,
                T.X("Blendet diese Meldung aus.", "Hides this message."),
                null,
                "Flachknopf"
            );
            x.VerticalAlignment = VerticalAlignment.Top;
            x.Margin = new Thickness(12, -4, -4, 0);
            x.FontSize = 13;
            var kopf = new DockPanel();
            DockPanel.SetDock(x, Dock.Right);
            kopf.Children.Add(x);
            kopf.Children.Add(
                Bau.Stapel(Bau.Text(v.Satz), v.Hinweis == "" ? null : Bau.Text(v.Hinweis, "LeiserText", new Thickness(0, 2, 0, 0)))
            );
            var r = Bau.Karte(Bau.Stapel(kopf, k), new Thickness(0, 0, 8, 14));
            r.BorderBrush = Bau.Farbe("Warnung");
            r.Padding = new Thickness(16, 11, 14, 11);
            return r;
        }
    }

    public sealed class RettungAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly StackPanel s = new StackPanel();
        Vorfall vorfall;
        bool gruendlich;
        string stand;
        string gebaut = "";
        Dictionary<string, Border> marken = new Dictionary<string, Border>();
        TextBlock zahl,
            von,
            text,
            zeit;
        ProgressBar balken;

        public RettungAnsicht(IAppMehr app)
        {
            this.app = app;
            Children.Add(Bau.Rollen(s));
            gruendlich = false;
            Action neu = () =>
            {
                if (IsLoaded || gebaut == "")
                    Neu();
            };
            Suchlauf.Geaendert += neu;
            Loaded += (o, e) =>
            {
                Suchlauf.Geaendert -= neu;
                Suchlauf.Geaendert += neu;
                Neu();
                Blick();
            };
            Unloaded += (o, e) => Suchlauf.Geaendert -= neu;
            app.SpielordnerGeaendert += () =>
            {
                stand = null;
                vorfall = null;
                gebaut = "";
                Neu();
                Blick();
            };
            app.InfoGeaendert += () =>
            {
                if (IsLoaded && Suchlauf.Jetzt?.Laeuft != true)
                {
                    gebaut = "";
                    Neu();
                    Blick();
                }
            };
            if (app.Uebergabe as string == "suchen" && Suchlauf.Jetzt?.Laeuft != true && app.Info?.ModsMoeglich == true && !app.Info.Laeuft)
                Suchen();
            Neu();
        }

        async void Blick()
        {
            var o = app.Spielordner;
            if (o == null)
                return;
            var v = RettungMeldung.Vorfuehren
                ?? await Task.Run(() =>
                {
                    try
                    {
                        return Rueckblick.Letzter(o);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is HinweisFehler)
                    {
                        return null;
                    }
                });
            if (o != app.Spielordner || v?.Kennung == vorfall?.Kennung)
                return;
            vorfall = v;
            gebaut = "";
            Neu();
        }

        void Suchen()
        {
            var g = gruendlich;
            List<string> neu = new List<string>();
            try
            {
                var da = ModListe.VomSpiel(app.Spielordner);
                neu = Rueckblick.ZuletztGeaendert(app.Spielordner, da, GearZustand.Lesen(app.Spielordner).Angeschaltet(da));
            }
            catch (HinweisFehler) { }
            Suchlauf.Starten(
                app,
                new Suchwunsch
                {
                    Stand = stand,
                    Gruendlich = g,
                    Verdaechtig = neu,
                }
            );
        }

        void Neu()
        {
            var l = Suchlauf.Jetzt;
            if (l != null && l.Ordner != app.Spielordner && !l.Laeuft)
                l = null;
            var lage =
                l == null ? "bereit"
                : l.Laeuft ? "sucht"
                : "fertig" + l.GetHashCode() + "/" + l.Aus.Count + (l.Ergebnis == null ? "" : l.Ergebnis.Art.ToString());
            if (lage == "sucht" && gebaut == lage)
            {
                Auffrischen(l);
                return;
            }
            if (gebaut == lage && lage != "bereit")
                return;
            gebaut = lage;
            s.Children.Clear();
            s.Children.Add(
                Bau.Kopf(
                    T.X("Mein Spiel spinnt", "Fix my game"),
                    l?.Laeuft == true
                        ? T.X("Du kannst den PC ganz normal weiter benutzen.", "You can keep using your PC as usual.")
                        : T.X(
                            "Es stürzt ab, friert ein oder ein Mod macht Fehler? Hier findest du heraus, woran es liegt.",
                            "It crashes, freezes or a mod makes errors? Find out here what is to blame."
                        )
                )
            );
            if (l == null)
                Bereit();
            else if (l.Laeuft)
                Sucht(l);
            else
                Fertig(l);
        }

        void Bereit()
        {
            var i = app.Info;
            if (i == null)
            {
                s.Children.Add(
                    Bau.Karte(
                        Bau.Text(
                            T.X(
                                "Zeig der Zentrale erst links unten, wo Sacred Gold liegt.",
                                "First show this program where Sacred Gold is, at the bottom left."
                            )
                        )
                    )
                );
                return;
            }
            if (vorfall != null)
            {
                var k = RettungMeldung.Karte(
                    app,
                    vorfall,
                    () =>
                    {
                        vorfall = null;
                        gebaut = "";
                        Neu();
                    },
                    false
                );
                k.Margin = new Thickness(0, 0, 0, 14);
                s.Children.Add(k);
            }
            var los = Bau.Knopf(
                T.X("Schuldigen suchen", "Find the culprit"),
                Suchen,
                T.X("Startet die Suche. Du kannst sie jederzeit abbrechen.", "Starts the search. You can stop it at any time."),
                "suche",
                "Hauptknopf"
            );
            los.HorizontalAlignment = HorizontalAlignment.Left;
            los.FontSize = 17;
            los.Padding = new Thickness(24, 9, 28, 10);
            los.IsEnabled = i.ModsMoeglich && !i.Laeuft;
            var wahl = new ComboBox
            {
                Width = 420,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 5, 0, 0),
                IsEnabled = false,
            };
            System.Windows.Automation.AutomationProperties.SetName(wahl, T.X("Spielstand", "Save"));
            wahl.Mit(
                T.X(
                    "Nimm einen Stand, in dem der Fehler auftritt. Er wird nur kopiert.",
                    "Use a save in which the problem happens. It is only copied."
                )
            );
            wahl.Items.Add(new ComboBoxItem { Content = T.X("Spielstände werden gelesen …", "Reading saves …") });
            wahl.SelectedIndex = 0;
            Staende(wahl);
            var lang = new CheckBox
            {
                Content = T.X(
                    "Länger zusehen, der Fehler kommt erst nach einer Weile",
                    "Watch longer, the problem only shows after a while"
                ),
                IsChecked = gruendlich,
                Margin = new Thickness(0, 14, 0, 18),
            };
            lang.Mit(T.X("Jeder Probestart dauert dann deutlich länger.", "Each test start then takes much longer."));
            lang.Click += (o, e) => gruendlich = lang.IsChecked == true;
            var grund =
                !i.ModsMoeglich
                    ? T.X(
                        "Im Moment laufen gar keine Mods, also gibt es auch keinen Schuldigen.",
                        "No mods are running at the moment, so there is no culprit either."
                    )
                : i.Laeuft
                    ? T.X(
                        "Das Spiel läuft gerade. Beende es, dann kann die Suche starten.",
                        "The game is running. Quit it, then the search can start."
                    )
                : null;
            var warn = grund == null ? null : Bau.Text(grund, "Text", new Thickness(0, 12, 0, 0));
            if (warn != null)
                warn.Foreground = Bau.Farbe("Warnung");
            var t = Bau.Stapel(
                Bau.Text(T.X("Welcher Mod ist schuld?", "Which mod is to blame?"), "Zwischentitel", 6),
                Bau.Text(
                    T.X(
                        "Ich starte dein Spiel ein paar Mal kurz und unsichtbar, jedes Mal mit anderen Mods. So bleibt am Ende der übrig, der stört. Das dauert meist ein bis drei Minuten.",
                        "I start your game a few times, briefly and invisibly, each time with different mods. In the end the one that breaks it is left. This usually takes one to three minutes."
                    ),
                    "LeiserText",
                    8
                ),
                Punkt(
                    T.X(
                        "Deine Spielstände und Einstellungen bleiben, wie sie sind. Alles läuft in einer Kopie.",
                        "Your saves and settings stay as they are. Everything runs in a copy."
                    )
                ),
                Bau.Text(T.X("Mit diesem Spielstand", "With this save"), "KleinerText", new Thickness(0, 14, 0, 0)),
                wahl,
                lang,
                los,
                warn
            );
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var bild = Bau.Symbol("suche", 64, Bau.Farbe("Gold"), 1.1);
            bild.VerticalAlignment = VerticalAlignment.Top;
            bild.Margin = new Thickness(4, 4, 24, 0);
            g.Children.Add(bild);
            SetColumn(t, 1);
            g.Children.Add(t);
            var karte = Bau.Karte(g);
            karte.Padding = new Thickness(22, 20, 22, 22);
            s.Children.Add(karte);
            var r = new Kartenreihe
            {
                Hoehe = 66,
                Mindestbreite = 200,
                Luecke = 14,
                Margin = new Thickness(0, 14, 0, 0),
            };
            var ohne = Bau.Kachel(
                "start",
                T.X("Ohne Mods spielen", "Play without mods"),
                T.X("Läuft es dann?", "Does it run then?"),
                async () => await Rettungstat.OhneMods(app),
                T.X(
                    "Schaltet alle Mods aus und startet Sacred. Deine Auswahl bleibt als Karte auf der Startseite.",
                    "Switches all mods off and starts Sacred. Your selection stays as a card on the start page."
                )
            );
            ohne.IsEnabled = !i.Laeuft && i.ModsMoeglich;
            r.Children.Add(ohne);
            r.Children.Add(
                Bau.Kachel("hilfe", T.X("Fehler-Sprechstunde", "Error check"), T.X("Erklärt dein Protokoll", "Explains your log"), () =>
                    Rettungstat.Sprechstunde(app)
                )
            );
            r.Children.Add(
                Bau.Kachel("sicherung", T.X("Spielstände", "Saves"), T.X("Älteren Stand holen", "Get an older save"), () =>
                    app.Zeige("sicherung")
                )
            );
            s.Children.Add(r);
            var auto = new CheckBox
            {
                Style = (Style)Bau.Q("Schalter"),
                Content = T.X(
                    "Nach jedem Mod-Update kurz prüfen, ob das Spiel noch läuft",
                    "After every mod update, check briefly whether the game still runs"
                ),
                IsChecked = Probelauf.Eingeschaltet,
                Margin = new Thickness(4, 20, 0, 4),
            };
            auto.Mit(
                T.X(
                    "Ein unsichtbarer Probestart von etwa zehn Sekunden. Läuft es nicht mehr, kannst du gleich zur vorigen Fassung zurück.",
                    "One invisible test start of about ten seconds. If it no longer runs, you can go straight back to the previous version."
                )
            );
            auto.Click += (o, e) => Probelauf.Eingeschaltet = auto.IsChecked == true;
            s.Children.Add(auto);
        }

        static StackPanel Punkt(string t)
        {
            var h = Bau.Symbol("haken", 16, Bau.Farbe("Gut"));
            h.Margin = new Thickness(0, 3, 8, 0);
            h.VerticalAlignment = VerticalAlignment.Top;
            var d = new DockPanel();
            d.Children.Add(h);
            d.Children.Add(Bau.Text(t));
            return Bau.Stapel(d);
        }

        async void Staende(ComboBox w)
        {
            var o = app.Spielordner;
            var l = await Task.Run(() => Spielstaende.Liste(o));
            if (o != app.Spielordner)
                return;
            w.Items.Clear();
            if (l.Count == 0)
            {
                w.Items.Add(new ComboBoxItem { Content = T.X("Kein Spielstand da, nur das Hauptmenü", "No save there, main menu only") });
                w.SelectedIndex = 0;
                return;
            }

            var fabrik = new FrameworkElementFactory(typeof(TextBlock));
            fabrik.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding());
            fabrik.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            fabrik.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            fabrik.SetValue(FrameworkElement.MaxWidthProperty, 372.0);
            var form = new DataTemplate { VisualTree = fabrik };
            foreach (var x in l)
                w.Items.Add(
                    new ComboBoxItem
                    {
                        Tag = x.Datei,
                        ContentTemplate = form,
                        Content = x.Titel + (x == l[0] ? T.X(" (der neueste)", " (the newest)") : "") + ": " + x.Kurz,
                    }
                );
            w.SelectedIndex = Math.Max(0, l.FindIndex(x => x.Datei == stand));
            w.IsEnabled = true;
            w.SelectionChanged += (a, b) => stand = (w.SelectedItem as ComboBoxItem)?.Tag as string;
        }

        void Sucht(Suchlauf l)
        {
            zahl = Bau.Text("", "Titel");
            zahl.FontSize = 58;
            zahl.LineHeight = 62;
            zahl.Foreground = Bau.Farbe("GoldHell");
            zahl.HorizontalAlignment = HorizontalAlignment.Center;
            von = Bau.Text("", "LeiserText");
            von.TextAlignment = TextAlignment.Center;
            von.HorizontalAlignment = HorizontalAlignment.Center;
            var links = Bau.Stapel(zahl, von);
            links.Width = 150;
            links.VerticalAlignment = VerticalAlignment.Center;
            links.Margin = new Thickness(0, 0, 24, 0);
            text = Bau.Text("", "Zwischentitel", 10);
            text.TextWrapping = TextWrapping.Wrap;
            text.MinHeight = 26;
            balken = new ProgressBar { Maximum = 1, Margin = new Thickness(0, 0, 0, 8) };
            zeit = Bau.Text("", "KleinerText");
            zeit.VerticalAlignment = VerticalAlignment.Center;
            var ab = Bau.Knopf(
                T.X("Abbrechen", "Cancel"),
                () => Suchlauf.Jetzt?.Anhalten(),
                T.X("Beendet die Suche sofort und räumt auf.", "Stops the search at once and cleans up.")
            );
            var fuss = new DockPanel();
            DockPanel.SetDock(ab, Dock.Right);
            fuss.Children.Add(ab);
            fuss.Children.Add(zeit);
            var rechts = Bau.Stapel(text, balken, fuss);
            rechts.VerticalAlignment = VerticalAlignment.Center;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(links);
            SetColumn(rechts, 1);
            g.Children.Add(rechts);
            var k = Bau.Karte(g);
            k.Padding = new Thickness(22, 18, 22, 18);
            k.BorderBrush = Bau.Farbe("Gold");
            s.Children.Add(k);
            marken = new Dictionary<string, Border>();
            var u = Bau.Umbruch();
            u.Margin = new Thickness(0, 16, 0, 0);
            u.Tag = "marken";
            s.Children.Add(u);
            Auffrischen(l);
        }

        static readonly Brush Verdaechtig = Einfach(0x5A, 0xC8, 0x8A, 0x3A);

        static Brush Einfach(byte a, byte r, byte g, byte b)
        {
            var x = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            x.Freeze();
            return x;
        }

        void Auffrischen(Suchlauf l)
        {
            var z = l.Stand;
            if (text == null || z == null)
                return;
            zahl.Text = z.Gesamt == 0 ? "…" : z.Verdaechtig.ToString();
            von.Text = z.Gesamt == 0 ? "" : T.X("von " + z.Gesamt + " Mods\nim Verdacht", "of " + z.Gesamt + " mods\nsuspected");
            text.Text = z.Text;
            balken.Value = Math.Max(0.02, z.Anteil);
            zeit.Text =
                z.Starts == 0
                    ? ""
                    : (z.Starts == 1 ? T.X("1 Probestart", "1 test start") : z.Starts + T.X(" Probestarts", " test starts"))
                        + ", "
                        + Dauer(z.Zeit);
            var u = s.Children.OfType<WrapPanel>().FirstOrDefault(x => (string)x.Tag == "marken");
            if (u == null)
                return;
            if (marken.Count == 0)
                foreach (
                    var id in z.Verdacht.Keys.OrderBy(
                        x => l.Namen.TryGetValue(x, out var n) ? n : x,
                        StringComparer.CurrentCultureIgnoreCase
                    )
                )
                {
                    var b = new Border
                    {
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(10, 4, 10, 5),
                        Margin = new Thickness(0, 0, 7, 7),
                        Child = new TextBlock { Text = Rettungstat.Kurz(l.Namen.TryGetValue(id, out var n2) ? n2 : id), FontSize = 13.5 },
                    };
                    marken[id] = b;
                    u.Children.Add(b);
                }
            foreach (var m in marken)
            {
                z.Verdacht.TryGetValue(m.Key, out var v);
                bool frei = v <= 0.004,
                    heiss = v > 0.3 && z.Verdaechtig < z.Gesamt;
                var t = (TextBlock)m.Value.Child;
                m.Value.BorderBrush = Bau.Farbe(heiss ? "GoldHell" : "Linie");
                m.Value.Background = heiss ? Verdaechtig : Bau.Farbe("Glas");
                t.Foreground = Bau.Farbe(
                    heiss ? "GoldHell"
                    : frei ? "Leise"
                    : "Schrift"
                );
                m.Value.Mit(
                    frei
                        ? T.X(
                            "Entlastet: Ohne ihn passiert es auch, oder mit ihm lief es gut.",
                            "Cleared: it happens without it too, or it ran fine with it."
                        )
                        : T.X("Noch im Verdacht.", "Still suspected.")
                );
                Blenden(m.Value, frei ? 0.38 : 1);
            }
        }

        static void Blenden(UIElement e, double ziel)
        {
            if (Math.Abs(((e.Tag2() as double?) ?? 1) - ziel) < 0.01)
                return;
            e.Tag2(ziel);
            if (Hauptfenster.OhneBewegung || !SystemParameters.ClientAreaAnimation)
                e.Opacity = ziel;
            else
                e.BeginAnimation(
                    OpacityProperty,
                    new DoubleAnimation(ziel, TimeSpan.FromMilliseconds(450)) { EasingFunction = new QuadraticEase() }
                );
        }

        static string Dauer(TimeSpan t) =>
            t.TotalSeconds < 100
                ? (int)t.TotalSeconds + T.X(" Sekunden", " seconds")
                : (int)t.TotalMinutes + ":" + t.Seconds.ToString("00") + T.X(" Minuten", " minutes");

        void Fertig(Suchlauf l)
        {
            if (l.Ergebnis == null)
            {
                Ergebniskarte("konflikte", "Warnung", T.X("Die Suche ging nicht.", "The search did not work."), l.Fehler, "", Nochmal(l));
                return;
            }
            for (var f = l.Ergebnis; f != null; f = f.Weiterer)
            {
                var x = f;
                bool ok = f.Art == FundArt.KeinFund || f.Art == FundArt.Abgebrochen;
                if (f != l.Ergebnis)
                    s.Children.Add(Bau.Text(T.X("Und noch einer", "And one more"), "Zwischentitel", new Thickness(2, 18, 0, 8)));
                Ergebniskarte(
                    l.Aus.ContainsKey(f) ? "haken"
                        : ok ? "suche"
                        : f.Art == FundArt.AuchOhneMods || f.Art == FundArt.Spielstand || f.Art == FundArt.GehtNicht ? "rettung"
                        : "konflikte",
                    l.Aus.ContainsKey(f) ? "Gut"
                        : ok ? "Gold"
                        : "Warnung",
                    f.Titel,
                    f.Satz,
                    f.Rat,
                    Knoepfe(l, x)
                );
            }
            var e = l.Ergebnis;
            if (e.Starts > 0)
            {
                var u = Bau.Umbruch();
                u.Margin = new Thickness(2, 16, 0, 0);
                void C(string t, string p = null)
                {
                    var c = Bau.Chip(t, "Leise", p);
                    c.Margin = new Thickness(0, 0, 8, 6);
                    u.Children.Add(c);
                }
                C(
                    (e.Starts == 1 ? T.X("1 Probestart", "1 test start") : e.Starts + T.X(" Probestarts", " test starts"))
                        + ", "
                        + Dauer(e.Dauer)
                );
                if (e.Stand != null)
                    C(e.StandName);
                C(T.X("Spielstände unberührt", "Saves untouched"), "Gut");
                if (e.Stelle != null)
                    C(T.X("Absturzstelle ", "Crash address ") + e.Stelle);
                if (e.Protokolle != null)
                {
                    var b = Bau.Knopf(
                        T.X("Protokolle öffnen", "Open logs"),
                        () => app.Oeffnen(e.Protokolle),
                        T.X(
                            "Der Ordner mit den Protokollen des Absturzes. Die kannst du dem Autor des Mods schicken.",
                            "The folder with the logs of the crash. You can send them to the mod's author."
                        ),
                        "ordner",
                        "Flachknopf"
                    );
                    b.Padding = new Thickness(6, 2, 6, 2);
                    b.FontSize = 13;
                    b.Margin = new Thickness(0, 0, 0, 6);
                    b.VerticalAlignment = VerticalAlignment.Center;
                    u.Children.Add(b);
                }
                s.Children.Add(u);
            }
            var leise = e.Fehler.Where(f => !(e.Art == FundArt.ModFehler && e.Mods.Contains(f.Id))).Take(4).ToList();
            if (leise.Count > 0)
            {
                s.Children.Add(Bau.Text(T.X("Nebenbei aufgefallen", "Also noticed"), "Zwischentitel", new Thickness(2, 14, 0, 8)));
                s.Children.Add(
                    Bau.Karte(
                        Bau.Stapel(
                            leise
                                .Select(f =>
                                    (UIElement)
                                        Bau.Stapel(
                                            Bau.Text(f.Satz(l.Namen.TryGetValue(f.Id, out var n) ? n : f.Id)),
                                            f.Roh == "" ? null : Bau.Text(Protokoll.Kurz(f.Roh), "KleinerText", 8)
                                        )
                                )
                                .ToArray()
                        )
                    )
                );
            }
        }

        void Ergebniskarte(string symbol, string farbe, string titel, string satz, string rat, UIElement knoepfe)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var i = Bau.Symbol(symbol, 58, Bau.Farbe(farbe), 1.2);
            i.VerticalAlignment = VerticalAlignment.Top;
            i.Margin = new Thickness(2, 6, 22, 0);
            g.Children.Add(i);
            var t = Bau.Text(titel, "Titel", 8);
            t.FontSize = 25;
            t.TextWrapping = TextWrapping.Wrap;
            var r = Bau.Stapel(t, Bau.Text(satz, "Text", 6), string.IsNullOrEmpty(rat) ? null : Bau.Text(rat, "LeiserText"), knoepfe);
            SetColumn(r, 1);
            g.Children.Add(r);
            var k = Bau.Karte(g);
            k.Padding = new Thickness(22, 18, 22, 16);
            k.BorderBrush = Bau.Farbe(farbe);
            s.Children.Add(k);
        }

        Panel Nochmal(Suchlauf l)
        {
            var u = Bau.Umbruch();
            u.Margin = new Thickness(0, 18, 0, 0);
            var b = Bau.Knopf(T.X("Zurück", "Back"), Suchlauf.Verwerfen);
            b.Margin = new Thickness(0, 0, 10, 6);
            u.Children.Add(b);
            return u;
        }

        Panel Knoepfe(Suchlauf l, Fund f)
        {
            var u = Bau.Umbruch();
            u.Margin = new Thickness(0, 18, 0, 0);
            void K(string t, Action tu, string hin = null, string sym = null, bool haupt = false)
            {
                var b = Bau.Knopf(t, tu, hin, sym, haupt ? "Hauptknopf" : null);
                b.Margin = new Thickness(0, 0, 10, 8);
                b.VerticalAlignment = VerticalAlignment.Stretch;
                b.MinHeight = 44;
                u.Children.Add(b);
            }
            string N(string id) => Rettungstat.Kurz(l.Namen.TryGetValue(id, out var n) ? n : id);
            bool erster = f == l.Ergebnis;
            if (l.Aus.TryGetValue(f, out var aus))
            {
                var t = Bau.Text(
                    T.X("Ausgeschaltet: ", "Switched off: ") + string.Join(", ", aus.Select(N)),
                    "Text",
                    new Thickness(0, 0, 16, 8)
                );
                t.Foreground = Bau.Farbe("Gut");
                t.VerticalAlignment = VerticalAlignment.Center;
                u.Children.Add(t);
                K(
                    T.X("Jetzt spielen", "Play now"),
                    async () => await Rettungstat.Spielen(app, T.X("ohne ", "without ") + string.Join(", ", aus.Select(N)), null),
                    T.X("Sichert deine Spielstände und startet Sacred.", "Backs up your saves and starts Sacred."),
                    "spielen",
                    true
                );
                K(
                    T.X("Wieder einschalten", "Switch on again"),
                    async () =>
                    {
                        if (await app.Arbeite(T.X("Wird eingeschaltet …", "Switching on …"), () => Eingriff.Einschalten(l.Ordner, aus)))
                        {
                            l.Aus.Remove(f);
                            app.SpielNeuLesen();
                            gebaut = "";
                            Neu();
                        }
                    },
                    null,
                    "zurueck"
                );
                if (erster)
                    K(T.X("Fertig", "Done"), Suchlauf.Verwerfen);
                return u;
            }
            void Aus(string t, List<string> ids, bool haupt) =>
                K(
                    t,
                    async () =>
                    {
                        List<string> weg = null;
                        if (
                            !await app.Arbeite(T.X("Wird ausgeschaltet …", "Switching off …"), () =>
                                weg = Eingriff.Ausschalten(l.Ordner, ids)
                            )
                        )
                            return;
                        if (weg.Count == 0)
                            weg = ids;
                        l.Aus[f] = weg;
                        if (vorfall != null)
                        {
                            Rueckblick.Erledigen(vorfall);
                            vorfall = null;
                        }
                        app.SpielNeuLesen();
                        gebaut = "";
                        Neu();
                    },
                    T.X(
                        "Schaltet ihn in der Mod-Liste aus. Das lässt sich jederzeit zurücknehmen.",
                        "Switches it off in the mod list. You can undo this at any time."
                    ),
                    haupt ? "haken" : null,
                    haupt
                );
            if (f.Art == FundArt.KeinFund && !l.Wunsch.Gruendlich)
                K(
                    T.X("Gründlicher suchen", "Search more thoroughly"),
                    () =>
                    {
                        gruendlich = true;
                        Suchlauf.Verwerfen();
                        Suchen();
                    },
                    T.X(
                        "Schaut bei jedem Probestart länger zu. Das kann eine Viertelstunde dauern.",
                        "Watches longer in each test start. This can take a quarter of an hour."
                    ),
                    "suche",
                    true
                );
            if (f.Art == FundArt.Schuldig)
                Aus(T.X("Diesen Mod ausschalten", "Switch this mod off"), f.Mods, true);
            if (f.Art == FundArt.Paar)
            {
                Aus(
                    T.X("„" + N(f.Vorschlag) + "“ ausschalten", "Switch off “" + N(f.Vorschlag) + "”"),
                    new List<string> { f.Vorschlag },
                    true
                );
                Aus(
                    T.X("Lieber „" + N(f.Mods[0]) + "“ ausschalten", "Rather switch off “" + N(f.Mods[0]) + "”"),
                    new List<string> { f.Mods[0] },
                    false
                );
            }
            if (f.Art == FundArt.ModFehler)
                Aus(
                    f.Mods.Count == 1
                        ? T.X("Diesen Mod ausschalten", "Switch this mod off")
                        : T.X("Diese " + f.Mods.Count + " Mods ausschalten", "Switch these " + f.Mods.Count + " mods off"),
                    f.Mods,
                    true
                );
            if (f.Art == FundArt.Spielstand)
                K(T.X("Zu den Sicherungen", "Go to the backups"), () => app.Zeige("sicherung"), null, "sicherung", true);
            if (f.Art == FundArt.AuchOhneMods || f.Art == FundArt.KeinFund)
                K(
                    T.X("Fehler-Sprechstunde", "Error check"),
                    () => Rettungstat.Sprechstunde(app),
                    null,
                    "hilfe",
                    f.Art == FundArt.AuchOhneMods
                );
            if (erster)
                K(T.X("Zurück", "Back"), Suchlauf.Verwerfen);
            return u;
        }
    }

    static class Anhang
    {
        static readonly DependencyProperty P = DependencyProperty.RegisterAttached("RettungZiel", typeof(object), typeof(Anhang));

        public static object Tag2(this UIElement e) => e.GetValue(P);

        public static void Tag2(this UIElement e, object w) => e.SetValue(P, w);
    }
}
