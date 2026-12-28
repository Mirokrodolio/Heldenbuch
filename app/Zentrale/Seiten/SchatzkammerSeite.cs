using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Spielstand;
using Kammer = Ancaria.Kern.Spielstand.Schatzkammer;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class SchatzkammerSeite : ISeite
    {
        public string Id => "schatzkammer";
        public int Reihenfolge => 50;
        public string Titel => T.X("Schatzkammer", "Treasury");
        public string Untertitel =>
            T.X("Findet jedes Schwert und jeden Ring deiner Helden wieder.", "Finds every sword and ring your heroes own.");

        public FrameworkElement Erzeugen(IApp app) => new SchatzAnsicht(app).Wurzel;
    }

    sealed class SchatzAnsicht
    {
        readonly IApp app;
        public readonly Grid Wurzel = Sp.Seite();
        readonly Grid inhalt = new Grid();
        readonly DispatcherTimer tippen = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        Kammer k;
        ListBox liste;
        TextBox suche;
        ComboBox held;
        WrapPanel ansichten,
            gruppen;
        CheckBox alt,
            alleSets;
        Border details;
        TextBlock zahl;
        object uebergabe;
        string ansicht = "alles";
        Gruppe? gruppe;
        int lauf;
        bool still,
            neu;

        public SchatzAnsicht(IApp a)
        {
            app = a;
            uebergabe = a.Uebergabe;
            Wurzel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Wurzel.RowDefinitions.Add(new RowDefinition());
            Wurzel.Children.Add(
                Sp.Kopf(
                    T.X("Schatzkammer", "Treasury"),
                    T.X(
                        "Alles, was deine Helden tragen und in ihren Truhen haben. Such nach einem Namen und sieh, wer es hat. Deine Dateien werden nur gelesen.",
                        "Everything your heroes wear and keep in their chests. Search for a name and see who has it. Your files are only read."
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
            tippen.Tick += (o, e) =>
            {
                tippen.Stop();
                Fuellen();
            };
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
            if (k == null)
                Zeige(
                    Sp.Hinweis(
                        T.X("Die Truhen werden geöffnet", "Opening the chests"),
                        T.X("Das dauert nur einen Moment.", "This only takes a moment.")
                    )
                );
            Sp.Hintergrund(
                () => Kammer.Lesen(o),
                s =>
                {
                    if (nr != lauf)
                        return;
                    k = s;
                    if (neu)
                        app.Meldung(T.X("Spielstände und Truhen neu eingelesen.", "Saves and chests read again."));
                    neu = false;
                    if (s.Funde.Count == 0)
                    {
                        Zeige(
                            Sp.Hinweis(
                                T.X("Noch keine Schätze", "No treasures yet"),
                                s.Fehler.Count > 0
                                    ? string.Join("\n", s.Fehler)
                                    : T.X(
                                        "Im Ordner Save liegt noch kein Spielstand. Spiel ein Stück, speichere und komm wieder.",
                                        "There is no save in the Save folder yet. Play for a while, save and come back."
                                    )
                            )
                        );
                        return;
                    }
                    var gesucht = uebergabe as string ?? suche?.Text ?? "";
                    uebergabe = null;
                    Aufbauen();
                    suche.Text = gesucht;
                    Fuellen();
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

        void Aufbauen()
        {
            var g = new Grid();
            for (int i = 0; i < 4; i++)
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition());
            var oben = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            oben.ColumnDefinitions.Add(new ColumnDefinition());
            oben.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
            suche = Sp.Suche(
                T.X("Name, Set, Klasse oder Art, zum Beispiel „Ring Zwerg“", "Name, set, class or kind, for example “ring dwarf”"),
                () =>
                {
                    tippen.Stop();
                    tippen.Start();
                }
            );
            suche.Margin = new Thickness(0, 0, 12, 0);
            oben.Children.Add(suche);
            var vorher = (held?.SelectedItem as ComboBoxItem)?.Tag as string;
            held = new ComboBox { Style = Sp.S("SpWahl") };
            AutomationProperties.SetName(held, T.X("Held", "Hero"));
            void H(string t, string tag)
            {
                held.Items.Add(new ComboBoxItem { Content = t, Tag = tag });
                if (tag == vorher)
                    held.SelectedIndex = held.Items.Count - 1;
            }
            H(T.X("Alle Helden", "All heroes"), null);
            foreach (var s in k.Neueste.OrderByDescending(s => s.Zeit))
            {
                var n = s.Held.Name.Length > 0 ? s.Held.Name : s.Held.Klassenname;
                H(
                    k.Neueste.Count(x => string.Equals(x.Held.Name, s.Held.Name, StringComparison.OrdinalIgnoreCase)) > 1
                        ? n + T.X(", Stufe ", ", level ") + s.Held.Stufe
                        : n,
                    s.Heldenschluessel
                );
            }
            if (k.StashZahl > 0)
                H(T.X("Gemeinsame Truhe", "Shared stash"), "#stash");
            if (held.SelectedIndex < 0)
                held.SelectedIndex = 0;
            held.SelectionChanged += (o, e) => Fuellen();
            Grid.SetColumn(held, 1);
            oben.Children.Add(held);
            g.Children.Add(oben);
            ansichten = new WrapPanel();
            gruppen = new WrapPanel();
            var zeile = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            gruppen.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(ansichten, Dock.Left);
            zeile.Children.Add(ansichten);
            zeile.Children.Add(gruppen);

            zeile.SizeChanged += (o, e) =>
            {
                bool eng = zeile.ActualWidth < 700;
                DockPanel.SetDock(ansichten, eng ? Dock.Top : Dock.Left);
                gruppen.HorizontalAlignment = eng ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            };
            Grid.SetRow(zeile, 1);
            g.Children.Add(zeile);
            foreach (
                var (t, w) in new[]
                {
                    (T.X("Alle Arten", "All kinds"), (Gruppe?)null),
                    (T.X("Waffen", "Weapons"), Gruppe.Waffe),
                    (T.X("Rüstung", "Armour"), Gruppe.Ruestung),
                    (T.X("Schmuck", "Jewellery"), Gruppe.Schmuck),
                    (T.X("Sonstiges", "Other"), Gruppe.Sonstiges),
                }
            )
            {
                var r = Sp.Reiter("schatzart", t, null, gruppe == w, () =>
                {
                    gruppe = w;
                    Fuellen();
                });
                r.FontSize = 14;
                gruppen.Children.Add(r);
            }
            bool warAlt = alt?.IsChecked == true,
                warAlle = alleSets?.IsChecked == true;
            var haken = new DockPanel { Margin = new Thickness(0, 0, 0, 10), LastChildFill = true };
            alt = new CheckBox
            {
                Style = Sp.S("SpHaken"),
                Content = T.X("Auch ältere Spielstände", "Older saves too"),
                IsChecked = warAlt,
                Margin = new Thickness(18, 0, 0, 0),
            };
            alleSets = new CheckBox
            {
                Style = Sp.S("SpHaken"),
                Content = T.X("Auch Sets, von denen dir alles fehlt", "Sets you have nothing of, too"),
                IsChecked = warAlle,
                Margin = new Thickness(18, 0, 0, 0),
            };
            alt.ToolTip = T.X(
                "Normalerweise zählt je Held nur der neueste Spielstand, sonst taucht jedes Stück mehrfach auf.",
                "Normally only the newest save of each hero counts, otherwise every item shows up several times."
            );
            foreach (var c in new[] { alt, alleSets })
            {
                c.Checked += (o, e) => Fuellen();
                c.Unchecked += (o, e) => Fuellen();
                DockPanel.SetDock(c, Dock.Right);
                haken.Children.Add(c);
            }
            if (k.Staende.Count == k.Neueste.Count)
                alt.Visibility = Visibility.Collapsed;
            zahl = Sp.Kurz("", 14, Sp.F("Leise"));
            zahl.VerticalAlignment = VerticalAlignment.Center;
            haken.Children.Add(zahl);
            Grid.SetRow(haken, 2);
            g.Children.Add(haken);
            if (k.Fehler.Count > 0)
            {
                var f = Sp.Text(
                    (
                        k.Fehler.Count == 1
                            ? T.X("Mit einer Datei stimmt etwas nicht: ", "Something is wrong with one file: ")
                            : T.X(
                                "Mit " + k.Fehler.Count + " Dateien stimmt etwas nicht: ",
                                "Something is wrong with " + k.Fehler.Count + " files: "
                            )
                    )
                        + (
                            k.Fehler.Count == 1
                                ? k.Fehler[0]
                                : string.Join(", ", k.Fehler.Select(x => x.Split(':')[0]).Distinct())
                                    + T.X(". Mehr dazu, wenn du die Maus hierhin hältst.", ". Hold the mouse here for details.")
                        ),
                    "LeiserText",
                    0,
                    14,
                    Sp.F("Warnung")
                );
                f.Margin = new Thickness(0, 0, 0, 10);
                f.MaxHeight = 60;
                f.TextTrimming = TextTrimming.CharacterEllipsis;
                f.ToolTip = string.Join("\n", k.Fehler);
                Grid.SetRow(f, 3);
                g.Children.Add(f);
            }
            var unten = new Grid();
            unten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Star) });
            unten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            unten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5, GridUnitType.Star) });
            Grid.SetRow(unten, 4);
            g.Children.Add(unten);
            liste = new ListBox { Style = Sp.S("SpListe") };
            AutomationProperties.SetName(liste, T.X("Gegenstände", "Items"));
            liste.SelectionChanged += (o, e) =>
            {
                if (!still)
                    Zeigen();
            };
            unten.Children.Add(liste);
            details = new Border();
            Grid.SetColumn(details, 2);
            unten.Children.Add(details);
            Zeige(g);
        }

        IEnumerable<Fund> Auswahl()
        {
            var h = (held.SelectedItem as ComboBoxItem)?.Tag as string;
            IEnumerable<Fund> l = alt.IsChecked == true ? k.Funde : k.Funde.Where(k.Aktuell);
            if (h == "#stash")
                l = l.Where(f => f.Stand == null);
            else if (h != null)
                l = l.Where(f => f.Stand != null && f.Stand.Heldenschluessel == h);
            return l;
        }

        void Fuellen()
        {
            if (k == null || liste == null)
                return;
            var alles = Auswahl().ToList();
            var basis = alles.Where(f => gruppe == null || f.G.Gruppe == gruppe).ToList();
            var s = suche.Text.Trim();
            var treffer = basis.Where(f => Kammer.Passt(f, s)).ToList();
            var doppelt = Kammer.Doppelte(treffer);
            var sets = k.Setliste(alles, alleSets.IsChecked == true);
            int voll = sets.Count(e => e.Vollstaendig);
            sets = sets.Where(e => Kammer.Passt(e, s)).ToList();
            still = true;
            ansichten.Children.Clear();
            void R(string id, string t, int n) => ansichten.Children.Add(Sp.Reiter("schatzansicht", t, n, ansicht == id, () =>
                    {
                        ansicht = id;
                        Dispatcher.CurrentDispatcher.BeginInvoke(new Action(Fuellen));
                    }));
            R("alles", T.X("Alles", "Everything"), treffer.Count);
            R("doppelt", T.X("Doppelt", "Duplicates"), doppelt.Count);
            R("sets", "Sets", sets.Count);
            gruppen.Visibility = ansicht == "sets" ? Visibility.Collapsed : Visibility.Visible;
            alleSets.Visibility = ansicht == "sets" ? Visibility.Visible : Visibility.Collapsed;
            var zeilen = new List<FrameworkElement>();
            if (ansicht == "alles")
            {
                var gr = treffer
                    .GroupBy(f =>
                        f.G.Guete >= Guete.Magisch || f.G.Gruppe != Gruppe.Sonstiges
                            ? (object)f
                            : f.G.Name + "|" + f.Quelle + "|" + f.Held + "|" + f.Ort
                    )
                    .Select(x => x.ToList());
                foreach (
                    var x in gr.OrderBy(x => x[0].G.Gruppe == Gruppe.Sonstiges)
                        .ThenByDescending(x => x[0].G.Guete)
                        .ThenBy(x => x[0].G.Name, StringComparer.CurrentCultureIgnoreCase)
                        .ThenBy(x => x[0].Held, StringComparer.CurrentCultureIgnoreCase)
                )
                    zeilen.Add(Zeile(x[0], x.Count, x));
                int n = treffer.Count,
                    b = treffer.Select(f => f.Stand?.Heldenschluessel ?? "").Distinct().Count();
                zahl.Text = T.X(
                    $"{n} {(n == 1 ? "Gegenstand" : "Gegenstände")} bei {b} {(b == 1 ? "Besitzer" : "Besitzern")}",
                    $"{n} {(n == 1 ? "item" : "items")} with {b} {(b == 1 ? "owner" : "owners")}"
                );
            }
            else if (ansicht == "doppelt")
            {
                foreach (var x in doppelt)
                    zeilen.Add(Zeile(x[0], x.Count, x, true));
                zahl.Text = T.X("Set-Teile und Einzelstücke, die du mehrmals hast", "Set parts and uniques you own more than once");
            }
            else
            {
                foreach (var e in sets)
                    zeilen.Add(Setzeile(e));
                zahl.Text = T.X($"{voll} von {k.Db.Sets.Count} Sets vollständig", $"{voll} of {k.Db.Sets.Count} sets complete");
            }
            zahl.ToolTip = zahl.Text;
            liste.ItemsSource = zeilen;
            still = false;
            if (zeilen.Count == 0)
            {
                details.Child = Sp.Hinweis(
                    s.Length > 0 ? T.X("Nichts gefunden", "Nothing found") : T.X("Hier ist nichts", "Nothing here"),
                    ansicht == "doppelt" && s.Length == 0
                        ? T.X("Kein Set-Teil und kein Einzelstück ist doppelt.", "No set part and no unique is there twice.")
                        : T.X("Nichts passt zu dieser Auswahl.", "Nothing matches this selection.")
                );
                return;
            }
            liste.SelectedIndex = 0;
            liste.ScrollIntoView(zeilen[0]);
            Zeigen();
        }

        static string Wo(Fund f) => f.Held.Length > 0 ? f.Held + ", " + f.Ortstext : f.Ortstext;

        static FrameworkElement Zeile(Fund f, int n, List<Fund> alle, bool mehrere = false)
        {
            var g = new Grid { Tag = alle };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var wer = mehrere ? string.Join(", ", alle.Select(x => x.Held.Length > 0 ? x.Held : x.Ortstext).Distinct()) : Wo(f);
            g.Children.Add(Sp.Stapel(Sp.Kurz(f.G.Name, 15, Sp.Guetefarbe(f.G.Guete)), Sp.Kurz(wer, 13, Sp.F("Leise"), 1)));
            if (n > 1)
            {
                var z = new TextBlock
                {
                    Text = n + " ×",
                    FontSize = 15,
                    Foreground = Sp.F("SpGold"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0),
                };
                Grid.SetColumn(z, 1);
                g.Children.Add(z);
            }
            AutomationProperties.SetName(g, f.G.Name + ", " + wer);
            return g;
        }

        static FrameworkElement Setzeile(Setstand e)
        {
            var g = new Grid { Tag = e };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(
                Sp.Stapel(
                    Sp.Kurz(e.Set.Name, 15, e.Vorhanden == 0 ? Sp.F("Leise") : Sp.F("SpSet")),
                    Sp.Kurz(e.Klassen, 13, Sp.F("Leise"), 1)
                )
            );
            var t = new TextBlock
            {
                Text = e.Vollstaendig ? T.X("vollständig", "complete") : T.X($"{e.Vorhanden} von {e.Alle}", $"{e.Vorhanden} of {e.Alle}"),
                FontSize = 14,
                Foreground = e.Vollstaendig ? Sp.F("Gut") : Sp.F("SpGold"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
            };
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            AutomationProperties.SetName(g, e.Set.Name + ", " + t.Text);
            return g;
        }

        void Zeigen()
        {
            var t = (liste.SelectedItem as FrameworkElement)?.Tag;
            if (t is Setstand e)
                details.Child = Sp.Rollen(Setkarte(e));
            else if (t is List<Fund> l)
                details.Child = Sp.Rollen(Karte(l));
        }

        static Grid Angabe(string was, string wert)
        {
            var g = new Grid { Margin = new Thickness(0, 7, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(112) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(Sp.Text(was, "LeiserText", 0, 14));
            var w = Sp.Text(wert);
            Grid.SetColumn(w, 1);
            g.Children.Add(w);
            return g;
        }

        UIElement Karte(List<Fund> l)
        {
            var f = l[0];
            var g = f.G;
            var s = new StackPanel();
            s.Children.Add(Sp.Text(g.Name, "Zwischentitel", 0, 0, Sp.Guetefarbe(g.Guete)));
            s.Children.Add(
                Sp.Schilder(
                    g.Guete == Guete.Normal ? null : Sp.Schild(g.Gueteltext, Sp.Guetefarbe(g.Guete)),
                    g.Gruppe == Gruppe.Sonstiges && !g.Rune ? null : Sp.Schild(g.ArtText, Sp.F("Leise"))
                )
            );
            bool Gleich(Func<Fund, object> w) => l.Select(w).Distinct().Count() == 1;
            if (g.Gruppe != Gruppe.Sonstiges)
            {
                s.Children.Add(
                    Angabe(
                        T.X("Tragbar ab", "Needs level"),
                        Gleich(x => x.G.Mindeststufe)
                            ? T.X("Stufe ", "") + Math.Max(1, g.Mindeststufe)
                            : T.X("je nach Stück", "depends on the item")
                    )
                );
                s.Children.Add(Angabe(T.X("Für", "For"), g.Klassentext));
                if (g.Fassungen > 0 && l.Count == 1)
                    s.Children.Add(
                        Angabe(
                            T.X("Fassungen", "Sockets"),
                            g.Gefuellt == 0
                                ? T.X($"{g.Fassungen}, alle leer", $"{g.Fassungen}, all empty")
                                : T.X($"{g.Fassungen}, davon {g.Gefuellt} gefüllt", $"{g.Fassungen}, {g.Gefuellt} filled")
                        )
                    );
            }
            else if (g.Rune)
                s.Children.Add(Angabe(T.X("Für", "For"), g.Klassentext));
            s.Children.Add(Sp.Text(l.Count > 1 ? T.X("Wer es hat", "Who has it") : T.X("Wo es ist", "Where it is"), "LeiserText", 20));
            foreach (
                var x in l.GroupBy(x =>
                    x.Quelle + "|" + x.Held + "|" + x.Ortstext + "|" + (g.Gruppe == Gruppe.Sonstiges ? 0 : x.G.Mindeststufe)
                )
            )
                s.Children.Add(Ort(x.First(), x.Count(), l.Count > 1 && g.Gruppe != Gruppe.Sonstiges));
            if (g.Set > 0)
            {
                var e = k.Setliste(Auswahl()).FirstOrDefault(x => x.Set.Nr == g.Set);
                if (e != null)
                {
                    s.Children.Add(
                        Sp.Text(
                            T.X("Gehört zum Set ", "Part of the set ")
                                + g.Setname
                                + T.X($", {e.Vorhanden} von {e.Alle} Teilen da", $", {e.Vorhanden} of {e.Alle} parts here"),
                            "LeiserText",
                            20
                        )
                    );
                    foreach (var t in e.Teile)
                        s.Children.Add(Teil(t.Key, t.Value, false));
                }
            }
            return s;
        }

        static UIElement Ort(Fund f, int n, bool stufe) =>
            Sp.Stapel(
                Sp.Text(Wo(f) + (n > 1 ? " (" + n + " ×)" : ""), oben: 8),
                f.Stand == null
                    ? null
                    : Sp.Text(
                        (f.Stand.IstHeld ? f.Stand.Titel : f.Stand.Titel + ", " + Sp.Tag(f.Stand.Zeit))
                            + (stufe ? T.X(", ab Stufe ", ", from level ") + Math.Max(1, f.G.Mindeststufe) : ""),
                        "LeiserText",
                        1,
                        13
                    )
            );

        static UIElement Teil(Art a, List<Fund> f, bool mitWem)
        {
            var g = new Grid { Margin = new Thickness(0, 9, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            bool da = f.Count > 0;
            var z = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(da ? "M1,7 L5.5,11.5 L13,2" : "M3,3 L11,11 M11,3 L3,11"),
                Stroke = Sp.F(da ? "Gut" : "Leise"),
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 14,
                Height = 14,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 3, 0, 0),
            };
            g.Children.Add(z);
            var t = Sp.Stapel(
                Sp.Text(a.Name.Length > 0 ? a.Name : Gegenstaende.KategorieText(a.Kategorie), farbe: Sp.F(da ? "Schrift" : "Leise")),
                !mitWem
                    ? null
                    : Sp.Text(
                        da
                            ? string.Join("; ", f.Select(Wo).Distinct())
                            : T.X("fehlt dir, ", "missing, ") + Gegenstaende.KategorieText(a.Kategorie),
                        "LeiserText",
                        1,
                        13
                    )
            );
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            return g;
        }

        UIElement Setkarte(Setstand e)
        {
            var s = new StackPanel();
            s.Children.Add(Sp.Text(e.Set.Name, "Zwischentitel"));
            s.Children.Add(
                Sp.Schilder(
                    Sp.Schild(
                        e.Vollstaendig
                            ? T.X("vollständig", "complete")
                            : T.X($"{e.Vorhanden} von {e.Alle} Teilen", $"{e.Vorhanden} of {e.Alle} parts"),
                        Sp.F(e.Vollstaendig ? "Gut" : "SpGold")
                    ),
                    Sp.Schild(e.Klassen, Sp.F("Leise"))
                )
            );
            foreach (var t in e.Teile)
                s.Children.Add(Teil(t.Key, t.Value, true));
            return s;
        }
    }
}
