using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Baukasten;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class BaukastenSeite : ISeite
    {
        public string Id => "baukasten";
        public int Reihenfolge => 70;
        public string Titel => T.X("Mod-Baukasten", "Mod builder");
        public string Untertitel =>
            T.X(
                "Baue in drei Schritten einen eigenen Mod, ohne zu programmieren.",
                "Build a mod of your own in three steps, without programming."
            );

        public FrameworkElement Erzeugen(IApp app) => new BaukastenAnsicht(app);

        public static Action<string, string> Oeffne = (programm, was) =>
        {
            if (programm == null)
                Ancaria.Kern.Startzentrale.Zeigen.Los(was);
            else
                Process.Start(new ProcessStartInfo(programm, was) { UseShellExecute = false })?.Dispose();
        };
    }

    public sealed class BaukastenAnsicht : Grid
    {
        static string wahl,
            ordner;
        static Werte werte;
        static bool deutsch;
        static int schritt = 1;
        static Spieldaten daten;
        static string datenOrdner,
            ortVorgabe,
            spielordner;

        readonly IApp app;
        readonly Grid inhalt = new Grid();
        readonly DockPanel kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        readonly DispatcherTimer vorschau = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) },
            logUhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        Vorlage v;
        BkFormular formular;
        string datei = "main.lua";
        Fertig gezeigt;
        RichTextBox code;
        StackPanel reiter;
        TextBlock fehlt;
        bool geprueft;
        StackPanel log;
        TextBlock logKopf,
            stand;
        DateTime logZeit;
        long logGroesse;

        public BaukastenAnsicht(IApp app)
        {
            this.app = app;
            spielordner = app.Spielordner;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            SetRow(inhalt, 1);
            Children.Add(kopf);
            Children.Add(inhalt);
            if (app.Uebergabe is string s && s != "")
            {
                if (Vorlagen.Alle().Any(x => x.Id == s))
                    Beginne(s);
                else if (Ort.Lies(s) is Ort o)
                {
                    ortVorgabe = o.ToString();
                    schritt = 1;
                }
            }
            vorschau.Tick += (o, e) =>
            {
                vorschau.Stop();
                Vorschau();
            };
            logUhr.Tick += (o, e) => LogLesen(false);
            Unloaded += (o, e) => logUhr.Stop();
            Loaded += (o, e) =>
            {
                if (schritt == 3 && log != null)
                    logUhr.Start();
            };
            app.SpielordnerGeaendert += () =>
            {
                spielordner = app.Spielordner;
                if (Window.GetWindow(this) != null || Parent != null)
                    Zeige(schritt);
            };
            Zeige(schritt);
        }

        Spieldaten Daten()
        {
            if (!Spieldaten.IstSpielordner(app.Spielordner))
                return null;
            string k = app.Spielordner + "|" + T.Deutsch;
            if (datenOrdner == k)
                return daten;
            try
            {
                daten = Spieldaten.Laden(app.Spielordner);
                datenOrdner = k;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
            {
                daten = null;
                app.Meldung(T.X("Die Spieldaten ließen sich nicht lesen: ", "The game's data could not be read: ") + e.Message, true);
            }
            return daten;
        }

        static void Beginne(string vorlage, Werte w = null, string o = null, bool? de = null)
        {
            var v = Bauer.Vorlage(vorlage);
            wahl = vorlage;
            werte = w ?? Bauer.Vorgaben(v);
            ordner = o;
            deutsch = de ?? T.Deutsch;
            schritt = 2;
            if (w == null)
                v.Anfang?.Invoke(werte);
            if (w == null && v.Felder.Any(f => f.Id == "taste"))
                werte["taste"] = Bauer.FreieTaste(werte["taste"], Bauer.Ziel, spielordner);
            if (w == null && ortVorgabe != null)
            {
                if (v.Felder.Any(f => f.Id == "ort"))
                    werte["ort"] = ortVorgabe;
                else if (v.Felder.FirstOrDefault(f => f.Id == "orte") is Feld l)
                {
                    var z = Bauer.NeueZeile(l);
                    z["ort"] = ortVorgabe;
                    werte.Liste("orte").Add(z);
                }
            }
        }

        public void Zeige(int n)
        {
            if (n > 1 && werte == null || n > 2 && ordner == null)
                n = 1;
            if (n > 2 && !Directory.Exists(ordner))
            {
                n = 2;
                app.Meldung(
                    T.X(
                        "Der Ordner dieses Mods ist nicht mehr da. Deine Eingaben sind noch da, du kannst ihn neu bauen.",
                        "The folder of this mod is gone. Your entries are still here, you can build it again."
                    ),
                    true
                );
            }
            schritt = n;
            vorschau.Stop();
            logUhr.Stop();
            log = null;
            formular = null;
            v = wahl == null ? null : Bauer.Vorlage(wahl);
            inhalt.Children.Clear();
            inhalt.RowDefinitions.Clear();
            inhalt.ColumnDefinitions.Clear();
            kopf.Children.Clear();
            var schritte = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(schritte, Dock.Right);
            kopf.Children.Add(schritte);
            string[] namen = { T.X("Vorlage", "Template"), T.X("Ausfüllen", "Fill in"), T.X("Fertig", "Done") };
            for (int i = 1; i <= 3; i++)
            {
                int ziel = i;
                bool hier = i == n,
                    geht = i < n;
                var kreis = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(13),
                    Background = BkTeile.Farbe(hier ? "Tuerkis" : "Tief"),
                    BorderBrush = BkTeile.Farbe(i <= n ? "Tuerkis" : "Linie"),
                    BorderThickness = new Thickness(1),
                    Child = new TextBlock
                    {
                        Text = i.ToString(),
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = BkTeile.Farbe(
                            hier ? "Tief"
                            : i < n ? "Tuerkis"
                            : "Leise"
                        ),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                };
                var z = BkTeile.Zeile(
                    kreis,
                    new TextBlock
                    {
                        Text = namen[i - 1],
                        FontSize = 15,
                        Margin = new Thickness(8, 0, 0, 0),
                        Foreground = BkTeile.Farbe(hier ? "Schrift" : "Leise"),
                        VerticalAlignment = VerticalAlignment.Center,
                    }
                );
                z.Margin = new Thickness(i > 1 ? 18 : 0, 0, 0, 0);
                z.Background = Brushes.Transparent;
                if (geht)
                {
                    z.Cursor = System.Windows.Input.Cursors.Hand;
                    z.ToolTip = T.X("Zurück zu diesem Schritt", "Back to this step");
                    z.MouseLeftButtonUp += (o, e) => Zeige(ziel);
                }
                schritte.Children.Add(z);
            }
            kopf.Children.Add(BkTeile.Text(n == 1 ? T.X("Mod-Baukasten", "Mod builder") : v.Titel, "Titel"));
            if (n == 1)
                Schritt1();
            else if (n == 2)
                Schritt2();
            else
                Schritt3();
        }

        Border KeinSpiel()
        {
            var t = BkTeile.Text(
                T.X(
                    "Ich brauche deinen Spielordner, um Kreaturen, Gegenstände und Texte zu finden. Du kannst trotzdem schon eine Vorlage ansehen.",
                    "I need your game folder to find creatures, items and texts. You can look at a template already, though."
                ),
                "Text"
            );
            var m = app.GetType().GetMethod("SpielordnerWaehlen", Type.EmptyTypes);
            var s = BkTeile.Stapel(t);
            if (m != null)
            {
                var k = BkTeile.Knopf(T.X("Spielordner auswählen", "Choose game folder"), () => m.Invoke(app, null), null, "ordner");
                k.HorizontalAlignment = HorizontalAlignment.Left;
                k.Margin = new Thickness(0, 10, 0, 0);
                s.Children.Add(k);
            }
            var b = BkTeile.Karte(s);
            b.BorderBrush = BkTeile.Farbe("Warnung");
            b.Margin = new Thickness(0, 0, 0, 16);
            return b;
        }

        static bool Angefangen()
        {
            string Abdruck(Werte w) =>
                string.Join(
                    "\n",
                    w.Einzeln.Where(p => p.Key != "taste" && !string.IsNullOrEmpty(p.Value))
                        .Select(p => p.Key + "=" + p.Value)
                        .Concat(
                            w.Listen.SelectMany(l =>
                                l.Value.Select(
                                    (z, i) =>
                                        l.Key
                                        + i
                                        + "="
                                        + string.Join("|", z.OrderBy(q => q.Key, StringComparer.Ordinal).Select(q => q.Key + ":" + q.Value))
                                )
                            )
                        )
                        .OrderBy(x => x, StringComparer.Ordinal)
                );
            var da = ordner == null ? Bauer.Vorgaben(Bauer.Vorlage(wahl)) : Bauer.Lies(ordner)?.Werte;
            if (ordner == null)
                Bauer.Vorlage(wahl).Anfang?.Invoke(da);
            return da == null || Abdruck(da) != Abdruck(werte);
        }

        void Schritt1()
        {
            var s = new StackPanel();
            inhalt.Children.Add(BkTeile.Rollen(s));
            if (!Spieldaten.IstSpielordner(app.Spielordner))
                s.Children.Add(KeinSpiel());
            if (ortVorgabe != null)
            {
                var h = BkTeile.Text(
                    T.X("Der Ort ", "The place ")
                        + ortVorgabe
                        + T.X(" ist gemerkt. Such dir aus, was dort hin soll.", " is remembered. Pick what should go there.")
                );
                h.Foreground = BkTeile.Farbe("Gut");
                h.Margin = new Thickness(0, 0, 0, 12);
                s.Children.Add(h);
            }
            if (werte != null && wahl != null && Angefangen())
            {
                var weiter = new DockPanel();
                var kn = BkTeile.Knopf(T.X("Weiter ausfüllen", "Go on filling in"), () => Zeige(2), null, "stift");
                DockPanel.SetDock(kn, Dock.Right);
                weiter.Children.Add(kn);
                var sym = BkTeile.Symbol(Bauer.Vorlage(wahl).Bild, 24, "Tuerkis");
                DockPanel.SetDock(sym, Dock.Left);
                weiter.Children.Add(sym);
                var name = BkTeile.Text(Bauer.Modname(v, werte));
                name.TextWrapping = TextWrapping.NoWrap;
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                var st = BkTeile.Stapel(
                    name,
                    BkTeile.Klein(
                        v.Titel
                            + T.X(
                                ", noch offen. Eine neue Vorlage verwirft, was du nicht gebaut hast.",
                                ", still open. A new template drops what you have not built."
                            )
                    )
                );
                st.Margin = new Thickness(14, 0, 12, 0);
                weiter.Children.Add(st);
                var karte = BkTeile.Karte(weiter, 12);
                karte.BorderBrush = BkTeile.Farbe("Tuerkis");
                karte.Margin = new Thickness(0, 0, 0, 16);
                s.Children.Add(karte);
            }
            s.Children.Add(
                BkTeile.Text(
                    T.X(
                        "Was möchtest du bauen? Alles lässt sich später ändern.",
                        "What would you like to build? You can change everything later."
                    ),
                    "LeiserText",
                    12
                )
            );
            var r = new BkRaster();
            foreach (var x in Vorlagen.Alle())
            {
                var y = x;
                var titel = BkTeile.Text(x.Titel, "Zwischentitel");
                titel.FontSize = 19;
                titel.Margin = new Thickness(0, 10, 0, 4);
                var b = new Button
                {
                    Content = BkTeile.Stapel(BkTeile.Zeile(BkTeile.Symbol(x.Bild, 30, "Tuerkis")), titel, BkTeile.Klein(x.Satz)),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Top,
                    Padding = new Thickness(16, 14, 16, 14),
                    Background = BkTeile.Farbe("Flaeche"),
                };
                System.Windows.Automation.AutomationProperties.SetName(b, x.Titel);
                b.Click += (o, e) =>
                {
                    Beginne(y.Id);
                    Zeige(2);
                };
                r.Children.Add(b);
            }
            s.Children.Add(r);
            var p = Bauer.Projekte(Bauer.Ziel);
            if (p.Count > 0)
            {
                var t = BkTeile.Text(T.X("Deine Mods", "Your mods"), "Zwischentitel");
                t.Margin = new Thickness(0, 26, 0, 10);
                s.Children.Add(t);
                foreach (var x in p)
                {
                    var y = x;
                    var g = new DockPanel();
                    var k1 = BkTeile.Knopf(
                        T.X("Ändern", "Edit"),
                        () =>
                        {
                            Beginne(y.Vorlage, y.Werte, y.Ordner, y.Deutsch);
                            Zeige(2);
                        },
                        null,
                        "stift"
                    );
                    var k2 = BkTeile.Knopf(
                        T.X("Testen", "Test"),
                        () =>
                        {
                            Beginne(y.Vorlage, y.Werte, y.Ordner, y.Deutsch);
                            Zeige(3);
                        },
                        null,
                        "starten"
                    );
                    k1.Margin = new Thickness(0, 0, 8, 0);
                    var rechts = BkTeile.Zeile(k1, k2);
                    DockPanel.SetDock(rechts, Dock.Right);
                    g.Children.Add(rechts);
                    var bild = BkTeile.Symbol(Bauer.Vorlage(x.Vorlage).Bild, 24, "Tuerkis");
                    DockPanel.SetDock(bild, Dock.Left);
                    g.Children.Add(bild);
                    var n = BkTeile.Text(x.Name);
                    n.TextWrapping = TextWrapping.NoWrap;
                    n.TextTrimming = TextTrimming.CharacterEllipsis;
                    var st = BkTeile.Stapel(n, BkTeile.Klein(Bauer.Vorlage(x.Vorlage).Titel + ", " + x.Zeit.ToString("g")));
                    st.Margin = new Thickness(14, 0, 12, 0);
                    st.VerticalAlignment = VerticalAlignment.Center;
                    g.Children.Add(st);
                    var b = BkTeile.Karte(g, 12);
                    b.Margin = new Thickness(0, 0, 0, 8);
                    s.Children.Add(b);
                }
            }
            var buch = Kochbuch();
            if (buch != null)
            {
                var k = BkTeile.Knopf(
                    T.X("Kochbuch öffnen", "Open the cookbook"),
                    () => BaukastenSeite.Oeffne(null, buch),
                    T.X(
                        "20 kurze Anleitungen zum Selbstschreiben, mit fertigem Code.",
                        "20 short guides for writing mods yourself, with finished code."
                    ),
                    "buch"
                );
                k.HorizontalAlignment = HorizontalAlignment.Left;
                k.Margin = new Thickness(0, 20, 0, 0);
                s.Children.Add(k);
            }
        }

        static string Kochbuch()
        {
            string o = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            for (int i = 0; i < 7 && o != null; i++, o = System.IO.Path.GetDirectoryName(o))
                foreach (var p in new[] { @"kochbuch\index.html", @"web\kochbuch\index.html" })
                {
                    string f = System.IO.Path.Combine(o, p);
                    if (File.Exists(f))
                        return f;
                }
            return null;
        }

        void Schritt2()
        {
            geprueft = false;
            inhalt.RowDefinitions.Add(new RowDefinition());
            inhalt.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            inhalt.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var spalte = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            inhalt.ColumnDefinitions.Add(spalte);
            var d = Daten();
            formular = new BkFormular(v, werte, d);
            formular.Geaendert += () =>
            {
                vorschau.Stop();
                vorschau.Start();
            };
            var links = BkTeile.Stapel(d == null ? KeinSpiel() : null, BkTeile.Text(v.Satz, "LeiserText", 18), formular);
            inhalt.Children.Add(BkTeile.Rollen(links));

            var rechts = new DockPanel { Margin = new Thickness(18, 0, 0, 0) };
            Grid.SetColumn(rechts, 1);
            reiter = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            var oben = new DockPanel();
            DockPanel.SetDock(oben, Dock.Top);
            rechts.Children.Add(oben);
            var sprache = new ComboBox
            {
                MinWidth = 124,
                MinHeight = 32,
                FontSize = 14,
                ToolTip = T.X("Sprache der Erklärungen im Code", "Language of the explanations in the code"),
            };
            sprache.Items.Add("Deutsch");
            sprache.Items.Add("English");
            sprache.SelectedIndex = deutsch ? 0 : 1;
            sprache.SelectionChanged += (o, e) =>
            {
                deutsch = sprache.SelectedIndex == 0;
                Vorschau();
            };
            DockPanel.SetDock(sprache, Dock.Right);
            sprache.Margin = new Thickness(8, 0, 0, 6);
            oben.Children.Add(sprache);
            oben.Children.Add(reiter);
            fehlt = BkTeile.Klein("", "Warnung");
            fehlt.Margin = new Thickness(2, 6, 0, 0);
            DockPanel.SetDock(fehlt, Dock.Bottom);
            rechts.Children.Add(fehlt);
            code = new RichTextBox
            {
                IsReadOnly = true,
                Background = BkTeile.Farbe("Tief"),
                Foreground = BkTeile.Farbe("Schrift"),
                BorderBrush = BkTeile.Farbe("Linie"),
                BorderThickness = new Thickness(1),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(8),
                IsUndoEnabled = false,
            };
            System.Windows.Automation.AutomationProperties.SetName(code, T.X("Der erzeugte Code", "The generated code"));
            code.Resources[SystemColors.ControlBrushKey] = BkTeile.Farbe("Tief");
            rechts.Children.Add(code);
            inhalt.Children.Add(rechts);

            var unten = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
            Grid.SetRow(unten, 1);
            Grid.SetColumnSpan(unten, 2);
            var fertig = BkTeile.Knopf(
                ordner == null ? T.X("Mod bauen", "Build mod") : T.X("Änderungen übernehmen", "Apply changes"),
                () => Baue(),
                null,
                null,
                true
            );
            fertig.MinWidth = 190;
            DockPanel.SetDock(fertig, Dock.Right);
            unten.Children.Add(fertig);
            var zurueck = BkTeile.Knopf(T.X("Andere Vorlage", "Other template"), () => Zeige(1));
            unten.Children.Add(zurueck);
            bool? gewollt = null;
            Button zeig = null;
            zeig = BkTeile.Knopf(
                T.X("Code ansehen", "Show code"),
                () =>
                {
                    gewollt = rechts.Visibility != Visibility.Visible;
                    Breite();
                },
                T.X("Zeigt den Code, der gerade entsteht.", "Shows the code that is being made.")
            );
            zeig.Margin = new Thickness(8, 0, 0, 0);
            void Breite()
            {
                bool auf = gewollt ?? inhalt.ActualWidth > 760;
                bool ganz = auf && inhalt.ActualWidth <= 760;
                rechts.Visibility = auf ? Visibility.Visible : Visibility.Collapsed;
                spalte.Width = auf ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
                inhalt.ColumnDefinitions[0].Width = ganz ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
                ((TextBlock)zeig.Content).Text = auf ? T.X("Code ausblenden", "Hide code") : T.X("Code ansehen", "Show code");
            }
            SizeChangedEventHandler h = (o, e) =>
            {
                if (inhalt.ColumnDefinitions.Contains(spalte))
                    Breite();
            };
            inhalt.SizeChanged += h;
            unten.Children.Add(zeig);
            inhalt.Children.Add(unten);
            Breite();
            datei = "main.lua";
            Vorschau();
        }

        bool fehltGemeldet;

        void Vorschau()
        {
            if (formular == null)
                return;
            Fertig f;
            List<Hinweis> h;
            var d = Daten();
            try
            {
                f = Bauer.Vorschau(v, werte, d, deutsch, ordner == null ? null : System.IO.Path.GetFileName(ordner), out h);
            }
            catch (Exception e)
                when (e is InvalidOperationException || e is FormatException || e is OverflowException || e is KeyNotFoundException)
            {
                fehlt.Text = e.Message;
                return;
            }
            if (fehltGemeldet && h.Count == 0)
            {
                fehltGemeldet = false;
                app.Meldung("");
            }
            gezeigt = f;
            if (!f.Dateien.ContainsKey(datei))
                datei = "main.lua";
            reiter.Children.Clear();
            foreach (var n in f.Dateien.Keys.OrderBy(k => k == "main.lua" ? 0 : 1))
            {
                var m = n;
                var b = new Button
                {
                    Content = n,
                    Padding = new Thickness(10, 4, 10, 4),
                    MinHeight = 32,
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 4, 0),
                    Foreground = BkTeile.Farbe(n == datei ? "Tuerkis" : "Leise"),
                    BorderBrush = BkTeile.Farbe(n == datei ? "Tuerkis" : "Linie"),
                };
                b.Click += (o, e) =>
                {
                    datei = m;
                    Vorschau();
                    code.ScrollToHome();
                };
                reiter.Children.Add(b);
            }
            double y = code.VerticalOffset,
                x = code.HorizontalOffset;
            string t = f.Dateien[datei];
            code.Document = new FlowDocument(BkTeile.Farbig(t, datei))
            {
                PageWidth = Math.Max(400, t.Split('\n').Max(z => z.Length) * 7.4 + 30),
                PagePadding = new Thickness(0),
            };
            code.ScrollToVerticalOffset(y);
            code.ScrollToHorizontalOffset(x);
            fehlt.Text =
                h.Count == 0
                    ? ""
                    : T.X("Hier stehen noch Beispielwerte. Es fehlt: ", "This still holds sample values. Missing: ")
                        + string.Join(", ", h.Select(q => FeldName(q.Feld)).Distinct());
            fehlt.Visibility = h.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            formular.Zeige(geprueft ? h : h.Where(q => Eingetippt(q.Feld)).ToList(), false);
        }

        string FeldName(string f)
        {
            var t = f.Split('#', '.');
            return v.AlleFelder().FirstOrDefault(x => x.Id == t[0])?.Name ?? t[0];
        }

        bool Eingetippt(string f)
        {
            var t = f.Split('#', '.');
            if (t.Length == 1)
                return werte[f] != "";
            return werte.Liste(t[0])[int.Parse(t[1]) - 1].TryGetValue(t[2], out var s) && s != "";
        }

        public bool Baue()
        {
            geprueft = true;
            var d = Daten();
            var h = Bauer.Pruefe(v, werte, d);
            formular?.Zeige(h, true);
            fehltGemeldet = h.Count > 0;
            if (h.Count > 0)
            {
                app.Meldung(T.X("Es fehlt noch etwas: ", "Something is missing: ") + h[0].Text, true);
                return false;
            }
            if (d == null && v.Id == "text")
            {
                app.Meldung(T.X("Für Textänderungen brauche ich deinen Spielordner.", "Changing texts needs your game folder."), true);
                return false;
            }
            try
            {
                string id =
                    ordner != null
                        ? System.IO.Path.GetFileName(ordner)
                        : Bauer.FreieKennung(Bauer.Ziel, Bauer.Modname(v, werte), app.Spielordner);
                var alt = ordner == null ? null : Bauer.Lies(ordner);
                if (
                    alt != null
                    && Bauer.VonHandGeaendert(alt)
                    && !app.Frage(
                        T.X("Eigene Änderungen gefunden", "Changes of your own found"),
                        T.X(
                            "Du hast an den Dateien dieses Mods selbst etwas geändert. Der Baukasten schreibt sie neu. Deine Fassung bleibt daneben liegen, mit der Endung .alt.",
                            "You changed files of this mod yourself. The builder writes them anew. Your version stays next to them, ending in .alt."
                        ),
                        T.X("Neu schreiben", "Write anew"),
                        T.X("Abbrechen", "Cancel")
                    )
                )
                    return false;
                var f = Bauer.Erzeuge(v, werte, d, deutsch, id);
                ordner = Bauer.Schreibe(Bauer.Ziel, v, werte, f, deutsch);
                app.Meldung("");
                Zeige(3);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                app.Meldung(T.X("Das Schreiben ging nicht: ", "Writing failed: ") + e.Message, true);
                return false;
            }
        }

        void Schritt3()
        {
            inhalt.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            inhalt.RowDefinitions.Add(new RowDefinition());
            string id = System.IO.Path.GetFileName(ordner);
            var s = new StackPanel();
            inhalt.Children.Add(s);
            var t = BkTeile.Text(
                T.X("„" + Bauer.Modname(v, werte) + "“ ist gebaut.", "“" + Bauer.Modname(v, werte) + "” is built."),
                "Zwischentitel",
                4
            );
            s.Children.Add(t);
            s.Children.Add(
                BkTeile.Text(
                    T.X(
                        "So probierst du ihn aus: ins Spiel kopieren, Spiel starten. ",
                        "To try it, copy it into the game and start the game. "
                    ) + v.Ergebnis,
                    "LeiserText",
                    14
                )
            );
            var k = new WrapPanel();
            void K(string text, Action tu, string hinweis, string symbol, bool haupt = false)
            {
                var b = BkTeile.Knopf(text, () => Sicher(tu), hinweis, symbol, haupt);
                b.Margin = new Thickness(0, 0, 10, 10);
                k.Children.Add(b);
            }
            K(
                T.X("Ins Spiel kopieren", "Copy into the game"),
                Kopiere,
                T.X("Legt den Mod in den Ordner mods deines Spiels.", "Puts the mod into the folder mods of your game."),
                "kopieren",
                true
            );
            K(
                T.X("Spiel starten", "Start the game"),
                Starte,
                T.X("Kopiert den Mod und startet Sacred Gold.", "Copies the mod and starts Sacred Gold."),
                "starten"
            );
            K(
                T.X("Log anzeigen", "Show log"),
                () =>
                {
                    LogLesen(true);
                    app.Meldung(T.X("Log neu gelesen.", "Log read again."));
                },
                T.X("Liest, was das Spiel über diesen Mod aufgeschrieben hat.", "Reads what the game wrote about this mod."),
                "log"
            );
            K(
                T.X("Als ZIP packen", "Pack as ZIP"),
                Packe,
                T.X(
                    "Zum Weitergeben. Wer sie bekommt, entpackt sie in den Spielordner.",
                    "To pass it on. Whoever gets it extracts it into the game folder."
                ),
                "zip"
            );
            K(T.X("Ordner öffnen", "Open folder"), () => BaukastenSeite.Oeffne(null, ordner), ordner, "ordner");
            s.Children.Add(k);
            stand = BkTeile.Klein("");
            stand.Margin = new Thickness(0, 0, 0, 12);
            s.Children.Add(stand);
            Stand();

            var kasten = new DockPanel();
            Grid.SetRow(kasten, 1);
            var zeile = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(zeile, Dock.Top);
            kasten.Children.Add(zeile);
            var unten = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 14, 0, 0) };
            DockPanel.SetDock(unten, Dock.Bottom);
            kasten.Children.Add(unten);
            var aendern = BkTeile.Knopf(T.X("Mod ändern", "Change the mod"), () => Zeige(2), null, "stift");
            unten.Children.Add(aendern);
            var neu = BkTeile.Knopf(
                T.X("Neuen Mod bauen", "Build another mod"),
                () =>
                {
                    ordner = null;
                    werte = null;
                    wahl = null;
                    ortVorgabe = null;
                    Zeige(1);
                },
                null,
                "plus"
            );
            neu.Margin = new Thickness(8, 0, 0, 0);
            unten.Children.Add(neu);
            var lt = BkTeile.Text(T.X("Was das Spiel dazu sagt", "What the game says about it"), "Zwischentitel");
            lt.FontSize = 18;
            zeile.Children.Add(lt);
            logKopf = BkTeile.Klein("");
            logKopf.HorizontalAlignment = HorizontalAlignment.Right;
            logKopf.VerticalAlignment = VerticalAlignment.Bottom;
            zeile.Children.Add(logKopf);
            log = new StackPanel();
            var r = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = log,
                Focusable = false,
            };
            kasten.Children.Add(
                new Border
                {
                    Background = BkTeile.Farbe("Tief"),
                    BorderBrush = BkTeile.Farbe("Linie"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(14, 10, 6, 10),
                    Child = r,
                }
            );
            inhalt.Children.Add(kasten);
            LogLesen(true);
            if (IsLoaded)
                logUhr.Start();
        }

        void Sicher(Action tu)
        {
            if (!Directory.Exists(ordner))
            {
                Zeige(3);
                return;
            }
            try
            {
                tu();
            }
            catch (Exception e)
                when (e is IOException
                    || e is UnauthorizedAccessException
                    || e is InvalidOperationException
                    || e is System.ComponentModel.Win32Exception
                    || e is InvalidDataException
                )
            {
                app.Meldung(e.Message, true);
            }
        }

        string BrauchtSpiel() =>
            Spieldaten.IstSpielordner(app.Spielordner)
                ? app.Spielordner
                : throw new InvalidOperationException(T.X("Wähle zuerst deinen Spielordner.", "Choose your game folder first."));

        void Stand()
        {
            string id = System.IO.Path.GetFileName(ordner),
                o = app.Spielordner,
                t;
            string farbe = "Leise";
            string ziel = o == null ? null : System.IO.Path.Combine(o, "mods", id);
            if (!Spieldaten.IstSpielordner(o))
            {
                t = T.X("Es ist kein Spielordner gewählt.", "No game folder is chosen.");
                farbe = "Warnung";
            }
            else if (!Spiel.HatGear(o))
            {
                t = T.X(
                    "In deinem Spielordner fehlt Sacred Gear (SacredGear.dll). Ohne das lädt das Spiel keine Mods.",
                    "Your game folder lacks Sacred Gear (SacredGear.dll). Without it the game loads no mods."
                );
                farbe = "Warnung";
            }
            else if (!Directory.Exists(ziel))
                t = T.X("Der Mod ist noch nicht im Spiel.", "The mod is not in the game yet.");
            else if (!Gleich(ordner, ziel))
            {
                t = T.X(
                    "Im Spiel liegt noch eine ältere Fassung. Kopiere den Mod noch einmal.",
                    "The game still has an older version. Copy the mod again."
                );
                farbe = "Warnung";
            }
            else if (Spiel.Eingeschaltet(o, id) == false)
            {
                t = T.X(
                    "Der Mod liegt im Spiel, ist dort aber ausgeschaltet. Drück im Spiel F11 und schalte ihn ein.",
                    "The mod is in the game but switched off there. Press F11 in the game and switch it on."
                );
                farbe = "Warnung";
            }
            else if (Spiel.ErsterStart(o))
                t = T.X(
                    "Der Mod liegt im Spiel. Beim allerersten Start sind neue Mods aus: Drück dann F11 und schalte ihn ein.",
                    "The mod is in the game. On the very first start new mods are off: press F11 then and switch it on."
                );
            else
            {
                t = T.X(
                    "Der Mod liegt im Spiel. Läuft es schon, schalte ihn mit F11 aus und wieder ein, dann lädt es ihn neu.",
                    "The mod is in the game. If the game is running already, switch the mod off and on with F11 to reload it."
                );
                farbe = "Gut";
            }
            stand.Text = t;
            stand.Foreground = BkTeile.Farbe(farbe);
        }

        static bool Gleich(string a, string b) =>
            Directory
                .GetFiles(a)
                .Where(f => f.EndsWith(".lua") || f.EndsWith(".rml") || f.EndsWith(".txt"))
                .All(f =>
                {
                    string g = System.IO.Path.Combine(b, System.IO.Path.GetFileName(f));
                    return File.Exists(g) && File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(g));
                });

        public void Kopiere()
        {
            Spiel.Kopiere(ordner, BrauchtSpiel());
            Stand();
            app.Meldung(T.X("Kopiert nach mods\\", "Copied to mods\\") + System.IO.Path.GetFileName(ordner));
        }

        public void Starte()
        {
            string o = BrauchtSpiel();
            Spiel.Kopiere(ordner, o);
            Stand();
            Spiel.Starte(o);
            app.Meldung(
                T.X(
                    "Das Spiel startet. Unten erscheint gleich, was es über deinen Mod sagt.",
                    "The game is starting. What it says about your mod appears below in a moment."
                )
            );
        }

        public void Packe()
        {
            string z = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Bauer.Ziel.TrimEnd('\\')), "ZIP");
            Directory.CreateDirectory(z);
            z = System.IO.Path.Combine(z, System.IO.Path.GetFileName(ordner) + ".zip");
            Spiel.Packe(ordner, z, deutsch);
            app.Meldung(T.X("Gepackt: ", "Packed: ") + z);
            BaukastenSeite.Oeffne(
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                "/select,\"" + z + "\""
            );
        }

        void LogLesen(bool immer)
        {
            if (log == null)
                return;
            string o = app.Spielordner;
            var f = o == null ? null : new FileInfo(Protokoll.Pfad(o));
            if (f == null || !f.Exists)
            {
                log.Children.Clear();
                logKopf.Text = "";
                log.Children.Add(
                    BkTeile.Text(
                        T.X(
                            "Noch kein Log da. Es entsteht, sobald das Spiel mit Sacred Gear startet.",
                            "No log yet. It appears once the game runs with Sacred Gear."
                        ),
                        "LeiserText"
                    )
                );
                return;
            }
            if (!immer && f.LastWriteTimeUtc == logZeit && f.Length == logGroesse)
                return;
            logZeit = f.LastWriteTimeUtc;
            logGroesse = f.Length;
            string id = System.IO.Path.GetFileName(ordner);
            List<Logzeile> l;
            try
            {
                l = Protokoll.Lies(f.FullName, id, System.IO.Path.Combine(o, "mods", id));
            }
            catch (IOException)
            {
                return;
            }
            log.Children.Clear();
            logKopf.Text = T.X("Log vom ", "Log of ") + f.LastWriteTime.ToString("g");
            int schlecht = l.Count(x => x.Art == Meldungsart.Fehler);
            if (l.Count == 0)
            {
                log.Children.Add(
                    BkTeile.Text(
                        T.X(
                            "Im letzten Log steht nichts über diesen Mod. Kopiere ihn ins Spiel und starte es.",
                            "The last log does not mention this mod. Copy it into the game and start it."
                        ),
                        "LeiserText"
                    )
                );
                return;
            }
            if (schlecht == 0)
            {
                var g = BkTeile.Klein(T.X("Keine Fehler.", "No errors."), "Gut");
                g.Margin = new Thickness(0, 0, 0, 8);
                log.Children.Add(g);
            }
            foreach (var x in l.Skip(Math.Max(0, l.Count - 200)))
            {
                var g = new Grid { Margin = new Thickness(0, 0, 8, 6) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.Children.Add(BkTeile.Klein(x.Zeit));
                var farbe =
                    x.Art == Meldungsart.Fehler ? "Warnung"
                    : x.Art == Meldungsart.Gut ? "Gut"
                    : "Schrift";
                var st = new StackPanel();
                Grid.SetColumn(st, 1);
                g.Children.Add(st);
                if (x.Erklaerung != null)
                {
                    var e = BkTeile.Text(x.Erklaerung);
                    e.Foreground = BkTeile.Farbe(farbe);
                    st.Children.Add(e);
                }
                if (x.Zeile > 0)
                {
                    var c = new TextBlock
                    {
                        Text =
                            x.Datei
                            + T.X(", Zeile ", ", line ")
                            + x.Zeile
                            + (!string.IsNullOrEmpty(x.Codezeile) ? ":  " + x.Codezeile : ""),
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 13,
                        Foreground = BkTeile.Farbe("Schrift"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 3, 0, 3),
                    };
                    st.Children.Add(c);
                }
                st.Children.Add(
                    x.Erklaerung != null
                        ? BkTeile.Klein(x.Text + (x.Anzahl > 1 ? "  (" + x.Anzahl + "×)" : ""))
                        : new TextBlock
                        {
                            Text = x.Text + (x.Anzahl > 1 ? "  (" + x.Anzahl + "×)" : ""),
                            FontSize = 14,
                            Foreground = BkTeile.Farbe(farbe),
                            TextWrapping = TextWrapping.Wrap,
                        }
                );
                log.Children.Add(g);
            }
        }

        public static void Zuruecksetzen()
        {
            wahl = null;
            werte = null;
            ordner = null;
            ortVorgabe = null;
            schritt = 1;
            datenOrdner = null;
            daten = null;
        }

        public static Werte Eingaben => werte;
        public static string Modordner => ordner;

        public void Beginnen(string vorlage)
        {
            Beginne(vorlage);
            Zeige(2);
        }

        public void Neuzeichnen() => Zeige(schritt);
    }
}
