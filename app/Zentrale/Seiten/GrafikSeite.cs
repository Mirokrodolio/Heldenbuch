using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Grafikwahl;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class GrafikSeite : ISeite
    {
        public GrafikSeite()
        {
            if (Application.Current != null && !Application.Current.Resources.Contains("S.grafik"))
            {
                var g = Geometry.Parse("M3,4.5 H21 V16.5 H3 Z M9,20 H15 M12,16.5 V20 M6,13.5 L9.5,9.5 L12,12 L14.5,8.5 L18,13.5");
                g.Freeze();
                Application.Current.Resources["S.grafik"] = g;
            }
        }

        public string Id => "grafik";
        public int Reihenfolge => 25;
        public string Titel => T.X("Grafik", "Graphics");
        public string Untertitel =>
            T.X(
                "Original, scharf mit SacredBild oder neu gemalt mit Sacra Ancaria. Du kannst jederzeit wechseln.",
                "Original, sharp with SacredBild or repainted with Sacra Ancaria. You can switch at any time."
            );

        public FrameworkElement Erzeugen(IApp app) => new GrafikAnsicht((IAppMehr)app);
    }

    public sealed class GrafikAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly StackPanel s = new StackPanel(),
            unten = new StackPanel();
        readonly Kartenreihe karten = new Kartenreihe { Mindestbreite = 196, HoechstensSpalten = 3 };
        readonly ScrollViewer rolle;
        readonly DispatcherTimer takt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        Bildlage lage;
        Bildart gewaehlt;
        bool selbst,
            arbeitet;
        SacraLauf lauf;
        static SacraAusgabe neueste;
        static DateTime gefragt;
        static string netzfehler;
        ProgressBar balken;
        TextBlock prozent,
            wie,
            kartenstand;
        BildEinstellungen vorher;
        string vorherOrdner;

        public GrafikAnsicht(IAppMehr app)
        {
            this.app = app;
            rolle = Bau.Rollen(s);
            Children.Add(rolle);
            if (app.Uebergabe is string u && Enum.TryParse(u, true, out Bildart z))
            {
                gewaehlt = z;
                selbst = true;
            }
            rolle.SizeChanged += (o, e) => Hoehe();
            app.SpielordnerGeaendert += () =>
            {
                selbst = false;
                vorher = null;
                Neu();
            };
            app.InfoGeaendert += () =>
            {
                if (IsLoaded)
                    Neu();
            };
            bool erstes = true;
            Loaded += (o, e) =>
            {
                if (!erstes)
                    Neu();
                erstes = false;
                takt.Start();
                Netz();
            };
            Unloaded += (o, e) => takt.Stop();
            takt.Tick += (o, e) => Tick();
            Neu();
        }

        void Hoehe()
        {
            double v = rolle.ActualHeight;
            if (v < 50)
                return;
            var h = Math.Max(278, Math.Min(v * 0.56, 460));
            if (Math.Abs(h - karten.Hoehe) > 0.5)
            {
                karten.Hoehe = h;
                karten.InvalidateMeasure();
            }
        }

        void Neu()
        {
            var o = app.Spielordner;
            s.Children.Clear();
            karten.Children.Clear();
            unten.Children.Clear();
            balken = null;
            prozent = wie = kartenstand = null;
            var los = Bau.Knopf(
                T.X("Zum Spielen", "Go and play"),
                () => app.Zeige("start"),
                T.X("Öffnet die Seite Spielen.", "Opens the Play page."),
                "spielen"
            );
            s.Children.Add(
                Bau.Kopf(
                    T.X("Wie soll Sacred aussehen?", "How should Sacred look?"),
                    T.X(
                        "Du kannst jederzeit wechseln. Deine Spielstände bleiben, wie sie sind.",
                        "You can switch at any time. Your saves stay as they are."
                    ),
                    los
                )
            );
            if (o == null)
            {
                s.Children.Add(
                    Kasten(
                        T.X("Zeig mir zuerst, wo Sacred Gold liegt.", "First show me where Sacred Gold is."),
                        T.X("Spielordner suchen", "Find game folder"),
                        app.SpielordnerWaehlen
                    )
                );
                return;
            }
            lage = Umschalter.Lesen(o);
            lauf = SacraLauf.Von(o);
            if (vorherOrdner != o)
            {
                vorher = null;
                vorherOrdner = o;
            }
            if (!selbst)
                gewaehlt = lauf != null || lage.Sacra.Halb ? Bildart.SacraAncaria : lage.Aktiv ?? Bildart.SacredBild;
            if (app.Info?.Laeuft == true)
                s.Children.Add(
                    Kasten(
                        T.X(
                            "Sacred läuft gerade. Wechseln geht erst, wenn du es beendet hast.",
                            "Sacred is running. You can switch after you have quit it."
                        ),
                        null,
                        null
                    )
                );
            if (lage.Unterbrochen != null && lage.Sacra.Eingebaut)
            {
                var ziel = lage.Unterbrochen.Value;
                s.Children.Add(
                    Kasten(
                        T.X("Der letzte Wechsel wurde unterbrochen.", "The last switch was interrupted."),
                        T.X("Zu Ende bringen", "Finish it"),
                        () => Wechseln(ziel)
                    )
                );
            }
            if (lage.Fremd != null)
                s.Children.Add(
                    Kasten(
                        T.X("Im Spielordner steckt eine andere Grafik-Datei: ", "The game folder has another graphics file: ")
                            + lage.Fremd
                            + T.X(
                                ". Ich fasse sie nicht an. Entfern sie mit dem Programm, das sie eingebaut hat, dann kannst du hier wechseln.",
                                ". I do not touch it. Remove it with the program that installed it, then you can switch here."
                            ),
                        null,
                        null
                    )
                );
            foreach (Bildart b in Enum.GetValues(typeof(Bildart)))
                karten.Children.Add(Karte(b));
            s.Children.Add(karten);
            s.Children.Add(unten);
            if (gewaehlt == Bildart.Original)
                Original();
            else if (gewaehlt == Bildart.SacredBild)
                Bild(o);
            else
                Sacra(o);
            Hoehe();
        }

        static string Heisst(Bildart b) =>
            b == Bildart.Original ? "Original"
            : b == Bildart.SacredBild ? "SacredBild"
            : "Sacra Ancaria";

        bool Frei =>
            !arbeitet
            && app.Info?.Laeuft != true
            && lage.Fremd == null
            && !(lauf?.Laeuft == true)
            && lage.Sacra.Phase != "switching"
            && lage.Sacra.Phase != "removing"
            && !lage.Sacra.Unlesbar
            && !lage.Sacra.VonHand;
        bool Aelter => neueste != null && lage.Sacra.Eingebaut && ModListe.Vergleiche(neueste.Version, lage.Sacra.Version) > 0;

        FrameworkElement Karte(Bildart b)
        {
            var o = app.Spielordner;
            bool aktiv = lage.Aktiv == b,
                wahl = gewaehlt == b;
            var g = new Grid { ClipToBounds = true };
            Brush pinsel =
                b == Bildart.Original ? Bilder.Karte(o, 0)
                : b == Bildart.SacredBild ? Bilder.Karte(o, 2)
                : Vorschau();
            g.Children.Add(new Rectangle { Fill = pinsel });
            var v = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            foreach (var x in new[] { new[] { 0x60, 0 }, new[] { 0, 18 }, new[] { 0, 24 }, new[] { 0xD0, 54 }, new[] { 0xF7, 76 } })
                v.GradientStops.Add(new GradientStop(Color.FromArgb((byte)x[0], 3, 14, 14), x[1] / 100.0));
            g.Children.Add(new Rectangle { Fill = v });
            var titel = Bau.Text(Heisst(b), "Titel", 4);
            titel.FontSize = 25;
            titel.Margin = new Thickness(0, 0, 0, 3);
            var satz = Bau.Text(
                b == Bildart.Original
                        ? T.X(
                            "Wie 2004, mit fester Auflösung und groben Pixeln. Mit Mods.",
                            "As in 2004, with a fixed resolution and coarse pixels. With mods."
                        )
                    : b == Bildart.SacredBild
                        ? T.X(
                            "Dieselben Bilder, scharf in jeder Auflösung. Dazu laufen alle Gear-Mods.",
                            "The same pictures, sharp at any resolution. All Gear mods run with it."
                        )
                    : T.X(
                        "Neu gemalte Welt mit Licht, Tag und Nacht. Von Bardur, noch eine Beta.",
                        "A repainted world with light, day and night. By Bardur, still a beta."
                    ),
                "Text",
                6
            );
            satz.FontSize = 14;
            var st = Bau.Text(Stand(b), "Text");
            st.FontSize = 13.5;
            st.Foreground = Bau.Farbe(aktiv ? "Gut" : "Leise");
            if (b == Bildart.SacraAncaria)
                kartenstand = st;
            var knopf = Hauptknopf(b, aktiv);
            if (knopf != null)
            {
                knopf.HorizontalAlignment = HorizontalAlignment.Left;
                knopf.Margin = new Thickness(0, 11, 0, 0);
                knopf.Padding = new Thickness(16, 8, 16, 9);
            }
            var u = Bau.Stapel(titel, satz, st, knopf);
            u.VerticalAlignment = VerticalAlignment.Bottom;
            u.Margin = new Thickness(16, 0, 14, 16);
            g.Children.Add(u);
            if (aktiv)
            {
                var c = Bau.Chip(T.X("Aktiv", "Active"), "Schrift", "Gut");
                c.Background = Bau.Farbe("Glas");
                c.HorizontalAlignment = HorizontalAlignment.Left;
                c.VerticalAlignment = VerticalAlignment.Top;
                c.Margin = new Thickness(12);
                g.Children.Add(c);
            }
            var mehr = Bau.Knopf(
                "",
                () => Waehlen(b),
                b == Bildart.SacredBild
                    ? T.X("Zeigt die Einstellungen von SacredBild.", "Shows the settings of SacredBild.")
                    : T.X("Zeigt unten mehr dazu.", "Shows more about it below.")
            );
            mehr.Content = Bau.Symbol(b == Bildart.SacredBild ? "stift" : "hilfe", 17);
            System.Windows.Automation.AutomationProperties.SetName(mehr, T.X("Mehr zu ", "More about ") + Heisst(b));
            mehr.Padding = new Thickness(8);
            mehr.HorizontalAlignment = HorizontalAlignment.Right;
            mehr.VerticalAlignment = VerticalAlignment.Top;
            mehr.Margin = new Thickness(10);
            g.Children.Add(mehr);
            var rand = Bau.Farbe(
                aktiv ? "Gold"
                : wahl ? "Tuerkis"
                : "Linie"
            );
            var r = new Border
            {
                BorderBrush = rand,
                BorderThickness = new Thickness(1),
                Child = g,
                Background = Bau.Farbe("Tief"),
                SnapsToDevicePixels = true,
                Cursor = System.Windows.Input.Cursors.Hand,
            }.Mit(satz.Text);
            r.MouseEnter += (x, e) => r.BorderBrush = Bau.Farbe("GoldHell");
            r.MouseLeave += (x, e) => r.BorderBrush = rand;
            r.MouseLeftButtonUp += (x, e) =>
            {
                if (!e.Handled)
                    Waehlen(b);
            };
            return r;
        }

        void Waehlen(Bildart b)
        {
            gewaehlt = b;
            selbst = true;
            Neu();
        }

        static BitmapSource vorschau;

        static Brush Vorschau()
        {
            if (vorschau == null)
                try
                {
                    var p = SacraQuelle.Vorschau(false);
                    if (p != null)
                    {
                        var i = new BitmapImage();
                        i.BeginInit();
                        i.CacheOption = BitmapCacheOption.OnLoad;
                        i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                        i.DecodePixelWidth = 1200;
                        i.UriSource = new Uri(p);
                        i.EndInit();
                        i.Freeze();
                        vorschau = i;
                    }
                }
                catch (Exception e)
                    when (e is IOException
                        || e is NotSupportedException
                        || e is FileFormatException
                        || e is UnauthorizedAccessException
                        || e is System.Runtime.InteropServices.COMException
                        || e is ArgumentException
                        || e is OverflowException
                    ) { }
            if (vorschau != null)
            {
                var q = new ImageBrush(vorschau)
                {
                    Stretch = Stretch.UniformToFill,
                    AlignmentX = AlignmentX.Center,
                    AlignmentY = AlignmentY.Top,
                    ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
                    Viewbox = new Rect(0.06, 0, 0.9, 0.86),
                };
                q.Freeze();
                return q;
            }
            return Eigenes();
        }

        static Brush Eigenes()
        {
            Brush V(params object[] f)
            {
                var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                for (int i = 0; i < f.Length; i += 2)
                    g.GradientStops.Add(
                        new GradientStop((Color)ColorConverter.ConvertFromString((string)f[i]), Convert.ToDouble(f[i + 1]))
                    );
                return g;
            }
            var d = new DrawingGroup();
            void F(Brush b, string pfad) => d.Children.Add(new GeometryDrawing(b, null, Geometry.Parse(pfad)));
            F(V("#16264F", 0, "#4A3A63", 0.34, "#B4683A", 0.6, "#2A2A30", 1), "M0,0 H300 V400 H0 Z");
            d.Children.Add(
                new GeometryDrawing(
                    new RadialGradientBrush(Color.FromArgb(0x70, 0xF3, 0xE3, 0xC2), Color.FromArgb(0, 0xF3, 0xE3, 0xC2)),
                    null,
                    new EllipseGeometry(new Point(76, 66), 62, 62)
                )
            );
            d.Children.Add(
                new GeometryDrawing(
                    new SolidColorBrush(Color.FromRgb(0xF6, 0xEA, 0xCF)),
                    null,
                    new EllipseGeometry(new Point(76, 66), 19, 19)
                )
            );
            F(V("#3B2F4C", 0, "#1E2430", 1), "M0,190 L52,138 L84,164 L138,112 L186,158 L226,130 L300,186 V400 H0 Z");
            F(V("#17262C", 0, "#0A1719", 1), "M0,214 C50,196 92,208 140,200 C196,190 248,204 300,196 V400 H0 Z");
            F(
                new SolidColorBrush(Color.FromRgb(0x0B, 0x16, 0x1A)),
                "M112,212 V184 L132,166 L152,184 V212 Z M158,212 V176 L170,150 L182,176 V212 Z M188,212 V190 L210,172 L232,190 V212 Z M62,216 V196 L80,180 L98,196 V216 Z"
            );
            F(
                new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x6B)),
                "M120,190 H127 V199 H120 Z M137,190 H144 V199 H137 Z M167,178 H173 V188 H167 Z M197,195 H204 V203 H197 Z M216,195 H223 V203 H216 Z M76,200 H83 V208 H76 Z"
            );
            var p = new DrawingBrush(d) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top };
            p.Freeze();
            return p;
        }

        string Stand(Bildart b)
        {
            if (b == Bildart.Original)
                return lage.Aktiv == b ? T.X("So spielst du gerade", "You are playing like this") : T.X("Immer bereit", "Always ready");
            if (b == Bildart.SacredBild)
                return (
                        lage.Aktiv == b ? T.X("So spielst du gerade", "You are playing like this")
                        : lage.SacredBildDa ? T.X("Liegt bereit", "Ready")
                        : T.X("Nicht eingebaut", "Not installed")
                    ) + (lage.SacredBildDa && lage.SacredBildVersion.Length > 0 ? ", " + lage.SacredBildVersion : "");
            if (lauf?.Laeuft == true)
                return Prozent();
            if (lage.Sacra.Eingebaut)
                return lage.SacraFehlt
                    ? T.X("Dateien fehlen", "Files are missing")
                    : (lage.Aktiv == b ? T.X("So spielst du gerade", "You are playing like this") : T.X("Liegt bereit", "Ready"))
                        + ", "
                        + lage.Sacra.Version
                        + (Aelter ? T.X(", neu: ", ", new: ") + neueste.Version : "");
            if (lage.Sacra.Halb)
                return T.X("Halb eingebaut", "Half installed");
            if (lage.Sacra.Da)
                return T.X("Von Hand eingebaut", "Put in by hand");
            return T.X("Nicht eingebaut, rund 12 GB", "Not installed, about 12 GB");
        }

        string Prozent() =>
            lauf.Befehl == LaufBefehl.Entfernen
                ? T.X("Wird entfernt …", "Being removed …")
                : (lauf.Anteil * 100).ToString("0") + T.X(" % fertig", "% done");

        Button Hauptknopf(Bildart b, bool aktiv)
        {
            Button K(string t, Action tu, string h, bool frei, string stil = "Hauptknopf")
            {
                var k = Bau.Knopf(t, tu, h, null, stil);
                k.IsEnabled = frei;
                return k;
            }
            if (b == Bildart.SacraAncaria)
            {
                if (lauf?.Laeuft == true)
                    return lauf.Befehl == LaufBefehl.Entfernen
                        ? null
                        : K(
                            T.X("Anhalten", "Stop"),
                            Anhalten,
                            T.X(
                                "Hält das Laden an. Du kannst später genau dort weitermachen.",
                                "Stops the download. You can go on from there later."
                            ),
                            true,
                            null
                        );
                if (lage.Sacra.Unlesbar || lage.Sacra.VonHand)
                    return null;
                bool ruhe = !arbeitet && app.Info?.Laeuft != true && lage.Fremd == null;
                if (lage.Sacra.Halb)
                    return lage.Sacra.Phase == "removing"
                        ? K(T.X("Fertig entfernen", "Finish removing"), Entfernen, null, ruhe)
                        : K(
                            T.X("Fortsetzen", "Continue"),
                            () => Einbauen(LaufBefehl.Einbauen),
                            T.X("Macht da weiter, wo der Einrichter aufgehört hat.", "Goes on where the installer stopped."),
                            ruhe
                        );
                if (!lage.Sacra.Eingebaut)
                    return K(
                        T.X("Einbauen …", "Install …"),
                        () => Einbauen(LaufBefehl.Einbauen),
                        T.X("Zeigt erst, was passiert, und fragt dich dann.", "First shows what will happen, then asks you."),
                        ruhe
                    );
                if (lage.SacraFehlt)
                    return K(
                        T.X("Reparieren", "Repair"),
                        () => Einbauen(LaufBefehl.Reparieren),
                        T.X("Prüft alle Dateien und holt fehlende zurück.", "Checks all files and brings missing ones back."),
                        ruhe
                    );
                if (Aelter && aktiv)
                    return K(
                        T.X("Auf ", "Update to ") + neueste.Version + T.X(" bringen", ""),
                        () => Einbauen(LaufBefehl.Aktualisieren),
                        T.X("Lädt nur, was sich geändert hat.", "Downloads only what changed."),
                        ruhe
                    );
            }
            if (aktiv && lage.Unterbrochen == null)
                return null;
            if (b == Bildart.SacredBild && !lage.SacredBildDa)
                return lage.Fremd != null
                    ? null
                    : K(
                        T.X("Projektseite öffnen", "Open project page"),
                        () => app.Oeffnen(ModTexte.Bild),
                        T.X(
                            "SacredBild ist hier noch nicht eingebaut. Dort bekommst du es.",
                            "SacredBild is not installed here yet. You get it there."
                        ),
                        true,
                        null
                    );
            return K(
                T.X(Heisst(b) + " nehmen", "Use " + Heisst(b)),
                () => Wechseln(b),
                b == Bildart.Original
                    ? T.X("Legt SacredBild zur Seite. Ein Klick holt es zurück.", "Puts SacredBild aside. One click brings it back.")
                    : T.X("Stellt das Spiel darauf um. Das dauert nur einen Moment.", "Switches the game to it. This takes only a moment."),
                Frei
            );
        }

        void Original()
        {
            unten.Children.Add(
                Feld(
                    T.X("Original", "Original"),
                    Bau.Text(
                        T.X(
                            "So sah Sacred 2004 aus, mit 1024 x 768 Bildpunkten. Deine Mods laufen auch hier.\n\nSacredBild wird nur zur Seite gelegt (Ordner Ancaria-Grafik im Spielordner). Seine Einstellungen bleiben. Zickt das Original auf deinem PC, klick einfach wieder auf SacredBild.",
                            "This is how Sacred looked in 2004, at 1024 x 768 pixels. Your mods run here too.\n\nSacredBild is only put aside (folder Ancaria-Grafik in the game folder). Its settings stay. If the original causes trouble on your PC, just click SacredBild again."
                        ),
                        "LeiserText"
                    )
                )
            );
        }

        void Bild(string o)
        {
            if (!lage.SacredBildDa)
            {
                unten.Children.Add(
                    Feld(
                        "SacredBild",
                        Bau.Text(
                            T.X(
                                "SacredBild von kirides zeigt Sacred scharf und in jeder Auflösung, im Fenster oder im Vollbild. Sacred Gear und damit alle Gear-Mods brauchen es. Hier ist es noch nicht eingebaut.",
                                "SacredBild by kirides shows Sacred sharp and at any resolution, in a window or full screen. Sacred Gear and so all Gear mods need it. It is not installed here yet."
                            ),
                            "LeiserText"
                        )
                    )
                );
                return;
            }
            if (lage.Sacra.Eingebaut && lage.Aktiv != Bildart.SacredBild)
            {
                unten.Children.Add(
                    Feld(
                        T.X("Einstellungen von SacredBild", "Settings of SacredBild"),
                        Bau.Text(
                            lage.Aktiv == Bildart.SacraAncaria
                                ? T.X(
                                    "Gerade ist Sacra Ancaria an. Auflösung, Fenster, Schärfe und Licht stellst du dort im Spiel unter Optionen ein. Deine Einstellungen für SacredBild sind aufgehoben und gelten wieder, sobald du SacredBild nimmst.",
                                    "Sacra Ancaria is on right now. You set resolution, window, sharpness and light in the game's options. Your settings for SacredBild are kept and apply again as soon as you choose SacredBild."
                                )
                                : T.X(
                                    "Nimm zuerst SacredBild, dann kannst du es hier einstellen.",
                                    "Choose SacredBild first, then you can set it up here."
                                ),
                            "LeiserText"
                        )
                    )
                );
                return;
            }
            BildEinstellungen e;
            try
            {
                e = BildEinstellungen.Lesen(o);
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException)
            {
                unten.Children.Add(
                    Kasten(
                        T.X("SacredBild.ini lässt sich gerade nicht lesen: ", "SacredBild.ini cannot be read right now: ") + x.Message,
                        T.X("Noch einmal versuchen", "Try again"),
                        Neu
                    )
                );
                return;
            }
            if (vorher == null)
                vorher = e;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            int nr = 0;
            bool darf = app.Info?.Laeuft != true && !arbeitet;
            void Setze(Action<BildEinstellungen> tu)
            {
                try
                {
                    BildEinstellungen.Aendern(o, tu);
                    app.Meldung(T.X("Gespeichert. Gilt ab dem nächsten Start.", "Saved. Applies from the next start."));
                }
                catch (Exception x) when (x is HinweisFehler || x is IOException || x is UnauthorizedAccessException)
                {
                    app.Hinweis(T.X("Das ließ sich nicht speichern", "This could not be saved"), x.Message);
                }
                Dispatcher.BeginInvoke(new Action(Neu));
            }
            void Rein(FrameworkElement f)
            {
                if (nr % 2 == 0)
                    g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                SetRow(f, nr / 2);
                SetColumn(f, nr % 2 * 2);
                f.Margin = new Thickness(0, 0, 0, 16);
                f.IsEnabled = darf;
                g.Children.Add(f);
                nr++;
            }
            void Wahl<TW>(
                string titel,
                string hinweis,
                TW jetzt,
                Action<BildEinstellungen, TW> tu,
                IEnumerable<KeyValuePair<TW, string>> werte
            )
            {
                var c = new ComboBox().Mit(hinweis);
                System.Windows.Automation.AutomationProperties.SetName(c, titel);
                var l = werte.ToList();
                if (!l.Any(x => Equals(x.Key, jetzt)))
                    l.Insert(0, new KeyValuePair<TW, string>(jetzt, T.X("Eigener Wert: ", "Own value: ") + jetzt));
                foreach (var x in l)
                {
                    var i = new ComboBoxItem { Content = x.Value, Tag = x.Key };
                    c.Items.Add(i);
                    if (Equals(x.Key, jetzt))
                        c.SelectedItem = i;
                }
                c.SelectionChanged += (a, b) =>
                {
                    if (c.SelectedItem is ComboBoxItem i && !Equals(i.Tag, jetzt))
                    {
                        var w = (TW)i.Tag;
                        Setze(y => tu(y, w));
                    }
                };
                Rein(Bau.Stapel(Bau.Text(titel, "Text", 5), c));
            }
            void Schalter(string titel, string hinweis, bool an, Action<BildEinstellungen, bool> tu)
            {
                var c = new CheckBox
                {
                    Style = (Style)Bau.Q("Schalter"),
                    Content = Bau.Text(titel),
                    IsChecked = an,
                    VerticalAlignment = VerticalAlignment.Center,
                }.Mit(hinweis);
                System.Windows.Automation.AutomationProperties.SetName(c, titel);
                c.Click += (a, b) =>
                {
                    var w = c.IsChecked == true;
                    Setze(y => tu(y, w));
                };
                Rein(c);
            }
            KeyValuePair<TW, string> P<TW>(TW w, string t) => new KeyValuePair<TW, string>(w, t);

            var art = new List<KeyValuePair<Fensterart, string>>
            {
                P(Fensterart.Automatisch, T.X("Automatisch", "Automatic")),
                P(Fensterart.MitRahmen, T.X("Fenster mit Rahmen", "Window with a frame")),
                P(Fensterart.OhneRahmen, T.X("Fenster ohne Rahmen", "Window without a frame")),
            };
            if (e.KannVollbild)
            {
                art.Add(P(Fensterart.Vollbild, T.X("Vollbild mit schwarzen Rändern", "Full screen with black bars")));
                art.Add(P(Fensterart.Gestreckt, T.X("Vollbild, gestreckt", "Full screen, stretched")));
            }
            Wahl(
                T.X("Fenster", "Window"),
                T.X(
                    "Automatisch: randlos, wenn das Bild den Schirm füllt, sonst mit Rahmen. Vollbild vergrößert auch kleine Auflösungen auf den ganzen Schirm.",
                    "Automatic: no frame when the picture fills the screen, otherwise a frame. Full screen also enlarges small resolutions to the whole screen."
                ),
                e.Fenster,
                (y, w) => y.Fenster = w,
                art
            );
            var gr = BildEinstellungen.Moeglich(out var hz);
            var auf = new List<KeyValuePair<Tuple<int, int>, string>>
            {
                P(Tuple.Create(0, 0), T.X("Wie der Bildschirm", "Same as the screen")),
            };
            auf.AddRange(gr.Select(x => P(x, x.Item1 + " x " + x.Item2)));
            var ist = Tuple.Create(e.Breite, e.Hoehe);
            if (auf.All(x => !x.Key.Equals(ist)))
                auf.Insert(0, P(ist, e.Breite + " x " + e.Hoehe));
            Wahl(
                T.X("Auflösung", "Resolution"),
                T.X(
                    "Mehr Bildpunkte zeigen mehr von der Welt. Bei 1024 x 768 lässt SacredBild das Spiel, wie es ist.",
                    "More pixels show more of the world. At 1024 x 768 SacredBild leaves the game as it is."
                ),
                ist,
                (y, w) => y.Aufloesung(w.Item1, w.Item2),
                auf
            );
            var raten = new[] { 30, 60, 75, 90, 120, 144, 165, 240, hz }
                .Where(x => x > 0)
                .Distinct()
                .OrderBy(x => x)
                .Select(x =>
                    P(
                        x,
                        x
                            + (
                                x == 60 ? T.X(" (wie im Original)", " (as in the original)")
                                : x == hz ? T.X(" (dein Bildschirm)", " (your screen)")
                                : ""
                            )
                    )
                )
                .Concat(new[] { P(0, T.X("Ohne Grenze", "No limit")) })
                .ToList();
            if (raten.All(x => x.Key != e.Bildrate))
                raten.Insert(0, P(e.Bildrate, e.Bildrate.ToString()));
            Wahl(
                T.X("Bilder je Sekunde im Spiel", "Frames per second in the game"),
                T.X(
                    "Mehr Bilder wirken flüssiger. Mehr als dein Bildschirm zeigt, bringt nichts.",
                    "More frames look smoother. More than your screen can show brings nothing."
                ),
                e.Bildrate,
                (y, w) => y.Bildrate = w,
                raten
            );
            Wahl(
                T.X("Schärfe der Welt", "Sharpness of the world"),
                T.X(
                    "Gilt für Boden, Häuser und Figuren, vor allem beim Heranzoomen.",
                    "For ground, houses and characters, mostly when you zoom in."
                ),
                e.Schaerfe,
                (y, w) => y.Schaerfe = w,
                new[]
                {
                    P("Point", T.X("Wie im Original (harte Bildpunkte)", "As in the original (hard pixels)")),
                    P("Sharp", T.X("Scharf mit glatten Kanten", "Sharp with smooth edges")),
                    P("Bilinear", T.X("Weich", "Soft")),
                }
            );
            Wahl(
                T.X("Treppchen an Kanten glätten", "Smooth jagged edges"),
                T.X(
                    "Glättet Kanten in der Welt (SMAA). Schrift und Fenster bleiben scharf. Stark kostet etwas Leistung.",
                    "Smooths edges in the world (SMAA). Text and windows stay sharp. Strong costs a little performance."
                ),
                e.Kanten,
                (y, w) => y.Kanten = w,
                new[]
                {
                    P("Off", T.X("Aus", "Off")),
                    P("Low", T.X("Wenig", "Low")),
                    P("Medium", T.X("Mittel", "Medium")),
                    P("High", T.X("Stark", "High")),
                }
            );
            Schalter(
                T.X("Bild ruhig halten (VSync)", "Keep the picture steady (VSync)"),
                T.X(
                    "Zeigt jedes Bild im Takt des Bildschirms, dann reißt nichts. Aus: Bilder kommen sofort.",
                    "Shows every frame in step with the screen, so nothing tears. Off: frames come right away."
                ),
                e.VSync,
                (y, w) => y.VSync = w
            );
            Schalter(
                T.X("Vor dem Spiel das Fenster von SacredBild zeigen", "Show SacredBild's window before the game"),
                T.X(
                    "Dort gibt es noch mehr Einstellungen. Ist es aus, hilft beim Start die Umschalttaste.",
                    "It has more settings. If it is off, hold Shift while the game starts."
                ),
                e.Nachfragen,
                (y, w) => y.Nachfragen = w
            );
            var zur = Bau.Knopf(
                T.X("Rückgängig", "Undo"),
                () =>
                {
                    try
                    {
                        vorher.Zuruecksetzen();
                        vorher = null;
                        app.Meldung(T.X("Die Einstellungen sind wieder wie vorher.", "The settings are back to how they were."));
                    }
                    catch (Exception x) when (x is HinweisFehler || x is IOException || x is UnauthorizedAccessException)
                    {
                        app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), x.Message);
                    }
                    Neu();
                },
                T.X(
                    "Stellt alles so ein, wie es beim Öffnen dieser Seite war.",
                    "Sets everything to how it was when you opened this page."
                ),
                "zurueck"
            );
            zur.IsEnabled = darf && !vorher.Gleich(e);
            var auf2 = Bau.Knopf(
                T.X("SacredBild.ini öffnen", "Open SacredBild.ini"),
                () => app.Oeffnen(BildEinstellungen.Pfad(o)),
                T.X(
                    "Für alles, was hier nicht steht. Deine Kommentare und eigenen Zeilen bleiben erhalten.",
                    "For everything that is not here. Your comments and own lines are kept."
                ),
                null,
                "Flachknopf"
            );
            auf2.IsEnabled = e.GabEs;
            auf2.Margin = new Thickness(12, 0, 0, 0);
            zur.HorizontalAlignment = HorizontalAlignment.Left;
            var kopf = Bau.Text(
                lage.Aktiv == Bildart.SacredBild
                    ? T.X(
                        "Jede Änderung wird sofort gespeichert und gilt ab dem nächsten Start.",
                        "Every change is saved at once and applies from the next start."
                    )
                    : T.X("Gilt, sobald du SacredBild wieder nimmst.", "Applies as soon as you choose SacredBild again."),
                "LeiserText",
                16
            );
            unten.Children.Add(Feld(T.X("Einstellungen von SacredBild", "Settings of SacredBild"), kopf, g, Bau.Zeile(zur, auf2)));
        }

        void Sacra(string o)
        {
            var st = lage.Sacra;
            if (lauf?.Laeuft == true)
            {
                Fortschritt();
                return;
            }
            if (lauf != null)
            {
                bool gut = lauf.Ende != LaufEnde.Fehler;
                var t = lauf.Text + (lauf.Hinweise.Count > 0 ? "\n" + string.Join("\n", lauf.Hinweise) : "");
                var k = Kasten(t, "OK", () =>
                {
                    SacraLauf.Vergessen(o);
                    Neu();
                });
                k.Margin = new Thickness(0, 16, 0, 0);
                k.BorderBrush = Bau.Farbe(gut ? "Gut" : "Warnung");
                unten.Children.Add(k);
                if (!gut && File.Exists(lauf.Protokoll))
                {
                    var p = lauf.Protokoll;
                    var b = Bau.Knopf(
                        T.X("Protokoll des Einrichters ansehen", "Look at the installer's log"),
                        () => app.Oeffnen(p),
                        p,
                        null,
                        "Flachknopf"
                    );
                    b.HorizontalAlignment = HorizontalAlignment.Left;
                    unten.Children.Add(b);
                }
            }
            var fenster = Bau.Knopf(
                T.X("Fenster von Sacra Ancaria öffnen", "Open the window of Sacra Ancaria"),
                Fenster,
                T.X(
                    "Das eigene Programm des Autors: Neuigkeiten, weitere Einstellungen, Hilfe.",
                    "The author's own program: news, more settings, help."
                ),
                "link"
            );
            fenster.IsEnabled = !arbeitet;
            var seite = Bau.Knopf(
                T.X("Projektseite", "Project page"),
                () => app.Oeffnen(SacraQuelle.Seite),
                SacraQuelle.Seite,
                null,
                "Flachknopf"
            );
            if (st.Eingebaut)
            {
                bool ruhe = !arbeitet && app.Info?.Laeuft != true;
                var pr = Bau.Knopf(
                    T.X("Prüfen und reparieren", "Check and repair"),
                    () => Einbauen(LaufBefehl.Reparieren),
                    T.X(
                        "Liest alle Dateien und lädt nur nach, was fehlt oder beschädigt ist.",
                        "Reads all files and downloads only what is missing or damaged."
                    ),
                    "haken"
                );
                var weg = Bau.Knopf(
                    T.X("Entfernen", "Remove"),
                    Entfernen,
                    T.X(
                        "Stellt das Spiel wieder so her wie vorher und macht rund 12 GB frei.",
                        "Puts the game back as it was before and frees about 12 GB."
                    ),
                    "weg"
                );
                pr.IsEnabled = weg.IsEnabled = ruhe;
                var u = Bau.Umbruch(fenster, pr, weg, seite);
                foreach (Button b in u.Children)
                    b.Margin = new Thickness(0, 14, 10, 0);
                var neu = Bau.Text(
                    Aelter
                            ? T.X("Es gibt eine neue Ausgabe: ", "There is a new release: ")
                                + neueste.Version
                                + T.X(". Geladen wird nur, was sich geändert hat.", ". Only what changed is downloaded.")
                        : neueste != null ? T.X("Du hast die neueste Ausgabe.", "You have the newest release.")
                        : netzfehler ?? "",
                    "LeiserText",
                    8
                );
                if (Aelter)
                {
                    neu.Foreground = Bau.Farbe("GoldHell");
                    if (lage.Aktiv != Bildart.SacraAncaria)
                    {
                        var h = Bau.Knopf(
                            T.X("Auf ", "Update to ") + neueste.Version + T.X(" bringen", ""),
                            () => Einbauen(LaufBefehl.Aktualisieren),
                            null,
                            "holen"
                        );
                        h.IsEnabled = ruhe;
                        h.Margin = new Thickness(0, 14, 10, 0);
                        u.Children.Insert(0, h);
                    }
                }
                unten.Children.Add(
                    Feld(
                        "Sacra Ancaria " + st.Version,
                        neu.Text.Length > 0 ? neu : null,
                        Bau.Text(
                            T.X("Licht an und aus: ", "Light on and off: ")
                                + (
                                    app.Info?.Gear != null
                                        ? T.X(
                                            "F10, denn F11 gehört Sacred Gear. Umschalt+F10: Schnee.",
                                            "F10, because F11 belongs to Sacred Gear. Shift+F10: snow."
                                        )
                                        : T.X("F11. Umschalt+F11: Schnee.", "F11. Shift+F11: snow.")
                                )
                                + T.X(" Alles andere steht im Spiel unter Optionen.", " Everything else is in the game's options."),
                            "LeiserText"
                        ),
                        u
                    )
                );
                Warnen(SacraPruefung.Alles(o).Where(p => p.Id == "nuova"));
                unten.Children.Add(Feld(T.X("Gut zu wissen", "Good to know"), Wissen(false)));
                return;
            }
            if (st.Unlesbar || st.VonHand)
            {
                unten.Children.Add(
                    Feld(
                        "Sacra Ancaria",
                        Bau.Text(SacraPruefung.Alles(o).First(p => p.Id == "hand" || p.Id == "notiz").Text, "LeiserText", 10),
                        Bau.Umbruch(fenster, seite)
                    )
                );
                return;
            }
            if (st.Halb)
            {
                var w = Bau.Knopf(
                    T.X("Doch nicht: wieder entfernen", "Never mind: remove it"),
                    Entfernen,
                    T.X(
                        "Löscht, was schon geladen ist, und stellt das Spiel zurück.",
                        "Deletes what was downloaded and puts the game back."
                    ),
                    "weg"
                );
                w.IsEnabled = !arbeitet && app.Info?.Laeuft != true;
                w.HorizontalAlignment = HorizontalAlignment.Left;
                unten.Children.Add(
                    Feld(
                        T.X("Halb eingebaut", "Half installed"),
                        Bau.Text(
                            st.Phase == "removing"
                                ? T.X("Das Entfernen kam nicht zu Ende.", "Removing did not finish.")
                                : T.X(
                                    "Was schon geladen ist, liegt bereit. Mit Fortsetzen geht es dort weiter. Bis dahin läuft dein Spiel wie vorher.",
                                    "What was downloaded is ready. Continue goes on from there. Until then your game runs as before."
                                ),
                            "LeiserText",
                            14
                        ),
                        w
                    )
                );
            }
            else
            {
                var u = Bau.Umbruch(fenster, seite);
                fenster.Margin = new Thickness(0, 14, 10, 0);
                seite.Margin = new Thickness(0, 14, 0, 0);
                unten.Children.Add(
                    Feld(
                        T.X("Was ist das?", "What is it?"),
                        Bau.Text(
                            T.X(
                                "Ein Fanprojekt von Bardur: Die Welt ist in doppelter Auflösung neu gemalt, dazu Sonne und Mond mit Schatten, Laternen, Regen, Nebel und Schnee, neue Menüs, eine neue Karte und Filme in 4K. Regeln und Balance bleiben. Kostenlos für alle, die das Spiel haben.",
                                "A fan project by Bardur: the world is repainted at twice the resolution, with sun and moon with shadows, street lamps, rain, fog and snow, new menus, a new map and films in 4K. Rules and balance stay. Free for everyone who has the game."
                            ),
                            "LeiserText"
                        ),
                        u
                    )
                );
            }
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var liste = new StackPanel();
            foreach (var p in SacraPruefung.Alles(o, neueste == null ? null : SacraQuelle.Inhalt(neueste), neueste?.Version))
                liste.Children.Add(Zeile(p));
            g.Children.Add(Feld(T.X("Passt dein PC?", "Does your PC fit?"), liste));
            var r = Feld(T.X("Gut zu wissen", "Good to know"), Wissen(true));
            SetColumn(r, 2);
            g.Children.Add(r);
            unten.Children.Add(g);
        }

        static UIElement Wissen(bool vorher)
        {
            var l = new List<string>
            {
                T.X(
                    "Es ist eine Beta. Der Autor kann sie nur auf einem PC testen.",
                    "It is a beta. The author can test it on one PC only."
                ),
                T.X(
                    "Einzelne Grafikkarten sind damit schon stehen geblieben. Dann meldet sich das Spiel und geht zu.",
                    "Some graphics cards have stopped with it. The game then says so and closes."
                ),
                T.X(
                    "Die Welt mit neuen Tieren hat eigene Spielstände. Welche Welt du nimmst, stellst du im Buch auf der Seite Grafik ein.",
                    "The world with the new animals has saves of its own. You choose the world on the Graphics page of the book."
                ),
                T.X("Online ist es noch nicht getestet.", "It has not been tested online yet."),
            };
            if (vorher)
                l.Add(
                    T.X(
                        "Der Einrichter hat keine bezahlte Signatur. Windows kann davor warnen.",
                        "The installer has no paid signature. Windows may warn about it."
                    )
                );
            l.Add(
                T.X(
                    "Solange es eingebaut ist, lässt sich SacredBild nicht erneuern.",
                    "While it is installed, SacredBild cannot be updated."
                )
            );
            var s = new StackPanel();
            foreach (var t in l)
            {
                var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                d.Children.Add(
                    new Ellipse
                    {
                        Width = 5,
                        Height = 5,
                        Fill = Bau.Farbe("Gold"),
                        Margin = new Thickness(1, 9, 11, 0),
                        VerticalAlignment = VerticalAlignment.Top,
                    }
                );
                d.Children.Add(Bau.Text(t, "LeiserText"));
                s.Children.Add(d);
            }
            return s;
        }

        static UIElement Zeile(Punkt p)
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            d.Children.Add(
                new Ellipse
                {
                    Width = 9,
                    Height = 9,
                    Fill = Bau.Farbe(
                        p.Stufe == Stufe.Gut ? "Gut"
                        : p.Stufe == Stufe.Achtung ? "Gold"
                        : "Rot"
                    ),
                    Margin = new Thickness(0, 7, 11, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                }
            );
            d.Children.Add(Bau.Stapel(Bau.Text(p.Titel), Bau.Text(p.Text, "LeiserText")));
            return d;
        }

        void Warnen(IEnumerable<Punkt> l)
        {
            foreach (var p in l)
            {
                var k = Kasten(p.Text, null, null);
                k.Margin = new Thickness(0, 14, 0, 0);
                unten.Children.Add(k);
            }
        }

        void Fortschritt()
        {
            prozent = Bau.Text("", "Zwischentitel");
            balken = new ProgressBar
            {
                Maximum = 1000,
                Height = 14,
                Margin = new Thickness(0, 8, 0, 10),
            };
            System.Windows.Automation.AutomationProperties.SetName(balken, T.X("Fortschritt", "Progress"));
            wie = Bau.Text("", "LeiserText");
            var h =
                lauf.Befehl == LaufBefehl.Entfernen
                    ? null
                    : Bau.Text(
                        T.X(
                            "Du kannst die Zentrale schließen oder im Original oder mit SacredBild weiterspielen: Der Einrichter lädt allein weiter. Nur zum Schluss muss Sacred zu sein, und der PC muss an bleiben.",
                            "You can close this program or keep playing as before: the installer goes on by itself. Only for the last step Sacred must be closed, and the PC must stay on."
                        ),
                        "KleinerText",
                        new Thickness(0, 12, 0, 0)
                    );
            if (lauf.Befehl == LaufBefehl.Entfernen)
                balken.Visibility = Visibility.Collapsed;
            unten.Children.Add(Feld("Sacra Ancaria " + lauf.Version, prozent, balken, wie, h));
            Zahlen();
        }

        void Zahlen()
        {
            if (prozent == null || lauf == null)
                return;
            prozent.Text = lauf.Befehl == LaufBefehl.Entfernen ? T.X("Wird entfernt …", "Being removed …") : Prozent();
            balken.Value = 1000 * lauf.Anteil;
            if (kartenstand != null && lauf.Laeuft)
                kartenstand.Text = Prozent();
            var t = lauf.Lage;
            if (lauf.Befehl != LaufBefehl.Entfernen && lauf.Gesamt > 0)
            {
                t += "\n" + SacraPruefung.Gb(lauf.Getan) + T.X(" von rund ", " of about ") + SacraPruefung.Gb(lauf.Gesamt);
                if (lauf.JeSekunde > 50000)
                    t +=
                        ", "
                        + (lauf.JeSekunde / 1e6).ToString(
                            "0.0",
                            T.Deutsch
                                ? System.Globalization.CultureInfo.GetCultureInfo("de-DE")
                                : System.Globalization.CultureInfo.InvariantCulture
                        )
                        + T.X(" MB je Sekunde", " MB per second");
                if (lauf.Rest is TimeSpan r && r.TotalHours < 100)
                    t += T.X(", noch ", ", ") + Dauer(r) + T.X("", " left");
            }
            wie.Text = t;
        }

        static string Dauer(TimeSpan r)
        {
            int m = (int)Math.Ceiling(r.TotalMinutes);
            return m <= 1 ? T.X("etwa eine Minute", "about a minute")
                : m < 60 ? T.X("etwa ", "about ") + m + T.X(" Minuten", " minutes")
                : T.X("etwa ", "about ") + m / 60 + T.X(" Std. ", " h ") + (m % 60) + T.X(" Min.", " min");
        }

        void Tick()
        {
            if (lauf == null || arbeitet)
                return;
            if (lauf.Laeuft)
            {
                if (prozent == null && gewaehlt == Bildart.SacraAncaria)
                    Neu();
                else if (prozent != null)
                    Zahlen();
                else if (kartenstand != null)
                    kartenstand.Text = Prozent();
                return;
            }
            if (beobachtet == lauf)
                return;
            beobachtet = lauf;
            app.Meldung(lauf.Text, lauf.Ende == LaufEnde.Fehler);
            app.SpielNeuLesen();
        }

        SacraLauf beobachtet;

        async void Wechseln(Bildart ziel)
        {
            if (arbeitet)
                return;
            arbeitet = true;
            var o = app.Spielordner;
            try
            {
                if (await app.Arbeite(T.X("Das Aussehen wird gewechselt …", "Switching the look …"), () => Umschalter.Wechseln(o, ziel)))
                    app.Meldung(
                        ziel == Bildart.Original
                            ? T.X(
                                "Fertig: Sacred startet jetzt mit dem Original-Bild.",
                                "Done: Sacred now starts with the original picture."
                            )
                            : Heisst(ziel) + T.X(" ist jetzt an.", " is on now.")
                    );
            }
            finally
            {
                arbeitet = false;
                selbst = true;
                gewaehlt = ziel;
                app.SpielNeuLesen();
            }
        }

        void Anhalten()
        {
            lauf?.Anhalten();
            app.Meldung(T.X("Ich halte an …", "Stopping …"));
        }

        async void Netz()
        {
            if (Hauptfenster.OhneBewegung && Netzweg.Testserver == null || DateTime.UtcNow - gefragt < TimeSpan.FromHours(3))
                return;
            gefragt = DateTime.UtcNow;
            bool ohne = vorschau == null;
            string f = null;
            SacraAusgabe a = null;
            await Task.Run(() =>
            {
                try
                {
                    a = SacraQuelle.Neu();
                }
                catch (Exception e)
                {
                    f =
                        e is HinweisFehler
                            ? e.Message
                            : T.X("Ich konnte nicht nach neuen Ausgaben sehen.", "I could not look for new releases.");
                }
                if (a != null)
                    SacraQuelle.Vorschau(true);
            });
            neueste = a ?? neueste;
            netzfehler = f;
            if (IsLoaded && !arbeitet && (a != null || f != null))
                Neu();
        }

        public static void NetzVergessen()
        {
            neueste = null;
            gefragt = DateTime.MinValue;
            netzfehler = null;
            vorschau = null;
        }

        async void Einbauen(LaufBefehl was)
        {
            if (arbeitet)
                return;
            var o = app.Spielordner;
            bool weiter = lage.Sacra.Halb;
            var alles = SacraPruefung.Alles(o, neueste == null ? null : SacraQuelle.Inhalt(neueste), neueste?.Version);
            if (Halt(alles))
                return;
            var warn = alles.Where(p => p.Stufe == Stufe.Achtung).ToList();
            var beta =
                warn.Count == 0
                    ? ""
                    : T.X("\n\nVorher wissen:\n", "\n\nKnow before you start:\n") + string.Join("\n", warn.Select(p => "• " + p.Text));
            bool erst = was == LaufBefehl.Einbauen && !weiter;
            var windows = T.X(
                "\n\nWindows kann warnen, weil der Einrichter keine bezahlte Signatur hat. Wenn du ihm vertraust, klick auf „Weitere Informationen“ und dann auf „Trotzdem ausführen“. Einen Schutz schalte ich dafür nie ab.",
                "\n\nWindows may warn because the installer has no paid signature. If you trust it, click “More info” and then “Run anyway”. I never turn a protection off for this."
            );
            if (
                erst
                && !app.Frage(
                    T.X("Sacra Ancaria einbauen?", "Install Sacra Ancaria?"),
                    T.X(
                        "1. Ich sichere deine Spielstände.\n2. Ich lade den offiziellen Einrichter (3 MB) von github.com/byBardur/sacra-ancaria und prüfe, ob er wirklich vom Autor kommt.\n3. Der Einrichter lädt rund 12 GB in deinen Spielordner. Bei 100 MBit/s dauert das etwa 18 Minuten. Du kannst jederzeit anhalten und später fortsetzen.\n\nErsetzte Dateien hebt der Einrichter auf. „Entfernen“ stellt alles zurück.",
                        "1. I back up your saves.\n2. I download the official installer (3 MB) from github.com/byBardur/sacra-ancaria and check that it really comes from the author.\n3. The installer downloads about 12 GB into your game folder. At 100 Mbit/s this takes about 18 minutes. You can stop at any time and continue later.\n\nThe installer keeps the files it replaces. “Remove” puts everything back."
                    )
                        + windows
                        + beta,
                    T.X("Einbauen", "Install"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            if (
                was == LaufBefehl.Reparieren
                && !app.Frage(
                    T.X("Prüfen und reparieren?", "Check and repair?"),
                    T.X(
                        "Der Einrichter liest alle 12 GB und lädt nach, was fehlt oder beschädigt ist. Das dauert ein paar Minuten.",
                        "The installer reads all 12 GB and downloads what is missing or damaged. This takes a few minutes."
                    ),
                    T.X("Los", "Go"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            await Laufen(o, was, erst || was == LaufBefehl.Aktualisieren);
        }

        bool Halt(List<Punkt> l)
        {
            var x = l.Where(p => p.Stufe == Stufe.Stopp).ToList();
            if (x.Count == 0)
                return false;
            app.Hinweis(T.X("So geht es noch nicht", "Not possible yet"), string.Join("\n\n", x.Select(p => p.Text)));
            return true;
        }

        async Task Laufen(string o, LaufBefehl was, bool sichern)
        {
            arbeitet = true;
            Neu();
            try
            {
                if (
                    Spielart.Vorhandene(o).Any(x => Spielart.Dateien1(System.IO.Path.Combine(o, Spielart.Rel(x))).Count > 0)
                    && (sichern || was == LaufBefehl.Entfernen)
                    && !await app.Arbeite(T.X("Spielstände werden gesichert …", "Backing up saves …"), () =>
                        Sicherungen.Anlegen(
                            o,
                            was == LaufBefehl.Einbauen ? "hand" : "start",
                            was == LaufBefehl.Einbauen ? T.X("Vor Sacra Ancaria", "Before Sacra Ancaria") : ""
                        )
                    )
                )
                    return;
                if (app.WirdGeschlossen)
                    return;
                SacraAusgabe a = null;
                if (
                    !await app.Arbeite(T.X("Der Einrichter wird geladen und geprüft …", "Downloading and checking the installer …"), () =>
                        a = Einrichter(was)
                    )
                )
                    return;
                if (app.WirdGeschlossen)
                    return;
                if (was != LaufBefehl.Entfernen && Halt(SacraPruefung.Alles(o, SacraQuelle.Inhalt(a), a.Version)))
                    return;
                if (
                    !await app.Arbeite(
                        T.X("Der Einrichter startet. Windows fragt vielleicht nach …", "The installer is starting. Windows may ask …"),
                        () =>
                        {
                            Umschalter.VorEinrichter(o);
                            SacraLauf.Vergessen(o);
                            SacraLauf.Starten(o, was, a);
                            SacraQuelle.Aufraeumen(a.Version, SacraStand.Lesen(o).Version);
                        }
                    )
                )
                    return;
                lauf = SacraLauf.Von(o);
                selbst = true;
                gewaehlt = Bildart.SacraAncaria;
            }
            finally
            {
                arbeitet = false;
                app.SpielNeuLesen();
                Neu();
            }
        }

        static SacraAusgabe Einrichter(LaufBefehl was)
        {
            SacraAusgabe a = null;
            try
            {
                a = SacraQuelle.Neu();
                neueste = a;
                gefragt = DateTime.UtcNow;
                SacraQuelle.Holen(a);
                return a;
            }
            catch (HinweisFehler)
            {
                var da = SacraQuelle.Bereit().FirstOrDefault();
                if (was != LaufBefehl.Aktualisieren && da != null && (a == null || da.Version == a.Version))
                    return da;
                if (was == LaufBefehl.Entfernen && da != null)
                    return da;
                throw;
            }
        }

        async void Entfernen()
        {
            if (arbeitet)
                return;
            var o = app.Spielordner;
            bool halb = lage.Sacra.Halb;
            if (
                lage.Sacra.Phase != "removing"
                && !app.Frage(
                    T.X("Sacra Ancaria entfernen?", "Remove Sacra Ancaria?"),
                    (
                        halb
                            ? ""
                            : T.X(
                                "Willst du nur mal anders spielen? Dann nimm oben SacredBild oder das Original. Dabei bleibt alles liegen und du kannst sofort zurück.\n\n",
                                "Do you just want to play differently for a while? Then choose SacredBild or the original above. Everything stays and you can switch back at once.\n\n"
                            )
                    )
                        + T.X(
                            "Entfernen löscht die geladenen Dateien und stellt das Spiel so her wie vorher. Später müsstest du alles neu laden. Mods, die du über das Fenster von Sacra Ancaria hinzugefügt hast, gehen mit. Spielstände mit den neuen Tieren bleiben liegen.",
                            "Removing deletes the downloaded files and puts the game back as it was. Later you would have to download everything again. Mods that you added in the window of Sacra Ancaria go with it. Saves with the new animals stay."
                        ),
                    T.X("Entfernen", "Remove"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            await Laufen(o, LaufBefehl.Entfernen, false);
        }

        async void Fenster()
        {
            if (arbeitet)
                return;
            var o = app.Spielordner;
            bool um = lage.Sacra.Eingebaut && lage.Aktiv != Bildart.SacraAncaria;
            if (
                !app.Frage(
                    T.X("Fenster von Sacra Ancaria öffnen?", "Open the window of Sacra Ancaria?"),
                    (um ? T.X("Dabei schalte ich das Spiel auf Sacra Ancaria um.\n\n", "This switches the game to Sacra Ancaria.\n\n") : "")
                        + T.X(
                            "Ich lade und prüfe das Programm des Autors (3 MB), wenn es noch nicht da ist, und öffne es. Was du dort klickst, macht es selbst.\n\nWindows kann davor warnen, weil es keine bezahlte Signatur hat. Einen Schutz schalte ich dafür nie ab.",
                            "I download and check the author's program (3 MB) if it is not here yet, and open it. What you click there it does by itself.\n\nWindows may warn about it because it has no paid signature. I never turn a protection off for this."
                        ),
                    T.X("Öffnen", "Open"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            arbeitet = true;
            try
            {
                await app.Arbeite(T.X("Das Programm wird geladen und geprüft …", "Downloading and checking the program …"), () =>
                {
                    var a = Einrichter(LaufBefehl.Einbauen);
                    if (!Spiel.Laeuft(o))
                        Umschalter.VorEinrichter(o);
                    SacraLauf.FensterOeffnen(o, a);
                });
            }
            finally
            {
                arbeitet = false;
                Neu();
            }
        }

        static Border Feld(string titel, params UIElement[] k)
        {
            var r = Bau.Karte(
                Bau.Stapel(
                    new UIElement[] { Bau.Text(titel, "Zwischentitel", 8) }
                        .Concat(k.Where(x => x != null))
                        .ToArray()
                ),
                new Thickness(0, 14, 0, 0)
            );
            r.Padding = new Thickness(20, 16, 20, 18);
            return r;
        }

        static Border Kasten(string text, string knopf, Action tu)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Bau.Text(text);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            if (knopf != null)
            {
                var b = Bau.Knopf(knopf, tu);
                b.Margin = new Thickness(16, 0, 0, 0);
                b.VerticalAlignment = VerticalAlignment.Center;
                SetColumn(b, 1);
                g.Children.Add(b);
            }
            var r = Bau.Karte(g, new Thickness(0, 0, 0, 14));
            r.BorderBrush = Bau.Farbe("Warnung");
            r.Padding = new Thickness(16, 10, 12, 10);
            return r;
        }
    }
}
