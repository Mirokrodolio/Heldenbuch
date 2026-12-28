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
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Ancaria.Kern;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;
using Eintrag = Ancaria.Kern.Installer.Eintrag;

namespace Ancaria.Zentrale.Seiten
{
    public interface IModsReiter
    {
        string Id { get; }
        int Reihenfolge { get; }
        string Titel { get; }
        string Hinweis { get; }
        FrameworkElement Erzeugen(IAppMehr app, ModsAnsicht seite);
    }

    public sealed partial class ModsAnsicht
    {
        string suche2 = "",
            gruppe = "alle",
            einzel,
            einzelVersion;
        Dictionary<string, Stueck> da2 = new Dictionary<string, Stueck>();
        double entdeckHoehe;
        ScrollViewer entdeckRolle;
        bool entdeckGesucht;
        static readonly string[] Gruppen2 = new[] { "basis" }.Concat(ModTexte.Gruppen).ToArray();

        static string GruppenName(string g) => g == "basis" ? T.X("Grundlage", "The base") : ModTexte.GruppenText(g);

        void BestandLesen()
        {
            da2 = new Dictionary<string, Stueck>();
            eigene = app.Spielordner == null ? new List<GemerkteQuelle>() : EigeneMods.Fuer(app.Spielordner);
            if (app.Spielordner == null)
                return;
            try
            {
                foreach (var s in Bestand.Lesen(app.Spielordner).Alles(app.Spielordner, da))
                    if (!da2.ContainsKey(s.Id))
                        da2[s.Id] = s;
            }
            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException) { }
        }

        static Neuheit NeuesFuer(string id) => Modwacht.Neues.FirstOrDefault(n => n.Id == id);

        public void Einzel(string id)
        {
            if (einzel == null && entdeckRolle != null)
                entdeckHoehe = entdeckRolle.VerticalOffset;
            einzel = id;
            einzelVersion = null;
            Zeigen();
        }

        static readonly Dictionary<string, BitmapSource> bilder = new Dictionary<string, BitmapSource>();
        static readonly SemaphoreSlim leitung = new SemaphoreSlim(4);

        static BitmapSource Laden(string datei, int breite)
        {
            try
            {
                using (var f = File.OpenRead(datei))
                {
                    var i = new BitmapImage();
                    i.BeginInit();
                    i.CacheOption = BitmapCacheOption.OnLoad;
                    i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    i.DecodePixelWidth = breite;
                    i.StreamSource = f;
                    i.EndInit();
                    i.Freeze();
                    return i;
                }
            }
            catch (Exception e)
                when (e is IOException
                    || e is NotSupportedException
                    || e is FileFormatException
                    || e is UnauthorizedAccessException
                    || e is System.Runtime.InteropServices.COMException
                    || e is OverflowException
                    || e is ArgumentException
                    || e is InvalidOperationException
                )
            {
                return null;
            }
        }

        Grid Modbild(Eintrag e, int breite)
        {
            var g = new Grid { ClipToBounds = true };
            var id = e?.Id ?? "x";
            int nr = 4 + Math.Abs(id.Aggregate(7, (h, c) => unchecked(h * 31 + c)) % 3);
            var r = new Rectangle { Fill = Bilder.Karte(app.Spielordner, nr) };
            g.Children.Add(r);
            var s = Bau.Symbol("mods", 54, new SolidColorBrush(Color.FromArgb(0x90, 0xF3, 0xD3, 0xA2)), 1);
            g.Children.Add(s);
            if (e?.Angebot.BildUrl != null)
                Nachladen(e.Angebot.BildUrl, breite, b =>
                {
                    r.Fill = new ImageBrush(b) { Stretch = Stretch.UniformToFill };
                    RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.HighQuality);
                    s.Visibility = Visibility.Collapsed;
                });
            return g;
        }

        async void Nachladen(string url, int breite, Action<BitmapSource> setzen)
        {
            var k = breite + "|" + url;
            if (bilder.TryGetValue(k, out var b))
            {
                if (b != null)
                    setzen(b);
                return;
            }
            b = await Task.Run(async () =>
            {
                var p = Katalog.Bild(url);
                if (p == null)
                {
                    if (!Modwacht.Netz)
                        return null;
                    await leitung.WaitAsync();
                    try
                    {
                        using (var c = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
                            p = await Katalog.BildHolen(url, new Holer(), c.Token);
                    }
                    catch (OperationCanceledException) { }
                    finally
                    {
                        leitung.Release();
                    }
                }
                return p == null ? null : Laden(p, breite);
            });
            if (b == null)
                return;
            bilder[k] = b;
            setzen(b);
        }

        readonly StackPanel karten = new StackPanel();

        FrameworkElement Entdecken()
        {
            var k = Modwacht.Katalog;
            if (!entdeckGesucht && Modwacht.Netz && !Modwacht.Sucht && k.Quellen.Any(q => q.Eingabe != Quelle.Beilage && q.Gelesen == null))
            {
                entdeckGesucht = true;
                _ = Modwacht.Suchen(app);
            }
            var d = new DockPanel();
            var oben = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var such = Suchfeld(suche2, T.X("Mods suchen", "Search mods"), x =>
            {
                suche2 = x;
                KartenFuellen();
            });
            DockPanel.SetDock(such, Dock.Left);
            oben.Children.Add(such);
            var an = new CheckBox
            {
                Style = (Style)Bau.Q("Schalter"),
                IsChecked = Einstellung.Lesen().GleichAn,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(18, 0, 8, 0),
            };
            AutomationProperties.SetName(an, T.X("Neue Mods gleich einschalten", "Turn new mods on right away"));
            an.Mit(
                T.X(
                    "Aus: Neue Mods werden eingebaut, bleiben aber erst einmal ausgeschaltet.",
                    "Off: new mods are installed but stay turned off at first."
                )
            );
            an.Click += (o, e) =>
            {
                var x = an.IsChecked == true;
                Merke(y => y.GleichAn = x);
            };
            var at = Bau.Text(T.X("Neue Mods gleich einschalten", "Turn new mods on right away"), "LeiserText");
            at.VerticalAlignment = VerticalAlignment.Center;
            oben.Children.Add(Bau.Zeile(an, at));
            DockPanel.SetDock(oben, Dock.Top);
            d.Children.Add(oben);
            var gr = new WrapPanel { Margin = new Thickness(-16, 0, 0, 8) };
            foreach (var g in new[] { "alle" }.Concat(Gruppen2.Where(g => k.Beste.Any(e => e.Gruppe == g))))
            {
                var b = new RadioButton
                {
                    Style = (Style)Bau.Q("Reiter"),
                    Content = g == "alle" ? T.X("Alle", "All") : GruppenName(g),
                    GroupName = "ModsGruppe",
                    IsChecked = g == gruppe,
                    FontSize = 14,
                };
                var x = g;
                b.Checked += (o, e) =>
                {
                    gruppe = x;
                    KartenFuellen();
                };
                gr.Children.Add(b);
            }
            DockPanel.SetDock(gr, Dock.Top);
            d.Children.Add(gr);
            foreach (
                var h in new[]
                {
                    LaeuftKasten(),
                    app.Spielordner == null
                        ? Hinweiskasten(
                            T.X("Zeig mir zuerst, wo Sacred Gold liegt.", "First show me where Sacred Gold is."),
                            T.X("Spielordner suchen", "Find game folder"),
                            app.SpielordnerWaehlen
                        )
                        : null,
                }
            )
                if (h != null)
                {
                    DockPanel.SetDock(h, Dock.Top);
                    d.Children.Add(h);
                }
            if (karten.Parent is Border alt)
                alt.Child = null;
            entdeckRolle = Bau.Rollen(karten);
            d.Children.Add(entdeckRolle);
            KartenFuellen();
            if (entdeckHoehe > 0)
            {
                var v = entdeckHoehe;
                var r = entdeckRolle;
                r.Loaded += (o, e) => r.ScrollToVerticalOffset(v);
            }
            return d;
        }

        Grid Suchfeld(string text, string name, Action<string> neu)
        {
            var s = new TextBox
            {
                Text = text,
                Width = 250,
                Padding = new Thickness(34, 7, 9, 7),
                Tag = "suche",
            };
            AutomationProperties.SetName(s, name);
            s.TextChanged += (o, e) => neu(s.Text);
            if (suchFokus)
                s.Loaded += (o, e) =>
                {
                    s.Focus();
                    s.CaretIndex = s.Text.Length;
                };
            var lupe = Bau.Symbol("suche", 17, Bau.Farbe("Leise"));
            lupe.HorizontalAlignment = HorizontalAlignment.Left;
            lupe.Margin = new Thickness(10, 0, 0, 0);
            lupe.IsHitTestVisible = false;
            var sg = new Grid();
            sg.Children.Add(s);
            sg.Children.Add(lupe);
            return sg.Mit(T.X("Sucht in Namen und Beschreibung.", "Searches names and descriptions."));
        }

        int zeige = 90;

        void KartenFuellen()
        {
            karten.Children.Clear();
            var k = Modwacht.Katalog;
            var w = suche2.Trim();
            bool Passt(string t) => w.Length == 0 || t.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0;
            var alle = k
                .Beste.Where(e =>
                    Passt(e.Id + " " + e.Name + " " + e.Kurz + " " + e.Angebot.Name + " " + e.Angebot.Beschreibung + " " + e.Angebot.Autor)
                )
                .ToList();
            if (gruppe == "alle" || gruppe == "basis")
                if (Passt("Sacra Ancaria Grafik Remaster Bardur graphics"))
                    karten.Children.Add(SacraKarte());
            foreach (var g in Gruppen2.Where(g => gruppe == "alle" || g == gruppe))
            {
                var l = alle.Where(e => e.Gruppe == g)
                    .OrderBy(e => e.Id == Bestand.Bild ? 0 : 1)
                    .ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
                if (l.Count == 0)
                    continue;
                var kopf = new DockPanel { Margin = new Thickness(2, karten.Children.Count == 0 ? 0 : 20, 0, 10) };
                var fehlt = l.Where(e => !da2.ContainsKey(e.Id) || NeuesFuer(e.Id) is var n && n != null && n.Regel != Regel.Behalten)
                    .ToList();
                if (g == "werkstatt" && fehlt.Count > 0)
                {
                    var b = Bau.Knopf(
                        T.X("Alle einbauen", "Install all"),
                        () => _ = Einbauhilfe.Einbauen(app, fehlt),
                        T.X(
                            "Baut alle Mods ein, die dieser Zentrale beiliegen. Dafür braucht es kein Internet.",
                            "Installs all mods that come with this program. No internet needed."
                        ),
                        "plus"
                    );
                    b.IsEnabled = !Laeuft;
                    DockPanel.SetDock(b, Dock.Right);
                    kopf.Children.Add(b);
                }
                var kt = Bau.Text(GruppenName(g), "Zwischentitel");
                kt.VerticalAlignment = VerticalAlignment.Center;
                kopf.Children.Add(kt);
                karten.Children.Add(kopf);
                var r = new Kartenreihe
                {
                    Mindestbreite = 236,
                    Hoehe = 306,
                    Luecke = 14,
                    MindestensSpalten = 99,
                };
                foreach (var e in l.Take(zeige))
                    r.Children.Add(ModKarte(e));
                karten.Children.Add(r);
                if (l.Count > zeige)
                {
                    var m = Bau.Knopf(
                        T.X("Weitere anzeigen (", "Show more (") + (l.Count - zeige) + ")",
                        () =>
                        {
                            zeige += 90;
                            KartenFuellen();
                        },
                        T.X("Zeigt die nächsten Mods dieser Gruppe.", "Shows the next mods of this group."),
                        "plus"
                    );
                    m.HorizontalAlignment = HorizontalAlignment.Left;
                    m.Margin = new Thickness(0, 14, 0, 0);
                    karten.Children.Add(m);
                }
            }
            if (k.Alle.All(e => e.Quelle.Eingabe == Quelle.Beilage))
                karten.Children.Add(
                    Modwacht.Sucht
                        ? (UIElement)
                            Bau.Text(
                                T.X("Die Liste der Mods wird geladen …", "Loading the list of mods …"),
                                "LeiserText",
                                new Thickness(2, 18, 0, 0)
                            )
                        : Hinweiskasten(
                            T.X(
                                "Die Liste der Mods ist noch nicht geladen. Dafür brauche ich einmal Internet, danach geht es auch ohne.",
                                "The list of mods is not loaded yet. I need the internet once for that; after that it works without."
                            ),
                            T.X("Liste laden", "Load list"),
                            () => _ = Modwacht.Suchen(app)
                        )
                );
            else if (karten.Children.Count == 0)
                karten.Children.Add(Bau.Text(T.X("Nichts passt zu „", "Nothing matches “") + suche2 + T.X("“.", "”."), "LeiserText"));
        }

        Button Tuknopf(Eintrag e, string stil = "Hauptknopf")
        {
            var n = NeuesFuer(e.Id);
            bool da3 = da2.ContainsKey(e.Id);
            if (n?.Eigen != null)
            {
                var x = Bau.Knopf(
                    n.Eigen.Beobachten ? T.X("Seite ansehen", "View page")
                        : n.Eigen.NurBrowser ? T.X("Neue Version holen", "Get new version")
                        : T.X("Aktualisieren", "Update"),
                    () =>
                    {
                        if (n.Eigen.Beobachten)
                            app.Oeffnen(n.Eigen.Seite ?? n.Eigen.Eingabe);
                        else
                            Aktualisieren(n);
                    },
                    n.Eigen.Beobachten
                        ? T.X("Öffnet die Seite im Browser.", "Opens the page in the browser.")
                        : T.X(
                            "Zeigt zuerst, was sich ändert, wenn es etwas zu beachten gibt.",
                            "First shows what changes if there is anything to watch out for."
                        ),
                    n.Eigen.Beobachten ? "link" : "holen",
                    stil
                );
                AutomationProperties.SetName(x, ((TextBlock)((StackPanel)x.Content).Children[1]).Text + ": " + e.Name);
                x.IsEnabled = n.Eigen.Beobachten || !Laeuft && Modwacht.Lauf == null;
                return x;
            }
            if (da3 && n == null)
                return null;
            if (n?.Sperre != null)
                return null;
            if (!da3 && e.Id == Bestand.Bild && Modwacht.Sacra.Eingebaut)
                return null;
            Button b;
            if (e.Angebot.PaketUrl == null && e.Ordner == null && !Paketlager.Da(e.Angebot))
            {
                if (e.Angebot.Seite == null)
                    return null;
                b = Bau.Knopf(
                    T.X("Zur Webseite", "Open website"),
                    () => app.Oeffnen(e.Angebot.Seite),
                    T.X("Diesen Mod lädst du im Browser herunter.", "You download this mod in the browser."),
                    "link",
                    stil
                );
                AutomationProperties.SetName(b, T.X("Zur Webseite: ", "Open website: ") + e.Name);
                return b;
            }
            b = Bau.Knopf(
                da3 ? T.X("Aktualisieren", "Update") : T.X("Installieren", "Install"),
                () => _ = Einbauhilfe.Einbauen(app, new[] { n?.Eintrag ?? e }),
                da3
                    ? e.Name + ": " + n.Von + " → " + n.Auf
                    : T.X(
                        "Lädt den Mod, prüft ihn und baut ihn ein. Deine Spielstände werden vorher gesichert.",
                        "Downloads the mod, checks it and installs it. Your saves are backed up first."
                    ),
                da3 ? "holen" : "plus",
                stil
            );
            AutomationProperties.SetName(b, (da3 ? T.X("Aktualisieren: ", "Update: ") : T.X("Installieren: ", "Install: ")) + e.Name);
            b.IsEnabled = app.Spielordner != null && !Laeuft && Modwacht.Lauf == null;
            return b;
        }

        FrameworkElement ModKarte(Eintrag e)
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(132) });
            g.RowDefinitions.Add(new RowDefinition());
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.Children.Add(Modbild(e, 520));
            da2.TryGetValue(e.Id, out var s);
            var n = NeuesFuer(e.Id);
            if (s != null)
            {
                var c = Bau.Chip(
                    n == null || n.Regel == Regel.Behalten ? T.X("Eingebaut", "Installed") : T.X("Update da", "Update available"),
                    n == null || n.Regel == Regel.Behalten ? "Gut" : "GoldHell"
                );
                c.Background = Bau.Farbe("Tief");
                c.HorizontalAlignment = HorizontalAlignment.Right;
                c.VerticalAlignment = VerticalAlignment.Top;
                c.Margin = new Thickness(8);
                g.Children.Add(c);
            }
            var t = new TextBlock
            {
                Text = e.Name,
                FontFamily = (FontFamily)Bau.Q("TitelSchrift"),
                FontSize = 19,
                Foreground = Bau.Farbe("Schrift"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 3),
            };
            var x = Bau.Text(e.Kurz, "KleinerText");
            x.TextTrimming = TextTrimming.WordEllipsis;
            x.FontSize = 14;
            var tx = new DockPanel { Margin = new Thickness(14, 10, 14, 0), LastChildFill = true };
            DockPanel.SetDock(t, Dock.Top);
            tx.Children.Add(t);
            tx.Children.Add(x);
            Grid.SetRow(tx, 1);
            g.Children.Add(tx);
            var u = new DockPanel { Margin = new Thickness(14, 8, 10, 12) };
            var mehr = Bau.Knopf(
                T.X("Mehr", "More"),
                () => Einzel(e.Id),
                T.X("Beschreibung, Versionen und was dazugehört.", "Description, versions and what belongs to it."),
                null,
                "Flachknopf"
            );
            AutomationProperties.SetName(mehr, T.X("Mehr: ", "More: ") + e.Name);
            DockPanel.SetDock(mehr, Dock.Right);
            u.Children.Add(mehr);
            var tu = Tuknopf(e);
            if (tu != null)
            {
                tu.Padding = new Thickness(12, 7, 14, 8);
                tu.HorizontalAlignment = HorizontalAlignment.Left;
                u.Children.Add(tu);
            }
            else
            {
                var v = Bau.Text(s != null ? "Version " + s.Version : "Version " + e.Angebot.Version, "KleinerText");
                v.VerticalAlignment = VerticalAlignment.Center;
                u.Children.Add(v);
            }
            Grid.SetRow(u, 2);
            g.Children.Add(u);
            var r = new Border
            {
                BorderBrush = Bau.Farbe("Linie"),
                BorderThickness = new Thickness(1),
                Child = g,
                Background = Bau.Farbe("Tief"),
                SnapsToDevicePixels = true,
                Cursor = Cursors.Hand,
            }.Mit(e.Kurz);
            r.MouseEnter += (o, a) => r.BorderBrush = Bau.Farbe("GoldHell");
            r.MouseLeave += (o, a) => r.BorderBrush = Bau.Farbe("Linie");
            r.MouseLeftButtonUp += (o, a) =>
            {
                if (!a.Handled)
                    Einzel(e.Id);
            };
            return r;
        }

        FrameworkElement SacraKarte()
        {
            var s = Modwacht.Sacra;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.34, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var b = new Grid();
            b.Children.Add(new Rectangle { Fill = Bilder.Karte(app.Spielordner, 2) });
            g.Children.Add(b);
            string lage = s.Eingebaut
                ? T.X("In deinem Spiel: ", "In your game: ")
                    + (s.Version ?? T.X("Version unbekannt", "version unknown"))
                    + (s.Unfertig ? T.X(" (Einrichtung nicht abgeschlossen)", " (setup not finished)") : "")
                    + (
                        s.Neueste == null ? ""
                        : s.Update ? T.X(". Neu ist ", ". New is ") + s.Neueste + "."
                        : T.X(". Das ist die neueste Ausgabe.", ". That is the newest release.")
                    )
                : (
                    s.Neueste != null
                        ? T.X("Neueste Ausgabe: ", "Newest release: ")
                            + s.Neueste
                            + (
                                s.Datum != null
                                    ? T.X(" vom ", " from ")
                                        + s.Datum.Value.ToString(
                                            "d",
                                            System.Globalization.CultureInfo.GetCultureInfo(T.Deutsch ? "de-DE" : "en-GB")
                                        )
                                    : ""
                            )
                            + "."
                        : T.X("Nicht eingebaut.", "Not installed.")
                );
            var l = Bau.Text(lage, "Text", 10);
            l.FontSize = 14;
            l.Foreground = Bau.Farbe(
                s.Update ? "GoldHell"
                : s.Eingebaut ? "Gut"
                : "Leise"
            );
            var kn = Bau.Umbruch();
            var seite = Bau.Knopf(
                T.X("Offizielle Seite", "Official page"),
                () => app.Oeffnen(SacraAncaria.Seite),
                T.X(
                    "Öffnet die Seite des Autors im Browser. Dort gibt es den Einrichter und die Anleitung.",
                    "Opens the author's page in the browser. The installer and the instructions are there."
                ),
                "link",
                s.Einrichter == null ? "Hauptknopf" : null
            );
            seite.Margin = new Thickness(0, 0, 10, 0);
            if (s.Einrichter != null)
            {
                var ein = Bau.Knopf(
                    T.X("Einrichter öffnen", "Open its installer"),
                    () => app.Oeffnen(s.Einrichter),
                    T.X(
                        "Startet den Einrichter von Sacra Ancaria, der schon auf deinem PC liegt.",
                        "Starts the Sacra Ancaria installer that is already on your PC."
                    ),
                    "holen",
                    "Hauptknopf"
                );
                ein.Margin = new Thickness(0, 0, 10, 0);
                kn.Children.Add(ein);
            }
            kn.Children.Add(seite);
            var t = new StackPanel { Margin = new Thickness(18, 14, 16, 16) };
            t.Children.Add(
                new TextBlock
                {
                    Text = T.X("Sacra Ancaria: neue Grafik", "Sacra Ancaria: new graphics"),
                    FontFamily = (FontFamily)Bau.Q("TitelSchrift"),
                    FontSize = 21,
                    Foreground = Bau.Farbe("Schrift"),
                    Margin = new Thickness(0, 0, 0, 4),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                }
            );
            t.Children.Add(
                Bau.Text(
                    T.X(
                        "Das Grafik-Remaster von Bardur mit neu gezeichneter Welt. Es braucht rund 12 GB und hat einen eigenen Einrichter, deshalb baue ich es nicht selbst ein, sondern sage dir nur, wenn es etwas Neues gibt.",
                        "The graphics remaster by Bardur with a redrawn world. It needs about 12 GB and has its own installer, so I do not install it myself. I only tell you when there is something new."
                    ),
                    "LeiserText",
                    6
                )
            );
            t.Children.Add(
                Bau.Text(
                    T.X(
                        "Gut zu wissen: Es ist eine Beta. Der Autor hat es mit der englischen Fassung geprüft, mit der deutschen noch nicht. Der Einrichter ist nicht signiert, Windows warnt deshalb. Sichere vorher deine Spielstände.",
                        "Good to know: it is a beta. The author tested it with the English version, not yet with the German one. The installer is not signed, so Windows warns you. Back up your saves first."
                    ),
                    "KleinerText",
                    10
                )
            );
            t.Children.Add(l);
            t.Children.Add(kn);
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            return new Border
            {
                BorderBrush = Bau.Farbe(s.Update ? "Gold" : "Linie"),
                BorderThickness = new Thickness(1),
                Child = g,
                Background = Bau.Farbe("Tief"),
                SnapsToDevicePixels = true,
            };
        }

        FrameworkElement Einzelheiten()
        {
            var id = einzel;
            da2.TryGetValue(id, out var s);
            var n = NeuesFuer(id);
            var eigen = n?.Eigen ?? EigenVon(id);
            var e = n?.Eintrag
                ?? (eigen != null ? EigeneMods.AlsEintrag(eigen, s, false) : null)
                ?? (s != null ? Modwacht.Katalog.Update(s) : null)
                ?? Modwacht.Katalog.Suche(id);
            if (s == null && e == null)
            {
                einzel = null;
                return null;
            }
            var name = e?.Name ?? s.Name;
            var a = e?.Angebot;
            var o = app.Spielordner;
            var autor = string.IsNullOrEmpty(a?.Autor) ? s?.Autor ?? "" : a.Autor;
            var d = new DockPanel();
            var zur = Bau.Knopf(
                T.X("Zurück zur Liste", "Back to the list"),
                () => Einzel(null),
                T.X("Zeigt wieder alle Mods.", "Shows all mods again."),
                "zurueck",
                "Flachknopf"
            );
            zur.HorizontalAlignment = HorizontalAlignment.Left;
            zur.Margin = new Thickness(-8, 0, 0, 8);
            DockPanel.SetDock(zur, Dock.Top);
            d.Children.Add(zur);
            var lk = LaeuftKasten();
            if (lk != null)
            {
                DockPanel.SetDock(lk, Dock.Top);
                d.Children.Add(lk);
            }
            var l = new StackPanel();
            var kopf = new Grid();
            kopf.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.66, GridUnitType.Star), MaxWidth = 460 });
            kopf.ColumnDefinitions.Add(new ColumnDefinition());
            var bild = new Border
            {
                Height = 210,
                BorderBrush = Bau.Farbe("Linie"),
                BorderThickness = new Thickness(1),
                Child = Modbild(e, 900),
                VerticalAlignment = VerticalAlignment.Top,
            };
            kopf.Children.Add(bild);
            var t = new StackPanel { Margin = new Thickness(20, 0, 0, 0) };
            t.Children.Add(Bau.Text(name, "Titel", 2));
            t.Children.Add(
                Bau.Text(
                    (
                        s != null
                            ? T.X("Bei dir: Version ", "You have: version ")
                                + s.Version
                                + ", "
                                + (
                                    eigen != null
                                        ? T.X("aus deiner Quelle ", "from your source ") + EigeneMods.Herkunft(eigen.Eingabe)
                                        : s.Herkunft
                                )
                            : T.X("Neueste Version: ", "Newest version: ") + a.Version
                    ) + (autor.Length > 0 ? T.X(", Autor: ", ", author: ") + autor : ""),
                    "KleinerText",
                    8
                )
            );
            var kurz = e?.Kurz ?? s.Mod?.Kurz ?? "";
            if (kurz.Length > 0)
                t.Children.Add(Bau.Text(kurz, "Text", 8));
            if (n != null)
            {
                var u = Bau.Text(
                    n.Sperre
                        ?? (
                            n.Regel == Regel.Behalten
                                ? T.X("Angehalten. Es gibt Version ", "On hold. There is version ") + n.Auf + "."
                                : T.X("Neue Version: ", "New version: ") + n.Auf
                        ),
                    "Text",
                    8
                );
                u.Foreground = Bau.Farbe("GoldHell");
                t.Children.Add(u);
            }
            else if (eigen != null && (eigen.Pause || eigen.Fehler != null || eigen.Quelle == "ordner"))
                t.Children.Add(
                    Bau.Text(
                        eigen.Fehler != null && !eigen.Pause ? eigen.Fehler
                            : eigen.Pause
                                ? T.X(
                                    "Diese Quelle ist pausiert. Ich sehe dort nicht nach Neuem.",
                                    "This source is paused. I do not check there."
                                )
                            : eigen.Verbunden
                                ? T.X(
                                    "Der Ordner ist verbunden, und es gibt keine Änderungen.",
                                    "The folder is connected and there are no changes."
                                )
                            : T.X("Neue Fassungen ziehst du selbst ins Fenster.", "You drag new versions into the window yourself."),
                        "LeiserText",
                        8
                    )
                );
            else if (s != null && a != null)
            {
                var u = Bau.Text(T.X("Das ist die neueste Version.", "This is the newest version."), "Text", 8);
                u.Foreground = Bau.Farbe("Gut");
                t.Children.Add(u);
            }
            else if (s != null)
                t.Children.Add(
                    Bau.Text(
                        T.X(
                            "Für diesen Mod kenne ich keine Quelle. Updates holst du dort, wo du ihn herhast.",
                            "I know no source for this mod. You get updates where you got it from."
                        ),
                        "LeiserText",
                        8
                    )
                );
            var kn = Bau.Umbruch();
            void K(Button b)
            {
                if (b == null)
                    return;
                b.Margin = new Thickness(0, 4, 10, 6);
                kn.Children.Add(b);
            }
            if (e != null)
                K(Tuknopf(e));
            if (s != null && o != null)
            {
                var auf = Einbau.ZurueckZu(o, id);
                if (auf != null)
                {
                    var b = Bau.Knopf(
                        T.X("Zurück zu ", "Back to ") + auf,
                        () => _ = Einbauhilfe.Zurueck(app, s, auf),
                        T.X(
                            "Holt die vorige Version zurück. Gesammeltes bleibt.",
                            "Brings back the previous version. What you collected stays."
                        ),
                        "zurueck"
                    );
                    b.IsEnabled = !Laeuft && !(id == Bestand.Bild && Modwacht.Sacra.Eingebaut);
                    K(b);
                }
                if (!(id == Bestand.Bild && Modwacht.Sacra.Eingebaut))
                {
                    var b = Bau.Knopf(
                        T.X("Entfernen", "Remove"),
                        async () =>
                        {
                            if (await Einbauhilfe.Entfernen(app, s))
                                Einzel(null);
                        },
                        T.X(
                            "Nimmt es aus dem Spiel. Es liegt danach im Ordner Ancaria-Rueckweg.",
                            "Takes it out of the game. It is then kept in the folder Ancaria-Rueckweg."
                        ),
                        "weg"
                    );
                    b.IsEnabled = !Laeuft;
                    K(b);
                }
            }
            if (eigen != null)
                K(
                    Bau.Knopf(
                        T.X("Quelle verwalten", "Manage source"),
                        () => Reiter("quellen"),
                        T.X("Umbenennen, pausieren oder entfernen.", "Rename, pause or remove."),
                        "stift"
                    )
                );
            if (a?.Seite != null)
                K(
                    Bau.Knopf(
                        T.X("Webseite", "Website"),
                        () => app.Oeffnen(a.Seite),
                        T.X("Öffnet die Seite dieses Mods im Browser.", "Opens this mod's page in the browser."),
                        "link"
                    )
                );
            t.Children.Add(kn);
            Grid.SetColumn(t, 1);
            kopf.Children.Add(t);
            l.Children.Add(kopf);
            if (s != null && a != null && (eigen == null || !eigen.Pause && (eigen.Quelle != "ordner" || eigen.Verbunden)))
            {
                var z = Bau.Umbruch(
                    Mittig(Bau.Text(T.X("Bei Updates:", "For updates:"), "Text", new Thickness(0, 0, 12, 0))),
                    Regelwahl(
                        Einstellung.Lesen().Fuer(o, id, e.Quelle.Eingabe),
                        T.X("Bei Updates von ", "For updates of ") + name,
                        r =>
                        {
                            Merke(y => y.Setzen(o, id, r == y.QuellenRegel(e.Quelle.Eingabe) ? (Regel?)null : r));
                            _ = Uebernehmen();
                        },
                        eigen == null || EigeneMods.VonAlleinMoeglich(eigen)
                    )
                );
                if (eigen != null && !EigeneMods.VonAlleinMoeglich(eigen))
                    z.Children.Add(
                        Mittig(
                            Bau.Text(
                                T.X("Von allein geht es hier nicht: ", "Not on its own here: ")
                                    + (
                                        !eigen.NurMods
                                            ? T.X("Es ändert Programmteile oder Spieldateien.", "it changes program parts or game files.")
                                        : eigen.NurBrowser
                                            ? T.X("Die Datei gibt es nur im Browser.", "the file is only available in the browser.")
                                        : T.X("Es gibt keine Prüfsumme.", "there is no checksum.")
                                    ),
                                "KleinerText",
                                new Thickness(12, 0, 0, 0)
                            )
                        )
                    );
                z.Margin = new Thickness(0, 14, 0, 0);
                l.Children.Add(z);
            }
            if (a != null && a.Aeltere.Count > 0 && o != null)
            {
                var wahl = new ComboBox { MinWidth = 210, Margin = new Thickness(0, 0, 10, 0) };
                AutomationProperties.SetName(wahl, T.X("Andere Version", "Other version"));
                foreach (var x in a.Aeltere.Where(x => x.Version != s?.Version && x.PaketUrl != null).Take(25))
                    wahl.Items.Add(
                        new ComboBoxItem
                        {
                            Content =
                                "Version "
                                + x.Version
                                + (
                                    x.Datum != null
                                        ? "  ("
                                            + x.Datum.Value.ToString(
                                                "d",
                                                System.Globalization.CultureInfo.GetCultureInfo(T.Deutsch ? "de-DE" : "en-GB")
                                            )
                                            + ")"
                                        : ""
                                ),
                            Tag = x.Version,
                            IsSelected = x.Version == einzelVersion,
                        }
                    );
                if (wahl.SelectedIndex < 0)
                    wahl.SelectedIndex = 0;
                wahl.SelectionChanged += (q, r) => einzelVersion = (wahl.SelectedItem as ComboBoxItem)?.Tag as string;
                var los = Bau.Knopf(
                    T.X("Diese Version einbauen", "Install this version"),
                    () =>
                    {
                        if ((wahl.SelectedItem as ComboBoxItem)?.Tag is string v)
                            _ = Einbauhilfe.Einbauen(app, new[] { e }, v);
                    },
                    T.X(
                        "Baut eine ältere Version ein. Sie bleibt dann, bis du sie selbst aktualisierst.",
                        "Installs an older version. It then stays until you update it yourself."
                    )
                );
                los.IsEnabled = !Laeuft && !(id == Bestand.Bild && Modwacht.Sacra.Eingebaut);
                if (wahl.Items.Count > 0)
                {
                    var z = Bau.Zeile(
                        Mittig(Bau.Text(T.X("Ältere Version:", "Older version:"), "Text", new Thickness(0, 0, 12, 0))),
                        wahl,
                        los
                    );
                    z.Margin = new Thickness(0, 10, 0, 0);
                    l.Children.Add(z);
                }
            }
            void Absatz(string titel, string text)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return;
                l.Children.Add(Bau.Text(titel, "Zwischentitel", new Thickness(0, 18, 0, 4)));
                l.Children.Add(Bau.Text(text, "LeiserText"));
            }
            string Namen(IEnumerable<string> x) =>
                string.Join(
                    ", ",
                    x.Select(Bedarf.Von)
                        .Where(b => b != null)
                        .Select(b =>
                            (Modwacht.Katalog.Suche(b.Id)?.Name ?? ModTexte.Name(b.Id) ?? b.Id)
                            + (b.Mindestens != null ? T.X(" ab ", " from ") + b.Mindestens : "")
                        )
                );
            if (
                s != null
                && s.Art != PaketArt.GearMod
                && s.Gilt != null
                && s.Gilt.Dateien.Count > 0
                && id != Bestand.Bild
                && id != Bestand.Gear
            )
                Absatz(
                    T.X("Dateien im Spiel", "Files in the game"),
                    string.Join(
                        "\n",
                        s.Gilt.Dateien.Keys.OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                            .Take(40)
                            .Select(f =>
                                f.Replace('/', '\\')
                                + (
                                    s.Vermerk?.Originale.Contains(f, StringComparer.OrdinalIgnoreCase) == true
                                        ? T.X("  (Original aufgehoben)", "  (original kept)")
                                        : ""
                                )
                            )
                    ) + (s.Gilt.Dateien.Count > 40 ? "\n…" : "")
                );
            if (a != null)
            {
                Absatz(T.X("Braucht", "Needs"), Namen(a.Braucht));
                Absatz(T.X("Empfohlen dazu", "Recommended with it"), Namen(a.Empfohlen));
                Absatz(T.X("Verträgt sich nicht mit", "Does not go with"), Namen(a.Unvertraeglich));
                Absatz(
                    T.X("Beschreibung des Autors", "The author's description"),
                    a.Beschreibung != kurz && !id.StartsWith("ancaria-") ? a.Beschreibung : null
                );
            }
            if (e != null)
            {
                var neu = new StackPanel();
                l.Children.Add(neu);
                AenderungenLaden(neu, e, n?.Von, a.Version, 60, T.X("Was ist neu", "What is new"));
                l.Children.Add(Bau.Text(T.X("Quelle: ", "Source: ") + e.Quelle.Titel, "KleinerText", new Thickness(0, 18, 0, 10)));
            }
            d.Children.Add(Bau.Rollen(l));
            return d;
        }

        static T1 Mittig<T1>(T1 e)
            where T1 : FrameworkElement
        {
            e.VerticalAlignment = VerticalAlignment.Center;
            return e;
        }

        void Merke(Action<Einstellung> tu)
        {
            try
            {
                Einstellung.Aendern(tu);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(T.X("Einstellungen konnten nicht gespeichert werden: ", "Settings could not be saved: ") + e.Message, true);
            }
        }

        async Task Uebernehmen()
        {
            await Modwacht.Vergleichen(app);
            await Modwacht.Automatisch(app);
        }

        static ComboBox Regelwahl(Regel jetzt, string name, Action<Regel> neu, bool allein = true)
        {
            var c = new ComboBox { MinWidth = 236 };
            AutomationProperties.SetName(c, name);
            foreach (
                var x in new[]
                {
                    new KeyValuePair<Regel, string>(Regel.Melden, T.X("Nur Bescheid sagen", "Only tell me")),
                    new KeyValuePair<Regel, string>(Regel.Automatisch, T.X("Automatisch einbauen", "Install automatically")),
                    new KeyValuePair<Regel, string>(Regel.Behalten, T.X("Diese Version behalten", "Keep this version")),
                }.Where(x => allein || x.Key != Regel.Automatisch)
            )
                c.Items.Add(
                    new ComboBoxItem
                    {
                        Content = x.Value,
                        Tag = x.Key,
                        IsSelected = x.Key == jetzt,
                    }
                );
            if (c.SelectedIndex < 0)
                c.SelectedIndex = 0;
            c.SelectionChanged += (o, e) =>
            {
                if ((c.SelectedItem as ComboBoxItem)?.Tag is Regel r)
                    neu(r);
            };
            return c.Mit(
                T.X(
                    "Automatisch geht es nur, wenn das Spiel aus ist und die Prüfsumme stimmt.",
                    "Automatic only works while the game is off and the checksum matches."
                )
            );
        }

        async void AenderungenLaden(StackPanel wohin, Eintrag e, string von, string bis, int hoechstens, string titel)
        {
            var l = await Task.Run(() => Katalog.Neues(e, von, bis, Modwacht.Netz ? new Holer() : null, CancellationToken.None));
            if (l.Count == 0)
                return;
            if (titel != null)
            {
                wohin.Children.Add(Bau.Text(titel, "Zwischentitel", new Thickness(0, 18, 0, 2)));
                if (T.Deutsch && !e.Id.StartsWith("ancaria-"))
                    wohin.Children.Add(Bau.Text("So hat es der Autor aufgeschrieben, meist auf Englisch.", "KleinerText"));
            }
            int n = 0,
                ganz = l.Sum(x => x.Punkte.Count);
            foreach (var x in l)
            {
                if (n >= hoechstens)
                    break;
                if (titel != null || l.Count > 1)
                    wohin.Children.Add(
                        Bau.Text(
                            "Version " + x.Version + (string.IsNullOrEmpty(x.Datum) ? "" : "  (" + x.Datum + ")"),
                            "KleinerText",
                            new Thickness(0, 6, 0, 2)
                        )
                    );
                foreach (var p in x.Punkte)
                {
                    if (n++ >= hoechstens)
                        break;
                    var z = new DockPanel();
                    var pt = Bau.Text("•", "LeiserText", new Thickness(2, 0, 8, 0));
                    DockPanel.SetDock(pt, Dock.Left);
                    z.Children.Add(pt);
                    z.Children.Add(Bau.Text(titel == null ? Knapp(p) : p, "LeiserText", 2));
                    wohin.Children.Add(z);
                }
            }
            if (titel == null && (ganz > hoechstens || l.SelectMany(x => x.Punkte).Take(hoechstens).Any(x => x.Length > 150)))
            {
                var m = Bau.Knopf(T.X("Alles ansehen", "See everything"), () => Einzel(e.Id), null, null, "Flachknopf");
                m.HorizontalAlignment = HorizontalAlignment.Left;
                m.Padding = new Thickness(0, 2, 6, 2);
                m.FontSize = 14;
                wohin.Children.Add(m);
            }
        }

        static string Knapp(string s)
        {
            if (s.Length <= 150)
                return s;
            int p = s.IndexOf(". ", 40, StringComparison.Ordinal);
            if (p > 0 && p < 150)
                return s.Substring(0, p + 1);
            p = s.LastIndexOf(' ', 145);
            return s.Substring(0, p > 60 ? p : 145).TrimEnd(',', ';', ':', ' ') + " …";
        }

        FrameworkElement UpdateReiter()
        {
            var ein = Einstellung.Lesen();
            var o = app.Spielordner;
            var l = new StackPanel();
            var offen = Modwacht.Offen;
            var los = offen.Where(n => n.Sperre == null).ToList();
            var ruht = Modwacht.Neues.Where(n => n.Regel == Regel.Behalten).ToList();
            var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var alle = Bau.Knopf(
                T.X("Alle einbauen", "Install all"),
                () => _ = Einbauhilfe.AlleUpdates(app),
                T.X(
                    "Baut alle Updates auf einmal ein. Deine Spielstände werden vorher gesichert.",
                    "Installs all updates at once. Your saves are backed up first."
                ),
                "holen",
                "Hauptknopf"
            );
            alle.IsEnabled = los.Count > 0 && !Laeuft && Modwacht.Lauf == null;
            var jetzt = Bau.Knopf(
                T.X("Jetzt suchen", "Check now"),
                () =>
                {
                    entdeckGesucht = true;
                    _ = Modwacht.Suchen(app);
                },
                T.X("Fragt alle Quellen nach neuen Versionen.", "Asks all sources for new versions."),
                "suche"
            );
            jetzt.IsEnabled = !Modwacht.Sucht;
            jetzt.Margin = new Thickness(0, 0, 10, 0);
            var rechts = Bau.Zeile(jetzt, alle);
            rechts.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(rechts, Dock.Right);
            kopf.Children.Add(rechts);
            var stand = Modwacht
                .Katalog.Quellen.Where(q => q.Eingabe != Quelle.Beilage)
                .Select(q => q.Gelesen)
                .Where(g => g != null)
                .DefaultIfEmpty(null)
                .Min();
            var kt = Bau.Stapel(
                Bau.Text(
                    Modwacht.Sucht ? T.X("Ich sehe nach …", "Checking …")
                        : offen.Count == 0
                            ? Modwacht.Fehler != null ? T.X("Keine neuen Updates bekannt", "No new updates known")
                                : T.X("Alles auf dem neuesten Stand", "Everything is up to date")
                        : offen.Count == 1 ? T.X("1 Update", "1 update")
                        : offen.Count + " Updates",
                    "Zwischentitel"
                ),
                Bau.Text(
                    stand == null
                        ? T.X("Noch nie nachgesehen.", "Never checked yet.")
                        : T.X("Zuletzt nachgesehen: ", "Last checked: ") + Dateien.Wann(stand.Value),
                    "KleinerText"
                )
            );
            kt.VerticalAlignment = VerticalAlignment.Center;
            kopf.Children.Add(kt);
            l.Children.Add(kopf);
            if (Modwacht.Fehler != null && !Modwacht.Sucht)
                l.Children.Add(
                    Hinweiskasten(
                        Modwacht.Fehler + (stand != null ? T.X(" Ich zeige den letzten Stand.", " I show the last known state.") : "")
                    )
                );
            var lk = LaeuftKasten();
            if (lk != null)
                l.Children.Add(lk);
            if (offen.Count > 0)
            {
                var k = new StackPanel();
                foreach (var n in offen)
                    k.Children.Add(UpdateZeile(n, ein, k.Children.Count > 0));
                var r = Bau.Karte(k, new Thickness(0, 0, 0, 14));
                r.Padding = new Thickness(0);
                l.Children.Add(r);
            }
            if (Modwacht.Sacra.Update)
            {
                var s = SacraKarte();
                s.Margin = new Thickness(0, 0, 0, 14);
                l.Children.Add(s);
            }
            if (ruht.Count > 0)
            {
                l.Children.Add(Bau.Text(T.X("Angehalten", "On hold"), "Zwischentitel", new Thickness(2, 4, 0, 8)));
                var k = new StackPanel();
                foreach (var n in ruht)
                    k.Children.Add(UpdateZeile(n, ein, k.Children.Count > 0));
                var r = Bau.Karte(k, new Thickness(0, 0, 0, 14));
                r.Padding = new Thickness(0);
                l.Children.Add(r);
            }

            var e2 = new StackPanel();
            var an = new CheckBox
            {
                Style = (Style)Bau.Q("Schalter"),
                IsChecked = ein.BeimStart,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0),
            };
            AutomationProperties.SetName(an, T.X("Beim Start nach Updates suchen", "Check for updates at start"));
            an.Click += (q, r) =>
            {
                var x = an.IsChecked == true;
                Merke(y => y.BeimStart = x);
                app.Meldung(
                    x
                        ? T.X("Ab jetzt sehe ich bei jedem Start nach Updates.", "From now on I check for updates at every start.")
                        : T.X("Ich suche nur noch, wenn du auf „Jetzt suchen“ klickst.", "I only check when you click “Check now”.")
                );
            };
            e2.Children.Add(
                Bau.Zeile(
                    an,
                    Bau.Stapel(
                        Bau.Text(T.X("Beim Start nach Updates suchen", "Check for updates at start")),
                        Bau.Text(
                            T.X(
                                "Läuft im Hintergrund und hält weder das Programm noch das Spiel auf.",
                                "Runs in the background and holds up neither this program nor the game."
                            ),
                            "KleinerText"
                        )
                    )
                )
            );
            e2.Children.Add(
                Bau.Text(
                    T.X("Was soll bei einem Update passieren?", "What should happen with an update?"),
                    "Text",
                    new Thickness(0, 16, 0, 6)
                )
            );
            foreach (
                var q in Modwacht.Katalog.Quellen.Where(q => q.Eingabe != Quelle.Beilage || Modwacht.Katalog.Alle.Any(x => x.Quelle == q))
            )
            {
                var z = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var x = q;
                var w = Regelwahl(ein.QuellenRegel(q.Eingabe), q.Titel, r =>
                {
                    Merke(y => y.QuelleSetzen(x.Eingabe, r));
                    app.Meldung(
                        r == Regel.Automatisch
                            ? T.X(
                                "Updates aus dieser Quelle kommen ab jetzt von allein, solange das Spiel aus ist.",
                                "Updates from this source now install on their own while the game is off."
                            )
                            : T.X("Gespeichert.", "Saved.")
                    );
                    _ = Uebernehmen();
                });
                DockPanel.SetDock(w, Dock.Right);
                z.Children.Add(w);
                z.Children.Add(Mittig(Bau.Stapel(Bau.Text(q.Titel), q.Fehler != null ? Bau.Text(q.Fehler, "KleinerText") : null)));
                e2.Children.Add(z);
            }
            e2.Children.Add(
                Bau.Text(
                    T.X(
                        "Für einen einzelnen Mod stellst du das in seinen Einzelheiten ein.",
                        "For a single mod you set this in its details."
                    ),
                    "KleinerText"
                )
            );
            l.Children.Add(Bau.Text(T.X("Einstellungen", "Settings"), "Zwischentitel", new Thickness(2, 4, 0, 8)));
            l.Children.Add(Bau.Karte(e2));
            return Bau.Rollen(l);
        }

        FrameworkElement UpdateZeile(Neuheit n, Einstellung ein, bool linie)
        {
            var d = new DockPanel();
            var r = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(16, 0, 0, 0),
            };
            var w = Regelwahl(
                n.Regel,
                T.X("Bei Updates von ", "For updates of ") + n.Eintrag.Name,
                x =>
                {
                    Merke(y => y.Setzen(app.Spielordner, n.Id, x == y.QuellenRegel(n.Eintrag.Quelle.Eingabe) ? (Regel?)null : x));
                    _ = Uebernehmen();
                },
                n.Eigen == null || EigeneMods.VonAlleinMoeglich(n.Eigen)
            );
            if (n.Eigen?.Beobachten == true)
                w.Visibility = Visibility.Collapsed;
            w.MinWidth = 214;
            w.Margin = new Thickness(0, 0, 10, 0);
            w.VerticalAlignment = VerticalAlignment.Center;
            r.Children.Add(w);
            var b = Tuknopf(n.Eintrag, null);
            if (b != null)
                r.Children.Add(b);
            DockPanel.SetDock(r, Dock.Right);
            d.Children.Add(r);
            var t = new StackPanel();
            var titel = Bau.Knopf(
                n.Eintrag.Name,
                () =>
                {
                    if (n.Eigen?.Beobachten == true)
                        Reiter("quellen");
                    else
                        Einzel(n.Id);
                },
                T.X("Zeigt alle Einzelheiten.", "Shows all details."),
                null,
                "Flachknopf"
            );
            AutomationProperties.SetName(titel, T.X("Einzelheiten: ", "Details: ") + n.Eintrag.Name);
            titel.HorizontalAlignment = HorizontalAlignment.Left;
            titel.Padding = new Thickness(0);
            titel.FontSize = 16;
            titel.Foreground = Bau.Farbe("Schrift");
            t.Children.Add(titel);
            var v = Bau.Text(
                n.Von + " → " + n.Auf + (n.Eigen != null ? "  ·  " + EigeneMods.Herkunft(n.Eigen.Eingabe) : ""),
                "KleinerText",
                4
            );
            if (n.Eigen != null)
            {
                v.TextWrapping = TextWrapping.NoWrap;
                v.TextTrimming = TextTrimming.CharacterEllipsis;
                v.ToolTip = n.Eigen.Eingabe;
            }
            v.Foreground = Bau.Farbe("GoldHell");
            t.Children.Add(v);
            d.Children.Add(t);
            var neu = new StackPanel();
            AenderungenLaden(neu, n.Eintrag, n.Von, n.Auf, 3, null);
            return new Border
            {
                Child = Bau.Stapel(d, n.Sperre == null ? null : Bau.Text(n.Sperre, "LeiserText", 4), neu),
                Padding = new Thickness(16, 12, 14, 12),
                BorderBrush = Bau.Farbe("Linie"),
                BorderThickness = new Thickness(0, linie ? 1 : 0, 0, 0),
            };
        }
    }
}
