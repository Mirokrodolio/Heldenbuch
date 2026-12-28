using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class SicherungSeite : ISeite
    {
        public string Id => "sicherung";
        public int Reihenfolge => 20;
        public string Titel => T.X("Spielstände", "Saves");
        public string Untertitel =>
            T.X(
                "Spielstände sichern und zurückholen. Beim Zurückholen wird vorher immer der jetzige Stand gesichert.",
                "Back up and restore saves. Before restoring, the current state is always backed up."
            );

        public FrameworkElement Erzeugen(IApp app) => new SicherungAnsicht((IAppMehr)app);
    }

    public sealed class SicherungAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly StackPanel jetzt = new StackPanel { Orientation = Orientation.Horizontal };
        readonly ListBox liste = new ListBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent };
        readonly ContentControl rechts = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Focusable = false,
        };
        readonly TextBlock summe = Bau.Text("", "KleinerText"),
            warnung = Bau.Text("", "Text");
        readonly Border warnkasten;
        readonly CheckBox andere = new CheckBox { FontSize = 13 };
        Button sichern;
        Dictionary<string, string> jetztSha = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        List<StandInfo> staende = new List<StandInfo>();
        string waehle;
        int lauf;

        public SicherungAnsicht(IAppMehr app)
        {
            this.app = app;
            foreach (var h in new[] { GridLength.Auto, GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star) })
                RowDefinitions.Add(new RowDefinition { Height = h });
            sichern = Bau.Knopf(
                T.X("Jetzt sichern", "Back up now"),
                Sichern,
                T.X(
                    "Legt sofort eine Sicherung aller Spielstände an. Sie bleibt, bis du sie löschst.",
                    "Makes a backup of all saves right now. It stays until you delete it."
                ),
                "sicherung",
                "Hauptknopf"
            );
            var kopf = Bau.Kopf(Titeltext(), null, sichern);
            kopf.Margin = new Thickness(0, 0, 8, 10);
            Children.Add(kopf);
            var rj = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = jetzt,
                Margin = new Thickness(0, 0, 8, 10),
                Focusable = false,
            };
            SetRow(rj, 1);
            Children.Add(rj);
            warnkasten = Bau.Karte(warnung, new Thickness(0, 0, 8, 12));
            warnkasten.BorderBrush = Bau.Farbe("Warnung");
            warnkasten.Padding = new Thickness(14, 9, 14, 10);
            warnkasten.Visibility = Visibility.Collapsed;
            SetRow(warnkasten, 2);
            Children.Add(warnkasten);
            var g = new Grid { Margin = new Thickness(0, 0, 8, 0) };
            g.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(0.8, GridUnitType.Star),
                    MinWidth = 270,
                    MaxWidth = 390,
                }
            );
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
            andere.Content = T.X("auch aus anderen Spielordnern", "also from other game folders");
            andere.Margin = new Thickness(14, 0, 0, 10);
            andere.Checked += (o, e) => Neu();
            andere.Unchecked += (o, e) => Neu();
            summe.Margin = new Thickness(14, 8, 12, 12);
            var l = new DockPanel();
            var t = Bau.Text(T.X("Deine Sicherungen", "Your backups"), "Zwischentitel", new Thickness(14, 10, 0, 6));
            DockPanel.SetDock(t, Dock.Top);
            l.Children.Add(t);
            DockPanel.SetDock(summe, Dock.Bottom);
            l.Children.Add(summe);
            DockPanel.SetDock(andere, Dock.Bottom);
            l.Children.Add(andere);
            l.Children.Add(liste);
            var lk = Bau.Karte(l, new Thickness(0, 0, 14, 0));
            lk.Padding = new Thickness(0);
            g.Children.Add(lk);
            var rk = Bau.Karte(rechts);
            rk.Padding = new Thickness(18, 12, 8, 14);
            SetColumn(rk, 1);
            g.Children.Add(rk);
            SetRow(g, 3);
            Children.Add(g);
            System.Windows.Automation.AutomationProperties.SetName(liste, T.X("Deine Sicherungen", "Your backups"));
            liste.SelectionChanged += (o, e) => Zeigen((liste.SelectedItem as ListBoxItem)?.Tag as Sicherung);
            app.SpielordnerGeaendert += Neu;
            app.InfoGeaendert += () =>
            {
                if (IsLoaded)
                    Neu();
            };
            Loaded += (o, e) => Neu();
        }

        static string Titeltext() => T.X("Spielstände", "Saves");

        static string Mod(string id) => ModTexte.Name(id) ?? id;

        async void Neu()
        {
            int nr = ++lauf;
            var o = app.Spielordner;
            sichern.IsEnabled = o != null;
            if (liste.SelectedItem is ListBoxItem a && waehle == null)
                waehle = ((Sicherung)a.Tag).Datei;
            bool mitAnderen = andere.IsChecked == true;
            var r = await Task.Run(() =>
            {
                var s = StandInfo.Alle(o);
                var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var a in Spielart.Vorhandene(o))
                foreach (var f in Spielart.Dateien1(System.IO.Path.Combine(o, Spielart.Rel(a))))
                    try
                    {
                        h[a == Spielart.Alt ? f.Name : Spielart.Pfad(a, f.Name)] = Dateien.Sha(Dateien.Lesen(f.FullName));
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                var th = o == null ? null : System.IO.Path.Combine(o, Sicherungen.Truhe.Replace('/', '\\'));
                try
                {
                    if (th != null && File.Exists(th))
                        h[Sicherungen.Truhe] = Dateien.Sha(Dateien.Lesen(th));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                return Tuple.Create(s, h, Sicherungen.Alle());
            });
            if (nr != lauf)
                return;
            staende = r.Item1;
            jetztSha = r.Item2;
            var alle = r.Item3;
            var meine = alle.Where(s => mitAnderen || s.Info == null || o == null || Dateien.Gleich(s.Info.Spielordner, o)).ToList();
            andere.Visibility = mitAnderen || alle.Count > meine.Count ? Visibility.Visible : Visibility.Collapsed;
            jetzt.Children.Clear();
            var gross = StandInfo.Gross(staende);
            foreach (var s in staende.Where(s => !s.IstHeld))
                jetzt.Children.Add(Stand(s, gross.Contains(s)));
            int helden = staende.Count(s => s.IstHeld);
            if (staende.Count == helden)
            {
                var c = Bau.Karte(
                    Bau.Text(
                        o == null
                            ? T.X("Wähle links unten deinen Spielordner.", "Choose your game folder at the bottom left.")
                            : T.X("Im Spiel gibt es noch keine Spielstände.", "There are no saves in the game yet."),
                        "LeiserText"
                    )
                );
                jetzt.Children.Add(c);
            }
            var kaputt = staende.Where(s => s.Fehler != null).ToList();
            bool spielt = app.Info?.Laeuft == true;
            warnkasten.Visibility = spielt || gross.Count + kaputt.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            var w = new List<string>();
            if (spielt)
                w.Add(
                    T.X(
                        "Das Spiel läuft. Sichern geht jetzt schon, zurückholen erst nach dem Beenden.",
                        "The game is running. You can back up now, but restore only after quitting."
                    )
                );
            if (gross.Count > 0)
                w.Add(
                    string.Join(", ", gross.Select(s => s.Titel + " (" + Dateien.Groesse(s.Groesse) + ")"))
                        + T.X(
                            gross.Count == 1 ? " ist ungewöhnlich groß. " : " sind ungewöhnlich groß. ",
                            gross.Count == 1 ? " is unusually large. " : " are unusually large. "
                        )
                        + T.X(
                            "Viele zusätzliche Gegner oder liegende Gegenstände können einen Stand aufblähen. Leg jetzt eine Sicherung an und speichere öfter auf einem neuen Platz.",
                            "Lots of extra enemies or items on the ground can bloat a save. Make a backup now and save to a new slot more often."
                        )
                );
            foreach (var s in kaputt)
                w.Add(
                    s.Datei
                        + T.X(" lässt sich nicht lesen: ", " cannot be read: ")
                        + s.Fehler
                        + T.X(
                            ". Vielleicht hast du unten noch eine heile Sicherung davon.",
                            ". Maybe you still have a good backup of it below."
                        )
                );
            warnung.Text = string.Join("\n", w);
            liste.Items.Clear();
            ListBoxItem wahl = null;
            foreach (var s in meine)
            {
                var e = Eintrag(s, o);
                liste.Items.Add(e);
                if (s.Datei == waehle)
                    wahl = e;
            }
            waehle = null;
            summe.Text =
                meine.Count == 0
                    ? T.X(
                        "Noch keine Sicherung. Vor jedem Spielen entsteht von selbst eine.",
                        "No backup yet. One is made automatically before every game."
                    )
                    : meine.Count
                        + T.X(meine.Count == 1 ? " Sicherung, " : " Sicherungen, ", meine.Count == 1 ? " backup, " : " backups, ")
                        + Dateien.Groesse(meine.Sum(s => s.Groesse))
                        + T.X(
                            ". Automatische räumen sich mit der Zeit auf, deine eigenen bleiben immer.",
                            ". Automatic ones are thinned out over time, your own always stay."
                        );
            liste.SelectedItem = wahl ?? liste.Items.Cast<ListBoxItem>().FirstOrDefault();
            if (liste.SelectedItem == null)
                Zeigen(null);
        }

        static FrameworkElement Bild(ushort[] b, double breite)
        {
            var q = Bilder.Stand(b);
            var h = breite * 0.75;
            if (q == null)
                return new Border
                {
                    Width = breite,
                    Height = h,
                    Background = Bau.Farbe("Tief"),
                    Child = Bau.Symbol("schatzkammer", breite * 0.36, Bau.Farbe("Linie")),
                };
            var i = new Image
            {
                Source = q,
                Width = breite,
                Height = h,
                Stretch = Stretch.Fill,
            };
            RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            return i;
        }

        FrameworkElement Stand(StandInfo s, bool gross)
        {
            var t = Bau.Stapel(
                Bau.Text(s.Titel + (s.EigenerName.Length > 0 ? ": " + s.EigenerName : ""), "Text"),
                Bau.Text(s.Fehler != null ? T.X("nicht lesbar", "cannot be read") : s.Held, "KleinerText"),
                Bau.Text(
                    s.Fehler != null ? "" : (s.Klassenname + ", " + T.X("Stufe ", "level ") + s.Stufe).TrimStart(',', ' '),
                    "KleinerText"
                ),
                Bau.Text(Dateien.Wann(s.Zeit), "KleinerText", new Thickness(0, 3, 0, 0)),
                Bau.Text(Dateien.Groesse(s.Groesse) + (s.Netz ? T.X(", Netzspiel", ", network") : ""), "KleinerText")
            );
            foreach (TextBlock x in t.Children)
            {
                x.TextWrapping = TextWrapping.NoWrap;
                x.TextTrimming = TextTrimming.CharacterEllipsis;
            }
            if (gross || s.Fehler != null)
                ((TextBlock)t.Children[4]).Foreground = Bau.Farbe("Warnung");
            t.Margin = new Thickness(12, 0, 0, 0);
            t.Width = 142;
            t.VerticalAlignment = VerticalAlignment.Center;
            var k = Bau.Karte(Bau.Zeile(Bild(s.Bild, 116), t), new Thickness(0, 0, 12, 0));
            k.Padding = new Thickness(7);
            if (gross || s.Fehler != null)
                k.BorderBrush = Bau.Farbe("Warnung");
            return k.Mit(s.Datei + ", " + s.Kurz);
        }

        ListBoxItem Eintrag(Sicherung s, string o)
        {
            var i = s.Info;
            var oben = new DockPanel();
            var gr = Bau.Text(Dateien.Groesse(s.Groesse), "KleinerText");
            DockPanel.SetDock(gr, Dock.Right);
            oben.Children.Add(gr);
            oben.Children.Add(Bau.Text(Dateien.Wann(i?.Zeit ?? File.GetLastWriteTime(s.Datei))));
            var held = i?.Staende.Where(x => !x.IstHeld && x.Stufe > 0).OrderByDescending(x => x.Zeit).FirstOrDefault();
            var u = Bau.Text(
                i == null ? T.X("nicht lesbar", "cannot be read")
                    : held == null
                        ? (
                            i.Staende.All(x => x.IstHeld)
                                ? T.X("nur Heldendateien", "hero files only")
                                : T.X("kein lesbarer Stand", "no readable save")
                        )
                    : held.Held + ", " + T.X("Stufe ", "level ") + held.Stufe,
                "KleinerText"
            );
            u.TextWrapping = TextWrapping.NoWrap;
            u.TextTrimming = TextTrimming.CharacterEllipsis;
            var art = Bau.Text((i?.Notiz ?? "").Length > 0 && i.Art == "hand" ? "„" + i.Notiz + "“" : s.ArtText, "KleinerText");
            art.Foreground = Bau.Farbe(
                i == null ? "Warnung"
                : i.Art == "hand" ? "GoldHell"
                : "Leise"
            );
            art.TextWrapping = TextWrapping.NoWrap;
            art.TextTrimming = TextTrimming.CharacterEllipsis;
            var e = new ListBoxItem { Tag = s, Content = Bau.Stapel(oben, u, art) };
            System.Windows.Automation.AutomationProperties.SetName(e, Dateien.Wann(i?.Zeit ?? DateTime.MinValue) + " " + s.ArtText);
            return e;
        }

        void Zeigen(Sicherung s)
        {
            if (s == null)
            {
                rechts.Content = Bau.Stapel(
                    Bau.Text(T.X("Hier siehst du, was in einer Sicherung steckt.", "Here you see what is inside a backup."), "LeiserText")
                );
                return;
            }
            var zeig = Bau.Knopf(
                T.X("Im Ordner zeigen", "Show in folder"),
                () => app.Oeffnen(System.IO.Path.GetDirectoryName(s.Datei)),
                T.X(
                    "Öffnet den Ordner mit allen Sicherungen. Es sind gewöhnliche ZIP-Dateien.",
                    "Opens the folder with all backups. They are ordinary ZIP files."
                ),
                "ordner"
            );
            var weg = Bau.Knopf(
                T.X("Löschen", "Delete"),
                () => Loeschen(s),
                T.X("Legt diese Sicherung in den Papierkorb.", "Moves this backup to the recycle bin."),
                "weg"
            );
            zeig.Margin = weg.Margin = new Thickness(0, 8, 10, 0);
            if (s.Info == null)
            {
                rechts.Content = Bau.Stapel(
                    Bau.Text(T.X("Diese Datei lässt sich nicht lesen", "This file cannot be read"), "Zwischentitel"),
                    Bau.Text(s.Fehler, "LeiserText", 14),
                    Bau.Zeile(zeig, weg)
                );
                return;
            }
            var i = s.Info;
            var d = new DockPanel();
            var haken = new List<CheckBox>();
            Button los = null;
            void Zaehle()
            {
                bool tr = haken.Any(h => h.IsChecked == true && (string)h.Tag == Sicherungen.Truhe);
                int n = haken.Count(h => h.IsChecked == true) - (tr ? 1 : 0);
                los.IsEnabled = (n > 0 || tr) && app.Spielordner != null && app.Info?.Laeuft != true;
                ((TextBlock)((StackPanel)los.Content).Children[1]).Text =
                    tr
                        ? (
                            n == 0 ? T.X("Truhe zurückholen", "Restore chest")
                            : n == 1 ? T.X("1 Stand und Truhe zurückholen", "Restore 1 save and chest")
                            : T.X(n + " Stände und Truhe zurückholen", "Restore " + n + " saves and chest")
                        )
                    : n == 0 ? T.X("Zurückholen", "Restore")
                    : n == 1 ? T.X("1 Stand zurückholen", "Restore 1 save")
                    : T.X(n + " Stände zurückholen", "Restore " + n + " saves");
            }
            los = Bau.Knopf(
                T.X("Zurückholen", "Restore"),
                () => Zurueck(s, haken.Where(h => h.IsChecked == true).Select(h => (string)h.Tag).ToList()),
                T.X(
                    "Holt die angehakten Stände zurück. Vorher wird der jetzige Stand gesichert.",
                    "Restores the ticked saves. The current state is backed up first."
                ),
                "zurueck",
                "Hauptknopf"
            );
            var fuss = Bau.Umbruch(los, zeig, weg);
            los.Margin = new Thickness(0, 8, 10, 0);
            fuss.Margin = new Thickness(0, 4, 0, 0);
            DockPanel.SetDock(fuss, Dock.Bottom);
            d.Children.Add(fuss);
            var k = Bau.Stapel(
                Bau.Text(Dateien.Wann(i.Zeit), "Zwischentitel", 1),
                Bau.Text(
                    s.ArtText
                        + (i.Spielweise.Length > 0 ? T.X(", Spielweise ", ", play style ") + i.Spielweise : "")
                        + (i.Notiz.Length > 0 ? ". " + i.Notiz : ""),
                    "KleinerText",
                    10
                )
            );
            DockPanel.SetDock(k, Dock.Top);
            d.Children.Add(k);
            var l = new StackPanel();
            FrameworkElement Zeile(SicherungInfo.StandEintrag x, bool klein)
            {
                var sha = i
                    .Dateien.FirstOrDefault(f => f.Pfad.Equals(Spielart.Pfad(x.Art, x.Datei), StringComparison.OrdinalIgnoreCase))
                    ?.Sha;
                bool da = jetztSha.TryGetValue(x.Schluessel, out var js),
                    gleich = da && js == sha;
                var hier =
                    app.Spielordner == null || Spielart.Haupt(app.Spielordner, Spielart.Aktiv(app.Spielordner)) != x.Art
                        ? null
                        : staende.FirstOrDefault(y => y.Datei.Equals(x.Datei, StringComparison.OrdinalIgnoreCase));
                var info = new StandInfo { Datei = x.Datei, IstHeld = x.IstHeld };
                var lage = Bau.Text(
                    app.Spielordner == null ? ""
                        : gleich ? T.X("genau wie jetzt", "same as now")
                        : !da ? T.X("fehlt jetzt im Spiel", "not in the game now")
                        : T.X("jetzt im Spiel: ", "in the game now: ")
                            + (hier == null ? "?" : T.X("Stufe ", "level ") + hier.Stufe + ", " + Dateien.Wann(hier.Zeit)),
                    "KleinerText"
                );
                lage.Foreground = Bau.Farbe(
                    gleich ? "Leise"
                    : !da ? "Warnung"
                    : "GoldHell"
                );
                var t = Bau.Stapel(
                    Bau.Text(
                        info.Titel
                            + (string.IsNullOrEmpty(x.Name) ? "" : ": " + x.Name)
                            + (x.Art == Spielart.Alt ? "" : T.X(", Sacra Ancaria ", ", Sacra Ancaria ") + Spielart.Welt(x.Art))
                    ),
                    Bau.Text(
                        (
                            x.Stufe == 0
                                ? T.X("war schon damals nicht lesbar", "could not be read even then")
                                : x.Held + ", " + StandInfo.Klassen(x.Klasse) + " " + T.X("Stufe ", "level ") + x.Stufe
                        ) + (klein ? "" : ", " + Dateien.Wann(x.Zeit)),
                        "KleinerText"
                    ),
                    lage
                );
                t.VerticalAlignment = VerticalAlignment.Center;
                t.Margin = new Thickness(klein ? 0 : 12, 0, 0, 0);
                FrameworkElement inhalt = t;
                if (!klein)
                {
                    var b = new Border
                    {
                        Width = 88,
                        Height = 66,
                        Background = Bau.Farbe("Tief"),
                    };
                    var dz = new DockPanel();
                    dz.Children.Add(b);
                    dz.Children.Add(t);
                    inhalt = dz;
                    BildHolen(s, x.Schluessel, b);
                }
                var c = new CheckBox
                {
                    Content = inhalt,
                    Tag = x.Schluessel,
                    IsChecked = !klein && !gleich && x.Stufe > 0 && app.Spielordner != null,
                    Margin = new Thickness(0, 0, 0, klein ? 8 : 10),
                };
                System.Windows.Automation.AutomationProperties.SetName(c, info.Titel);
                c.Checked += (o, e) => Zaehle();
                c.Unchecked += (o, e) => Zaehle();
                haken.Add(c);
                return c;
            }
            foreach (var x in i.Staende.Where(x => !x.IstHeld).OrderByDescending(x => x.Zeit))
                l.Children.Add(Zeile(x, false));
            var helden = i.Staende.Where(x => x.IstHeld).OrderBy(x => x.Datei, StringComparer.OrdinalIgnoreCase).ToList();
            if (helden.Count > 0)
            {
                var hp = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 6, 0, 0) };
                foreach (var x in helden)
                    hp.Children.Add(Zeile(x, true));
                Button auf = null;
                auf = Bau.Knopf(
                    helden.Count + T.X(" Heldendateien zeigen (Netzspiel und Import)", " hero files (network play and import)"),
                    () => hp.Visibility = hp.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible,
                    T.X("Klappt die Heldendateien auf und zu.", "Opens and closes the list of hero files."),
                    null,
                    "Flachknopf"
                );
                auf.HorizontalAlignment = HorizontalAlignment.Left;
                auf.Margin = new Thickness(-8, 0, 0, 0);
                l.Children.Add(auf);
                l.Children.Add(hp);
            }
            var truhe = i.Dateien.FirstOrDefault(f => f.Pfad == Sicherungen.Truhe);
            if (
                truhe != null
                && app.Spielordner != null
                && Directory.Exists(System.IO.Path.Combine(app.Spielordner, "mods", "shared-stash"))
                && !(jetztSha.TryGetValue(Sicherungen.Truhe, out var tj) && tj == truhe.Sha)
            )
            {
                var t = Bau.Stapel(
                    Bau.Text(T.X("Gemeinsame Truhe", "Shared chest")),
                    Bau.Text(
                        T.X(
                            "War damals anders gefüllt. Sie gehört allen Helden, deshalb kommt sie nur mit, wenn du sie anhakst.",
                            "Its contents were different then. It belongs to all heroes, so it only comes back if you tick it."
                        ),
                        "KleinerText"
                    )
                );
                t.Margin = new Thickness(12, 0, 0, 0);
                t.VerticalAlignment = VerticalAlignment.Center;
                var b = new Border
                {
                    Width = 88,
                    Height = 50,
                    Background = Bau.Farbe("Tief"),
                    Child = Bau.Symbol("schatzkammer", 30, Bau.Farbe("Gold"), 1.4),
                };
                var dz = new DockPanel();
                dz.Children.Add(b);
                dz.Children.Add(t);
                var ch = new CheckBox
                {
                    Content = dz,
                    Tag = Sicherungen.Truhe,
                    Margin = new Thickness(0, 2, 0, 10),
                };
                System.Windows.Automation.AutomationProperties.SetName(ch, T.X("Gemeinsame Truhe", "Shared chest"));
                ch.Checked += (o, e) => Zaehle();
                ch.Unchecked += (o, e) => Zaehle();
                haken.Add(ch);
                l.Children.Insert(i.Staende.Count(x => !x.IstHeld), ch);
            }
            l.Children.Add(
                Bau.Text(
                    i.Mods.Count == 0
                        ? T.X("Damals waren keine Mods an.", "No mods were on at that time.")
                        : T.X("Mods, die damals an waren: ", "Mods that were on at that time: ")
                            + string.Join(", ", i.Mods.Select(m => Mod(m.Id))),
                    "KleinerText",
                    new Thickness(0, 10, 0, 0)
                )
            );
            if (!Dateien.Gleich(i.Spielordner, app.Spielordner))
                l.Children.Add(
                    Bau.Text(
                        T.X("Stammt aus dem Ordner ", "Comes from the folder ") + i.Spielordner,
                        "KleinerText",
                        new Thickness(0, 6, 0, 0)
                    )
                );
            d.Children.Add(Bau.Rollen(l));
            rechts.Content = d;
            Zaehle();
        }

        async void BildHolen(Sicherung s, string datei, Border b)
        {
            var i = await Task.Run(() => Sicherungen.StandLesen(s, datei));
            if (i != null)
                b.Child = Bild(i.Bild, 88);
        }

        async void Sichern()
        {
            var o = app.Spielordner;
            if (o == null)
                return;
            var n = app.Eingabe(
                T.X("Spielstände sichern", "Back up saves"),
                T.X("Schreib dir dazu, warum. Zum Beispiel: Vor dem Drachen.", "Write down why. For example: Before the dragon."),
                T.X("Sicherung vom ", "Backup of ") + DateTime.Now.ToString("dd.MM."),
                T.X("Sichern", "Back up")
            );
            if (n == null)
                return;
            Sicherung s = null;
            if (
                await app.Arbeite(T.X("Spielstände werden gesichert …", "Backing up saves …"), () =>
                    s = Sicherungen.Anlegen(o, "hand", n, app.Gemerkt.Spielweisen.FirstOrDefault(w => w.Id == app.Gemerkt.AktivIn(o))?.Name)
                )
            )
            {
                waehle = s.Datei;
                app.Meldung(
                    T.X("Gesichert und geprüft: ", "Backed up and checked: ")
                        + s.Info.Staende.Count
                        + T.X(" Dateien, ", " files, ")
                        + Dateien.Groesse(s.Groesse)
                );
                Neu();
            }
        }

        async void Zurueck(Sicherung s, List<string> was)
        {
            var o = app.Spielordner;
            var namen = string.Join(
                ", ",
                was.Select(w =>
                    w == Sicherungen.Truhe
                        ? T.X("Gemeinsame Truhe", "Shared chest")
                        : new StandInfo
                        {
                            Datei = System.IO.Path.GetFileName(w),
                            IstHeld = w.EndsWith(".pax", StringComparison.OrdinalIgnoreCase),
                        }.Titel
                )
            );
            if (
                !app.Frage(
                    was.All(w => w == Sicherungen.Truhe) ? T.X("Die Truhe zurückholen?", "Restore the chest?")
                        : was.Count == 1 ? T.X("Diesen Stand zurückholen?", "Restore this save?")
                        : T.X("Diese Stände zurückholen?", "Restore these saves?"),
                    namen
                        + T.X("\n\nSicherung: ", "\n\nBackup: ")
                        + Dateien.Wann(s.Info.Zeit)
                        + T.X(
                            ". Alle anderen Stände bleiben, wie sie sind.\n\nVorher sichere ich, was jetzt im Spiel ist. Du kannst also wieder zurück.",
                            ". All other saves stay as they are.\n\nBefore that I back up what is in the game now, so you can go back."
                        ),
                    T.X("Zurückholen", "Restore"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            Sicherung vor = null;
            if (
                await app.Arbeite(T.X("Spielstände werden zurückgeholt …", "Restoring saves …"), () =>
                    vor = Sicherungen.Zurueckholen(s, o, was)
                )
            )
            {
                app.Meldung(
                    T.X("Zurückgeholt: ", "Restored: ")
                        + namen
                        + T.X(
                            ". Der Stand davor liegt als neue Sicherung oben in der Liste.",
                            ". The previous state is a new backup at the top of the list."
                        )
                );
            }
            waehle = s.Datei;
            Neu();
        }

        async void Loeschen(Sicherung s)
        {
            if (
                !app.Frage(
                    T.X("Sicherung löschen?", "Delete backup?"),
                    Dateien.Wann(s.Info?.Zeit ?? File.GetLastWriteTime(s.Datei))
                        + ", "
                        + s.ArtText
                        + T.X("\n\nSie kommt in den Papierkorb von Windows.", "\n\nIt goes to the Windows recycle bin."),
                    T.X("In den Papierkorb", "Move to recycle bin"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            if (await app.Arbeite(T.X("Wird gelöscht …", "Deleting …"), () => Papierkorb(s.Datei)))
                app.Meldung(T.X("Die Sicherung liegt im Papierkorb.", "The backup is in the recycle bin."));
            Neu();
        }

        public static Action<string> Papierkorb = d =>
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                d,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin
            );
    }
}
