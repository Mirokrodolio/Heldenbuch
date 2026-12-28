using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Chronik;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class ChronikSeite : ISeite
    {
        public string Id => "chronik";
        public int Reihenfolge => 55;
        public string Titel => T.X("Heldenchronik", "Hero's Chronicle");
        public string Untertitel =>
            T.X(
                "Lies die Geschichte deiner Helden im Browser oder sichere sie als Datei für Freunde.",
                "Read the story of your heroes in the browser or save it as a file for friends."
            );

        public FrameworkElement Erzeugen(IApp app) => new ChronikAnsicht(app);
    }

    sealed class ChronikAnsicht : DockPanel
    {
        readonly IApp app;
        readonly StackPanel liste = new StackPanel();

        public ChronikAnsicht(IApp app)
        {
            this.app = app;
            var kopf = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
            kopf.Children.Add(Text(T.X("Heldenchronik", "Hero's Chronicle"), "Titel"));
            kopf.Children.Add(
                Text(
                    T.X(
                        "Der Mod „Heldenchronik“ schreibt im Spiel mit, was deine Helden erleben. Bei jedem Speichern kommt der neue Stand hier an.",
                        "The mod \"Hero's Chronicle\" records in the game what your heroes live through. With every save the latest state arrives here."
                    ),
                    "LeiserText"
                )
            );
            SetDock(kopf, Dock.Top);
            Children.Add(kopf);
            Children.Add(
                new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    Content = liste,
                    Focusable = false,
                }
            );
            app.SpielordnerGeaendert += Neu;
            Loaded += (o, e) => Neu();
            Neu();
        }

        static TextBlock Text(string t, string stil, double oben = 0)
        {
            var b = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap };
            if (Application.Current?.TryFindResource(stil) is Style s)
                b.Style = s;
            b.Margin = new Thickness(0, oben, 0, 0);
            return b;
        }

        Button Knopf(string t, string hilfe, Action tu, bool haupt = false)
        {
            var b = new Button
            {
                Content = t,
                ToolTip = hilfe,
                Margin = new Thickness(0, 14, 10, 0),
            };
            if (haupt && Application.Current?.TryFindResource("Hauptknopf") is Style s)
                b.Style = s;
            AutomationProperties.SetName(b, t);
            b.Click += (o, e) =>
            {
                try
                {
                    tu();
                }
                catch (Exception x)
                    when (x is IOException
                        || x is UnauthorizedAccessException
                        || x is InvalidDataException
                        || x is System.ComponentModel.Win32Exception
                    )
                {
                    app.Meldung(T.X("Das hat nicht geklappt: ", "That did not work: ") + x.Message, true);
                }
            };
            return b;
        }

        void Hinweis(string titel, string text)
        {
            liste.Children.Add(Text(titel, "Zwischentitel", 10));
            liste.Children.Add(Text(text, "LeiserText", 4));
        }

        void Neu()
        {
            liste.Children.Clear();
            var o = app.Spielordner;
            if (o == null)
            {
                Hinweis(
                    T.X("Noch kein Spielordner", "No game folder yet"),
                    T.X("Sag der Zentrale zuerst, wo Sacred Gold liegt.", "First tell the app where Sacred Gold is.")
                );
                return;
            }
            if (!Chronikbuch.Installiert(o))
            {
                Hinweis(
                    T.X("Der Mod fehlt noch", "The mod is missing"),
                    T.X(
                        "Installiere den Mod „Ancaria: Heldenchronik“. Danach schreibt er im Spiel von selbst mit.",
                        "Install the mod \"Ancaria: Heldenchronik\". It then records in the game by itself."
                    )
                );
                return;
            }
            System.Collections.Generic.List<Heldenbuch> alle;
            try
            {
                alle = Chronikbuch.Lesen(o);
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException)
            {
                Hinweis(T.X("Gerade nicht lesbar", "Not readable right now"), x.Message);
                return;
            }
            if (alle.Count == 0)
            {
                Hinweis(
                    T.X("Noch keine Geschichte", "No story yet"),
                    T.X(
                        "Spiel ein Stück und speichere. Dann steht hier das erste Kapitel.",
                        "Play a little and save. Then the first chapter appears here."
                    )
                );
                return;
            }
            foreach (var b in alle)
                liste.Children.Add(Karte(o, b));
        }

        FrameworkElement Karte(string o, Heldenbuch b)
        {
            var s = new StackPanel();
            s.Children.Add(Text(b.Titel, "Zwischentitel"));
            s.Children.Add(
                Text(
                    b.Klasse
                        + "  ·  "
                        + b.Kapitel
                        + (b.Kapitel == 1 ? T.X(" Kapitel", " chapter") : T.X(" Kapitel", " chapters"))
                        + "  ·  "
                        + T.X("Stand vom ", "as of ")
                        + b.Stand.ToString(
                            T.Deutsch ? "d.M.yyyy, HH:mm" : "d MMM yyyy, HH:mm",
                            System.Globalization.CultureInfo.InvariantCulture
                        ),
                    "LeiserText",
                    2
                )
            );
            if (b.LetzterAbsatz.Length > 0)
            {
                var z = Text(T.Deutsch ? "„" + b.LetzterAbsatz + "“" : "\"" + b.LetzterAbsatz + "\"", "Text", 10);
                z.FontStyle = FontStyles.Italic;
                z.MaxHeight = 66;
                z.TextTrimming = TextTrimming.CharacterEllipsis;
                s.Children.Add(z);
            }
            var k = new WrapPanel();
            s.Children.Add(k);
            k.Children.Add(
                Knopf(
                    T.X("Im Browser lesen", "Read in the browser"),
                    T.X("Öffnet diese Chronik als Buch in deinem Browser.", "Opens this chronicle as a book in your browser."),
                    () =>
                    {
                        var ziel = Path.Combine(Path.GetTempPath(), "Ancaria-Chronik");
                        Directory.CreateDirectory(ziel);
                        ziel = Path.Combine(ziel, Chronikbuch.Dateiname(b));
                        Chronikbuch.Schreiben(o, b, ziel);
                        Process.Start(new ProcessStartInfo(ziel) { UseShellExecute = true })?.Dispose();
                        app.Meldung(T.X("Die Chronik öffnet sich im Browser.", "The chronicle opens in the browser."));
                    },
                    true
                )
            );
            k.Children.Add(
                Knopf(
                    T.X("Als Datei sichern ...", "Save as a file ..."),
                    T.X(
                        "Speichert das ganze Buch in einer einzigen Datei, die du verschicken kannst.",
                        "Saves the whole book in one single file you can send to friends."
                    ),
                    () =>
                    {
                        var d = new Microsoft.Win32.SaveFileDialog
                        {
                            FileName = Chronikbuch.Dateiname(b),
                            Filter = T.X("Webseite", "Web page") + "|*.html",
                            DefaultExt = ".html",
                        };
                        if (d.ShowDialog(app.Fenster) == true)
                        {
                            Chronikbuch.Schreiben(o, b, d.FileName);
                            app.Meldung(T.X("Gesichert: ", "Saved: ") + d.FileName);
                        }
                    }
                )
            );
            var r = new Border { Child = s };
            if (Application.Current?.TryFindResource("Karte") is Style st)
                r.Style = st;
            else
            {
                r.Padding = new Thickness(16);
                r.BorderThickness = new Thickness(1);
                r.BorderBrush = Brushes.DimGray;
            }
            r.Margin = new Thickness(0, 0, 14, 14);
            return r;
        }
    }
}
