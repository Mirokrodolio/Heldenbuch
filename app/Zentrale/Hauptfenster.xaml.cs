using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale
{
    public partial class Hauptfenster : Window, IAppMehr
    {
        public static bool OhneBewegung;

        public static Action<string> OeffnenStatt;
        readonly List<ISeite> seiten;
        readonly Dictionary<string, FrameworkElement> offen = new Dictionary<string, FrameworkElement>();
        readonly DispatcherTimer uhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) },
            meldungWeg = new DispatcherTimer();
        string meldung,
            jetzt;
        bool liest;

        readonly bool alsWerkzeug;
        public Func<string, bool> ImBuch;

        public Hauptfenster()
            : this(Environment.GetCommandLineArgs().Skip(1).ToArray()) { }

        public Hauptfenster(string[] a)
        {
            Gemerkt = Gemerkt.Lesen();
            var spiel = App.Wert(a, "--spiel");
            Spielordner = Spiel.Gilt(spiel, Gemerkt, out _);
            Info = Spielordner == null ? null : Spiel.Info(Spielordner);
            var sp = App.Wert(a, "--sprache") ?? Gemerkt.Sprache;
            T.Deutsch =
                sp != null
                    ? sp == "de"
                    : new[]
                    {
                        System.Globalization.CultureInfo.CurrentUICulture,
                        System.Globalization.CultureInfo.CurrentCulture,
                        System.Globalization.CultureInfo.InstalledUICulture,
                    }.Any(c => c.TwoLetterISOLanguageName == "de")
                        || Info?.Sprache == "de";
            InitializeComponent();
            Schrift();
            Icon = Emblem();
            alsWerkzeug = a.Contains("--werkzeug");
            if (alsWerkzeug)
            {
                Seitenleiste.Visibility = Visibility.Collapsed;
                ((Grid)Seitenleiste.Parent).ColumnDefinitions[0].Width = new GridLength(0);
            }
            seiten = GetType()
                .Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(ISeite).IsAssignableFrom(t))
                .Select(t => (ISeite)Activator.CreateInstance(t))
                .OrderBy(s => s.Reihenfolge)
                .ToList();
            Aufbauen();
            Zeige(App.Wert(a, "--seite") ?? seiten.FirstOrDefault()?.Id ?? "");
            meldungWeg.Tick += (o, e) =>
            {
                meldungWeg.Stop();
                meldung = null;
                FussSetzen();
            };
            uhr.Tick += (o, e) => LaeuftPruefen();
            Loaded += (o, e) =>
            {
                uhr.Start();
                FensterMerken(true);
            };
            Closing += (o, e) =>
            {
                uhr.Stop();
                FensterMerken(false);
            };
            PreviewMouseMove += (o, e) => FussSetzen();
            MouseLeave += (o, e) => FussSetzen();
            PreviewKeyDown += Taste;
        }

        public string Spielordner { get; private set; }
        public event Action SpielordnerGeaendert;
        public event Action InfoGeaendert;
        public object Uebergabe { get; private set; }
        public Window Fenster => this;
        public SpielInfo Info { get; private set; }
        public Gemerkt Gemerkt { get; private set; }

        public void Zeige(string id, object uebergabe = null)
        {
            if (ImBuch?.Invoke(id) == true)
                return;
            var s = seiten.FirstOrDefault(x => x.Id == id);
            if (s != null && alsWerkzeug)
                Title = s.Titel;
            if (s == null)
            {
                if (uebergabe == null && seiten.Count > 0 && jetzt == null)
                    Zeige(seiten[0].Id);
                return;
            }
            Uebergabe = uebergabe;
            if (!offen.TryGetValue(id, out var e) || uebergabe != null)
                try
                {
                    offen[id] = e = s.Erzeugen(this);
                }
                catch (Exception x)
                {
                    e = Bau.Stapel(
                        Bau.Text(s.Titel, "Titel"),
                        Bau.Text(
                            T.X("Diese Seite ließ sich nicht öffnen: ", "This page could not be opened: ")
                                + (x.InnerException ?? x).Message,
                            "LeiserText"
                        )
                    );
                    offen.Remove(id);
                }
            var neu = jetzt != id;
            jetzt = id;
            Inhalt.Content = e;
            if (neu)
                Bau.Einblenden(e);
            foreach (var k in Leiste.Children.OfType<RadioButton>())
                if ((string)k.Tag == id && k.IsChecked != true)
                    k.IsChecked = true;
            FussSetzen();
        }

        public bool HatSeite(string id) => seiten.Any(s => s.Id == id);

        public void Meldung(string text, bool fehler = false)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => Meldung(text, fehler)));
                return;
            }
            meldung = string.IsNullOrEmpty(text) ? null : text;
            Punkt.Fill = Bau.Farbe(fehler ? "Rot" : "Gut");
            meldungWeg.Stop();
            if (meldung != null)
            {
                meldungWeg.Interval = TimeSpan.FromSeconds(fehler ? 20 : 9);
                meldungWeg.Start();
            }
            FussSetzen();
        }

        public bool Frage(string titel, string text, string ja, string nein) =>
            Dispatcher.CheckAccess()
                ? (Dialog(titel, Bau.Text(text, "LeiserText"), false, new[] { nein, ja }) == 1)
                : (bool)Dispatcher.Invoke(new Func<bool>(() => Frage(titel, text, ja, nein)));

        public void Hinweis(string titel, string text)
        {
            if (Dispatcher.CheckAccess())
                Dialog(titel, Bau.Text(text, "LeiserText"), false, new[] { "OK" });
            else
                Dispatcher.Invoke(new Action(() => Hinweis(titel, text)));
        }

        public int Auswahl(string titel, string text, params string[] knoepfe) =>
            Dispatcher.CheckAccess()
                ? Dialog(titel, Bau.Text(text, "LeiserText"), false, knoepfe)
                : (int)Dispatcher.Invoke(new Func<int>(() => Auswahl(titel, text, knoepfe)));

        public string Eingabe(string titel, string text, string vorgabe, string ja)
        {
            var f = new TextBox
            {
                Text = vorgabe ?? "",
                MaxLength = 60,
                Margin = new Thickness(0, 14, 0, 0),
            };
            System.Windows.Automation.AutomationProperties.SetName(f, titel);
            f.Loaded += (o, e) =>
            {
                f.Focus();
                f.SelectAll();
            };
            return
                Dialog(titel, Bau.Stapel(Bau.Text(text, "LeiserText"), f), false, new[] { T.X("Abbrechen", "Cancel"), ja }) == 1
                && f.Text.Trim().Length > 0
                ? f.Text.Trim()
                : null;
        }

        int laufend;
        public bool WirdGeschlossen { get; private set; }

        public async Task<bool> Arbeite(string text, Action arbeit)
        {
            Meldung(text);
            meldungWeg.Stop();
            Mouse.OverrideCursor = Cursors.AppStarting;
            Exception f = null;
            laufend++;
            try
            {
                await Task.Run(arbeit);
            }
            catch (Exception e)
            {
                f = e;
            }
            finally
            {
                laufend--;
                if (laufend == 0)
                    Mouse.OverrideCursor = null;
                if (WirdGeschlossen)
                    _ = Dispatcher.BeginInvoke(
                        DispatcherPriority.Background,
                        new Action(() =>
                        {
                            if (laufend == 0)
                                Close();
                        })
                    );
            }
            if (f == null)
            {
                if (meldung == text)
                    Meldung(null);
                return true;
            }
            Meldung(null);
            Hinweis(T.X("Das hat nicht geklappt", "That did not work"), f.Message);
            return false;
        }

        public void Oeffnen(string ziel)
        {
            if (OeffnenStatt != null)
            {
                OeffnenStatt(ziel);
                return;
            }
            try
            {
                Zeigen.Los(ziel);
            }
            catch (HinweisFehler e)
            {
                Hinweis(T.X("Das ließ sich nicht öffnen", "This could not be opened"), e.Message);
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException)
            {
                Hinweis(T.X("Das ließ sich nicht öffnen", "This could not be opened"), ziel + "\n\n" + e.Message);
            }
        }

        public void SpielordnerWaehlen()
        {
            var l = new StackPanel();
            string wahl = null;
            Action zu = null;
            foreach (var p in Spiel.Finden(Gemerkt.Spielordner).Take(6))
            {
                var i = Spiel.Info(p);
                var q = p;
                var b = new Button
                {
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 0, 0, 8),
                    Content = Bau.Stapel(
                        Bau.Text(p),
                        Bau.Text(
                            "Sacred Gold " + i.Version + ", " + i.SpracheText + (i.Bild != null ? ", SacredBild " + i.Bild : ""),
                            "KleinerText"
                        )
                    ),
                };
                if (Dateien.Gleich(p, Spielordner))
                    b.BorderBrush = Bau.Farbe("Gold");
                System.Windows.Automation.AutomationProperties.SetName(b, p);
                b.Click += (o, e) =>
                {
                    wahl = q;
                    zu();
                };
                l.Children.Add(b);
            }
            var art = Dialog(
                T.X("Wo liegt Sacred Gold?", "Where is Sacred Gold?"),
                Bau.Stapel(
                    Bau.Text(
                        l.Children.Count > 0
                            ? T.X("Diese Ordner habe ich gefunden. Klick auf den richtigen.", "I found these folders. Click the right one.")
                            : T.X(
                                "Ich habe Sacred Gold nicht gefunden. Zeig mir die Datei sacred.exe.",
                                "I could not find Sacred Gold. Show me the file sacred.exe."
                            ),
                        "LeiserText",
                        14
                    ),
                    l
                ),
                false,
                new[] { T.X("Abbrechen", "Cancel"), T.X("Anderen Ordner suchen …", "Browse …") },
                x => zu = x
            );
            if (wahl == null && art == 1)
            {
                var d = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Sacred Gold (sacred.exe)|sacred.exe",
                    Title = T.X("sacred.exe auswählen", "Select sacred.exe"),
                    CheckFileExists = true,
                };
                if (Spielordner != null)
                    d.InitialDirectory = Spielordner;
                if (d.ShowDialog(this) == true)
                    wahl = System.IO.Path.GetDirectoryName(d.FileName);
            }
            if (wahl != null)
                Ordner(wahl);
        }

        public void Ordner(string p)
        {
            Spielordner = Spiel.Ordner(p) ? Dateien.Normal(p) : null;
            Gemerkt.Spielordner = Spielordner;
            Merken();
            Info = Spielordner == null ? null : Spiel.Info(Spielordner);
            Schrift();
            UntenBauen();
            SpielordnerGeaendert?.Invoke();
            InfoGeaendert?.Invoke();
            Meldung(
                Spielordner == null
                    ? T.X("Kein Spielordner gewählt.", "No game folder selected.")
                    : T.X("Spielordner: ", "Game folder: ") + Spielordner,
                Spielordner == null
            );
        }

        public void SpielNeuLesen()
        {
            if (Spielordner != null && !Spiel.Ordner(Spielordner))
            {
                Spielordner = null;
                Info = null;
                UntenBauen();
                SpielordnerGeaendert?.Invoke();
                InfoGeaendert?.Invoke();
                Meldung(
                    T.X(
                        "Der Spielordner ist nicht mehr da. Klick links unten, um ihn neu zu suchen.",
                        "The game folder is gone. Click at the bottom left to find it again."
                    ),
                    true
                );
                return;
            }
            Info = Spielordner == null ? null : Spiel.Info(Spielordner);
            UntenBauen();
            InfoGeaendert?.Invoke();
        }

        void Merken()
        {
            try
            {
                Gemerkt.Schreiben();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Meldung(T.X("Einstellungen konnten nicht gespeichert werden: ", "Settings could not be saved: ") + e.Message, true);
            }
        }

        async void LaeuftPruefen()
        {
            if (liest || Spielordner == null)
                return;
            liest = true;
            try
            {
                var o = Spielordner;
                var l = await Task.Run(() => Spiel.Laeuft(o));
                if (Info != null && o == Spielordner && l != Info.Laeuft)
                {
                    SpielNeuLesen();
                    if (!l)
                        Meldung(T.X("Das Spiel ist beendet.", "The game has ended."));
                }
            }
            finally
            {
                liest = false;
            }
        }

        void Schrift()
        {
            var titel = Bilder.Buchschrift("Buch Titel");
            Application.Current.Resources["TitelSchrift"] = titel
                ?? Bilder.Titelschrift(Spielordner)
                ?? new FontFamily("Palatino Linotype, Georgia");
            Application.Current.Resources["TextSchrift"] = Bilder.Buchschrift("Buch Text") ?? new FontFamily("Segoe UI");
            Inhalt.LayoutTransform = Leiste.LayoutTransform = titel != null ? new ScaleTransform(1.12, 1.12) : null;
            var leder = Bilder.Leder();
            Hinter.Fill = leder ?? Bilder.Hintergrund(Spielordner);
            Hinter.Opacity = leder != null ? 0.75 : 0.34;
        }

        void Aufbauen()
        {
            Kopf.Children.Clear();
            Kopf.ColumnDefinitions.Clear();
            Kopf.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Kopf.ColumnDefinitions.Add(new ColumnDefinition());
            Kopf.Children.Add(Bau.Symbol("siegel", 46, Bau.Farbe("Gold"), 2.6));
            var n = Bau.Stapel(
                Bau.Text("Ancaria", "Zwischentitel", new Thickness(0, 0, 0, -3)),
                Bau.Text(T.X("für Sacred Gold", "for Sacred Gold"), "KleinerText")
            );
            n.Margin = new Thickness(12, 0, 0, 0);
            n.VerticalAlignment = VerticalAlignment.Center;
            ((TextBlock)n.Children[1]).FontSize = 13;
            Grid.SetColumn(n, 1);
            Kopf.Children.Add(n);
            Leiste.Children.Clear();
            int vor = -1;
            int Gruppe(int r) =>
                r < 40 ? 0
                : r < 60 ? 1
                : r < 80 ? 2
                : 3;
            foreach (var s in seiten)
            {
                if (vor >= 0 && Gruppe(vor) != Gruppe(s.Reihenfolge))
                    Leiste.Children.Add(
                        new Border
                        {
                            Height = 1,
                            Background = Bau.Farbe("Linie"),
                            Opacity = 0.55,
                            Margin = new Thickness(18, 7, 18, 7),
                        }
                    );
                vor = s.Reihenfolge;
                var k = new RadioButton
                {
                    Style = (Style)Bau.Q("Navi"),
                    Tag = s.Id,
                    Content = Bau.Zeile(
                        Bau.Symbol(s.Id, 21),
                        new TextBlock
                        {
                            Text = s.Titel,
                            Margin = new Thickness(13, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            MaxWidth = 140,
                        }
                    ),
                };
                System.Windows.Automation.AutomationProperties.SetName(k, s.Titel);
                k.Mit(s.Untertitel);
                var id = s.Id;
                k.Checked += (o, e) =>
                {
                    if (jetzt != id)
                        Zeige(id);
                };
                Leiste.Children.Add(k);
            }
            UntenBauen();
            Rechts.Text = T.X("Zentrale ", "Zentrale ") + GetType().Assembly.GetName().Version.ToString(3);
        }

        void UntenBauen()
        {
            Unten.Children.Clear();
            var o = Info;
            var p = new Button
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(11, 8, 10, 9),
                Margin = new Thickness(0, 0, 0, 8),
            };
            System.Windows.Automation.AutomationProperties.SetName(p, T.X("Spielordner ändern", "Change game folder"));
            var t1 = new TextBlock
            {
                Text =
                    o == null ? T.X("Kein Spielordner", "No game folder")
                    : o.Laeuft ? T.X("Spiel läuft gerade", "Game is running")
                    : "Sacred Gold " + o.Version,
                FontSize = 14,
            };
            var t2 = new TextBlock
            {
                Text = o == null ? T.X("Hier klicken zum Suchen", "Click here to find it") : Kurz(o.Ordner),
                FontSize = 12,
                Foreground = Bau.Farbe("Leise"),
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            var z = new DockPanel();
            var e1 = new System.Windows.Shapes.Ellipse
            {
                Width = 9,
                Height = 9,
                Margin = new Thickness(0, 6, 9, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Fill = Bau.Farbe(
                    o == null ? "Warnung"
                    : o.Laeuft ? "Tuerkis"
                    : "Gut"
                ),
            };
            z.Children.Add(e1);
            z.Children.Add(Bau.Stapel(t1, t2));
            p.Content = z;
            p.Click += (a, b) => SpielordnerWaehlen();
            p.Mit(
                o == null
                    ? T.X("Sucht Sacred Gold auf deinem PC.", "Looks for Sacred Gold on your PC.")
                    : T.X("Spielordner ändern: ", "Change game folder: ") + o.Ordner
            );
            Unten.Children.Add(p);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition());
            foreach (var d in new[] { true, false })
            {
                var b = new RadioButton
                {
                    Style = (Style)Bau.Q("Reiter"),
                    Content = d ? "Deutsch" : "English",
                    IsChecked = T.Deutsch == d,
                    GroupName = "Sprache",
                    Padding = new Thickness(0),
                    FontSize = 13,
                };
                b.Mit(d ? "Zeigt alles auf Deutsch." : "Shows everything in English.");
                var x = d;
                b.Checked += (s, e) =>
                {
                    if (T.Deutsch != x)
                        SpracheSetzen(x);
                };
                Grid.SetColumn(b, d ? 0 : 1);
                g.Children.Add(b);
            }
            Unten.Children.Add(g);
        }

        static string Kurz(string p) => p.Length <= 27 ? p : p.Substring(0, 3) + "…" + p.Substring(p.Length - 23);

        public void SpracheSetzen(bool deutsch)
        {
            T.Deutsch = deutsch;
            Spielweisen.Beschriften(Gemerkt);
            Gemerkt.Sprache = deutsch ? "de" : "en";
            Merken();
            offen.Clear();
            meldung = null;
            SpielordnerGeaendert = null;
            InfoGeaendert = null;
            Aufbauen();
            var j = jetzt;
            jetzt = null;
            Zeige(j);
        }

        void FussSetzen()
        {
            string h = null;
            if (Decke.Visibility != Visibility.Visible)
                for (var o = Mouse.DirectlyOver as DependencyObject; o != null; o = Eltern(o))
                {
                    h = Bau.GetHinweis(o) ?? (o as FrameworkElement)?.ToolTip as string;
                    if (h != null)
                        break;
                }
            Punkt.Visibility = h == null && meldung != null ? Visibility.Visible : Visibility.Collapsed;
            Fuss.Foreground = Bau.Farbe(h == null && meldung != null ? "Schrift" : "Leise");
            Fuss.Text = h ?? meldung ?? seiten?.FirstOrDefault(s => s.Id == jetzt)?.Untertitel ?? "";
        }

        static DependencyObject Eltern(DependencyObject o) =>
            o is Visual || o is System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(o) ?? LogicalTreeHelper.GetParent(o)
                : LogicalTreeHelper.GetParent(o);

        Action<int> antworten;
        public bool DialogOffen => antworten != null;

        int Dialog(string titel, UIElement inhalt, bool breit, string[] knoepfe, Action<Action> zu = null)
        {
            var vorher = antworten;
            var alt = Decke.Children.Cast<UIElement>().ToList();
            int wahl = 0;
            var rahmen = new DispatcherFrame();
            var fokus = Keyboard.FocusedElement;
            var k = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0) };
            for (int i = 0; i < knoepfe.Length; i++)
            {
                if (knoepfe[i] == null)
                    continue;
                int n = i;
                bool haupt = i == knoepfe.Length - 1;
                var b = Bau.Knopf(knoepfe[i], () => antworten(n), null, null, haupt ? "Hauptknopf" : null);
                b.Margin = new Thickness(10, 0, 0, 0);
                b.MinWidth = 96;
                b.IsDefault = haupt;
                if (haupt)
                    b.Loaded += (o, e) =>
                    {
                        if (!(inhalt is Panel p && p.Children.OfType<TextBox>().Any()))
                            b.Focus();
                    };
                k.Children.Add(b);
            }
            var oben = Bau.Text(titel, "Zwischentitel", 10);
            oben.Foreground = Bau.Farbe("GoldHell");
            var rolle = Bau.Rollen(inhalt, 4);
            rolle.MaxHeight = 420;
            var karte = new Border
            {
                Background = Bau.Farbe("Grund"),
                BorderBrush = Bau.Farbe("Gold"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(28, 22, 28, 24),
                Width = breit ? 760 : 560,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20),
                Child = Bau.Stapel(oben, rolle, k),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 40,
                    ShadowDepth = 6,
                    Opacity = 0.8,
                },
            };
            foreach (var x in alt)
                x.Visibility = Visibility.Collapsed;
            Decke.Children.Add(karte);
            Decke.Visibility = Visibility.Visible;
            KeyboardNavigation.SetTabNavigation(karte, KeyboardNavigationMode.Cycle);
            Bau.Einblenden(karte, 120);
            antworten = w =>
            {
                wahl = w;
                rahmen.Continue = false;
            };
            zu?.Invoke(() => antworten(-1));
            FussSetzen();
            try
            {
                Dispatcher.PushFrame(rahmen);
            }
            finally
            {
                Decke.Children.Remove(karte);
                foreach (var x in alt)
                    x.Visibility = Visibility.Visible;
                antworten = vorher;
                if (vorher == null)
                    Decke.Visibility = Visibility.Collapsed;
                (fokus as UIElement)?.Focus();
            }
            return wahl;
        }

        void Taste(object o, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && antworten != null)
            {
                e.Handled = true;
                antworten(0);
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (laufend > 0 && !WirdGeschlossen)
            {
                e.Cancel = WirdGeschlossen = true;
                antworten?.Invoke(0);
                Meldung(
                    T.X("Ich bringe das noch zu Ende, dann schließt sich das Fenster.", "I will finish this first, then the window closes.")
                );
                return;
            }
            if (laufend > 0)
            {
                e.Cancel = true;
                _ = Dispatcher.BeginInvoke(
                    new Action(() =>
                    {
                        if (
                            laufend > 0
                            && !DialogOffen
                            && Auswahl(
                                T.X("Mittendrin schließen?", "Close in the middle?"),
                                T.X(
                                    "Die Zentrale arbeitet noch an deinen Dateien. Das dauert meist nur ein paar Sekunden.",
                                    "The program is still working on your files. This usually takes only a few seconds."
                                ),
                                T.X("Warten", "Wait"),
                                T.X("Trotzdem schließen", "Close anyway")
                            ) == 1
                        )
                            Application.Current.Shutdown();
                    })
                );
                return;
            }
            antworten?.Invoke(0);
            base.OnClosing(e);
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int was, ref int wert, int gr);

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            try
            {
                var h = new WindowInteropHelper(this).Handle;
                int an = 1,
                    farbe = 0x00060B16,
                    schrift = 0x0086BEE6;
                DwmSetWindowAttribute(h, 20, ref an, 4);
                DwmSetWindowAttribute(h, 35, ref farbe, 4);
                DwmSetWindowAttribute(h, 36, ref schrift, 4);
            }
            catch (DllNotFoundException) { }
        }

        void FensterMerken(bool lesen)
        {
            if (!ShowInTaskbar)
                return;
            double Z(string n) =>
                Gemerkt.Fenster.TryGetValue(n, out var v) && (v is int || v is decimal || v is double) ? Convert.ToDouble(v) : 0;
            if (lesen)
            {
                double b = Z("breite"),
                    h = Z("hoehe");
                if (b >= MinWidth && h >= MinHeight)
                {
                    Width = Math.Min(b, SystemParameters.WorkArea.Width);
                    Height = Math.Min(h, SystemParameters.WorkArea.Height);
                    Left = SystemParameters.WorkArea.Left + (SystemParameters.WorkArea.Width - Width) / 2;
                    Top = SystemParameters.WorkArea.Top + (SystemParameters.WorkArea.Height - Height) / 2;
                }
                if (Z("gross") == 1)
                    WindowState = WindowState.Maximized;
            }
            else
            {
                Gemerkt.Fenster["breite"] = (int)RestoreBounds.Width;
                Gemerkt.Fenster["hoehe"] = (int)RestoreBounds.Height;
                Gemerkt.Fenster["gross"] = WindowState == WindowState.Maximized ? 1 : 0;
                Merken();
            }
        }

        internal static BitmapSource Emblem(int g = 64)
        {
            var z = new DrawingVisual();
            using (var c = z.RenderOpen())
            {
                c.PushTransform(new ScaleTransform(g / 64.0, g / 64.0));
                c.DrawEllipse(new SolidColorBrush(Color.FromRgb(22, 11, 6)), null, new Point(32, 32), 32, 32);
                c.PushTransform(new ScaleTransform(0.64, 0.64));
                c.DrawGeometry(
                    null,
                    new Pen(Bau.Farbe("GoldHell"), 4)
                    {
                        StartLineCap = PenLineCap.Round,
                        EndLineCap = PenLineCap.Round,
                        LineJoin = PenLineJoin.Round,
                    },
                    (Geometry)Bau.Q("S.siegel")
                );
                c.Pop();
                c.Pop();
            }
            var b = new RenderTargetBitmap(g, g, 96, 96, PixelFormats.Pbgra32);
            b.Render(z);
            b.Freeze();
            return b;
        }

        public void Unsichtbar(double b, double h)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            MinWidth = MinHeight = 0;
            Left = -20000;
            Top = -20000;
            Width = b;
            Height = h;
        }

        public static void EmblemMalen(string datei, int g) => Ablegen(Emblem(g), datei);

        public void Malen(string datei)
        {
            UpdateLayout();
            var b = new RenderTargetBitmap((int)Alles.ActualWidth, (int)Alles.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            b.Render(Alles);
            Ablegen(b, datei);
        }

        static void Ablegen(BitmapSource b, string datei)
        {
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(datei)));
            using (var f = File.Create(datei))
                e.Save(f);
        }
    }
}
