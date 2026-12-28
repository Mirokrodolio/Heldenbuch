using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Spielstand;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class QuestsSeite : ISeite
    {
        public string Id => "quests";
        public int Reihenfolge => 40;
        public string Titel => T.X("Quest-Doktor", "Quest doctor");
        public string Untertitel =>
            T.X(
                "Zeigt, wie es um deine Quests steht und wo das Spiel Fehler hat.",
                "Shows how your quests are doing and where the game has bugs."
            );

        public FrameworkElement Erzeugen(IApp app) => new QuestsAnsicht(app).Wurzel;
    }

    sealed class QuestsAnsicht
    {
        readonly IApp app;
        public readonly Grid Wurzel = Sp.Seite();
        readonly Grid inhalt = new Grid();
        ListBox reihe,
            liste;
        TextBox suche;
        WrapPanel filter;
        Border details,
            rucksack,
            kaputt;
        TextBlock kopfzeile;
        Grid arbeit;
        List<Stand> staende;
        object uebergabe;
        Stand stand;
        Questbuch buch;
        Spieltexte texte;
        string textordner,
            wahl = "laeuft";
        int lauf;
        bool neu;

        public QuestsAnsicht(IApp a)
        {
            app = a;
            uebergabe = a.Uebergabe;
            Wurzel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Wurzel.RowDefinitions.Add(new RowDefinition());
            Wurzel.Children.Add(
                Sp.Kopf(
                    T.X("Quest-Doktor", "Quest doctor"),
                    T.X(
                        "Wähle einen Spielstand und sieh, was läuft, was noch wartet und wo das Spiel selbst einen Fehler hat. Deine Dateien werden nur gelesen.",
                        "Pick a save and see what is running, what is still waiting and where the game itself has a bug. Your files are only read."
                    ),
                    Sp.Knopf(T.X("Neu einlesen", "Read again"), () =>
                    {
                        neu = true;
                        Laden();
                    })
                )
            );
            Grid.SetRow(inhalt, 1);
            Wurzel.Children.Add(inhalt);
            app.SpielordnerGeaendert += Laden;
            Laden();
        }

        void Zeige(UIElement e)
        {
            inhalt.Children.Clear();
            inhalt.Children.Add(e);
        }

        void Laden()
        {
            var o = app.Spielordner;
            int nr = ++lauf;
            if (o == null)
            {
                Zeige(Sp.OhneSpiel(app));
                return;
            }
            if (staende == null)
                Zeige(
                    Sp.Hinweis(
                        T.X("Spielstände werden gelesen", "Reading your saves"),
                        T.X("Das dauert nur einen Moment.", "This only takes a moment.")
                    )
                );
            Sp.Hintergrund(
                () => Stand.Alle(o, false),
                l =>
                {
                    if (nr != lauf)
                        return;
                    var vorher = stand?.Datei;
                    staende = l;
                    if (neu)
                        app.Meldung(T.X("Spielstände neu eingelesen.", "Saves read again."));
                    neu = false;
                    if (l.Count == 0)
                    {
                        Zeige(
                            Sp.Hinweis(
                                T.X("Noch keine Spielstände", "No saves yet"),
                                T.X(
                                    "Im Ordner Save liegt noch kein Spielstand. Spiel ein Stück, speichere und komm wieder.",
                                    "There is no save in the Save folder yet. Play for a while, save and come back."
                                )
                            )
                        );
                        return;
                    }
                    Aufbauen();
                    var ziel = Gewuenscht() ?? l.FirstOrDefault(s => s.Datei == vorher) ?? l.FirstOrDefault(s => s.Fehler == null) ?? l[0];
                    reihe.SelectedIndex = l.IndexOf(ziel);
                },
                f =>
                {
                    if (nr == lauf)
                        Zeige(
                            Sp.Hinweis(
                                T.X("Das hat nicht geklappt", "That did not work"),
                                f,
                                Sp.Knopf(T.X("Noch einmal versuchen", "Try again"), Laden)
                            )
                        );
                }
            );
        }

        Stand Gewuenscht()
        {
            var u = uebergabe;
            uebergabe = null;
            return u is string s
                    ? staende.FirstOrDefault(x => string.Equals(x.Datei, Path.GetFileName(s), StringComparison.OrdinalIgnoreCase))
                : u is int n ? staende.FirstOrDefault(x => x.Nummer == n)
                : null;
        }

        void Aufbauen()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition());
            reihe = new ListBox { Style = Sp.S("SpStandreihe"), Margin = new Thickness(0, 0, 0, 10) };
            AutomationProperties.SetName(reihe, T.X("Spielstände", "Saves"));
            foreach (var s in staende)
                reihe.Items.Add(Karte(s));
            reihe.PreviewMouseWheel += (o, e) =>
            {
                var r = (ScrollViewer)reihe.Template.FindName("PART_Rollen", reihe);
                if (r == null || r.ScrollableWidth <= 0)
                    return;
                r.ScrollToHorizontalOffset(r.HorizontalOffset - e.Delta);
                e.Handled = true;
            };
            reihe.SelectionChanged += (o, e) =>
            {
                if (reihe.SelectedIndex >= 0)
                    StandWaehlen(staende[reihe.SelectedIndex]);
            };
            g.Children.Add(reihe);

            arbeit = new Grid();
            for (int i = 0; i < 3; i++)
                arbeit.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            arbeit.RowDefinitions.Add(new RowDefinition());
            Grid.SetRow(arbeit, 1);
            g.Children.Add(arbeit);
            kaputt = new Border();
            Grid.SetRow(kaputt, 1);
            g.Children.Add(kaputt);
            suche = Sp.Suche(T.X("Quest suchen", "Search quests"), Fuellen);
            suche.Width = 250;
            arbeit.SizeChanged += (o, e) => suche.Width = arbeit.ActualWidth < 760 ? 172 : 250;
            suche.VerticalAlignment = VerticalAlignment.Top;
            filter = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var z = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            DockPanel.SetDock(suche, Dock.Right);
            z.Children.Add(suche);
            z.Children.Add(filter);
            arbeit.Children.Add(z);
            rucksack = new Border { Margin = new Thickness(0, 0, 0, 10) };
            Grid.SetRow(rucksack, 1);
            arbeit.Children.Add(rucksack);
            kopfzeile = Sp.Text("", "LeiserText");
            kopfzeile.Margin = new Thickness(0, 0, 0, 8);
            kopfzeile.Visibility = Visibility.Collapsed;
            Grid.SetRow(kopfzeile, 2);
            arbeit.Children.Add(kopfzeile);
            var unten = new Grid();
            unten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5, GridUnitType.Star), MinWidth = 230 });
            unten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            unten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7, GridUnitType.Star) });
            Grid.SetRow(unten, 3);
            arbeit.Children.Add(unten);
            liste = new ListBox { Style = Sp.S("SpListe") };
            AutomationProperties.SetName(liste, T.X("Quests", "Quests"));
            liste.SelectionChanged += (o, e) => Zeigen((liste.SelectedItem as FrameworkElement)?.Tag as Quest);
            unten.Children.Add(liste);
            details = new Border();
            Grid.SetColumn(details, 2);
            unten.Children.Add(details);
            Zeige(g);
        }

        static FrameworkElement Karte(Stand s)
        {
            var g = new Grid { Width = 268, Height = 78 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(104) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var b = Sp.Bild(s.Bild);
            var bild = new Border
            {
                Height = 78,
                CornerRadius = new CornerRadius(3),
                Background = b == null ? Sp.F("Tief") : new ImageBrush(b) { Stretch = Stretch.UniformToFill },
                Child =
                    b != null
                        ? null
                        : new TextBlock
                        {
                            Text = "?",
                            FontSize = 30,
                            Foreground = Sp.F("Leise"),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                        },
            };
            g.Children.Add(bild);
            var t =
                s.Fehler != null
                    ? Sp.Stapel(
                        Sp.Kurz(s.Titel, 13, Sp.F("SpGold")),
                        new TextBlock
                        {
                            Text = s.Fehler,
                            FontSize = 12,
                            Foreground = Sp.F("Warnung"),
                            TextWrapping = TextWrapping.Wrap,
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            MaxHeight = 58,
                            ToolTip = s.Fehler,
                        }
                    )
                    : Sp.Stapel(
                        Sp.Kurz(s.Titel + (s.EigenerName.Length > 0 ? " · " + s.EigenerName : ""), 13, Sp.F("SpGold")),
                        Sp.Kurz(s.Held.Name.Length > 0 ? s.Held.Name : s.Held.Klassenname, 15),
                        Sp.Kurz(s.Held.Klassenname + ", " + T.X("Stufe ", "level ") + s.Held.Stufe, 13, Sp.F("Leise"), 1),
                        Sp.Kurz(Sp.Tag(s.Zeit), 13, Sp.F("Leise"), 1)
                    );
            t.Margin = new Thickness(12, 0, 2, 0);
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            if (s.EigenerName.Length > 0)
                g.ToolTip = s.EigenerName;
            AutomationProperties.SetName(g, s.Titel + " " + s.Held.Name);
            return g;
        }

        void StandWaehlen(Stand s)
        {
            stand = s;
            int nr = ++lauf;
            var o = app.Spielordner;
            var karte = reihe.SelectedItem;
            reihe.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Loaded,
                new Action(() => (reihe.ItemContainerGenerator.ContainerFromItem(karte) as FrameworkElement)?.BringIntoView())
            );
            details.Child = null;
            if (s.Fehler != null)
            {
                Unlesbar(T.X("Dieser Stand lässt sich nicht lesen", "This save cannot be read"), s.Fehler);
                return;
            }
            Sp.Hintergrund(
                () =>
                {
                    if (texte == null || textordner != o)
                    {
                        texte = new Spieltexte(o);
                        textordner = o;
                    }
                    s.RucksackLesen();
                    return s.QuestsLesen(texte);
                },
                b =>
                {
                    if (nr != lauf)
                        return;
                    buch = b;
                    arbeit.Visibility = Visibility.Visible;
                    kaputt.Child = null;
                    Rucksackzeile(s);
                    if (wahl != "achtung" || !b.Quests.Any(Problem.Wichtig))
                        wahl = b.Quests.Any(q => q.Lage == Lage.Laeuft) ? "laeuft" : "wartet";
                    FilterBauen();
                    Fuellen();
                },
                f =>
                {
                    if (nr == lauf)
                        Unlesbar(T.X("Die Quests lassen sich nicht lesen", "The quests cannot be read"), f);
                }
            );
        }

        void Unlesbar(string titel, string text)
        {
            buch = null;
            arbeit.Visibility = Visibility.Collapsed;
            kaputt.Child = Sp.Hinweis(
                titel,
                text + T.X(" Die anderen Spielstände sind davon nicht betroffen.", " Your other saves are not affected.")
            );
        }

        void Rucksackzeile(Stand s)
        {
            if (s.Warnung != null)
            {
                rucksack.Visibility = Visibility.Visible;
                rucksack.Child = Sp.Rahmen(Sp.Text(s.Warnung, farbe: Sp.F("Warnung")), Sp.F("Warnung"), 0);
                return;
            }
            var p = Problem.Allgemein("rucksack");
            rucksack.Visibility = s.RucksackEng && p != null ? Visibility.Visible : Visibility.Collapsed;
            if (!s.RucksackEng || p == null)
                return;

            var mehr = Sp.Text(p.Was + " " + p.Rat, "LeiserText", 2, 14);
            var z = new DockPanel();
            Button l = null;
            l = Sp.Link(T.X("Was heißt das?", "What does that mean?"), () =>
            {
                mehr.Visibility = Visibility.Visible;
                l.Visibility = Visibility.Collapsed;
            });
            l.Margin = new Thickness(16, -2, 0, -2);
            DockPanel.SetDock(l, Dock.Right);
            z.Children.Add(l);
            z.Children.Add(Sp.Text(p.Titel, farbe: Sp.F("Warnung")));
            bool klein = Wurzel.ActualHeight > 0 && Wurzel.ActualHeight < 620;
            (klein ? (UIElement)mehr : l).Visibility = Visibility.Collapsed;
            var r = Sp.Rahmen(Sp.Stapel(z, mehr), Sp.F("Warnung"), 0);
            if (klein)
                r.Padding = new Thickness(16, 8, 16, 9);
            rucksack.Child = r;
        }

        static bool Drin(string w, Quest q) =>
            w == "laeuft" ? q.Lage == Lage.Laeuft
            : w == "fertig" ? q.Lage == Lage.Erledigt
            : w == "gescheitert" ? q.Lage == Lage.Gescheitert
            : w == "wartet" ? q.Lage == Lage.Wartet
            : w == "achtung" ? Problem.Wichtig(q)
            : q.Lage != Lage.Zufall;

        void FilterBauen()
        {
            filter.Children.Clear();
            void R(string id, string t, bool immer = true)
            {
                int n = buch.Quests.Count(q => Drin(id, q));
                if (n > 0 || immer)
                    filter.Children.Add(Sp.Reiter("quests", t, n, wahl == id, () =>
                        {
                            wahl = id;
                            Fuellen();
                        }));
            }
            R("laeuft", T.X("Läuft", "Running"));
            R("achtung", T.X("Achtung", "Watch out"), false);
            R("wartet", T.X("Wartet auf dich", "Waiting for you"));
            R("fertig", T.X("Erledigt", "Done"));
            R("gescheitert", T.X("Gescheitert", "Failed"), false);
            R("alle", T.X("Alle", "All"));
        }

        void Fuellen()
        {
            if (buch == null)
                return;
            var s = suche.Text.Trim();
            var vorher = (liste.SelectedItem as FrameworkElement)?.Tag as Quest;
            var l = buch
                .Quests.Where(q => Drin(wahl, q) && (s.Length == 0 || QuestsBefehl.Passt(q, s)))
                .OrderBy(q => s.Length > 0 && q.Titel.IndexOf(s, StringComparison.CurrentCultureIgnoreCase) < 0)
                .ToList();
            liste.Items.Clear();
            foreach (var q in l)
                liste.Items.Add(Zeile(q, wahl == "alle" || wahl == "achtung"));
            var satz =
                wahl == "wartet"
                    ? T.X(
                        "Das Spiel hat diese Quests vorbereitet. Manche beginnen erst, wenn die Geschichte weit genug ist.",
                        "The game has prepared these quests. Some only begin once the story has gone far enough."
                    )
                : wahl == "achtung"
                    ? T.X("Hier kann dir ein Fehler des Spiels in die Quere kommen.", "A bug in the game can get in your way here.")
                : wahl == "alle"
                    ? T.X("Mit allem, was erst später in der Geschichte kommt.", "Including everything that comes later in the story.")
                : null;
            kopfzeile.Text = satz ?? "";
            kopfzeile.Visibility = satz == null ? Visibility.Collapsed : Visibility.Visible;
            if (l.Count == 0)
            {
                details.Child = Sp.Hinweis(
                    s.Length > 0 ? T.X("Nichts gefunden", "Nothing found") : T.X("Hier ist nichts", "Nothing here"),
                    s.Length > 0 && wahl != "alle"
                            ? T.X("In dieser Auswahl passt keine Quest zu deiner Suche.", "No quest in this selection matches your search.")
                        : s.Length > 0 ? T.X("Keine Quest passt zu deiner Suche.", "No quest matches your search.")
                        : T.X("In diesem Spielstand gibt es dazu keine Quest.", "This save has no quest of this kind."),
                    s.Length > 0 && wahl != "alle" ? Sp.Knopf(T.X("In allen Quests suchen", "Search all quests"), () =>
                        {
                            wahl = "alle";
                            FilterBauen();
                            Fuellen();
                        }) : null
                );
                return;
            }
            int i = vorher == null ? -1 : l.IndexOf(vorher);
            liste.SelectedIndex = i >= 0 ? i : 0;
            liste.ScrollIntoView(liste.SelectedItem);
        }

        static Brush Lagefarbe(Lage l) =>
            Sp.F(
                l == Lage.Laeuft ? "Tuerkis"
                : l == Lage.Erledigt ? "Gut"
                : l == Lage.Gescheitert ? "Warnung"
                : "Leise"
            );

        static FrameworkElement Zeile(Quest q, bool mitLage)
        {
            var g = new Grid { Tag = q };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var unter =
                mitLage ? q.Lagetext
                : q.Haupt ? T.X("Hauptquest", "main quest")
                : q.Verfolgt ? T.X("wird verfolgt", "tracked")
                : null;
            g.Children.Add(
                Sp.Stapel(Sp.Kurz(q.Titel), unter == null ? null : Sp.Kurz(unter, 13, mitLage ? Lagefarbe(q.Lage) : Sp.F("SpGold"), 1))
            );
            if (Problem.Wichtig(q))
            {
                var z = new Border
                {
                    Width = 20,
                    Height = 20,
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1.5),
                    BorderBrush = Sp.F("Warnung"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 0, 0),
                    Child = new TextBlock
                    {
                        Text = "!",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = Sp.F("Warnung"),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, -1, 0, 0),
                    },
                    ToolTip = q.Problem.Titel,
                };
                Grid.SetColumn(z, 1);
                g.Children.Add(z);
            }
            AutomationProperties.SetName(g, q.Titel + ", " + q.Lagetext);
            return g;
        }

        void Zeigen(Quest q)
        {
            if (q == null)
                return;
            var s = new StackPanel();
            s.Children.Add(Sp.Text(q.Titel, "Zwischentitel"));
            s.Children.Add(
                Sp.Schilder(
                    Sp.Schild(q.Lagetext, Lagefarbe(q.Lage)),
                    q.Haupt ? Sp.Schild(T.X("Hauptquest", "main quest"), Sp.F("SpGold")) : null,
                    q.Verfolgt ? Sp.Schild(T.X("wird im Spiel verfolgt", "tracked in the game"), Sp.F("Leise")) : null
                )
            );
            if (q.Ziel.Length > 0)
                s.Children.Add(Sp.Text(q.Ziel, oben: 6, groesse: 16));
            else if (!q.ImBuch)
                s.Children.Add(
                    Sp.Text(
                        q.Lage == Lage.Wartet
                            ? T.X(
                                "Worum es geht, erfährst du von der Person, die dir den Auftrag gibt.",
                                "The person who gives you the task will tell you what it is about."
                            )
                            : T.X("Kommt später im Spiel.", "Comes later in the game."),
                        "LeiserText",
                        6
                    )
                );
            if (q.Problem != null)
                s.Children.Add(Problemkasten(q));
            else if (q.Befund != null)
                s.Children.Add(Sp.Rahmen(Sp.Text(q.Befund), Sp.F("Warnung")));
            if (q.Buch.Count > 0)
            {
                s.Children.Add(Sp.Text(T.X("Steht in deinem Questbuch", "In your quest book"), "LeiserText", 20));
                foreach (var z in q.Buch)
                    s.Children.Add(Sp.Text(z, oben: 8));
            }
            if (q.Weitere.Count > 0 && q.Lage != Lage.Fern && q.Lage != Lage.Zufall)
            {
                var mehr = new StackPanel { Visibility = Visibility.Collapsed };
                foreach (var z in q.Weitere)
                    mehr.Children.Add(Sp.Text(z, oben: 8));
                Button l = null;
                l = Sp.Link(
                    q.Lage == Lage.Erledigt
                        ? T.X("Zeige die übrigen Texte dieser Quest", "Show the other texts of this quest")
                        : T.X("Zeige alle Texte dieser Quest (verrät die Handlung)", "Show all texts of this quest (spoils the story)"),
                    () =>
                    {
                        mehr.Visibility = Visibility.Visible;
                        l.Visibility = Visibility.Collapsed;
                    }
                );
                l.Margin = new Thickness(0, 18, 0, 0);
                s.Children.Add(l);
                s.Children.Add(mehr);
            }
            details.Child = Sp.Rollen(s);
        }

        static Border Problemkasten(Quest q)
        {
            var p = q.Problem;
            bool wichtig = Problem.Wichtig(q);
            var s = new StackPanel();
            void Absatz(string kopf, string text)
            {
                if (string.IsNullOrEmpty(text))
                    return;
                if (kopf != null)
                    s.Children.Add(Sp.Text(kopf, "LeiserText", 12, 13));
                s.Children.Add(Sp.Text(text, oben: kopf == null ? 8 : 2));
            }
            s.Children.Add(Sp.Text(p.Titel, groesse: 17, farbe: Sp.F(wichtig ? "Warnung" : "SpGold")));
            if (q.Befund != null)
                Absatz(null, q.Befund);
            Absatz(T.X("Was passiert", "What happens"), p.Was);
            Absatz(T.X("Was du tun kannst", "What you can do"), q.Rat);
            Absatz(p.Bugfixtext, p.Fixtext);
            if (p.Tipp.Length > 0 && q.Lage != Lage.Erledigt && q.Lage != Lage.Gescheitert)
            {
                Button l = null;
                var t = Sp.Text(p.Tipp, oben: 10);
                t.Visibility = Visibility.Collapsed;
                l = Sp.Link(T.X("Zeige einen Tipp zur Lösung", "Show a hint for the solution"), () =>
                {
                    t.Visibility = Visibility.Visible;
                    l.Visibility = Visibility.Collapsed;
                });
                s.Children.Add(l);
                s.Children.Add(t);
            }
            s.Children.Add(Sp.Text(T.X("Woher wir das wissen: ", "How we know: ") + p.Sicherheit, "LeiserText", 12, 13));
            return Sp.Rahmen(s, Sp.F(wichtig ? "Warnung" : "Linie"));
        }
    }
}
