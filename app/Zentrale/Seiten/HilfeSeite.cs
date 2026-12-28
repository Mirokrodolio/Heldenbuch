using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class HilfeSeite : ISeite
    {
        public string Id => "hilfe";
        public int Reihenfolge => 90;
        public string Titel => T.X("Hilfe", "Help");
        public string Untertitel =>
            T.X(
                "Fehler verstehen, einen Bericht packen und wichtige Ordner öffnen.",
                "Understand errors, pack a report and open important folders."
            );

        public FrameworkElement Erzeugen(IApp app) => new HilfeAnsicht((IAppMehr)app);

        public static string Sprechstunde()
        {
            var o = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && o != null; i++)
            {
                foreach (var p in new[] { @"web\sprechstunde", "sprechstunde", @"Webseiten\sprechstunde" })
                {
                    var d = Path.Combine(o, p);
                    if (!Directory.Exists(d))
                        continue;
                    var x = Path.Combine(d, "index.html");
                    if (File.Exists(x))
                        return x;
                    x = Directory.GetFiles(d, "*.html").FirstOrDefault();
                    if (x != null)
                        return x;
                }
                o = Path.GetDirectoryName(o.TrimEnd('\\'));
            }
            return null;
        }
    }

    public sealed class HilfeAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly StackPanel s = new StackPanel();

        public HilfeAnsicht(IAppMehr app)
        {
            this.app = app;
            Children.Add(Bau.Rollen(s));
            Neu();
            app.SpielordnerGeaendert += Neu;
            app.InfoGeaendert += () =>
            {
                if (IsLoaded)
                    Neu();
            };
        }

        void Neu()
        {
            s.Children.Clear();
            s.Children.Add(
                Bau.Kopf(T.X("Hilfe", "Help"), T.X("Etwas klappt nicht? Fang links an.", "Something not working? Start on the left."))
            );
            var o = app.Spielordner;
            var seite = HilfeSeite.Sprechstunde();
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            Border K(string sym, string titel, string text, Button b, UIElement mehr = null)
            {
                var d = new DockPanel();
                var i = Bau.Symbol(sym, 44, Bau.Farbe("Gold"), 1.2);
                i.HorizontalAlignment = HorizontalAlignment.Left;
                i.Margin = new Thickness(0, 2, 0, 12);
                DockPanel.SetDock(i, Dock.Top);
                d.Children.Add(i);
                b.HorizontalAlignment = HorizontalAlignment.Left;
                b.Margin = new Thickness(0, 16, 0, 0);
                DockPanel.SetDock(b, Dock.Bottom);
                d.Children.Add(b);
                d.Children.Add(Bau.Stapel(Bau.Text(titel, "Zwischentitel", 6), Bau.Text(text, "LeiserText"), mehr));
                var k = Bau.Karte(d);
                k.Padding = new Thickness(22, 18, 22, 20);
                return k;
            }
            var b1 = Bau.Knopf(
                T.X("Sprechstunde öffnen", "Open the error check"),
                () => app.Oeffnen(HilfeSeite.Sprechstunde()),
                T.X(
                    "Öffnet eine Seite in deinem Browser. Sie funktioniert ohne Internet.",
                    "Opens a page in your browser. It works without internet."
                ),
                "hilfe",
                "Hauptknopf"
            );
            b1.IsEnabled = seite != null;
            UIElement hin =
                seite == null
                    ? Rot(
                        T.X(
                            "Die Seite liegt nicht neben der Zentrale (Ordner web\\sprechstunde). Entpack die ganze ZIP-Datei noch einmal.",
                            "The page is not next to this program (folder web\\sprechstunde). Unzip the whole ZIP file again."
                        )
                    )
                : o == null ? null
                : Bau.Text(
                    T.X(
                        "Die Protokolle heißen SacredBild.log und SacredGear.log und liegen im Spielordner.",
                        "The logs are called SacredBild.log and SacredGear.log and are in the game folder."
                    ),
                    "KleinerText",
                    new Thickness(0, 10, 0, 0)
                );
            g.Children.Add(
                K(
                    "hilfe",
                    T.X("Fehler-Sprechstunde", "Error check"),
                    T.X(
                        "Zieh dein Protokoll auf die Seite. Sie sagt dir in normalen Worten, was los ist und was du tun kannst. Die Datei bleibt auf deinem PC.",
                        "Drag your log onto the page. It tells you in plain words what is wrong and what you can do. The file stays on your PC."
                    ),
                    b1,
                    hin
                )
            );
            var b2 = Bau.Knopf(
                T.X("Bericht auf den Desktop legen", "Put a report on the desktop"),
                Packen,
                T.X(
                    "Packt Protokolle, Versionen und Mod-Liste in eine ZIP-Datei. Verschickt wird nichts.",
                    "Packs logs, versions and the mod list into a ZIP file. Nothing is sent."
                ),
                "packer"
            );
            b2.IsEnabled = o != null;
            UIElement was = null;
            if (o != null)
            {
                var v = Bericht.Vorschau(o);
                was = Bau.Text(
                    T.X("Kommt hinein: ", "Goes in: ")
                        + string.Join(", ", v.Select(x => x.Key).Concat(new[] { T.X("eine Übersicht", "an overview") })),
                    "KleinerText",
                    new Thickness(0, 10, 0, 0)
                );
            }
            var r = K(
                "packer",
                T.X("Bericht für Helfer", "Report for helpers"),
                T.X(
                    "Für jemanden, der dir helfen will. Nicht dabei sind CD-Keys, die Datei settings.cfg und deine Spielstände. Dein Windows-Name wird ersetzt.",
                    "For someone who wants to help you. It leaves out CD keys, the file settings.cfg and your saves. Your Windows name is replaced."
                ),
                b2,
                was
            );
            SetColumn(r, 2);
            g.Children.Add(r);
            s.Children.Add(g);

            s.Children.Add(Bau.Text(T.X("Ordner öffnen", "Open folders"), "Zwischentitel", new Thickness(2, 24, 0, 8)));
            var u = Bau.Umbruch();
            void O(string t, string p, string h)
            {
                var b = Bau.Knopf(
                    t,
                    () =>
                    {
                        if (p == Sicherungen.Ordner)
                            try
                            {
                                Directory.CreateDirectory(p);
                            }
                            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                        if (Directory.Exists(p))
                            app.Oeffnen(p);
                        else
                            app.Meldung(T.X("Diesen Ordner gibt es nicht: ", "This folder does not exist: ") + p, true);
                    },
                    h,
                    "ordner"
                );
                b.Margin = new Thickness(0, 0, 10, 10);
                b.IsEnabled = p != null;
                u.Children.Add(b);
            }
            O(T.X("Spielordner", "Game folder"), o, o);
            O("Mods", o == null ? null : Path.Combine(o, "mods"), T.X("Hier liegen alle Mods.", "All mods are here."));
            O(T.X("Sicherungen", "Backups"), Sicherungen.Ordner, Sicherungen.Ordner);
            s.Children.Add(u);
            s.Children.Add(Bau.Text(T.X("Schnelle Antworten", "Quick answers"), "Zwischentitel", new Thickness(2, 14, 0, 8)));
            var fr = new StackPanel();
            void F(string a, string b)
            {
                fr.Children.Add(Bau.Stapel(Bau.Text(a), Bau.Text(b, "LeiserText", 12)));
            }
            F(
                T.X("Wo sehe ich im Spiel meine Mods?", "Where do I see my mods in the game?"),
                T.X(
                    "Drück F11, sobald dein Held in der Welt steht. Im Hauptmenü sind die Mods noch nicht geladen.",
                    "Press F11 once your hero is in the world. In the main menu the mods are not loaded yet."
                )
            );
            F(
                T.X("Ich habe einen Spielstand überschrieben. Was nun?", "I overwrote a save. What now?"),
                T.X(
                    "Beende das Spiel und öffne die Seite Spielstände. Dort liegt die Sicherung vom letzten Start.",
                    "Quit the game and open the Saves page. The backup from the last start is there."
                )
            );
            F(
                T.X("Eine Spielweise fühlt sich falsch an.", "A play style does not feel right."),
                T.X(
                    "Wähl auf der Startseite eine andere. Eine Auswahl, die du selbst mit F11 eingestellt hast, bleibt als „Vorherige Auswahl“ erhalten.",
                    "Choose another one on the start page. A selection you made yourself with F11 is kept as “Previous selection”."
                )
            );
            ((StackPanel)fr.Children[fr.Children.Count - 1]).Children.OfType<TextBlock>().Last().Margin = new Thickness(0);
            s.Children.Add(Bau.Karte(fr));
            s.Children.Add(Bau.Text(T.X("Grundlage und Dank", "Foundations and thanks"), "Zwischentitel", new Thickness(2, 22, 0, 8)));
            var l = Bau.Umbruch();
            foreach (
                var x in new[]
                {
                    new[] { "SacredBild + Sacred Gear", ModTexte.Bild },
                    new[] { "Gear-Mods", ModTexte.Mods },
                    new[] { "Gear Mod Manager", ModTexte.Verwalter },
                }
            )
            {
                var z = x[1];
                var b = Bau.Knopf(x[0], () => app.Oeffnen(z), z, "link");
                b.Margin = new Thickness(0, 0, 10, 10);
                l.Children.Add(b);
            }
            s.Children.Add(l);
            s.Children.Add(
                Bau.Text(
                    T.X(
                        "Ohne die Arbeit von kirides gäbe es keine Mods in dieser Form. Die Ancaria-Werkstatt ist ein Fanprojekt und gehört nicht zu Ascaron oder den heutigen Rechteinhabern.",
                        "Without kirides' work there would be no mods like this. The Ancaria-Werkstatt is a fan project and is not connected to Ascaron or the current rights holders."
                    ),
                    "KleinerText"
                )
            );
        }

        static TextBlock Rot(string t)
        {
            var x = Bau.Text(t, "KleinerText", new Thickness(0, 10, 0, 0));
            x.Foreground = Bau.Farbe("Warnung");
            return x;
        }

        async void Packen()
        {
            var o = app.Spielordner;
            string d = null;
            if (
                await app.Arbeite(T.X("Bericht wird gepackt …", "Packing the report …"), () => d = Bericht.Packen(o))
                && app.Frage(
                    T.X("Der Bericht liegt auf dem Desktop", "The report is on your desktop"),
                    Path.GetFileName(d)
                        + T.X("\n\nSieh kurz hinein, bevor du ihn verschickst.", "\n\nHave a quick look before you send it."),
                    T.X("Ansehen", "Look inside"),
                    "OK"
                )
            )
                app.Oeffnen(d);
        }
    }
}
