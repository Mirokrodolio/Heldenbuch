using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Ancaria.Kern;
using Ancaria.Kern.Netz;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class EinladenSeite : ISeite
    {
        public string Id => "einladen";
        public int Reihenfolge => 10;
        public string Titel => T.X("Zusammen spielen", "Play together");
        public string Untertitel => T.X("Freunde mit einem Code in deine Kampagne holen.", "Bring friends into your campaign with a code.");

        public FrameworkElement Erzeugen(IApp app) => new EinladenAnsicht(app);
    }

    static class Einladung
    {
        internal static string[] Argumente = Environment.GetCommandLineArgs();
        internal static Sitzung Jetzt { get; private set; }
        internal static string Code { get; private set; }
        internal static readonly List<string> Verlauf = new List<string>();
        internal static event Action Geaendert;
        static bool angemeldet;
        static IApp app;
        static readonly HashSet<int> da = new HashSet<int>();

        internal static void Starten(IApp a, Sitzung s, string code)
        {
            Beenden();
            app = a;
            Code = code;
            Jetzt = s;
            da.Clear();
            lock (Verlauf)
                Verlauf.Clear();
            if (!angemeldet && Application.Current != null)
            {
                angemeldet = true;
                Application.Current.Exit += (o, e) =>
                {
                    Beenden();
                    Letztes.Wait(3500);
                };
            }
            Bewachen(a.Fenster);
            s.Protokoll += t =>
            {
                lock (Verlauf)
                {
                    Verlauf.Add(t);
                    if (Verlauf.Count > 300)
                        Verlauf.RemoveAt(0);
                }
            };
            s.Geaendert += () =>
            {
                if (s != Jetzt)
                    return;
                var b = s.Stand;

                if (
                    s.Gast
                    && !s.Freigegeben
                    && b.Plaetze.Any(p => p.Anderer != null && Abgleich.Vergleichen(s.Eigener, p.Anderer, false).Farbe == Ampel.Gruen)
                )
                    s.Freigeben();
                foreach (var p in b.Plaetze)
                {
                    bool neu;
                    lock (da)
                        neu = p.Lage == Lage.Verbunden ? da.Add(p.Nr) : (p.Lage != Lage.Unterbrochen && da.Remove(p.Nr) && false);
                    if (neu)
                        Sagen(
                            s.Gast
                                ? T.X("Du bist mit dem Gastgeber verbunden.", "You are connected to the host.")
                                : T.X("Dein Freund ist verbunden.", "Your friend is connected.")
                        );
                }
                Geaendert?.Invoke();
            };
            s.Starten();
            Geaendert?.Invoke();
        }

        static Window bewacht;
        static bool darfZu,
            fragt;

        static bool Dabei(Sitzung s) => s != null && s.Stand.Plaetze.Any(p => p.Lage == Lage.Verbunden || p.Lage == Lage.Unterbrochen);

        static void Bewachen(Window w)
        {
            if (w == null || w == bewacht)
                return;
            bewacht = w;
            w.Closing += (o, e) =>
            {
                if (e.Cancel || darfZu || !Dabei(Jetzt))
                    return;
                e.Cancel = true;
                w.Dispatcher.BeginInvoke(
                    new Action(() =>
                    {
                        if (fragt)
                            return;
                        fragt = true;
                        try
                        {
                            if (
                                !Dabei(Jetzt)
                                || app.Frage(
                                    T.X("Programm schließen?", "Close the program?"),
                                    T.X(
                                        "Ihr seid gerade verbunden. Ohne dieses Programm bricht euer gemeinsames Spiel ab.",
                                        "You are connected right now. Without this program your game together ends."
                                    ),
                                    T.X("Schließen", "Close"),
                                    T.X("Offen lassen", "Keep open")
                                )
                            )
                            {
                                darfZu = true;
                                w.Close();
                            }
                        }
                        finally
                        {
                            fragt = false;
                        }
                    })
                );
            };
        }

        static void Sagen(string t)
        {
            var d = Application.Current?.Dispatcher;
            d?.BeginInvoke(new Action(() => app?.Meldung(t)));
        }

        internal static void Beenden()
        {
            var s = Jetzt;
            Jetzt = null;
            if (s != null)
            {
                Letztes = Task.Run(() => s.Beenden(3000));
                Geaendert?.Invoke();
            }
        }

        internal static Task Letztes { get; private set; } = Task.CompletedTask;
    }

    sealed class EinladenAnsicht : UserControl
    {
        readonly IApp app;
        readonly StackPanel seite = new StackPanel { MaxWidth = 1000, HorizontalAlignment = HorizontalAlignment.Stretch };
        Action malen;
        object gezeigt;
        bool wartet,
            beschaeftigt;

        internal EinladenAnsicht(IApp app)
        {
            this.app = app;
            Focusable = false;
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
                Content = new Border { Padding = new Thickness(0, 0, 14, 8), Child = seite },
            };
            Loaded += (o, e) =>
            {
                Einladung.Geaendert -= Bald;
                Einladung.Geaendert += Bald;
                app.SpielordnerGeaendert -= NeuVergleichen;
                app.SpielordnerGeaendert += NeuVergleichen;
                Zeigen();
            };
            Unloaded += (o, e) =>
            {
                Einladung.Geaendert -= Bald;
            };
            Zeigen();
        }

        void Bald()
        {
            if (wartet)
                return;
            wartet = true;
            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    wartet = false;
                    Zeigen();
                })
            );
        }

        internal void Zeigen()
        {
            var s = Einladung.Jetzt;
            object soll = (object)s ?? this;
            if (gezeigt != soll)
            {
                gezeigt = soll;
                seite.Children.Clear();
                malen = null;
                if (s == null)
                    Anfang();
                else if (s.Gast)
                    Freund(s);
                else
                    Gastgeber(s);
            }
            malen?.Invoke();
        }

        static object Q(string n) => Application.Current.FindResource(n);

        static Brush F(string n) => (Brush)Q(n);

        static TextBlock Text(string t, string stil = "Text", double unten = 0, double oben = 0) =>
            new TextBlock
            {
                Text = t,
                Style = (Style)Q(stil),
                Margin = new Thickness(0, oben, 0, unten),
            };

        static Border Karte(UIElement innen, double unten = 16) =>
            new Border
            {
                Background = F("Flaeche"),
                BorderBrush = F("Linie"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(20, 16, 20, 18),
                Margin = new Thickness(0, 0, 0, unten),
                Child = innen,
            };

        static Button Knopf(string text, Action tu, bool haupt = false, double rechts = 10)
        {
            var b = new Button
            {
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                Margin = new Thickness(0, 0, rechts, 8),
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            if (haupt)
                b.Style = (Style)Q("Hauptknopf");
            System.Windows.Automation.AutomationProperties.SetName(b, text);
            if (tu != null)
                b.Click += (o, e) => tu();
            return b;
        }

        static void Beschriften(Button b, string t)
        {
            Setze((TextBlock)b.Content, t);
            System.Windows.Automation.AutomationProperties.SetName(b, t);
        }

        static StackPanel Stapel(params UIElement[] k)
        {
            var s = new StackPanel();
            foreach (var e in k)
                s.Children.Add(e);
            return s;
        }

        static WrapPanel Reihe(params UIElement[] k)
        {
            var s = new WrapPanel();
            foreach (var e in k)
                s.Children.Add(e);
            return s;
        }

        static Ellipse Lampe(double gr = 13) =>
            new Ellipse
            {
                Width = gr,
                Height = gr,
                Margin = new Thickness(0, 1, 11, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };

        static void An(UIElement e, bool ja)
        {
            e.Visibility = ja ? Visibility.Visible : Visibility.Collapsed;
        }

        static void Setze(TextBlock t, string neu)
        {
            if (t.Text != neu)
                t.Text = neu;
        }

        static readonly Brush gelb = Fest("#F2C14E");

        static Brush Fest(string f)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(f);
            b.Freeze();
            return b;
        }

        static Brush Farbe(Ampel a) =>
            a == Ampel.Gruen ? F("Gut")
            : a == Ampel.Gelb ? gelb
            : F("Rot");

        TextBox Feld(string name)
        {
            var t = new TextBox
            {
                FontFamily = new FontFamily("Consolas"),
                FontSize = 17,
                Padding = new Thickness(10, 8, 10, 8),
                Background = F("Tief"),
                Foreground = F("Schrift"),
                BorderBrush = F("Linie"),
                CaretBrush = F("Schrift"),
                MinHeight = 42,
                MaxLength = 4000,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            System.Windows.Automation.AutomationProperties.SetName(t, name);
            return t;
        }

        static Grid Zwei(UIElement a, UIElement b)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.Children.Add(a);
            g.Children.Add(b);
            Action<bool> legen = breit =>
            {
                Grid.SetColumnSpan(a, breit ? 1 : 3);
                Grid.SetColumn(b, breit ? 2 : 0);
                Grid.SetColumnSpan(b, breit ? 1 : 3);
                Grid.SetRow(b, breit ? 0 : 1);
            };
            legen(true);
            g.SizeChanged += (o, e) =>
            {
                if (e.WidthChanged)
                    legen(g.ActualWidth >= 640);
            };
            return g;
        }

        static Grid Schritte(params string[] l)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < l.Length; i++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var n = Text((i + 1) + ".", "Text", 7);
                n.Foreground = F("Tuerkis");
                var t = Betont(l[i]);
                t.Margin = new Thickness(0, 0, 0, 7);
                Grid.SetRow(n, i);
                Grid.SetRow(t, i);
                Grid.SetColumn(t, 1);
                g.Children.Add(n);
                g.Children.Add(t);
            }
            return g;
        }

        static TextBlock Betont(string text, string stil = "Text")
        {
            var t = Text("", stil);
            var teile = text.Split(new[] { "**" }, StringSplitOptions.None);
            t.Inlines.Clear();
            for (int i = 0; i < teile.Length; i++)
                t.Inlines.Add(
                    i % 2 == 1 ? new Run(teile[i]) { FontWeight = FontWeights.SemiBold, Foreground = F("Tuerkis") } : new Run(teile[i])
                );
            return t;
        }

        static Border Streifen(string text, double oben = 2, double unten = 18) =>
            new Border
            {
                BorderBrush = F("Warnung"),
                BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(14, 2, 0, 2),
                Margin = new Thickness(0, oben, 0, unten),
                Child = Text(text),
            };

        UIElement Vorsicht() =>
            Streifen(
                T.X(
                    "Gib deinen Code nur Freunden, denen du vertraust. In ihm steckt die Internetadresse deines PCs. Stell ihn nie öffentlich ins Netz. Fragt Windows, ob dieses Programm oder Sacred ins Netzwerk darf, wähl „Zulassen“.",
                    "Give your code only to friends you trust. It contains the internet address of your PC. Never post it in public. If Windows asks whether this program or Sacred may use the network, choose “Allow”."
                )
            );

        static string[] SchritteGastgeber() =>
            new[]
            {
                T.X(
                    "Starte Sacred. Im Hauptmenü: **Multiplayer**, dann **Lokales Netzwerk**.",
                    "Start Sacred. In the main menu: **Multiplayer**, then **LAN**."
                ),
                T.X(
                    "Wähl deinen Helden und klick auf **Weiter**, dann auf **Erstellen**.",
                    "Choose your hero, click the button at the bottom right, then **Create**."
                ),
                T.X(
                    "Voreingestellt ist „Freies Spiel“. Klapp die Liste auf und wähl **Kampagne** oder **Kampagne Underworld**: Das ist der Koop-Modus.",
                    "Open the list of game types and choose the **campaign** or the **Underworld campaign**. This is the co-op mode, called **Cooperative** in the manual."
                ),
                T.X(
                    "Wähl die Schwierigkeit und klick auf **Erstellen**. Mit **Laden** setzt ihr eine gespeicherte Kampagne fort. Es gehen bis zu 4 Spieler.",
                    "Choose the difficulty and click **Create** (the manual calls it **Set up**). With **Load** you continue a saved campaign. Up to 4 players can take part."
                ),
            };

        static string[] SchritteFreund() =>
            new[]
            {
                T.X(
                    "Starte Sacred. Im Hauptmenü: **Multiplayer**, dann **Lokales Netzwerk**.",
                    "Start Sacred. In the main menu: **Multiplayer**, then **LAN**."
                ),
                T.X("Wähl deinen Helden und klick auf **Weiter**.", "Choose your hero and click the button at the bottom right."),
                T.X("Klick links oben die Partie an, dann auf **Beitreten**.", "Click the game at the top left, then **Join**."),
            };

        internal static Func<string, bool> Ablage = t =>
        {
            for (int i = 0; i < 6; i++)
                try
                {
                    Clipboard.SetDataObject(t, true);
                    return true;
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    System.Threading.Thread.Sleep(50);
                }
            return false;
        };

        void Kopieren(string text, string gesagt)
        {
            if (Ablage(text))
                app.Meldung(gesagt);
            else
                app.Meldung(T.X("Die Zwischenablage ist gerade belegt. Klick noch einmal.", "The clipboard is busy. Click again."), true);
        }

        void Anfang()
        {
            seite.Children.Add(Text(T.X("Zusammen spielen", "Play together"), "Titel", 2));
            seite.Children.Add(
                Text(
                    T.X(
                        "Spielt die Kampagne zu zweit, zu dritt oder zu viert übers Internet. Einer lädt ein, die anderen fügen seinen Code ein. Ein VPN braucht ihr nicht.",
                        "Play the campaign with two, three or four people over the internet. One invites, the others paste the code. You do not need a VPN."
                    ),
                    "LeiserText",
                    18
                )
            );
            var ohne = Streifen(
                T.X(
                    "Noch kein Spielordner gewählt. Klick links unten, um Sacred zu suchen. Erst dann kann ich eure Spiele vergleichen.",
                    "No game folder chosen yet. Click at the bottom left to find Sacred. Only then can I compare your games."
                ),
                0,
                16
            );
            seite.Children.Add(ohne);
            var los = Knopf(T.X("Freund einladen", "Invite a friend"), Einladen, true);
            var links = Karte(
                Stapel(
                    Text(T.X("Bei dir wird gespielt", "You are the host"), "Zwischentitel", 6),
                    Text(
                        T.X(
                            "Du bekommst einen Code und schickst ihn deinem Freund. Bis zu drei Freunde passen dazu, jeder bekommt einen eigenen Code.",
                            "You get a code and send it to your friend. Up to three friends can join, each gets their own code."
                        ),
                        "Text",
                        16
                    ),
                    los
                )
            );
            var feld = Feld(T.X("Code deines Freundes", "Your friend's code"));
            var urteil = Text("", "Text", 0, 6);
            urteil.Foreground = F("Warnung");
            An(urteil, false);
            var rein = Knopf(T.X("Verbinden", "Connect"), null, true);
            rein.Margin = new Thickness(0, 12, 0, 0);
            rein.IsEnabled = false;
            Action<bool> pruefen = streng =>
            {
                var u = Sitzung.Pruefen(feld.Text);
                rein.IsEnabled = u == Sitzung.CodeUrteil.Einladung && !beschaeftigt;
                var t = u == Sitzung.CodeUrteil.Leer ? "" : Texte.Urteil(u, false);
                Setze(urteil, t);
                An(urteil, t != "");
            };
            Action verbinden = () =>
            {
                if (Sitzung.Pruefen(feld.Text) == Sitzung.CodeUrteil.Einladung)
                    Beitreten(feld.Text);
                else
                    pruefen(true);
            };
            rein.Click += (o, e) => verbinden();
            feld.TextChanged += (o, e) => pruefen(false);
            feld.KeyDown += (o, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    verbinden();
                }
            };
            if (app.Uebergabe is string mit && Sitzung.Pruefen(mit) == Sitzung.CodeUrteil.Einladung)
                feld.Text = mit.Trim();
            var rechts = Karte(
                Stapel(
                    Text(T.X("Du hast einen Code bekommen", "You have received a code"), "Zwischentitel", 6),
                    Text(
                        T.X(
                            "Füge ihn hier ein. Du kannst auch die ganze Nachricht einfügen.",
                            "Paste it here. You can also paste the whole message."
                        ),
                        "Text",
                        12
                    ),
                    feld,
                    urteil,
                    rein
                )
            );
            seite.Children.Add(Zwei(links, rechts));
            seite.Children.Add(Vorsicht());
            malen = () =>
            {
                los.IsEnabled = !beschaeftigt;
                pruefen(false);
                An(ohne, app.Spielordner == null);
            };

            seite.Children.Add(
                Karte(
                    Stapel(
                        Text(T.X("So startet ihr die Kampagne im Spiel", "How to start the campaign in the game"), "Zwischentitel", 10),
                        Zwei(
                            Stapel(Text(T.X("Wer einlädt", "The host"), "LeiserText"), Schritte(SchritteGastgeber())),
                            Stapel(Text(T.X("Wer beitritt", "Those who join"), "LeiserText"), Schritte(SchritteFreund()))
                        ),
                        Text(
                            T.X(
                                "Die Geschichte läuft für alle gemeinsam. Wer eingeladen hat, speichert auch.",
                                "The story runs for everybody together. The host is also the one who saves."
                            ),
                            "LeiserText",
                            0,
                            8
                        )
                    )
                )
            );
            seite.Children.Add(
                Karte(
                    Stapel(
                        Text(T.X("Ihr sitzt im selben Haus?", "Are you in the same house?"), "Zwischentitel", 6),
                        Text(
                            T.X(
                                "Dann geht es auch ohne Code. Sind alle PCs im selben Netzwerk, zeigt Sacred die Partie von selbst unter „Lokales Netzwerk“ an.",
                                "Then it also works without a code. If all PCs are in the same network, Sacred shows the game under “LAN” by itself."
                            ),
                            "Text",
                            6
                        ),
                        Text(
                            T.X(
                                "Fehlt sie dort, nehmt trotzdem einen Code. Er funktioniert auch im Heimnetz.",
                                "If it is missing there, use a code anyway. It also works in the home network."
                            ),
                            "LeiserText"
                        )
                    ),
                    4
                )
            );
        }

        void Einladen() =>
            Mit(
                b =>
                {
                    var s = Sitzung.AlsGastgeber(Umgebung(), b);
                    s.Einladen();
                    return s;
                },
                null
            );

        void Beitreten(string code) => Mit(b => Sitzung.AlsGast(Umgebung(), code, b), code);

        static NetzUmgebung Umgebung() => NetzUmgebung.AusArgumenten(Einladung.Argumente);

        async void Mit(Func<Steckbrief, Sitzung> neu, string code)
        {
            if (beschaeftigt)
                return;
            beschaeftigt = true;
            malen?.Invoke();
            app.Meldung(T.X("Einen Moment, ich sehe mir dein Spiel an.", "One moment, I am looking at your game."));
            var ordner = app.Spielordner;
            try
            {
                await Einladung.Letztes;
                var s = await Task.Run(() => neu(Steckbrief.Lesen(ordner)));
                if (s != null)
                {
                    app.Meldung("");
                    Einladung.Starten(app, s, code);
                }
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(T.X("Dein Spielordner lässt sich nicht lesen: ", "Your game folder cannot be read: ") + e.Message, true);
            }
            finally
            {
                beschaeftigt = false;
                Zeigen();
            }
        }

        async void NeuVergleichen()
        {
            var s = Einladung.Jetzt;
            if (s == null)
            {
                Zeigen();
                return;
            }
            if (beschaeftigt)
                return;
            beschaeftigt = true;
            var ordner = app.Spielordner;
            try
            {
                var b = await Task.Run(() => Steckbrief.Lesen(ordner));
                s.Aktualisieren(b);
                app.Meldung(T.X("Neu verglichen.", "Compared again."));
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(e.Message, true);
            }
            finally
            {
                beschaeftigt = false;
                Zeigen();
            }
        }

        UIElement Verlauf()
        {
            var t = new TextBox
            {
                IsReadOnly = true,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13,
                Background = F("Tief"),
                Foreground = F("Leise"),
                BorderBrush = F("Linie"),
                Padding = new Thickness(10),
                MaxHeight = 200,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            };
            var innen = Stapel(
                t,
                Knopf(T.X("Verlauf kopieren", "Copy history"), () => Kopieren(t.Text, T.X("Verlauf kopiert.", "History copied.")))
            );
            ((Button)innen.Children[1]).Margin = new Thickness(0, 10, 0, 0);
            An(innen, false);
            var auf = Knopf("", null);
            Action zeigen = () =>
            {
                bool offen = innen.Visibility == Visibility.Visible;
                ((TextBlock)auf.Content).Text = offen
                    ? T.X("Verlauf ausblenden", "Hide history")
                    : T.X("Es klappt nicht? Verlauf zeigen", "It does not work? Show history");
                System.Windows.Automation.AutomationProperties.SetName(auf, ((TextBlock)auf.Content).Text);
                if (offen)
                {
                    string x;
                    lock (Einladung.Verlauf)
                        x = string.Join("\r\n", Einladung.Verlauf);
                    if (t.Text != x)
                    {
                        t.Text = x;
                        t.ScrollToEnd();
                    }
                }
            };
            auf.Click += (o, e) =>
            {
                An(innen, innen.Visibility != Visibility.Visible);
                zeigen();
            };
            malen += () => zeigen();
            return Stapel(
                auf,
                innen,
                Text(
                    T.X("Im Verlauf stehen keine Codes und keine Adressen.", "The history contains no codes and no addresses."),
                    "LeiserText",
                    0,
                    4
                )
            );
        }

        sealed class AmpelFeld
        {
            internal StackPanel Alles;
            internal Action<PlatzBild> Malen;
        }

        AmpelFeld AmpelBauen(Sitzung s)
        {
            var f = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            object vorA = null,
                vorB = null;
            bool vorFrei = false,
                alleZeigen = false;
            PlatzBild letztes = null;
            void Malen(PlatzBild p)
            {
                letztes = p;
                An(f, p.Anderer != null);
                if (p.Anderer == null || (vorA == p.Anderer && vorB == s.Eigener && vorFrei == s.Freigegeben))
                    return;
                vorA = p.Anderer;
                vorB = s.Eigener;
                vorFrei = s.Freigegeben;
                f.Children.Clear();
                var g = Abgleich.Vergleichen(s.Eigener, p.Anderer, !s.Gast);
                var l = Lampe(18);
                l.Fill = Farbe(g.Farbe);
                var kopf = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
                kopf.Children.Add(l);
                var k = Text(Texte.AmpelKurz(g.Farbe), "Zwischentitel");
                k.Margin = new Thickness(0);
                kopf.Children.Add(k);
                f.Children.Add(kopf);
                foreach (var x in g.Punkte)
                {
                    var z = new Grid { Margin = new Thickness(3, 0, 0, 9) };
                    z.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
                    z.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(112) });
                    z.ColumnDefinitions.Add(new ColumnDefinition());
                    var q = Lampe(11);
                    q.Fill = Farbe(x.Farbe);
                    q.VerticalAlignment = VerticalAlignment.Top;
                    q.HorizontalAlignment = HorizontalAlignment.Left;
                    q.Margin = new Thickness(0, 6, 0, 0);
                    var ti = Text(x.Titel);
                    ti.FontWeight = FontWeights.SemiBold;
                    var te = Stapel(Text(x.Text));
                    if (x.Schritt != "")
                        te.Children.Add(Text(x.Schritt, "LeiserText"));
                    Grid.SetColumn(ti, 1);
                    Grid.SetColumn(te, 2);
                    z.Children.Add(q);
                    z.Children.Add(ti);
                    z.Children.Add(te);
                    f.Children.Add(z);
                    int n = alleZeigen || x.Einzeln.Count <= 5 ? x.Einzeln.Count : 3;
                    foreach (var e in x.Einzeln.Take(n))
                    {
                        var t = Text("", "Text", 0, 5);
                        t.Inlines.Clear();
                        t.Inlines.Add(
                            new Run(e.Name)
                            {
                                FontWeight = FontWeights.SemiBold,
                                Foreground = Farbe(e.Farbe) == F("Rot") ? F("Warnung") : Farbe(e.Farbe),
                            }
                        );
                        t.Inlines.Add(new Run(": " + e.Text + ". "));
                        t.Inlines.Add(new Run(e.Schritt) { Foreground = F("Leise") });
                        te.Children.Add(t);
                    }
                    if (x.Einzeln.Count > 5)
                    {
                        var b = Knopf(
                            alleZeigen
                                ? T.X("Weniger zeigen", "Show fewer")
                                : T.X("Alle " + x.Einzeln.Count + " zeigen", "Show all " + x.Einzeln.Count),
                            () =>
                            {
                                alleZeigen = !alleZeigen;
                                vorA = null;
                                Malen(letztes);
                            }
                        );
                        b.Margin = new Thickness(0, 9, 0, 0);
                        te.Children.Add(b);
                    }
                }
                var knoepfe = Reihe();
                knoepfe.Margin = new Thickness(0, 6, 0, 0);
                if (g.Farbe != Ampel.Gruen)
                {
                    if (s.Gast && !s.Freigegeben)
                    {
                        var b = Knopf(
                            T.X("Trotzdem beitreten", "Join anyway"),
                            () =>
                            {
                                if (
                                    g.Farbe != Ampel.Rot
                                    || app.Frage(
                                        T.X("Trotzdem beitreten?", "Join anyway?"),
                                        T.X(
                                            "Eure Spiele passen noch nicht zusammen. Das Spiel kann abstürzen, oder ihr seht Verschiedenes. Kaputt geht dabei nichts, aber sichere vorher deinen Helden.",
                                            "Your games do not fit together yet. The game may crash, or you may see different things. Nothing breaks, but back up your hero first."
                                        ),
                                        T.X("Trotzdem beitreten", "Join anyway"),
                                        T.X("Zurück", "Back")
                                    )
                                )
                                {
                                    s.Freigeben();
                                    Zeigen();
                                }
                            },
                            g.Farbe == Ampel.Gelb
                        );
                        knoepfe.Children.Add(b);
                    }
                    var paket = p.Anderer.Paket;
                    if (s.Gast && !string.IsNullOrEmpty(paket) && g.Punkte.Any(x => x.Einzeln.Count > 0))
                        knoepfe.Children.Add(
                            Knopf(
                                T.X("Paket-Code des Gastgebers kopieren und Mods öffnen", "Copy the host's package code and open Mods"),
                                () =>
                                {
                                    Kopieren(paket, T.X("Paket-Code kopiert. Füge ihn hier ein.", "Package code copied. Paste it here."));
                                    app.Zeige("mods", "code");
                                }
                            )
                        );
                    knoepfe.Children.Add(Knopf(T.X("Noch einmal vergleichen", "Compare again"), NeuVergleichen));
                }
                if (knoepfe.Children.Count > 0)
                    f.Children.Add(knoepfe);
            }
            return new AmpelFeld { Alles = f, Malen = Malen };
        }

        static Brush LampeFuer(PlatzBild p) =>
            p.Lage == Lage.Verbunden ? F("Gut")
            : p.Lage == Lage.Fehler ? F("Rot")
            : p.Lage == Lage.Unterbrochen || p.Lage == Lage.AntwortZeigen || p.Grund == Grund.FreundWeg || p.Grund == Grund.CodeNeu ? gelb
            : F("Tuerkis");

        static Border CodeKasten(out TextBlock t)
        {
            t = new TextBlock
            {
                FontFamily = new FontFamily("Consolas"),
                FontSize = 25,
                Foreground = F("Schrift"),
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            return new Border
            {
                Background = F("Tief"),
                BorderBrush = F("Tuerkis"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(16, 11, 16, 12),
                Margin = new Thickness(0, 14, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = t,
            };
        }

        static string Ping(PlatzBild p) => p.Lage == Lage.Verbunden && p.Ping >= 0 ? T.X("Verzögerung ", "Delay ") + p.Ping + " ms" : "";

        static Grid Kopf(string name, out Ellipse lampe, out TextBlock kurz, out TextBlock ping)
        {
            var g = new Grid();
            for (int i = 0; i < 4; i++)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 2 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
            lampe = Lampe(15);
            var n = Text(name, "Zwischentitel");
            n.Margin = new Thickness(0, 0, 14, 0);
            kurz = Text("", "LeiserText");
            kurz.VerticalAlignment = VerticalAlignment.Center;
            ping = Text("", "LeiserText");
            ping.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(n, 1);
            Grid.SetColumn(kurz, 2);
            Grid.SetColumn(ping, 3);
            g.Children.Add(lampe);
            g.Children.Add(n);
            g.Children.Add(kurz);
            g.Children.Add(ping);
            g.Margin = new Thickness(0, 0, 0, 6);
            return g;
        }

        static string Nachricht(string code) =>
            T.X(
                "Komm in meine Sacred-Partie!\r\n1. Öffne die Ancaria-Zentrale, Seite „Zusammen spielen“.\r\n2. Füge diesen Code ein: ",
                "Join my Sacred game!\r\n1. Open Ancaria-Zentrale, page “Play together”.\r\n2. Paste this code: "
            )
            + code
            + T.X("\r\nDer Code ist nur für dich. Gib ihn bitte nicht weiter.", "\r\nThe code is only for you. Please do not pass it on.");

        void Gastgeber(Sitzung s)
        {
            var karten = new Dictionary<int, KeyValuePair<UIElement, Action<PlatzBild>>>();
            var liste = new StackPanel();
            var kaputt = Text(Texte.Kaputt, "Text", 14);
            kaputt.Foreground = F("Warnung");
            int gezaehlt = 0;
            seite.Children.Add(Text(T.X("Deine Einladung", "Your invitation"), "Titel", 2));
            seite.Children.Add(
                Text(
                    T.X(
                        "Lass dieses Programm offen, solange ihr spielt. Du kannst die Seite wechseln.",
                        "Keep this program open while you play. You can switch pages."
                    ),
                    "LeiserText",
                    16
                )
            );
            seite.Children.Add(kaputt);
            seite.Children.Add(liste);
            var noch = Knopf(T.X("Noch einen Freund einladen", "Invite another friend"), () =>
            {
                if (s.Einladen() == 0)
                    app.Meldung(T.X("Mehr als drei Freunde gehen nicht.", "More than three friends are not possible."), true);
            });
            var ende = Knopf(T.X("Einladung beenden", "End invitation"), () =>
            {
                if (
                    !s.Stand.Plaetze.Any(p => p.Lage == Lage.Verbunden)
                    || app.Frage(
                        T.X("Einladung beenden?", "End invitation?"),
                        T.X(
                            "Deine Freunde fliegen dann aus der Partie. Eure Codes gelten nicht mehr.",
                            "Your friends will then drop out of the game. Your codes no longer work."
                        ),
                        T.X("Beenden", "End"),
                        T.X("Weiterspielen", "Keep playing")
                    )
                )
                    Einladung.Beenden();
            });
            var knoepfe = Reihe(noch, ende);
            knoepfe.Margin = new Thickness(0, 0, 0, 10);
            seite.Children.Add(knoepfe);
            seite.Children.Add(Vorsicht());

            var kopf = Kopf(T.X("Deine Partie", "Your game"), out var gl, out var gk, out _);
            var gt = Text("", "Text");
            var gs = Schritte(SchritteGastgeber());
            gs.Margin = new Thickness(0, 10, 0, 0);
            seite.Children.Add(Karte(Stapel(kopf, gt, gs)));
            seite.Children.Add(Verlauf());
            malen += () =>
            {
                var b = s.Stand;
                An(kaputt, b.Kaputt);
                An(noch, b.Plaetze.Count < Sitzung.MaxFreunde && !b.Kaputt);
                foreach (var weg in karten.Keys.Where(n => b.Plaetze.All(p => p.Nr != n)).ToList())
                {
                    liste.Children.Remove(karten[weg].Key);
                    karten.Remove(weg);
                }
                foreach (var p in b.Plaetze)
                {
                    if (!karten.TryGetValue(p.Nr, out var k))
                    {
                        karten[p.Nr] = k = PlatzKarte(s, p.Nr, ++gezaehlt);
                        liste.Children.Add(k.Key);
                    }
                    k.Value(p);
                }
                bool offen = b.Spiel != null;
                gl.Fill =
                    offen ? F("Gut")
                    : b.ServerOhneMeldung ? gelb
                    : F("Leise");
                Setze(gk, offen ? T.X("offen", "open") : T.X("noch nicht offen", "not open yet"));
                An(gs, !offen);
                Setze(
                    gt,
                    offen
                            ? T.X("„", "“")
                                + b.Spiel.Name
                                + T.X("“, ", "”, ")
                                + b.Spiel.Spieler
                                + T.X(" von ", " of ")
                                + b.Spiel.Hoechstens
                                + T.X(
                                    " Spielern. Verbundene Freunde sehen sie in ihrer Spieleliste.",
                                    " players. Connected friends see it in their game list."
                                )
                        : b.ServerOhneMeldung
                            ? T.X(
                                "Sacred hat eine Partie offen, aber SacredBild meldet sie nicht. Prüf, ob in der SacredBild.ini unter [Net] Relay=1 steht, und starte das Spiel neu.",
                                "Sacred has a game open, but SacredBild does not announce it. Check that SacredBild.ini says Relay=1 under [Net], and restart the game."
                            )
                        : T.X(
                            "Du kannst sie jetzt schon öffnen. Ich erkenne sie von selbst.",
                            "You can open it now. I notice it by myself."
                        )
                );
            };
        }

        KeyValuePair<UIElement, Action<PlatzBild>> PlatzKarte(Sitzung s, int nr, int zahl)
        {
            var kopf = Kopf(T.X("Freund ", "Friend ") + zahl, out var lampe, out var kurz, out var ping);
            var lang = Text("");
            var kasten = CodeKasten(out var code);
            PlatzBild jetzt = null;
            var kopieren = Reihe(
                Knopf(
                    T.X("Einladung kopieren", "Copy invitation"),
                    () =>
                        Kopieren(
                            Nachricht(jetzt.Code),
                            T.X("Einladung kopiert. Schick sie deinem Freund.", "Invitation copied. Send it to your friend.")
                        ),
                    true
                ),
                Knopf(T.X("Nur den Code kopieren", "Copy the code only"), () => Kopieren(jetzt.Code, T.X("Code kopiert.", "Code copied.")))
            );
            var feld = Feld(T.X("Antwort deines Freundes", "Your friend's answer"));
            var urteil = Text("", "Text", 0, 6);
            An(urteil, false);
            Action nehmen = () =>
            {
                var u = Sitzung.Pruefen(feld.Text);
                bool gut = u == Sitzung.CodeUrteil.Antwort && s.AntwortEingeben(feld.Text);
                Setze(
                    urteil,
                    gut
                            ? T.X(
                                "Antwort angenommen. Ich suche den Weg zu deinem Freund.",
                                "Answer accepted. I am looking for the way to your friend."
                            )
                        : u == Sitzung.CodeUrteil.Antwort ? Texte.AntwortPasstNicht
                        : Texte.Urteil(u, true)
                );
                urteil.Foreground = gut ? F("Gut") : F("Warnung");
                An(urteil, true);
                if (gut)
                    feld.Text = "";
            };
            var ok = Knopf(T.X("Antwort eingeben", "Enter answer"), nehmen, false, 0);
            ok.Margin = new Thickness(10, 0, 0, 0);
            feld.KeyDown += (o, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    nehmen();
                }
            };
            var zeile = new Grid();
            zeile.ColumnDefinitions.Add(new ColumnDefinition());
            zeile.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(ok, 1);
            zeile.Children.Add(feld);
            zeile.Children.Add(ok);
            zeile.MaxWidth = 620;
            zeile.HorizontalAlignment = HorizontalAlignment.Stretch;
            var antwort = Stapel(
                Text(
                    T.X(
                        "Hat dein Freund dir eine Antwort geschickt? Dann füge sie hier ein.",
                        "Did your friend send you an answer? Then paste it here."
                    ),
                    "LeiserText",
                    7,
                    8
                ),
                zeile,
                urteil
            );
            zeile.HorizontalAlignment = HorizontalAlignment.Left;
            zeile.Width = 620;
            antwort.SizeChanged += (o, e) => zeile.Width = Math.Min(620, Math.Max(200, antwort.ActualWidth));
            var ampel = AmpelBauen(s);
            var weg = Knopf(T.X("Diese Einladung zurücknehmen", "Take back this invitation"), () =>
            {
                if (
                    jetzt.Lage != Lage.Verbunden
                    || app.Frage(
                        T.X("Einladung zurücknehmen?", "Take back invitation?"),
                        T.X(
                            "Dieser Freund fliegt dann aus der Partie, und sein Code gilt nicht mehr.",
                            "This friend will then drop out of the game, and their code no longer works."
                        ),
                        T.X("Zurücknehmen", "Take back"),
                        T.X("Lassen", "Keep")
                    )
                )
                    s.Entfernen(nr);
            });
            weg.Margin = new Thickness(0, 14, 0, 0);
            var karte = Karte(Stapel(kopf, lang, kasten, kopieren, antwort, ampel.Alles, weg));
            return new KeyValuePair<UIElement, Action<PlatzBild>>(karte, p =>
            {
                jetzt = p;
                lampe.Fill = LampeFuer(p);
                Setze(kurz, Texte.Kurz(p, false));
                Setze(ping, Ping(p));
                Setze(lang, Texte.Lang(p, false));
                Setze(code, p.Code);
                bool da = p.Lage == Lage.Verbunden || p.Lage == Lage.Unterbrochen;
                An(kasten, p.Code != "" && !da);
                An(kopieren, p.Code != "" && !da);
                An(antwort, p.Code != "" && !da);
                if (da)
                    An(urteil, false);
                ampel.Malen(p);
            });
        }

        void Freund(Sitzung s)
        {
            seite.Children.Add(Text(T.X("Du trittst einem Freund bei", "You are joining a friend"), "Titel", 2));
            seite.Children.Add(
                Text(
                    T.X(
                        "Lass dieses Programm offen, solange ihr spielt. Du kannst die Seite wechseln.",
                        "Keep this program open while you play. You can switch pages."
                    ),
                    "LeiserText",
                    16
                )
            );
            var kopf = Kopf(T.X("Gastgeber", "Host"), out var lampe, out var kurz, out var ping);
            var lang = Text("");
            var kasten = CodeKasten(out var antwort);
            var kopieren = Reihe(
                Knopf(
                    T.X("Antwort kopieren", "Copy answer"),
                    () => Kopieren(antwort.Text, T.X("Antwort kopiert. Schick sie dem Gastgeber.", "Answer copied. Send it to the host.")),
                    true
                )
            );
            var nurIhm = Text(
                T.X(
                    "Schick die Antwort nur ihm. In ihr steckt die Internetadresse deines PCs.",
                    "Send the answer only to them. It contains the internet address of your PC."
                ),
                "LeiserText",
                0,
                2
            );
            var ampel = AmpelBauen(s);
            var nochmal = Knopf(T.X("Noch einmal versuchen", "Try again"), () =>
            {
                var c = Einladung.Code;
                Einladung.Beenden();
                Beitreten(c);
            });
            var ende = Knopf(T.X("Verbindung beenden", "End connection"), Einladung.Beenden);
            var knoepfe = Reihe(nochmal, ende);
            knoepfe.Margin = new Thickness(0, 14, 0, -8);
            seite.Children.Add(Karte(Stapel(kopf, lang, kasten, kopieren, nurIhm, ampel.Alles, knoepfe)));

            var k2 = Kopf(T.X("Die Partie", "The game"), out var gl, out var gk, out _);
            var gt = Text("");
            var gs = Schritte(SchritteFreund());
            gs.Margin = new Thickness(0, 10, 0, 0);
            var hilfe = HostsHilfe();
            var spiel = Karte(Stapel(k2, gt, gs, new Border { Child = hilfe }));
            var hilfeRahmen = (Border)hilfe.Parent;
            seite.Children.Add(spiel);
            seite.Children.Add(Verlauf());
            malen += () =>
            {
                var b = s.Stand;
                var p = b.Plaetze.FirstOrDefault() ?? new PlatzBild();
                lampe.Fill = b.Kaputt ? F("Rot") : LampeFuer(p);
                Setze(
                    kurz,
                    b.Kaputt ? T.X("Keine Verbindung", "No connection")
                        : b.Plaetze.Count == 0 ? T.X("Startet", "Starting")
                        : Texte.Kurz(p, true)
                );
                Setze(ping, Ping(p));
                Setze(
                    lang,
                    b.Kaputt ? Texte.Kaputt
                        : b.Plaetze.Count == 0 ? T.X("Einen Moment.", "One moment.")
                        : Texte.Lang(p, true)
                );
                Setze(antwort, p.Antwort);
                bool zeigen = p.Antwort != "" && p.Lage == Lage.AntwortZeigen;
                An(kasten, zeigen);
                An(kopieren, zeigen);
                An(nurIhm, zeigen);
                ampel.Malen(p);
                An(nochmal, p.Lage == Lage.Fehler || b.Kaputt);
                bool da = p.Lage == Lage.Verbunden || p.Lage == Lage.Unterbrochen;
                An(spiel, da);
                Beschriften(
                    ende,
                    da ? T.X("Verbindung beenden", "End connection")
                        : p.Lage == Lage.Fehler || b.Kaputt ? T.X("Zurück", "Back")
                        : T.X("Abbrechen", "Cancel")
                );
                gl.Fill = b.InDerListe ? F("Gut") : F("Leise");
                An(gs, b.InDerListe);
                An(hilfeRahmen, b.InDerListe);
                Setze(
                    gk,
                    b.InDerListe ? T.X("steht in deiner Spieleliste", "is in your game list")
                        : b.Spiel == null ? T.X("noch nicht offen", "not open yet")
                        : T.X("wartet", "waiting")
                );
                Setze(
                    gt,
                    b.InDerListe
                            ? T.X("„", "“")
                                + b.Spiel.Name
                                + T.X("“, ", "”, ")
                                + b.Spiel.Spieler
                                + T.X(" von ", " of ")
                                + b.Spiel.Hoechstens
                                + T.X(" Spielern.", " players.")
                        : b.Spiel == null
                            ? T.X(
                                "Der Gastgeber hat noch keine Partie offen. Sobald er sie öffnet, erscheint sie bei dir.",
                                "The host has no game open yet. As soon as they open it, it appears for you."
                            )
                        : !s.Freigegeben
                            ? T.X(
                                "Der Gastgeber hat eine Partie offen. Sieh dir zuerst den Vergleich oben an.",
                                "The host has a game open. Look at the comparison above first."
                            )
                        : T.X("Gleich steht sie in deiner Spieleliste.", "It will be in your game list in a moment.")
                );
            };
        }

        StackPanel HostsHilfe()
        {
            var t = Text("", "LeiserText", 8);
            var rein = Knopf(T.X("In die SacredBild.ini eintragen", "Enter it in SacredBild.ini"), null);
            var raus = Knopf(T.X("Eintrag wieder entfernen", "Remove the entry again"), null);
            var f = Stapel(
                Text(T.X("Die Partie steht nicht in der Liste?", "The game is not in the list?"), "Text", 2, 14),
                t,
                Reihe(rein, raus)
            );
            Action zeigen = () =>
            {
                var o = app.Spielordner;
                bool geht = HostsEintrag.Moeglich(o),
                    da = HostsEintrag.Da(o);
                An(f, geht);
                An(rein, geht && !da);
                An(raus, da);
                Setze(
                    t,
                    da
                        ? T.X(
                            "Die Adresse 127.77.1.1 steht in deiner SacredBild.ini. Sie führt nur zu diesem Programm auf deinem PC. Starte Sacred neu, damit sie gilt.",
                            "The address 127.77.1.1 is in your SacredBild.ini. It only leads to this program on your PC. Restart Sacred so that it takes effect."
                        )
                        : T.X(
                            "Warte ein paar Sekunden. Hilft das nicht, kann ich SacredBild sagen, wo die Partie zu finden ist.",
                            "Wait a few seconds. If that does not help, I can tell SacredBild where to find the game."
                        )
                );
            };
            zeigen();
            int um = Environment.TickCount;
            malen += () =>
            {
                if (Environment.TickCount - um > 3000)
                {
                    um = Environment.TickCount;
                    zeigen();
                }
            };
            Action<bool> tun = setzen =>
            {
                try
                {
                    if (setzen)
                        HostsEintrag.Setzen(app.Spielordner);
                    else
                        HostsEintrag.Zurueck(app.Spielordner);
                    app.Meldung(
                        setzen
                            ? T.X("Eingetragen. Starte Sacred jetzt neu.", "Entered. Restart Sacred now.")
                            : T.X("Der Eintrag ist wieder weg.", "The entry is gone again.")
                    );
                }
                catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
                {
                    app.Meldung(
                        T.X("Die SacredBild.ini lässt sich nicht ändern: ", "SacredBild.ini cannot be changed: ") + e.Message,
                        true
                    );
                }
                zeigen();
            };
            rein.Click += (o, e) =>
            {
                if (
                    app.Frage(
                        T.X("SacredBild.ini ändern?", "Change SacredBild.ini?"),
                        T.X(
                            "Ich trage unter [Net] bei Hosts die Adresse 127.77.1.1 ein. Sie führt nur zu diesem Programm auf deinem PC. Vorher lege ich eine Sicherung an (",
                            "I enter the address 127.77.1.1 at Hosts under [Net]. It only leads to this program on your PC. Before that I make a backup ("
                        )
                            + HostsEintrag.Sicherung
                            + T.X("). Mit einem Klick ist der Eintrag wieder weg.", "). One click removes the entry again."),
                        T.X("Eintragen", "Enter it"),
                        T.X("Nichts ändern", "Change nothing")
                    )
                )
                    tun(true);
            };
            raus.Click += (o, e) => tun(false);
            return f;
        }
    }
}
