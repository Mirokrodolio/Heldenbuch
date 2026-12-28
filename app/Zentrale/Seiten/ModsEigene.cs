using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;
using Eintrag = Ancaria.Kern.Installer.Eintrag;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class EigenerReiter : IModsReiter
    {
        public string Id => "quellen";
        public int Reihenfolge => 10;
        public string Titel => T.X("Eigene Quellen", "Own sources");
        public string Hinweis =>
            T.X(
                "Mods über einen Link, aus einer Datei oder einem Ordner einbauen und verwalten.",
                "Install and manage mods from a link, a file or a folder."
            );
        EigeneAnsicht ansicht;

        public FrameworkElement Erzeugen(IAppMehr app, ModsAnsicht seite)
        {
            var a = Ansicht(app, seite);
            a.Auffrischen();
            return a;
        }

        public EigeneAnsicht Ansicht(IAppMehr app, ModsAnsicht seite) => ansicht ?? (ansicht = new EigeneAnsicht(app, seite));
    }

    public sealed partial class ModsAnsicht
    {
        List<GemerkteQuelle> eigene = new List<GemerkteQuelle>();
        EigeneAnsicht Eigene => mehr.OfType<EigenerReiter>().First().Ansicht(app, this);

        GemerkteQuelle EigenVon(string id) => da2.TryGetValue(id, out var s) ? EigeneMods.Zu(eigene, s) : null;

        public void EigeneOeffnen(string was = null, GemerkteQuelle g = null)
        {
            einzel = null;
            if (reiter["quellen"].IsChecked != true)
                reiter["quellen"].IsChecked = true;
            else
                Zeigen();
            if (was != null)
                Eigene.Ansehen(was, g);
            else
                Eigene.Anfang();
        }

        void Aktualisieren(Neuheit n)
        {
            if (n.Eigen != null)
                EigeneOeffnen(n.Eigen.Eingabe, n.Eigen);
            else
                _ = Einbauhilfe.Einbauen(app, new[] { n.Eintrag });
        }

        Border schleier;

        void ZiehenEinrichten()
        {
            AllowDrop = true;
            Background = Brushes.Transparent;
            var t = Bau.Stapel(
                Bau.Symbol("holen", 44, Bau.Farbe("GoldHell"), 1.4),
                Bau.Text(
                    T.X("Loslassen, dann sehe ich nach, was das ist", "Drop it and I will see what it is"),
                    "Zwischentitel",
                    new Thickness(0, 14, 0, 4)
                ),
                Bau.Text(T.X("Eingebaut wird noch nichts.", "Nothing is installed yet."), "LeiserText")
            );
            foreach (FrameworkElement e in t.Children)
                e.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            schleier = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xEE, 0x14, 0x0F, 0x0B)),
                BorderBrush = Bau.Farbe("Gold"),
                BorderThickness = new Thickness(2),
                Child = t,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
            };
            SetRowSpan(schleier, 9);
            Panel.SetZIndex(schleier, 9);
            Children.Add(schleier);
            DragEventHandler ueber = (o, e) =>
            {
                if (!EigeneAnsicht.Taugt(e.Data))
                    return;
                e.Effects = (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : DragDropEffects.Link;
                e.Handled = true;
                schleier.Visibility = Visibility.Visible;
            };
            PreviewDragEnter += ueber;
            PreviewDragOver += ueber;
            PreviewDragLeave += (o, e) =>
            {
                var p = e.GetPosition(this);
                if (p.X <= 1 || p.Y <= 1 || p.X >= ActualWidth - 1 || p.Y >= ActualHeight - 1)
                    schleier.Visibility = Visibility.Collapsed;
            };
            PreviewDrop += (o, e) =>
            {
                schleier.Visibility = Visibility.Collapsed;
                if (!EigeneAnsicht.Taugt(e.Data))
                    return;
                e.Handled = true;
                var d = e.Data;
                _ = Dispatcher.BeginInvoke(new Action(() => Fallen(d)));
            };
        }

        public void Fallen(IDataObject d)
        {
            schleier.Visibility = Visibility.Collapsed;
            var l = EigeneAnsicht.Aus(d);
            if (l.Count == 0)
                return;
            if (l.Count > 1)
            {
                app.Hinweis(
                    T.X("Bitte eins nach dem anderen", "One at a time, please"),
                    T.X(
                        "Du hast mehrere Dateien auf einmal gezogen. Nimm bitte eine, oder den Ordner, in dem sie liegen.",
                        "You dropped several files at once. Please take one, or the folder they are in."
                    )
                );
                return;
            }
            einzel = null;
            if (reiter["quellen"].IsChecked != true)
                reiter["quellen"].IsChecked = true;
            else
                Zeigen();
            Eigene.Gezogen(l[0]);
        }
    }

    public sealed class EigeneAnsicht : Grid
    {
        enum Blatt
        {
            Anfang,
            Warten,
            Waehlen,
            Browser,
            Liste,
            Vorschau,
            Problem,
        }

        public static Func<Window, string> DateiFragen = f =>
        {
            var d = new Microsoft.Win32.OpenFileDialog
            {
                Title = T.X("Mod-Paket auswählen", "Select a mod package"),
                Filter =
                    T.X("Mod-Pakete", "Mod packages") + "|*.zip;*.7z;*.rar;*.tar;*.gz;*.tgz|" + T.X("Alle Dateien", "All files") + "|*.*",
                CheckFileExists = true,
            };
            return d.ShowDialog(f) == true ? d.FileName : null;
        };
        public static Func<Window, string> OrdnerFragen = w => Ordnerfrage.Zeigen(w);

        readonly IAppMehr app;
        readonly ModsAnsicht seite;
        Blatt blatt;
        Fund f;
        string text = "",
            problem;
        List<PaketTeil> teile = new List<PaketTeil>();
        bool achten = true,
            alleDateien;
        int lauf;
        CancellationTokenSource halt;
        string warten = "";
        double anteil = -1;
        readonly StackPanel liste = new StackPanel();
        TextBox feld;

        public EigeneAnsicht(IAppMehr app, ModsAnsicht seite)
        {
            this.app = app;
            this.seite = seite;
            app.SpielordnerGeaendert += () =>
            {
                if (blatt != Blatt.Anfang)
                    Anfang();
            };
            Zeigen();
        }

        public void Auffrischen()
        {
            if (blatt == Blatt.Anfang)
                ListeFuellen();
            else if (blatt == Blatt.Vorschau && !Modlauf)
                Zeigen();
        }

        static bool Modlauf => Modwacht.Lauf != null;
        bool Laeuft => app.Info?.Laeuft == true;

        void Auf(Blatt b)
        {
            blatt = b;
            Zeigen();
        }

        public void Anfang()
        {
            lauf++;
            halt?.Cancel();
            f?.Dispose();
            f = null;
            achten = true;
            Auf(Blatt.Anfang);
        }

        public static List<string> Aus(IDataObject d)
        {
            try
            {
                if (d.GetDataPresent(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] p)
                    return p.ToList();
                if (d.GetDataPresent(DataFormats.UnicodeText) && d.GetData(DataFormats.UnicodeText) is string t)
                {
                    t = t.Trim().Split('\r', '\n')[0];
                    if (QuellenWahl.Fuer(t) != null)
                        return new List<string> { t };
                }
            }
            catch (Exception e)
                when (e is System.Runtime.InteropServices.COMException || e is OutOfMemoryException || e is InvalidOperationException) { }
            return new List<string>();
        }

        public static bool Taugt(IDataObject d) => Aus(d).Count > 0;

        public void Gezogen(string was)
        {
            if (blatt == Blatt.Browser && File.Exists(was))
                Annehmen(was);
            else
            {
                if (blatt == Blatt.Anfang)
                    text = "";
                Ansehen(was);
            }
        }

        async Task Tun(string was, Func<CancellationToken, Task> arbeit, Action weiter)
        {
            int n = ++lauf;
            halt?.Cancel();
            var h = halt = new CancellationTokenSource();
            warten = was;
            anteil = -1;
            Auf(Blatt.Warten);
            string fehler = null;
            bool weg = false;
            try
            {
                await Task.Run(async () =>
                {
                    try
                    {
                        await arbeit(h.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        weg = true;
                    }
                    catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                    {
                        fehler = h.IsCancellationRequested ? null : e.Message;
                        weg = h.IsCancellationRequested;
                    }
                });
            }
            catch (Exception e)
            {
                fehler = e.Message;
            }
            if (n != lauf)
                return;
            if (weg)
            {
                Anfang();
                return;
            }
            if (fehler != null)
            {
                problem = fehler;
                Auf(Blatt.Problem);
                return;
            }
            weiter();
        }

        public async void Ansehen(string was, GemerkteQuelle g = null)
        {
            if (app.Spielordner == null)
            {
                app.SpielordnerWaehlen();
                if (app.Spielordner == null)
                    return;
            }
            was = QuellenWahl.Bereinigen(was);
            if (was == "")
            {
                app.Meldung(T.X("Füg zuerst einen Link ein.", "Paste a link first."), true);
                feld?.Focus();
                return;
            }
            var o = app.Spielordner;
            Fund neu = null;
            f?.Dispose();
            f = null;
            achten = true;
            alleDateien = false;
            await Tun(
                T.X("Ich sehe nach, was das ist …", "Checking what this is …"),
                async ct =>
                    neu = g != null ? await EigeneMods.Neueste(g, o, new Holer(), ct) : await EigeneMods.Lesen(was, o, new Holer(), ct),
                () =>
                {
                    f = neu;
                    Weiter();
                }
            );
        }

        void Weiter()
        {
            if (f.Liste != null)
                Auf(Blatt.Liste);
            else if (f.Lokal)
                Vorschau();
            else if (f.Stand.Angebote.Count == 0)
            {
                problem = f.Stand.Hinweis ?? T.X("Dort gibt es nichts zum Einbauen.", "There is nothing to install there.");
                Auf(Blatt.Problem);
            }
            else if (f.Angebot == null)
                Auf(Blatt.Waehlen);
            else if (f.Angebot.PaketUrl == null)
                Auf(Blatt.Browser);
            else
                Laden();
        }

        async void Laden()
        {
            var x = f;
            await Tun(
                T.X("Ich lade ", "Downloading ") + x.Angebot.Name + T.X(" und sehe hinein …", " and looking inside …"),
                ct =>
                {
                    EigeneMods.Holen(x, new Holer(), (n, soll) => anteil = soll > 0 ? (double)n / soll : -1, ct);
                    return Task.CompletedTask;
                },
                Vorschau
            );
        }

        async void Annehmen(string datei)
        {
            var x = f;
            await Tun(
                T.X("Ich sehe in die Datei …", "Looking inside the file …"),
                ct =>
                {
                    EigeneMods.Annehmen(x, datei, ct);
                    return Task.CompletedTask;
                },
                () =>
                {
                    if (
                        x.Annahme.Urteil == Urteil.Andere
                        && !app.Frage(
                            T.X("Passt diese Datei?", "Is this the right file?"),
                            x.Annahme.Text + T.X("\n\nDu kannst sie trotzdem ansehen.", "\n\nYou can look at it anyway."),
                            T.X("Trotzdem ansehen", "Look anyway"),
                            T.X("Andere Datei nehmen", "Take another file")
                        )
                    )
                    {
                        Auf(Blatt.Browser);
                        return;
                    }
                    Vorschau();
                }
            );
        }

        void Vorschau()
        {
            if (f.Befund.Teile.Count == 0)
            {
                problem = f.Befund.Hindernis + (f.Befund.Warnungen.Count > 0 ? "\n\n" + string.Join("\n\n", f.Befund.Warnungen) : "");
                Auf(Blatt.Problem);
                return;
            }
            teile = EigeneMods.Vorauswahl(f);
            if (EigeneMods.Unbedenklich(f, teile))
            {
                Auf(Blatt.Vorschau);
                Einbauen();
            }
            else
                Auf(Blatt.Vorschau);
        }

        async void Einbauen()
        {
            var x = f;
            var t = teile.ToList();
            List<Eintrag> w = null;
            bool ja = achten;
            if (Modlauf || x == null)
                return;
            if (Laeuft)
            {
                app.Hinweis(
                    T.X("Das Spiel läuft gerade", "The game is running"),
                    T.X("Beende erst Sacred, dann baue ich es ein.", "Quit Sacred first, then I install it.")
                );
                return;
            }
            if (
                !await app.Arbeite(T.X("Paket wird vorbereitet …", "Preparing the package …"), () =>
                    w = EigeneMods.Vorbereiten(x, t, null, CancellationToken.None)
                )
                || f != x
            )
                return;
            int n = lauf;
            if (await Einbauhilfe.Einbauen(app, w, null, () => EigeneMods.Eingebaut(x, t, w, ja), true) && n == lauf)
            {
                bool hier = IsLoaded;
                text = "";
                Anfang();
                if (hier)
                    seite.Reiter("da");
            }
        }

        void Beobachten()
        {
            var g = EigeneMods.Beobachten(f);
            app.Meldung(
                T.X("Gemerkt. Ich sage Bescheid, wenn es bei ", "Noted. I will tell you when there is something new at ")
                    + g.Anzeige
                    + T.X(" etwas Neues gibt.", ".")
            );
            text = "";
            Anfang();
        }

        void Zeigen()
        {
            Children.Clear();
            if (liste.Parent is Panel p)
                p.Children.Remove(liste);
            Children.Add(
                blatt == Blatt.Warten ? Wartet()
                : blatt == Blatt.Waehlen ? Waehlen()
                : blatt == Blatt.Browser ? ImBrowser()
                : blatt == Blatt.Liste ? Modliste()
                : blatt == Blatt.Vorschau ? Zeige()
                : blatt == Blatt.Problem ? Problem()
                : (FrameworkElement)Start()
            );
        }

        static T1 Mitte<T1>(T1 e)
            where T1 : FrameworkElement
        {
            e.VerticalAlignment = VerticalAlignment.Center;
            return e;
        }

        static Button Rand(Button b, double r = 10, double o = 0)
        {
            b.Margin = new Thickness(0, o, r, 0);
            return b;
        }

        FrameworkElement Start()
        {
            feld = new TextBox
            {
                Text = text,
                Padding = new Thickness(10, 9, 10, 9),
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            AutomationProperties.SetName(feld, T.X("Link zum Mod", "Link to the mod"));
            var leer = Bau.Text(
                T.X("Link von GitHub, Nexus Mods oder ModDB", "Link from GitHub, Nexus Mods or ModDB"),
                "LeiserText",
                new Thickness(14, 0, 0, 0)
            );
            leer.Opacity = 0.7;
            leer.IsHitTestVisible = false;
            leer.TextTrimming = TextTrimming.CharacterEllipsis;
            leer.TextWrapping = TextWrapping.NoWrap;
            Mitte(leer);
            var fg = new Grid();
            fg.Children.Add(feld);
            fg.Children.Add(leer);
            var was = Bau.Text("", "KleinerText", new Thickness(2, 6, 0, 0));
            var los = Bau.Knopf(
                T.X("Ansehen", "Look"),
                () => Ansehen(feld.Text),
                T.X("Sieht nach, was dahintersteckt. Eingebaut wird noch nichts.", "Checks what is behind it. Nothing is installed yet."),
                "suche",
                "Hauptknopf"
            );
            los.Margin = new Thickness(10, 0, 0, 0);
            var ein = Bau.Knopf(
                T.X("Einfügen", "Paste"),
                () =>
                {
                    var t = Bau.AblageLesen().Trim();
                    if (t == "")
                    {
                        app.Meldung(
                            T.X(
                                "Die Zwischenablage ist leer. Kopier zuerst den Link im Browser.",
                                "The clipboard is empty. Copy the link in your browser first."
                            ),
                            true
                        );
                        return;
                    }
                    feld.Text = t.Split('\r', '\n')[0];
                    feld.Focus();
                    feld.CaretIndex = feld.Text.Length;
                },
                T.X("Fügt den Link aus der Zwischenablage ein.", "Pastes the link from the clipboard."),
                "einfuegen"
            );
            ein.Margin = new Thickness(10, 0, 0, 0);
            void Sagen()
            {
                text = feld.Text;
                leer.Visibility = feld.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                los.IsEnabled = feld.Text.Trim().Length > 0;
                var q = feld.Text.Trim().Length == 0 ? null : QuellenWahl.Fuer(feld.Text);
                was.Text =
                    feld.Text.Trim().Length == 0 ? ""
                    : q == null
                        ? T.X(
                            "Das kenne ich nicht. Es gehen Links zu GitHub, Nexus Mods und ModDB.",
                            "I do not know this. Links to GitHub, Nexus Mods and ModDB work."
                        )
                    : EigeneMods.Herkunft(QuellenWahl.Bereinigen(feld.Text));
                was.Foreground = Bau.Farbe(q == null ? "Warnung" : "Gut");
                was.Visibility = was.Text == "" ? Visibility.Collapsed : Visibility.Visible;
            }
            feld.TextChanged += (o, e) => Sagen();
            feld.KeyDown += (o, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    Ansehen(feld.Text);
                }
            };
            Sagen();
            var z = new DockPanel();
            DockPanel.SetDock(los, Dock.Right);
            DockPanel.SetDock(ein, Dock.Right);
            z.Children.Add(los);
            z.Children.Add(ein);
            z.Children.Add(fg);
            var oder = Bau.Umbruch(
                Rand(
                    Bau.Knopf(
                        T.X("Datei wählen", "Choose file"),
                        () =>
                        {
                            var d = DateiFragen(app.Fenster);
                            if (d != null)
                                Ansehen(d);
                        },
                        T.X("Ein Paket von deinem PC: ZIP, 7z oder RAR.", "A package from your PC: ZIP, 7z or RAR."),
                        "packer"
                    ),
                    10,
                    12
                ),
                Rand(
                    Bau.Knopf(
                        T.X("Ordner wählen", "Choose folder"),
                        () =>
                        {
                            var d = OrdnerFragen(app.Fenster);
                            if (d != null)
                                Ansehen(d);
                        },
                        T.X(
                            "Ein Ordner mit einem Mod. Änderungen darin kann ich später übernehmen.",
                            "A folder with a mod. I can pick up later changes in it."
                        ),
                        "ordner"
                    ),
                    14,
                    12
                ),
                Mitte(Bau.Text(T.X("oder einfach hierher ziehen", "or just drag it here"), "LeiserText", new Thickness(0, 12, 0, 0)))
            );
            var k = Bau.Karte(
                Bau.Stapel(
                    Bau.Text(T.X("Eigenen Mod hinzufügen", "Add your own mod"), "Zwischentitel", 3),
                    Bau.Text(
                        T.X(
                            "Du siehst zuerst, was drin ist und was sich im Spiel ändert. Eingebaut wird erst, wenn du es sagst.",
                            "You first see what is inside and what changes in the game. Nothing is installed until you say so."
                        ),
                        "LeiserText",
                        14
                    ),
                    z,
                    was,
                    oder
                ),
                new Thickness(0, 0, 0, 18)
            );
            k.BorderBrush = Bau.Farbe("Gold");
            ListeFuellen();
            return Bau.Rollen(Bau.Stapel(k, liste));
        }

        FrameworkElement Wartet()
        {
            var t = Bau.Text(warten, "Zwischentitel");
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.TextAlignment = TextAlignment.Center;
            var b = new ProgressBar
            {
                Minimum = 0,
                Maximum = 1,
                Width = 320,
                Margin = new Thickness(0, 16, 0, 18),
                IsIndeterminate = !Hauptfenster.OhneBewegung,
            };
            AutomationProperties.SetName(b, T.X("Fortschritt", "Progress"));
            var a = Bau.Knopf(
                T.X("Abbrechen", "Cancel"),
                Anfang,
                T.X("Hört auf. Am Spiel ändert sich nichts.", "Stops. Nothing changes in the game.")
            );
            a.HorizontalAlignment = HorizontalAlignment.Center;
            var uhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            uhr.Tick += (o, e) =>
            {
                if (anteil >= 0)
                {
                    b.IsIndeterminate = false;
                    b.Value = anteil;
                }
            };
            var s = Mitte(Bau.Stapel(t, b, a));
            s.Loaded += (o, e) => uhr.Start();
            s.Unloaded += (o, e) => uhr.Stop();
            return s;
        }

        StackPanel Kopf(string titel, string satz)
        {
            var z = Bau.Knopf(
                T.X("Zurück", "Back"),
                Anfang,
                T.X("Zurück zu deinen Quellen. Eingebaut wird nichts.", "Back to your sources. Nothing is installed."),
                "zurueck",
                "Flachknopf"
            );
            z.HorizontalAlignment = HorizontalAlignment.Left;
            z.Margin = new Thickness(-8, 0, 0, 6);
            return Bau.Stapel(z, Bau.Text(titel, "Titel", 2), string.IsNullOrEmpty(satz) ? null : Bau.Text(satz, "KleinerText", 12));
        }

        static string Datum(DateTime? d) =>
            d == null
                ? null
                : d.Value.ToLocalTime().ToString("d", System.Globalization.CultureInfo.GetCultureInfo(T.Deutsch ? "de-DE" : "en-GB"));

        static string Punkte(params string[] s) => string.Join("  ·  ", s.Where(x => !string.IsNullOrWhiteSpace(x)));

        Button Seite(string url) =>
            url == null
                ? null
                : Bau.Knopf(
                    T.X("Seite ansehen", "View page"),
                    () => app.Oeffnen(url),
                    T.X("Öffnet die Seite des Autors im Browser.", "Opens the author's page in the browser."),
                    "link"
                );

        FrameworkElement Problem()
        {
            var t = Bau.Text(problem, "Text");
            var k = Bau.Karte(t, new Thickness(0, 4, 0, 14));
            k.BorderBrush = Bau.Farbe("Warnung");
            var kn = Bau.Umbruch();
            var a = f?.Angebot;
            if (f?.Stand != null && !f.Lokal && a != null)
                kn.Children.Add(
                    Rand(
                        Bau.Knopf(
                            T.X("Nur Bescheid sagen", "Only tell me"),
                            Beobachten,
                            T.X(
                                "Baut nichts ein. Ich melde mich, wenn es dort eine neue Version gibt.",
                                "Installs nothing. I tell you when there is a new version there."
                            ),
                            "haken"
                        )
                    )
                );
            if (Seite(a?.Seite) is Button s)
                kn.Children.Add(Rand(s));
            kn.Children.Add(
                Bau.Knopf(T.X("Etwas anderes nehmen", "Take something else"), Anfang, T.X("Zurück zur Eingabe.", "Back to the input."))
            );
            return Bau.Rollen(
                Bau.Stapel(
                    Kopf(
                        f?.Titel ?? T.X("Das hat nicht geklappt", "That did not work"),
                        f == null ? null : Punkte(EigeneMods.Herkunft(f.Eingabe), a?.Version)
                    ),
                    k,
                    kn
                )
            );
        }

        FrameworkElement Waehlen()
        {
            var l = new StackPanel();
            foreach (var a in f.Stand.Angebote)
            {
                var x = a;
                var g = new DockPanel();
                var b = Bau.Knopf(
                    T.X("Nehmen", "Take"),
                    () =>
                    {
                        f.Angebot = x;
                        if (x.PaketUrl == null)
                            Auf(Blatt.Browser);
                        else
                            Laden();
                    },
                    a.PaketUrl == null
                        ? T.X("Zeigt, wie du diese Datei bekommst.", "Shows how to get this file.")
                        : T.X("Lädt diese Datei und zeigt, was darin ist.", "Downloads this file and shows what is in it.")
                );
                AutomationProperties.SetName(b, T.X("Nehmen: ", "Take: ") + a.Name);
                Mitte(b);
                b.Margin = new Thickness(14, 0, 0, 0);
                DockPanel.SetDock(b, Dock.Right);
                g.Children.Add(b);
                var kurz = Bau.Text(
                    Punkte(
                        a.Version,
                        a.DateiName != a.Name ? a.DateiName : null,
                        Datum(a.Datum),
                        a.DateiGroesse > 0 ? Dateien.Groesse(a.DateiGroesse) : null
                    ),
                    "KleinerText"
                );
                var be = string.IsNullOrWhiteSpace(a.Beschreibung) ? null : Bau.Text(a.Beschreibung, "KleinerText");
                if (be != null)
                {
                    be.MaxHeight = 36;
                    be.TextTrimming = TextTrimming.WordEllipsis;
                }
                g.Children.Add(Mitte(Bau.Stapel(Bau.Text(a.Name), kurz, be)));
                l.Children.Add(
                    new Border
                    {
                        Child = g,
                        Padding = new Thickness(14, 10, 12, 10),
                        BorderBrush = Bau.Farbe("Linie"),
                        BorderThickness = new Thickness(0, l.Children.Count > 0 ? 1 : 0, 0, 0),
                    }
                );
            }
            var k = Bau.Karte(l);
            k.Padding = new Thickness(0);
            return Bau.Rollen(
                Bau.Stapel(
                    Kopf(f.Gemerkt?.Anzeige ?? f.Stand.Titel ?? EigeneMods.Herkunft(f.Eingabe), EigeneMods.Herkunft(f.Eingabe)),
                    Bau.Text(
                        f.Gemerkt != null
                            ? T.X(
                                "Die Datei von damals gibt es dort nicht mehr. Welche soll es jetzt sein?",
                                "The file from back then is no longer there. Which one should it be now?"
                            )
                            : T.X(
                                "Hier gibt es mehrere Dateien. Welche soll es sein?",
                                "There are several files here. Which one do you want?"
                            ),
                        "Text",
                        12
                    ),
                    k
                )
            );
        }

        FrameworkElement ImBrowser()
        {
            var a = f.Angebot;
            bool programm = f.Stand.Hinweis != null && f.Quelle.Id == "github";
            if (programm)
            {
                problem = f.Stand.Hinweis;
                return Problem();
            }
            var s = Kopf(
                f.Gemerkt?.Anzeige ?? a.Name,
                Punkte(
                    EigeneMods.Herkunft(f.Eingabe),
                    string.IsNullOrEmpty(a.Version) ? null : "Version " + a.Version,
                    a.Autor,
                    Datum(a.Datum)
                )
            );
            void Schritt(int nr, string t, UIElement tu)
            {
                var z = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
                var n = new Border
                {
                    Width = 30,
                    Height = 30,
                    CornerRadius = new CornerRadius(15),
                    BorderBrush = Bau.Farbe("Gold"),
                    BorderThickness = new Thickness(1.4),
                    Margin = new Thickness(0, 2, 14, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = new TextBlock
                    {
                        Text = nr + "",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Bau.Farbe("GoldHell"),
                        FontSize = 15,
                    },
                };
                DockPanel.SetDock(n, Dock.Left);
                z.Children.Add(n);
                z.Children.Add(Bau.Stapel(Bau.Text(t, "Text", 8), tu));
                s.Children.Add(z);
            }
            s.Children.Add(
                Bau.Text(
                    T.X(
                        "Diese Seite lässt Downloads nur im Browser zu. Das geht in drei Schritten:",
                        "This site only allows downloads in the browser. Three steps:"
                    ),
                    "Text",
                    14
                )
            );
            var offen = Bau.Knopf(
                T.X("Seite öffnen", "Open page"),
                () => app.Oeffnen(a.Seite ?? f.Eingabe),
                T.X("Öffnet die Seite im Browser.", "Opens the page in the browser."),
                "link",
                "Hauptknopf"
            );
            offen.HorizontalAlignment = HorizontalAlignment.Left;
            var datei = Bau.Knopf(
                T.X("Datei wählen", "Choose file"),
                () =>
                {
                    var d = DateiFragen(app.Fenster);
                    if (d != null)
                        Annehmen(d);
                },
                T.X("Die heruntergeladene Datei, meist im Ordner Downloads.", "The downloaded file, usually in your Downloads folder."),
                "packer"
            );
            datei.HorizontalAlignment = HorizontalAlignment.Left;
            Schritt(1, T.X("Öffne die Seite.", "Open the page."), offen);
            Schritt(
                2,
                T.X("Lade dort die Datei herunter", "Download the file there")
                    + (string.IsNullOrEmpty(a.DateiName) ? "." : ": " + a.DateiName),
                null
            );
            Schritt(3, T.X("Zieh sie hier ins Fenster oder wähl sie aus.", "Drag it into this window or pick it."), datei);
            if (!string.IsNullOrWhiteSpace(a.Beschreibung))
            {
                s.Children.Add(
                    Bau.Text(T.X("Beschreibung des Autors", "The author's description"), "Zwischentitel", new Thickness(0, 8, 0, 4))
                );
                s.Children.Add(Bau.Text(a.Beschreibung, "LeiserText", 12));
            }
            if (f.Gemerkt == null)
            {
                var nur = Bau.Knopf(
                    T.X("Nur Bescheid sagen", "Only tell me"),
                    Beobachten,
                    T.X(
                        "Baut nichts ein. Ich melde mich, wenn es dort eine neue Version gibt.",
                        "Installs nothing. I tell you when there is a new version there."
                    ),
                    "haken",
                    "Flachknopf"
                );
                nur.HorizontalAlignment = HorizontalAlignment.Left;
                nur.Margin = new Thickness(-8, 4, 0, 0);
                s.Children.Add(nur);
            }
            return Bau.Rollen(s);
        }

        FrameworkElement Modliste()
        {
            bool fest = f.Liste == GearListe.Bild || f.Liste == GearListe.Mods,
                da = Modwacht.Katalog.Quellen.Any(q => q.Eingabe.Equals(f.Liste, StringComparison.OrdinalIgnoreCase));
            var n = f.Stand.Angebote;
            var s = Kopf(
                f.Stand.Titel ?? EigeneMods.Herkunft(f.Eingabe),
                Punkte(
                    EigeneMods.Herkunft(f.Eingabe),
                    n.Count + T.X(n.Count == 1 ? " Mod" : " Mods", n.Count == 1 ? " mod" : " mods"),
                    n.Select(a => a.Autor).FirstOrDefault(a => !string.IsNullOrEmpty(a))
                )
            );
            s.Children.Add(
                Bau.Text(
                    fest || da
                        ? T.X(
                            "Diese Liste kennt die Zentrale schon. Du findest ihre Mods unter „Entdecken“.",
                            "This program already knows this list. Its mods are under “Discover”."
                        )
                        : T.X(
                            "Das ist eine ganze Liste von Mods. Ich kann sie unter „Entdecken“ dazustellen. Dort suchst du dir aus, was du willst, und neue Versionen meldet die Zentrale von allein.",
                            "This is a whole list of mods. I can add it under “Discover”. There you pick what you want, and this program reports new versions."
                        ),
                    "Text",
                    12
                )
            );
            s.Children.Add(
                Bau.Text(
                    string.Join(", ", n.Take(12).Select(a => a.Name))
                        + (n.Count > 12 ? T.X(" und ", " and ") + (n.Count - 12) + T.X(" weitere", " more") : ""),
                    "LeiserText",
                    14
                )
            );
            if (!fest && !da)
            {
                var w = Bau.Text(
                    T.X(
                        "Nimm nur Listen von Leuten auf, denen du vertraust. Mods mit eigenem Programmcode baue ich nie von allein ein.",
                        "Only add lists from people you trust. I never install mods with their own program code on my own."
                    ),
                    "Text"
                );
                var k = Bau.Karte(w, new Thickness(0, 0, 0, 14));
                k.BorderBrush = Bau.Farbe("Warnung");
                s.Children.Add(k);
            }
            var b = Bau.Knopf(
                fest || da ? T.X("Unter „Entdecken“ ansehen", "See under “Discover”") : T.X("Liste hinzufügen", "Add list"),
                async () =>
                {
                    var l = f.Liste;
                    if (!fest && !da)
                    {
                        try
                        {
                            Einstellung.Aendern(e =>
                            {
                                if (!e.Quellen.Contains(l))
                                    e.Quellen.Add(l);
                            });
                        }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                        {
                            app.Meldung(e.Message, true);
                            return;
                        }
                        Modwacht.KatalogNeu();
                        app.Meldung(T.X("Die Liste ist dabei.", "The list is added."));
                    }
                    text = "";
                    Anfang();
                    seite.Reiter("entdecken");
                    if (!fest && !da)
                        await Modwacht.Suchen(app);
                },
                null,
                fest || da ? "mods" : "plus",
                "Hauptknopf"
            );
            b.HorizontalAlignment = HorizontalAlignment.Left;
            s.Children.Add(b);
            return Bau.Rollen(s);
        }

        ScrollViewer rolle;

        FrameworkElement Zeige()
        {
            var a = f.Angebot;
            var b = f.Befund;
            bool neuer = f.Gemerkt != null;
            double hoehe = rolle?.VerticalOffset ?? 0;
            var sperre = EigeneMods.Sperre(f, teile);
            var eins =
                b.Teile.Count == 1 ? b.Teile[0]
                : teile.Count == 1 ? teile[0]
                : null;
            var version = !string.IsNullOrEmpty(eins?.Version) ? eins.Version : f.Fassung?.Version ?? a?.Version;
            var autoren = b.Teile.Select(t => t.Autor).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
            var autor =
                !string.IsNullOrEmpty(eins?.Autor) ? eins.Autor
                : !string.IsNullOrEmpty(a?.Autor) ? a.Autor
                : autoren.Count == 1 ? autoren[0]
                : null;
            bool viele = eins == null;
            var d = new DockPanel();
            var kopf = Kopf(
                neuer ? f.Titel
                    : b.Teile.Count == 1 && a == null ? b.Teile[0].Name
                    : f.Titel,
                Punkte(
                    !string.IsNullOrEmpty(version) ? "Version " + version
                        : viele ? b.Teile.Count + T.X(" Teile", " parts")
                        : T.X("Version nicht angegeben", "No version given"),
                    !string.IsNullOrEmpty(autor) ? T.X("von ", "by ") + autor
                        : viele ? null
                        : T.X("von unbekannt", "by unknown"),
                    Datum(f.Fassung?.Datum ?? a?.Datum),
                    EigeneMods.Herkunft(f.Eingabe)
                )
            );
            DockPanel.SetDock(kopf, Dock.Top);
            d.Children.Add(kopf);

            var kn = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            var los = Bau.Knopf(
                neuer ? T.X("Aktualisieren", "Update") : T.X("Einbauen", "Install"),
                Einbauen,
                sperre
                    ?? T.X(
                        "Deine Spielstände werden vorher gesichert, ersetzte Dateien aufgehoben.",
                        "Your saves are backed up first, replaced files are kept."
                    ),
                "plus",
                "Hauptknopf"
            );
            los.IsEnabled = sperre == null && !Laeuft && !Modlauf;
            kn.Children.Add(Rand(los));
            kn.Children.Add(Rand(Bau.Knopf(T.X("Abbrechen", "Cancel"), Anfang, T.X("Baut nichts ein.", "Installs nothing."))));
            if (Seite(a?.Seite) is Button sb)
                kn.Children.Add(Rand(sb));
            if (!f.Lokal || f.IstOrdner)
            {
                var an = new CheckBox
                {
                    Style = (Style)Bau.Q("Schalter"),
                    IsChecked = achten,
                    Margin = new Thickness(8, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                var at = f.IstOrdner
                    ? T.X("Ordner verbunden lassen", "Keep the folder connected")
                    : T.X("Auf neue Versionen achten", "Watch for new versions");
                AutomationProperties.SetName(an, at);
                an.Mit(
                    f.IstOrdner
                        ? T.X(
                            "Änderst du etwas in dem Ordner, meldet die Zentrale es als Update.",
                            "If you change something in the folder, this program reports it as an update."
                        )
                        : T.X(
                            "Die Zentrale sieht bei jedem Start nach und sagt Bescheid.",
                            "This program checks at every start and tells you."
                        )
                );
                an.Click += (o, e) => achten = an.IsChecked == true;
                kn.Children.Add(Bau.Zeile(an, Mitte(Bau.Text(at, "LeiserText"))));
            }
            DockPanel.SetDock(kn, Dock.Bottom);
            d.Children.Add(kn);
            var l = new StackPanel();
            void Kasten(string farbe, string titel, IEnumerable<string> saetze)
            {
                var s = new StackPanel();
                var ti = Bau.Text(titel, "Text", 4);
                ti.Foreground = Bau.Farbe(farbe);
                s.Children.Add(ti);
                foreach (var x in saetze)
                {
                    var z = new DockPanel();
                    var p = Bau.Text("•", "Text", new Thickness(2, 0, 9, 0));
                    DockPanel.SetDock(p, Dock.Left);
                    z.Children.Add(p);
                    z.Children.Add(Bau.Text(x, "Text", 4));
                    s.Children.Add(z);
                }
                var k = Bau.Karte(s, new Thickness(0, 0, 0, 12));
                k.BorderBrush = Bau.Farbe(farbe);
                k.Padding = new Thickness(16, 11, 14, 9);
                l.Children.Add(k);
            }
            if (sperre != null)
                Kasten(
                    "Rot",
                    teile.Count == 0 ? T.X("Noch ein Schritt", "One more step") : T.X("So geht es nicht", "This does not work"),
                    new[] { sperre }
                );
            var w = EigeneMods.Warnungen(f, teile);
            var ernst = w.Where(x => x.Ernst).Select(x => x.Text).ToList();
            if (ernst.Count > 0)
                Kasten("Rot", T.X("Bitte lies das zuerst", "Please read this first"), ernst);
            var rest = w.Where(x => !x.Ernst).Select(x => x.Text).ToList();
            if (rest.Count > 0)
                Kasten("Warnung", T.X("Gut zu wissen", "Good to know"), rest);
            if (b.Teile.Count == 1)
                l.Children.Add(Teil(b.Teile[0], null));
            else
            {
                var alle = Bau.Text(
                    T.X("Darin stecken ", "It contains ")
                        + b.Teile.Count
                        + T.X(" Teile. Hak an, was du willst.", " parts. Tick what you want."),
                    "Text",
                    8
                );
                l.Children.Add(alle);
                foreach (var t in b.Teile)
                    l.Children.Add(Teil(t, teile.Contains(t)));
            }
            if (!string.IsNullOrWhiteSpace(a?.Aenderungen) && neuer)
            {
                l.Children.Add(
                    Bau.Text(T.X("Was der Autor dazu schreibt", "What the author says"), "Zwischentitel", new Thickness(0, 8, 0, 4))
                );
                l.Children.Add(
                    Bau.Text(a.Aenderungen.Length > 1500 ? a.Aenderungen.Substring(0, 1500) + "…" : a.Aenderungen, "LeiserText")
                );
            }
            rolle = Bau.Rollen(l);
            if (hoehe > 0)
            {
                var r = rolle;
                r.Loaded += (o, e) => r.ScrollToVerticalOffset(hoehe);
            }
            d.Children.Add(rolle);
            return d;
        }

        FrameworkElement Teil(PaketTeil t, bool? an)
        {
            var s = new StackPanel();
            var kopf = new DockPanel();
            if (an != null)
            {
                var c = new CheckBox
                {
                    Style = (Style)Bau.Q("Schalter"),
                    IsChecked = an,
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                AutomationProperties.SetName(c, t.Name);
                c.Click += (o, e) =>
                {
                    if (c.IsChecked == true)
                        teile.Add(t);
                    else
                        teile.Remove(t);
                    teile = f.Befund.Teile.Where(teile.Contains).ToList();
                    Zeigen();
                };
                DockPanel.SetDock(c, Dock.Left);
                kopf.Children.Add(c);
            }
            var chip = Bau.Chip(
                t.Art == PaketArt.GearMod ? T.X("Gear-Mod", "Gear mod")
                    : EigeneMods.HatDll(t) ? T.X("Erweiterung (DLL)", "Extension (DLL)")
                    : T.X("Spieldateien", "Game files"),
                t.Art == PaketArt.GearMod ? "Gut"
                    : EigeneMods.HatDll(t) ? "Rot"
                    : "GoldHell"
            );
            chip.VerticalAlignment = VerticalAlignment.Center;
            chip.Margin = new Thickness(12, 0, 0, 0);
            DockPanel.SetDock(chip, Dock.Right);
            kopf.Children.Add(chip);
            kopf.Children.Add(
                Mitte(
                    Bau.Text(
                        an == null ? T.X("Das kommt in dein Spiel", "This goes into your game") : t.Name + " " + t.Version,
                        an == null ? "Zwischentitel" : "Text"
                    )
                )
            );
            s.Children.Add(kopf);
            if (an != false)
            {
                s.Children.Add(
                    Bau.Text(
                        t.Art == PaketArt.GearMod
                                ? (string.IsNullOrWhiteSpace(t.Beschreibung) ? "" : t.Beschreibung + "\n")
                                    + T.X(
                                        "Ein Mod für Sacred Gear. Du kannst ihn jederzeit an- und ausschalten.",
                                        "A mod for Sacred Gear. You can switch it on and off at any time."
                                    )
                            : EigeneMods.HatDll(t)
                                ? T.X(
                                    "Bringt eigenen Programmcode mit, der bei jedem Spielstart mitläuft. Lässt sich nur durch Entfernen abschalten.",
                                    "Contains its own program code that runs every time the game starts. The only way to turn it off is to remove it."
                                )
                            : T.X(
                                "Ändert Dateien des Spiels. Das gilt sofort für alle Spielstände, bis du es wieder entfernst.",
                                "Changes files of the game. This applies to all saves until you remove it."
                            ),
                        "LeiserText",
                        new Thickness(0, 6, 0, 8)
                    )
                );
                var z = EigeneMods.Ziele(f, t, Math.Max(1, teile.Count));
                if (t.Art == PaketArt.GearMod && !alleDateien)
                    s.Children.Add(
                        Datei(
                            "mods\\" + t.Id,
                            z.Count
                                + T.X(z.Count == 1 ? " Datei, " : " Dateien, ", z.Count == 1 ? " file, " : " files, ")
                                + Dateien.Groesse(t.Groesse),
                            "Leise"
                        )
                    );
                else
                    foreach (var x in z.OrderBy(x => x.Art == Zielart.Neu ? 1 : 0).Take(alleDateien ? 400 : 6))
                        s.Children.Add(
                            Datei(
                                x.Nach.Replace('/', '\\'),
                                x.Art == Zielart.Ersetzt ? T.X("ersetzt, Original wird aufgehoben", "replaced, original is kept")
                                    : x.Art == Zielart.Ueber ? T.X("liegt über ", "goes over ") + x.Wem
                                    : x.Art == Zielart.Unter ? T.X("bleibt unter ", "stays below ") + x.Wem
                                    : x.Art == Zielart.Eigen ? T.X("wird aktualisiert", "is updated")
                                    : T.X("neu, ", "new, ") + Dateien.Groesse(x.Groesse),
                                x.Art == Zielart.Ersetzt || x.Art == Zielart.Ueber || x.Art == Zielart.Unter ? "GoldHell" : "Leise"
                            )
                        );
                if (!alleDateien && z.Count > (t.Art == PaketArt.GearMod ? 0 : 6))
                {
                    var m = Bau.Knopf(
                        z.Count == 1
                            ? T.X("Datei zeigen", "Show file")
                            : T.X("Alle ", "Show all ") + z.Count + T.X(" Dateien zeigen", " files"),
                        () =>
                        {
                            alleDateien = true;
                            Zeigen();
                        },
                        T.X("Zeigt jede Datei mit ihrem Platz im Spielordner.", "Shows every file with its place in the game folder."),
                        null,
                        "Flachknopf"
                    );
                    m.HorizontalAlignment = HorizontalAlignment.Left;
                    m.Padding = new Thickness(0, 4, 6, 2);
                    m.FontSize = 14;
                    s.Children.Add(m);
                }
            }
            var k = Bau.Karte(s, new Thickness(0, 0, 0, 10));
            k.Padding = new Thickness(16, 11, 14, 11);
            return k;
        }

        static FrameworkElement Datei(string wo, string was, string farbe)
        {
            var z = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var r = Bau.Text(was, "KleinerText", new Thickness(14, 0, 0, 0));
            r.Foreground = Bau.Farbe(farbe);
            r.TextWrapping = TextWrapping.NoWrap;
            DockPanel.SetDock(r, Dock.Right);
            z.Children.Add(r);
            var t = Bau.Text(wo, "Text");
            t.FontSize = 14;
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.ToolTip = wo;
            z.Children.Add(t);
            return z;
        }

        void ListeFuellen()
        {
            liste.Children.Clear();
            if (app.Spielordner == null)
                return;
            var alle = EigeneMods.Fuer(app.Spielordner);
            List<Stueck> da;
            try
            {
                da = Bestand.Lesen(app.Spielordner).Alles(app.Spielordner);
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
            {
                da = new List<Stueck>();
            }
            var listen = Einstellung.Lesen().Quellen;
            if (alle.Count + listen.Count == 0)
                return;
            var kopf = new DockPanel { Margin = new Thickness(2, 0, 0, 8) };
            var jetzt = Bau.Knopf(
                Modwacht.Sucht ? T.X("Ich suche …", "Checking …") : T.X("Jetzt suchen", "Check now"),
                () => _ = Modwacht.Suchen(app),
                T.X("Fragt alle Quellen, ob es etwas Neues gibt.", "Asks all sources whether there is something new."),
                "suche"
            );
            jetzt.IsEnabled = !Modwacht.Sucht;
            DockPanel.SetDock(jetzt, Dock.Right);
            kopf.Children.Add(jetzt);
            kopf.Children.Add(Mitte(Bau.Text(T.X("Deine Quellen", "Your sources"), "Zwischentitel")));
            liste.Children.Add(kopf);
            var l = new StackPanel();
            void Dazu(UIElement e) =>
                l.Children.Add(
                    new Border
                    {
                        Child = e,
                        Padding = new Thickness(16, 12, 14, 12),
                        BorderBrush = Bau.Farbe("Linie"),
                        BorderThickness = new Thickness(0, l.Children.Count > 0 ? 1 : 0, 0, 0),
                    }
                );
            foreach (var g in alle.OrderBy(g => g.Anzeige, StringComparer.CurrentCultureIgnoreCase))
                Dazu(Zeile(g, EigeneMods.Eingebaute(g, alle, da)));
            foreach (var q in listen)
            {
                var x = q;
                var k = Modwacht.Katalog.Quellen.FirstOrDefault(y => y.Eingabe == q);
                var kn = Bau.Umbruch(
                    Klein(
                        T.X("Mods ansehen", "See mods"),
                        () => seite.Reiter("entdecken"),
                        T.X("Zeigt die Mods dieser Liste unter „Entdecken“.", "Shows the mods of this list under “Discover”."),
                        "mods",
                        k?.Titel
                    ),
                    Klein(
                        T.X("Entfernen", "Remove"),
                        () =>
                        {
                            if (
                                !app.Frage(
                                    T.X("Liste entfernen?", "Remove list?"),
                                    (k?.Titel ?? x)
                                        + T.X(
                                            "\n\nIhre Mods verschwinden aus „Entdecken“. Was du schon eingebaut hast, bleibt, bekommt aber keine Updates mehr.",
                                            "\n\nIts mods disappear from “Discover”. What you already installed stays but gets no more updates."
                                        ),
                                    T.X("Entfernen", "Remove"),
                                    T.X("Abbrechen", "Cancel")
                                )
                            )
                                return;
                            Einstellung.Aendern(e => e.Quellen.Remove(x));
                            Modwacht.KatalogNeu();
                            _ = Modwacht.Vergleichen(app);
                            ListeFuellen();
                        },
                        T.X("Nimmt die Liste aus „Entdecken“.", "Takes the list out of “Discover”."),
                        "weg",
                        k?.Titel
                    )
                );
                var fe = k?.Fehler == null ? null : Bau.Text(k.Fehler, "KleinerText");
                if (fe != null)
                    fe.Foreground = Bau.Farbe("Warnung");
                Dazu(
                    Bau.Stapel(
                        Bau.Text(k?.Titel ?? q),
                        Bau.Text(T.X("Mod-Liste, ", "Mod list, ") + EigeneMods.Herkunft(q), "KleinerText"),
                        fe,
                        kn
                    )
                );
            }
            var r = Bau.Karte(l);
            r.Padding = new Thickness(0);
            liste.Children.Add(r);
        }

        static Button Klein(string t, Action tu, string hinweis, string symbol, string wovon)
        {
            var b = Bau.Knopf(t, tu, hinweis, symbol, "Flachknopf");
            AutomationProperties.SetName(b, t + ": " + wovon);
            b.FontSize = 14;
            b.Padding = new Thickness(0, 5, 14, 3);
            b.Margin = new Thickness(0, 2, 4, 0);
            return b;
        }

        FrameworkElement Zeile(GemerkteQuelle g, List<Stueck> teile)
        {
            bool ordner = g.Quelle == "ordner",
                datei = ordner && g.Dateien == null,
                an = ordner ? g.Verbunden : !g.Pause;
            var neu = Modwacht.Neues.FirstOrDefault(n => n.Eigen != null && n.Eigen.Eingabe == g.Eingabe && n.Eigen.Wahl == g.Wahl);
            var name = g.Anzeige;
            var d = new DockPanel();
            var rechts = Mitte(Bau.Zeile());
            rechts.VerticalAlignment = VerticalAlignment.Top;
            rechts.Margin = new Thickness(14, 0, 0, 0);
            DockPanel.SetDock(rechts, Dock.Right);
            d.Children.Add(rechts);
            string lage,
                farbe = "Leise";
            if (g.Fehler != null && an)
            {
                lage = g.Fehler;
                farbe = "Warnung";
            }
            else if (neu != null)
            {
                lage =
                    (g.Beobachten ? T.X("Neue Version auf der Seite: ", "New version on the page: ") : T.X("Neu: ", "New: "))
                    + neu.Auf
                    + (neu.Regel == Regel.Behalten ? T.X(" (angehalten)", " (on hold)") : "");
                farbe = "GoldHell";
            }
            else if (datei)
                lage = T.X(
                    "Eine einzelne Datei. Neue Fassungen ziehst du selbst ins Fenster.",
                    "A single file. You drag new versions into the window yourself."
                );
            else if (!an)
                lage = ordner
                    ? T.X("Nicht verbunden. Änderungen im Ordner melde ich nicht.", "Not connected. I do not report changes in the folder.")
                    : T.X("Pausiert. Ich sehe dort nicht nach.", "Paused. I do not check there.");
            else if (g.Beobachten)
                lage = T.X("Nichts Neues.", "Nothing new.");
            else if (teile.Count == 0)
                lage = "";
            else
            {
                lage = ordner ? T.X("Keine Änderungen.", "No changes.") : T.X("Aktuell.", "Up to date.");
                farbe = "Gut";
            }
            if (an && !datei && g.Geprueft != null && farbe != "Warnung")
                lage += (lage == "" ? "" : "  ") + T.X("Nachgesehen: ", "Checked: ") + Dateien.Wann(g.Geprueft.Value);
            if (!g.Beobachten && (neu != null || teile.Count == 0))
            {
                var b = Bau.Knopf(
                    teile.Count == 0 ? T.X("Einbauen", "Install")
                        : g.NurBrowser ? T.X("Neue Version holen", "Get new version")
                        : T.X("Aktualisieren", "Update"),
                    () => Ansehen(g.Eingabe, g),
                    T.X("Zeigt zuerst, was sich ändert.", "First shows what changes."),
                    teile.Count == 0 ? "plus" : "holen"
                );
                AutomationProperties.SetName(b, ((TextBlock)((StackPanel)b.Content).Children[1]).Text + ": " + name);
                b.Padding = new Thickness(11, 5, 12, 6);
                b.IsEnabled = !Laeuft && !Modlauf;
                b.Margin = new Thickness(0, 0, 12, 0);
                rechts.Children.Add(b);
            }
            if (!datei)
            {
                var c = new CheckBox
                {
                    Style = (Style)Bau.Q("Schalter"),
                    IsChecked = an,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                AutomationProperties.SetName(c, T.X("Nach Neuem sehen: ", "Watch for news: ") + name);
                c.Mit(
                    an
                        ? T.X("Pausieren: Ich sehe dort nicht mehr nach Neuem.", "Pause: I no longer check there for news.")
                        : T.X("Wieder nach Neuem sehen.", "Check for news again.")
                );
                c.Click += (o, e) =>
                {
                    bool x = c.IsChecked == true;
                    Aendern(g, y =>
                    {
                        if (ordner)
                            y.Verbunden = x;
                        else
                            y.Pause = !x;
                    });
                    app.Meldung(
                        name
                            + (x ? T.X(": Ich sehe wieder nach Neuem.", ": I check for news again.") : T.X(" ist pausiert.", " is paused."))
                    );
                    if (x)
                        _ = Modwacht.Suchen(app);
                    else
                        _ = Modwacht.Vergleichen(app);
                };
                rechts.Children.Add(c);
            }
            var la = Bau.Text(lage, "KleinerText");
            la.Foreground = Bau.Farbe(farbe);
            var drin =
                g.Beobachten ? T.X("Nur gemerkt, nichts eingebaut", "Only watched, nothing installed")
                : teile.Count == 0 ? T.X("Gerade nicht eingebaut", "Not installed right now")
                : teile.Count == 1 ? "Version " + teile[0].Version
                : teile.Count + T.X(" Teile eingebaut", " parts installed");
            var kn = Bau.Umbruch();
            if (neu != null && g.Beobachten)
                kn.Children.Add(
                    Klein(
                        T.X("Gesehen", "Seen"),
                        () =>
                        {
                            Aendern(g, x => x.Da = x.Letzte);
                            _ = Modwacht.Vergleichen(app);
                        },
                        T.X("Blendet die Meldung bis zur nächsten Version aus.", "Hides this until the next version."),
                        "haken",
                        name
                    )
                );
            if (teile.Count == 1)
                kn.Children.Add(
                    Klein(
                        T.X("Einzelheiten", "Details"),
                        () => seite.Einzel(teile[0].Id),
                        T.X("Version, Updates, Zurück und Entfernen.", "Version, updates, back and remove."),
                        "mods",
                        name
                    )
                );
            kn.Children.Add(
                Klein(
                    T.X("Umbenennen", "Rename"),
                    () =>
                    {
                        var n = app.Eingabe(
                            T.X("Umbenennen", "Rename"),
                            T.X("Unter welchem Namen soll die Zentrale das zeigen?", "Which name should this program show?"),
                            name,
                            T.X("Umbenennen", "Rename")
                        );
                        if (n == null)
                            return;
                        Aendern(g, x => x.Rufname = n == x.Vorgabe ? null : n);
                        _ = Modwacht.Vergleichen(app);
                    },
                    T.X("Gibt der Quelle einen eigenen Namen.", "Gives the source a name of your own."),
                    "stift",
                    name
                )
            );
            if (ordner && !datei)
                kn.Children.Add(
                    Klein(
                        T.X("Ordner öffnen", "Open folder"),
                        () => app.Oeffnen(g.Eingabe),
                        T.X("Zeigt den Ordner im Explorer.", "Shows the folder in Explorer."),
                        "ordner",
                        name
                    )
                );
            else if (!ordner)
                kn.Children.Add(
                    Klein(
                        T.X("Seite ansehen", "View page"),
                        () => app.Oeffnen(g.Seite ?? g.Eingabe),
                        T.X("Öffnet die Seite im Browser.", "Opens the page in the browser."),
                        "link",
                        name
                    )
                );
            kn.Children.Add(
                Klein(
                    T.X("Entfernen", "Remove"),
                    () => Entfernen(g, teile),
                    T.X(
                        "Vergisst die Quelle. Was eingebaut ist, kannst du behalten.",
                        "Forgets the source. You can keep what is installed."
                    ),
                    "weg",
                    name
                )
            );
            d.Children.Add(Bau.Stapel(Bau.Text(name), Bau.Text(Punkte(drin, EigeneMods.Herkunft(g.Eingabe)), "KleinerText"), la));
            return Bau.Stapel(d, kn);
        }

        void Aendern(GemerkteQuelle g, Action<GemerkteQuelle> tu)
        {
            try
            {
                EigeneMods.Aendern(g, tu);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(T.X("Das konnte ich mir nicht merken: ", "I could not remember that: ") + e.Message, true);
            }
            ListeFuellen();
        }

        async void Entfernen(GemerkteQuelle g, List<Stueck> teile)
        {
            int n =
                teile.Count == 0
                    ? (
                        app.Frage(
                            T.X("Quelle entfernen?", "Remove source?"),
                            g.Anzeige
                                + T.X(
                                    " verschwindet aus der Liste, und ich sehe dort nicht mehr nach.",
                                    " disappears from the list and I no longer check there."
                                ),
                            T.X("Entfernen", "Remove"),
                            T.X("Abbrechen", "Cancel")
                        )
                            ? 1
                            : 0
                    )
                    : app.Auswahl(
                        T.X("Quelle entfernen?", "Remove source?"),
                        T.X("Eingebaut ist daraus: ", "Installed from it: ")
                            + string.Join(", ", teile.Select(t => t.Name + " " + t.Version))
                            + T.X(
                                ".\n\nSoll das im Spiel bleiben? Ohne Quelle gibt es dafür keine Updates mehr.",
                                ".\n\nShould it stay in the game? Without the source it gets no more updates."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Im Spiel lassen", "Keep in the game"),
                        T.X("Auch aus dem Spiel nehmen", "Take it out of the game too")
                    );
            if (n == 0)
                return;
            if (n == 2)
                foreach (var t in teile)
                    if (!await Einbauhilfe.Entfernen(app, t))
                        return;
            try
            {
                EigeneMods.Vergessen(g);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(e.Message, true);
                return;
            }
            app.Meldung(T.X("Die Quelle ist entfernt.", "The source is removed."));
            await Modwacht.Vergleichen(app);
            ListeFuellen();
        }
    }

    static class Ordnerfrage
    {
        [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        class Dialog { }

        [
            System.Runtime.InteropServices.ComImport,
            System.Runtime.InteropServices.Guid("42f85136-db7e-439c-85f1-e4075d135fc8"),
            System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)
        ]
        interface IFileDialog
        {
            [System.Runtime.InteropServices.PreserveSig]
            int Show(IntPtr fenster);
            void SetFileTypes(uint n, IntPtr l);
            void SetFileTypeIndex(uint i);
            void GetFileTypeIndex(out uint i);
            void Advise(IntPtr p, out uint c);
            void Unadvise(uint c);
            void SetOptions(uint o);
            void GetOptions(out uint o);
            void SetDefaultFolder(IShellItem i);
            void SetFolder(IShellItem i);
            void GetFolder(out IShellItem i);
            void GetCurrentSelection(out IShellItem i);
            void SetFileName([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string s);
            void GetFileName(out IntPtr s);
            void SetTitle([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string s);
            void SetOkButtonLabel([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string s);
            void SetFileNameLabel([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string s);
            void GetResult(out IShellItem i);
        }

        [
            System.Runtime.InteropServices.ComImport,
            System.Runtime.InteropServices.Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),
            System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)
        ]
        interface IShellItem
        {
            void BindToHandler(IntPtr c, ref Guid h, ref Guid i, out IntPtr p);
            void GetParent(out IShellItem i);
            void GetDisplayName(
                uint art,
                [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] out string s
            );
        }

        public static string Zeigen(Window w, string titel = null)
        {
            titel = titel ?? T.X("Ordner mit dem Mod auswählen", "Select the folder with the mod");
            try
            {
                var d = (IFileDialog)new Dialog();
                d.GetOptions(out var o);
                d.SetOptions(o | 0x20 | 0x40 | 0x800);
                d.SetTitle(titel);
                if (d.Show(new System.Windows.Interop.WindowInteropHelper(w).Handle) != 0)
                    return null;
                d.GetResult(out var i);
                i.GetDisplayName(0x80058000, out var p);
                return p;
            }
            catch (Exception e) when (e is System.Runtime.InteropServices.COMException || e is InvalidCastException)
            {
                using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = titel, ShowNewFolderButton = false })
                    return d.ShowDialog() == System.Windows.Forms.DialogResult.OK ? d.SelectedPath : null;
            }
        }
    }
}
