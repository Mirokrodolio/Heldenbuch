using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class ModsSeite : ISeite
    {
        public string Id => "mods";
        public int Reihenfolge => 30;
        public string Titel => "Mods";
        public string Untertitel =>
            T.X(
                "Mods einbauen, aktuell halten, an- und ausschalten und mit Freunden abgleichen.",
                "Install mods, keep them up to date, turn them on and off and compare with friends."
            );

        public FrameworkElement Erzeugen(IApp app) => new ModsAnsicht((IAppMehr)app);
    }

    public static class Holen
    {
        public static List<ModInfo> Beilagen()
        {
            var q = ModEinbau.Quelle();
            return q == null ? new List<ModInfo>() : ModListe.Lesen(q).Where(m => !m.Test).ToList();
        }
    }

    public sealed partial class ModsAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly ContentControl inhalt = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Focusable = false,
        };
        readonly Dictionary<string, RadioButton> reiter = new Dictionary<string, RadioButton>();
        string wo = "da",
            suche = "",
            gewaehlt,
            codeText = "";
        List<ModInfo> da = new List<ModInfo>();
        GearZustand z;
        string kaputt;
        bool still,
            gesperrt;

        public ModsAnsicht(IAppMehr app)
        {
            this.app = app;
            for (int i = 0; i < 4; i++)
                RowDefinitions.Add(new RowDefinition { Height = i < 3 ? GridLength.Auto : new GridLength(1, GridUnitType.Star) });
            var hinzu = Bau.Knopf(
                T.X("Eigenen Mod hinzufügen", "Add your own mod"),
                () => EigeneOeffnen(),
                T.X(
                    "Über einen Link, aus einer Datei oder einem Ordner. Du siehst zuerst, was drin ist.",
                    "From a link, a file or a folder. You first see what is inside."
                ),
                "plus",
                "Hauptknopf"
            );
            var k = Bau.Kopf("Mods", null, hinzu);
            k.Margin = new Thickness(0, 0, 8, 4);
            Children.Add(k);
            mehr = typeof(IModsReiter)
                .Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(IModsReiter).IsAssignableFrom(t))
                .Select(t => (IModsReiter)Activator.CreateInstance(t))
                .OrderBy(x => x.Reihenfolge)
                .ToList();
            var r = new WrapPanel { Margin = new Thickness(-16, 0, 0, 0) };
            foreach (
                var x in new[]
                {
                    new[]
                    {
                        "da",
                        T.X("Installiert", "Installed"),
                        T.X("Alles, was in deinem Spiel steckt, mit Schalter.", "Everything in your game, with a switch."),
                    },
                    new[]
                    {
                        "entdecken",
                        T.X("Entdecken", "Discover"),
                        T.X("Neue Mods ansehen und einbauen.", "Look at new mods and install them."),
                    },
                    new[]
                    {
                        "updates",
                        "Updates",
                        T.X(
                            "Neue Versionen ansehen, einbauen und einstellen, was von allein passiert.",
                            "See and install new versions, and choose what happens on its own."
                        ),
                    },
                }
                    .Concat(mehr.Select(m => new[] { m.Id, m.Titel, m.Hinweis }))
                    .Concat(
                        new[]
                        {
                            new[]
                            {
                                "weisen",
                                T.X("Spielweisen", "Play styles"),
                                T.X(
                                    "Deine Zusammenstellungen speichern, umbenennen und verschicken.",
                                    "Save, rename and send your selections."
                                ),
                            },
                            new[]
                            {
                                "code",
                                T.X("Paket-Code", "Package code"),
                                T.X("Mods mit einem Freund abgleichen.", "Compare mods with a friend."),
                            },
                        }
                    )
            )
            {
                var b = new RadioButton
                {
                    Style = (Style)Bau.Q("Reiter"),
                    Content = x[1],
                    GroupName = "ModsReiter",
                };
                AutomationProperties.SetName(b, x[1]);
                b.Mit(x[2]);
                var id = x[0];
                b.Checked += (o, e) =>
                {
                    wo = id;
                    einzel = null;
                    if (!still)
                        Zeigen();
                };
                b.Click += (o, e) =>
                {
                    if (einzel != null)
                        Einzel(null);
                };
                reiter[id] = b;
                r.Children.Add(b);
            }
            var rand = new Border
            {
                BorderBrush = Bau.Farbe("Linie"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Margin = new Thickness(0, 0, 8, 14),
                Child = r,
            };
            SetRow(rand, 1);
            Children.Add(rand);
            var balken = Einbauhilfe.Balken();
            balken.Margin = new Thickness(0, 0, 8, 14);
            SetRow(balken, 2);
            Children.Add(balken);
            SetRow(inhalt, 3);
            inhalt.Margin = new Thickness(0, 0, 8, 0);
            Children.Add(inhalt);
            var u = app.Uebergabe as string;
            if (u != null && reiter.ContainsKey(u))
                wo = u;
            else if (u != null && u.StartsWith("mod:"))
            {
                wo = "entdecken";
                einzel = u.Substring(4);
            }
            else if (u != null && u.Contains(":"))
            {
                wo = "weisen";
                gewaehlt = u.Substring(u.IndexOf(':') + 1);
            }
            var ziel = einzel;
            still = true;
            reiter[wo].IsChecked = true;
            still = false;
            einzel = ziel;
            ZiehenEinrichten();
            Zeigen();
            app.SpielordnerGeaendert += () =>
            {
                einzel = null;
                Zeigen();
            };
            app.InfoGeaendert += () =>
            {
                if (IsLoaded && wo != "code")
                    Zeigen();
            };
            Loaded += (o, e) =>
            {
                Modwacht.Geaendert -= Gemeldet;
                Modwacht.Geaendert += Gemeldet;
                Modwacht.Anfangen(app);
                if (gezeigt < DateTime.Now.AddSeconds(-1))
                    Zeigen();
            };
            Unloaded += (o, e) => Modwacht.Geaendert -= Gemeldet;
        }

        public void Reiter(string id)
        {
            einzel = null;
            if (reiter[id].IsChecked != true)
                reiter[id].IsChecked = true;
            else
                Zeigen();
        }

        readonly List<IModsReiter> mehr;
        bool suchFokus;

        void Gemeldet()
        {
            if (wo == "da" || wo == "entdecken" || wo == "updates" || wo == "quellen" || einzel != null)
                Zeigen();
            else
                Zaehler();
        }

        void Zaehler()
        {
            int n = Modwacht.Offen.Count;
            reiter["updates"].Content = n > 0 ? "Updates (" + n + ")" : "Updates";
        }

        DateTime gezeigt;
        bool Laeuft => app.Info?.Laeuft == true;

        void Lesen()
        {
            kaputt = null;
            gesperrt = false;
            da = ModListe.VomSpiel(app.Spielordner);
            try
            {
                z = app.Spielordner == null ? GearZustand.AusText("") : GearZustand.Lesen(app.Spielordner);
            }
            catch (HinweisFehler e)
            {
                kaputt = e.Message;
                gesperrt = e is GesperrtFehler;
                z = GearZustand.AusText("");
            }
        }

        void Zeigen()
        {
            gezeigt = DateTime.Now;
            suchFokus = (Keyboard.FocusedElement as FrameworkElement)?.Tag as string == "suche";
            Lesen();
            BestandLesen();
            Zaehler();
            var e = mehr.FirstOrDefault(m => m.Id == wo);
            if (einzel != null)
            {
                var x = Einzelheiten();
                if (x != null)
                {
                    inhalt.Content = x;
                    return;
                }
            }
            if (wo == "entdecken")
            {
                inhalt.Content = Entdecken();
                return;
            }
            if (wo == "updates")
            {
                inhalt.Content = UpdateReiter();
                return;
            }
            if (e != null)
            {
                inhalt.Content = e.Erzeugen(app, this);
                return;
            }
            if (app.Spielordner == null)
            {
                inhalt.Content = Oben(
                    Hinweiskasten(
                        T.X("Zeig mir zuerst, wo Sacred Gold liegt.", "First show me where Sacred Gold is."),
                        T.X("Spielordner suchen", "Find game folder"),
                        app.SpielordnerWaehlen
                    )
                );
                return;
            }
            if (kaputt != null)
            {
                inhalt.Content = Oben(
                    gesperrt
                        ? Hinweiskasten(kaputt, T.X("Noch einmal versuchen", "Try again"), Zeigen)
                        : Hinweiskasten(kaputt, T.X("Reparieren", "Repair"), async () =>
                        {
                            if (await Reparieren(app))
                                Zeigen();
                        })
                );
                return;
            }
            inhalt.Content =
                wo == "weisen" ? Weisen()
                : wo == "code" ? Code()
                : Schalter();
        }

        public static async Task<bool> Reparieren(IAppMehr app)
        {
            var o = app.Spielordner;
            Tuple<string, DateTime> alt = null;
            if (!await app.Arbeite(T.X("Einen Moment …", "One moment …"), () => alt = GearZustand.LetzteGute(o)))
                return false;
            var weg = T.X("Die beschädigte Datei wird umbenannt, nicht gelöscht. ", "The damaged file is renamed, not deleted. ");
            int n =
                alt != null
                    ? app.Auswahl(
                        T.X("Mod-Liste reparieren", "Repair the mod list"),
                        weg
                            + T.X("Ich habe eine heile Liste von ", "I have a good list from ")
                            + Dateien.Wann(alt.Item2)
                            + T.X(
                                ". Mit ihr sind deine Mods und ihre Einstellungen wieder wie damals.",
                                ". It brings your mods and their settings back to how they were then."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Ganz neu anfangen", "Start fresh"),
                        T.X("Heile Liste nehmen", "Use the good list")
                    )
                    : app.Auswahl(
                        T.X("Mod-Liste reparieren", "Repair the mod list"),
                        weg
                            + T.X(
                                "Eine ältere heile Liste habe ich leider nicht. Danach stellst du deine Mods neu ein.",
                                "I do not have an older good list. After that you set up your mods again."
                            ),
                        T.X("Abbrechen", "Cancel"),
                        T.X("Ganz neu anfangen", "Start fresh")
                    );
            if (n < 1)
                return false;
            if (!await app.Arbeite(T.X("Einen Moment …", "One moment …"), () => GearZustand.Retten(o, n == 2 ? alt.Item1 : null)))
                return false;
            app.Meldung(
                n == 2
                    ? T.X("Die Mod-Liste ist wieder heil.", "The mod list is fine again.")
                    : T.X("Die Mod-Liste ist leer. Such dir eine Spielweise aus.", "The mod list is empty. Choose a play style.")
            );
            return true;
        }

        static StackPanel Oben(params UIElement[] e) => Bau.Stapel(e);

        static Border Hinweiskasten(string text, string knopf = null, Action tu = null)
        {
            var t = Bau.Text(text);
            t.VerticalAlignment = VerticalAlignment.Center;
            var d = new DockPanel();
            if (knopf != null)
            {
                var b = Bau.Knopf(knopf, tu);
                b.Margin = new Thickness(16, 0, 0, 0);
                DockPanel.SetDock(b, Dock.Right);
                d.Children.Add(b);
            }
            d.Children.Add(t);
            var k = Bau.Karte(d, new Thickness(0, 0, 0, 14));
            k.BorderBrush = Bau.Farbe("Warnung");
            k.Padding = new Thickness(16, 10, 12, 10);
            return k;
        }

        UIElement LaeuftKasten() =>
            !Laeuft
                ? null
                : Hinweiskasten(
                    T.X(
                        "Das Spiel läuft. Mods schaltest du jetzt dort um: Taste F11. Hier geht es nach dem Beenden weiter.",
                        "The game is running. Switch mods there now: press F11. You can continue here after quitting."
                    )
                );

        async Task<bool> Aendern(Action tu, string fertig)
        {
            var ok = await app.Arbeite(T.X("Einen Moment …", "One moment …"), tu);
            if (ok && fertig != null)
                app.Meldung(fertig);
            return ok;
        }

        readonly StackPanel zeilen = new StackPanel();
        ScrollViewer rolle;
        TextBlock zahl;

        FrameworkElement Schalter()
        {
            var d = new DockPanel();
            var oben = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var merk = Bau.Knopf(
                T.X("Als Spielweise speichern", "Save as play style"),
                Speichern,
                T.X(
                    "Merkt sich alle Mods, die gerade an sind, mit ihren Einstellungen.",
                    "Remembers all mods that are on right now, with their settings."
                ),
                "plus"
            );
            DockPanel.SetDock(merk, Dock.Right);
            oben.Children.Add(merk);
            var sg = Suchfeld(suche, T.X("Mods suchen", "Search mods"), x =>
            {
                suche = x;
                Fuellen();
            });
            DockPanel.SetDock(sg, Dock.Left);
            oben.Children.Add(sg);
            zahl = Bau.Text("", "KleinerText", new Thickness(16, 0, 0, 0));
            zahl.VerticalAlignment = VerticalAlignment.Center;
            oben.Children.Add(zahl);
            DockPanel.SetDock(oben, Dock.Top);
            d.Children.Add(oben);
            foreach (
                var h in new[]
                {
                    LaeuftKasten(),
                    app.Info != null && !app.Info.ModsMoeglich
                        ? Hinweiskasten(
                            T.X(
                                "Sacred Gear fehlt. Ohne es lädt das Spiel keine Mods.",
                                "Sacred Gear is missing. Without it the game loads no mods."
                            ),
                            T.X("Jetzt einbauen", "Install now"),
                            () => GrundlageEinbauen(app)
                        )
                        : null,
                }
            )
                if (h != null)
                {
                    DockPanel.SetDock(h, Dock.Top);
                    d.Children.Add(h);
                }
            if (zeilen.Parent is Border alt)
                alt.Child = null;
            double v = rolle?.VerticalOffset ?? 0;
            rolle = Bau.Rollen(zeilen);
            d.Children.Add(rolle);
            Fuellen();
            if (v > 0)
                rolle.Loaded += (o, e) => rolle.ScrollToVerticalOffset(v);
            return d;
        }

        void Fuellen()
        {
            zeilen.Children.Clear();
            var an = z.Angeschaltet(da);
            zahl.Text = an.Count + T.X(" von ", " of ") + da.Count(m => !m.Kaputt) + T.X(" Mods sind an", " mods are on");
            if (da.Count == 0)
                zeilen.Children.Add(
                    Hinweiskasten(
                        T.X(
                            "Du hast noch keine Mods. Unter „Entdecken“ kannst du dir welche aussuchen.",
                            "You have no mods yet. Pick some under “Discover”."
                        ),
                        T.X("Mods entdecken", "Discover mods"),
                        () => reiter["entdecken"].IsChecked = true
                    )
                );
            bool Passt(ModInfo m) =>
                suche.Trim().Length == 0
                || (m.Id + " " + m.Name + " " + m.Anzeigename + " " + m.Kurz + " " + m.Text).IndexOf(
                    suche.Trim(),
                    StringComparison.CurrentCultureIgnoreCase
                ) >= 0;
            bool etwas = da.Count == 0;
            var meine = new HashSet<string>(
                da2.Values.Where(x => EigeneMods.Zu(eigene, x) != null || x.Mod == null && x.Id != Bestand.Bild && x.Id != Bestand.Gear)
                    .Select(x => x.Id)
            );
            var basis = da2
                .Values.Where(x =>
                    x.Mod == null
                    && !meine.Contains(x.Id)
                    && (suche.Trim().Length == 0 || x.Name.IndexOf(suche.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0)
                )
                .ToList();
            if (basis.Count > 0)
            {
                etwas = true;
                zeilen.Children.Add(
                    Bau.Text(GruppenName("basis"), "Zwischentitel", new Thickness(2, zeilen.Children.Count == 0 ? 0 : 16, 0, 8))
                );
                var k = new StackPanel();
                foreach (var x in basis)
                {
                    var g = new DockPanel();
                    var rechts = Rechts(x.Id, x.Name, x.Version);
                    DockPanel.SetDock(rechts, Dock.Right);
                    g.Children.Add(rechts);
                    g.Children.Add(Mittig(Bau.Stapel(Bau.Text(x.Name), Bau.Text(Modwacht.Katalog.Suche(x.Id)?.Kurz ?? "", "KleinerText"))));
                    k.Children.Add(
                        new Border
                        {
                            Child = g,
                            Padding = new Thickness(14, 9, 10, 9),
                            BorderBrush = Bau.Farbe("Linie"),
                            BorderThickness = new Thickness(0, k.Children.Count > 0 ? 1 : 0, 0, 0),
                        }
                    );
                }
                var r = Bau.Karte(k);
                r.Padding = new Thickness(0);
                zeilen.Children.Add(r);
            }
            var eig = da2
                .Values.Where(x =>
                    meine.Contains(x.Id)
                    && (
                        suche.Trim().Length == 0
                        || (x.Name + " " + EigenVon(x.Id)?.Anzeige + " " + EigenVon(x.Id)?.Eingabe).IndexOf(
                            suche.Trim(),
                            StringComparison.CurrentCultureIgnoreCase
                        ) >= 0
                    )
                )
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            if (eig.Count > 0)
            {
                etwas = true;
                zeilen.Children.Add(
                    Bau.Text(
                        T.X("Deine eigenen Mods", "Your own mods"),
                        "Zwischentitel",
                        new Thickness(2, zeilen.Children.Count == 0 ? 0 : 16, 0, 8)
                    )
                );
                var k = new StackPanel();
                foreach (var x in eig)
                    k.Children.Add(x.Mod != null ? Zeile(x.Mod, an, k.Children.Count > 0) : EigeneZeile(x, k.Children.Count > 0));
                var r = Bau.Karte(k);
                r.Padding = new Thickness(0);
                zeilen.Children.Add(r);
            }
            foreach (var g in ModTexte.Gruppen)
            {
                var l = da.Where(m => ModTexte.Gruppe(m.Id) == g && !meine.Contains(m.Id) && Passt(m))
                    .OrderBy(m => m.Anzeigename, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
                if (l.Count == 0)
                    continue;
                etwas = true;
                zeilen.Children.Add(
                    Bau.Text(ModTexte.GruppenText(g), "Zwischentitel", new Thickness(2, zeilen.Children.Count == 0 ? 0 : 16, 0, 8))
                );
                var k = new StackPanel();
                foreach (var m in l)
                    k.Children.Add(Zeile(m, an, k.Children.Count > 0));
                var r = Bau.Karte(k);
                r.Padding = new Thickness(0);
                zeilen.Children.Add(r);
            }
            if (!etwas)
                zeilen.Children.Add(Bau.Text(T.X("Kein Mod passt zu „", "No mod matches “") + suche + T.X("“.", "”."), "LeiserText"));
        }

        TextBlock HerkunftZeile(string id)
        {
            var g = EigenVon(id);
            if (g == null)
                return null;
            var t = Bau.Text(
                T.X("Von: ", "From: ") + EigeneMods.Herkunft(g.Eingabe) + (g.Pause ? T.X(", pausiert", ", paused") : ""),
                "KleinerText"
            );
            t.Foreground = Bau.Farbe("Gold");
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.ToolTip = g.Eingabe;
            return t;
        }

        FrameworkElement EigeneZeile(Stueck x, bool linie)
        {
            var g = new DockPanel();
            var rechts = Rechts(x.Id, x.Name, x.Version);
            DockPanel.SetDock(rechts, Dock.Right);
            g.Children.Add(rechts);
            bool dll = x.Gilt?.Dateien.Keys.Any(PaketPruefung.IstDll) == true;
            var was = dll
                ? T.X("Erweiterung, läuft immer mit", "Extension, always runs")
                : T.X("Ersetzte Spieldateien: ", "Replaced game files: ")
                    + PaketPruefung.Liste(
                        (x.Gilt?.Dateien.Keys.ToList() ?? new List<string>()).Select(f => f.Substring(f.LastIndexOf('/') + 1)),
                        3
                    );
            g.Children.Add(
                Mittig(Bau.Stapel(Bau.Text(EigenVon(x.Id)?.Rufname ?? x.Name), Bau.Text(was, "KleinerText"), HerkunftZeile(x.Id)))
            );
            return new Border
            {
                Child = g,
                Padding = new Thickness(14, 9, 10, 9),
                BorderBrush = Bau.Farbe("Linie"),
                BorderThickness = new Thickness(0, linie ? 1 : 0, 0, 0),
            };
        }

        FrameworkElement Zeile(ModInfo m, HashSet<string> an, bool linie)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bool ist = an.Contains(m.Id);
            var s = new CheckBox
            {
                Style = (Style)Bau.Q("Schalter"),
                IsChecked = ist,
                IsEnabled = !m.Kaputt && !Laeuft,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0),
            };
            AutomationProperties.SetName(s, m.Anzeigename);
            s.Mit(ist ? m.Anzeigename + T.X(" ausschalten", ": turn off") : m.Anzeigename + T.X(" einschalten", ": turn on"));
            s.Click += (o, e) => Umschalten(m, s.IsChecked == true);
            g.Children.Add(s);
            var t = Bau.Stapel(Bau.Text(EigenVon(m.Id)?.Rufname ?? m.Anzeigename), Bau.Text(m.Kaputt ? m.Fehler : m.Kurz, "KleinerText"));
            ((TextBlock)t.Children[1]).MaxHeight = 36;
            ((TextBlock)t.Children[1]).TextTrimming = TextTrimming.WordEllipsis;
            if (m.Kaputt)
                ((TextBlock)t.Children[1]).Foreground = Bau.Farbe("Warnung");
            t.VerticalAlignment = VerticalAlignment.Center;
            var her = HerkunftZeile(m.Id);
            if (her != null)
                t.Children.Add(her);
            var fehlt = m.Braucht.Where(b => da.All(x => x.Id != b)).ToList();
            var streit = da.Where(x =>
                    x.Id != m.Id && an.Contains(x.Id) && (m.VertraegtNicht.Contains(x.Id) || x.VertraegtNicht.Contains(m.Id))
                )
                .ToList();
            if (fehlt.Count > 0)
            {
                var w = Bau.Text(
                    T.X("Läuft erst mit: ", "Only runs with: ") + string.Join(", ", fehlt.Select(x => ModTexte.Name(x) ?? x)),
                    "KleinerText"
                );
                w.Foreground = Bau.Farbe("Warnung");
                t.Children.Add(w);
            }
            if (ist && streit.Count > 0)
            {
                var w = Bau.Text(
                    T.X("Verträgt sich nicht mit: ", "Does not go with: ") + string.Join(", ", streit.Select(x => x.Anzeigename)),
                    "KleinerText"
                );
                w.Foreground = Bau.Farbe("Warnung");
                t.Children.Add(w);
            }
            SetColumn(t, 1);
            g.Children.Add(t);
            var v = Rechts(m.Id, m.Anzeigename, m.Version);
            SetColumn(v, 2);
            g.Children.Add(v);
            return new Border
            {
                Child = g,
                Padding = new Thickness(14, 9, 10, 9),
                BorderBrush = Bau.Farbe("Linie"),
                BorderThickness = new Thickness(0, linie ? 1 : 0, 0, 0),
                Background = Brushes.Transparent,
            }.Mit(m.Kurz + (m.Autor.Length > 0 ? "  (" + m.Autor + ")" : ""));
        }

        StackPanel Rechts(string id, string name, string version)
        {
            var z = Mittig(Bau.Zeile());
            z.Margin = new Thickness(16, 0, 0, 0);
            var n = NeuesFuer(id);
            if (n != null && n.Regel != Regel.Behalten && n.Sperre == null)
            {
                var b = Bau.Knopf(T.X("Aktualisieren", "Update"), () => Aktualisieren(n), name + ": " + n.Von + " → " + n.Auf, "holen");
                AutomationProperties.SetName(b, T.X("Aktualisieren: ", "Update: ") + name);
                b.Padding = new Thickness(11, 5, 12, 6);
                b.IsEnabled = !Laeuft && Modwacht.Lauf == null;
                z.Children.Add(b);
            }
            else
                z.Children.Add(Mittig(Bau.Text(version, "KleinerText")));
            var d = Bau.Knopf(
                T.X("Einzelheiten", "Details"),
                () => Einzel(id),
                T.X(
                    "Vorige Version, Entfernen, Updates einstellen, Beschreibung.",
                    "Previous version, remove, update settings, description."
                ),
                null,
                "Flachknopf"
            );
            AutomationProperties.SetName(d, T.X("Einzelheiten: ", "Details: ") + name);
            d.FontSize = 14;
            d.Padding = new Thickness(10, 5, 8, 6);
            d.Margin = new Thickness(8, 0, 0, 0);
            z.Children.Add(d);
            return z;
        }

        public static async void GrundlageEinbauen(IAppMehr app)
        {
            if (Modwacht.Katalog.Suche(Bestand.Gear) == null)
                await Modwacht.Suchen(app);
            var e = Modwacht.Katalog.Suche(Bestand.Gear);
            if (e != null)
                await Einbauhilfe.Einbauen(app, new[] { e });
            else if (
                app.Frage(
                    T.X("Gerade kein Internet?", "No internet right now?"),
                    (Modwacht.Fehler ?? "")
                        + T.X(
                            "\n\nIch konnte SacredBild und Sacred Gear nicht holen. Auf der Projektseite steht, wie du sie von Hand bekommst.",
                            "\n\nI could not get SacredBild and Sacred Gear. The project page explains how to get them by hand."
                        ),
                    T.X("Projektseite öffnen", "Open project page"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                app.Oeffnen(ModTexte.Bild);
        }

        async void Umschalten(ModInfo m, bool an)
        {
            var o = app.Spielordner;
            Lesen();
            var jetzt = z.Angeschaltet(da);
            string dazu = null;
            if (an)
            {
                var fehlt = new List<string>();
                var neu = ModListe.MitBedarf(new[] { m.Id }, da.Where(x => !x.Kaputt), fehlt);
                var mehr = da.Where(x => neu.Contains(x.Id) && x.Id != m.Id && !jetzt.Contains(x.Id)).Select(x => x.Anzeigename).ToList();
                jetzt.UnionWith(neu);
                if (mehr.Count > 0)
                    dazu = T.X(" Dazu eingeschaltet: ", " Also turned on: ") + string.Join(", ", mehr) + ".";
                if (fehlt.Count > 0)
                    dazu += T.X(" Es fehlt noch: ", " Still missing: ") + string.Join(", ", fehlt.Select(x => ModTexte.Name(x) ?? x)) + ".";
            }
            else
            {
                var ab = ModListe.Abhaengige(m.Id, da, jetzt);
                if (
                    ab.Count > 0
                    && !app.Frage(
                        T.X("Diese Mods brauchen ihn", "These mods need it"),
                        string.Join(", ", ab.Select(x => x.Anzeigename))
                            + T.X(
                                ab.Count == 1 ? " läuft nicht ohne " : " laufen nicht ohne ",
                                ab.Count == 1 ? " does not run without " : " do not run without "
                            )
                            + m.Anzeigename
                            + ".",
                        T.X("Alle ausschalten", "Turn all off"),
                        T.X("Abbrechen", "Cancel")
                    )
                )
                {
                    Zeigen();
                    return;
                }
                jetzt.Remove(m.Id);
                foreach (var x in ab)
                    jetzt.Remove(x.Id);
            }
            await Aendern(
                () =>
                {
                    var y = GearZustand.Lesen(o);
                    y.Setzen(da, jetzt);
                    y.Schreiben(o);
                },
                m.Anzeigename + (an ? T.X(" ist an.", " is on.") : T.X(" ist aus.", " is off.")) + dazu
            );
            Zeigen();
        }

        void Speichern()
        {
            Lesen();
            var n = app.Eingabe(
                T.X("Als Spielweise speichern", "Save as play style"),
                T.X(
                    "Wie soll sie heißen? Sie erscheint dann als Karte auf der Startseite.",
                    "What should it be called? It then appears as a card on the start page."
                ),
                T.X("Meine Spielweise", "My play style"),
                T.X("Speichern", "Save")
            );
            if (n == null)
                return;
            var w = Ancaria.Kern.Startzentrale.Spielweisen.Speichern(app.Gemerkt, Frei(n), app.Spielordner, da);
            gewaehlt = w.Id;
            app.Meldung("„" + w.Name + T.X("“ ist gespeichert.", "” is saved."));
            reiter["weisen"].IsChecked = true;
        }

        string Frei(string n)
        {
            var alle = app
                .Gemerkt.Spielweisen.Select(w => w.Name)
                .Concat(Ancaria.Kern.Startzentrale.Spielweisen.Feste(da).Select(w => w.Name))
                .ToList();
            if (!alle.Contains(n, StringComparer.CurrentCultureIgnoreCase))
                return n;
            for (int i = 2; ; i++)
                if (!alle.Contains(n + " " + i, StringComparer.CurrentCultureIgnoreCase))
                    return n + " " + i;
        }

        FrameworkElement Weisen()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.75, GridUnitType.Star), MaxWidth = 340 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            var l = new ListBox { BorderThickness = new Thickness(0), Background = Brushes.Transparent };
            AutomationProperties.SetName(l, T.X("Spielweisen", "Play styles"));
            var r = new ContentControl
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                Focusable = false,
            };
            var aktiv = app.Gemerkt.AktivIn(app.Spielordner);
            var alle = Ancaria.Kern.Startzentrale.Spielweisen.Feste(da).Concat(app.Gemerkt.Spielweisen).ToList();
            ListBoxItem wahl = null;
            foreach (var w in alle)
            {
                var u = Bau.Text(
                    StartAnsicht.Anzahl(Ancaria.Kern.Startzentrale.Spielweisen.Ziel(w, da).Count)
                        + (w.Id == aktiv ? T.X(", zuletzt gespielt", ", last played") : ""),
                    "KleinerText"
                );
                if (w.Id == aktiv)
                    u.Foreground = Bau.Farbe("Gut");
                var e = new ListBoxItem { Tag = w, Content = Bau.Stapel(Bau.Text(w.Name), u) };
                AutomationProperties.SetName(e, w.Name);
                l.Items.Add(e);
                if (w.Id == (gewaehlt ?? aktiv))
                    wahl = e;
            }
            l.SelectionChanged += (o, e) =>
            {
                var w = (l.SelectedItem as ListBoxItem)?.Tag as Spielweise;
                if (w == null)
                    return;
                gewaehlt = w.Id;
                r.Content = Weise(w);
            };
            l.SelectedItem = wahl ?? l.Items[0];
            var neu = Bau.Knopf(
                T.X("Jetzige Auswahl speichern", "Save current selection"),
                Speichern,
                T.X("Merkt sich alle Mods, die gerade an sind.", "Remembers all mods that are on right now."),
                "plus"
            );
            neu.Margin = new Thickness(12);
            var d = new DockPanel();
            DockPanel.SetDock(neu, Dock.Bottom);
            d.Children.Add(neu);
            d.Children.Add(l);
            var k1 = Bau.Karte(d, new Thickness(0, 0, 14, 0));
            k1.Padding = new Thickness(0, 6, 0, 0);
            g.Children.Add(k1);
            var k2 = Bau.Karte(r);
            k2.Padding = new Thickness(18, 14, 8, 14);
            SetColumn(k2, 1);
            g.Children.Add(k2);
            return g;
        }

        FrameworkElement Weise(Spielweise w)
        {
            var d = new DockPanel();
            var k = Bau.Stapel(
                Bau.Text(w.Name, "Zwischentitel", 3),
                Bau.Text(
                    w.Text.Length > 0
                        ? w.Text
                        : T.X("Deine eigene Zusammenstellung, gespeichert ", "Your own selection, saved ") + Dateien.Wann(w.Zeit) + ".",
                    "LeiserText",
                    12
                )
            );
            DockPanel.SetDock(k, Dock.Top);
            d.Children.Add(k);
            var kn = Bau.Umbruch();
            void K(Button b)
            {
                b.Margin = new Thickness(0, 8, 10, 0);
                kn.Children.Add(b);
            }
            var los = Bau.Knopf(
                T.X("Einstellen", "Apply"),
                () => Einstellen(w),
                T.X("Schaltet genau diese Mods ein, ohne das Spiel zu starten.", "Turns on exactly these mods without starting the game."),
                "haken",
                "Hauptknopf"
            );
            los.IsEnabled = !Laeuft;
            K(los);
            K(
                Bau.Knopf(
                    T.X("Code kopieren", "Copy code"),
                    () => Kopieren(Paketcode.Packen(Paketcode.AusSpielweise(w, da, z))),
                    T.X(
                        "Kopiert einen kurzen Text. Dein Freund fügt ihn auf seiner Seite Paket-Code ein.",
                        "Copies a short text. Your friend pastes it on their Package code page."
                    ),
                    "kopieren"
                )
            );
            if (!w.Fest)
            {
                K(
                    Bau.Knopf(
                        T.X("Umbenennen", "Rename"),
                        () => Umbenennen(w),
                        T.X("Gibt der Spielweise einen neuen Namen.", "Gives the play style a new name."),
                        "stift"
                    )
                );
                K(
                    Bau.Knopf(
                        T.X("Löschen", "Delete"),
                        () => Weg(w),
                        T.X(
                            "Entfernt nur die Spielweise. Deine Mods bleiben installiert.",
                            "Only removes the play style. Your mods stay installed."
                        ),
                        "weg"
                    )
                );
            }
            DockPanel.SetDock(kn, Dock.Bottom);
            d.Children.Add(kn);
            var l = new StackPanel();
            var ziel = Ancaria.Kern.Startzentrale.Spielweisen.Ziel(w, da);
            var bei = Holen.Beilagen();
            var fehlt = Ancaria
                .Kern.Startzentrale.Spielweisen.Fehlend(w, da)
                .Where(i => !w.Fest || !i.StartsWith("ancaria-") || bei.Any(b => b.Id == i))
                .ToList();
            if (fehlt.Count > 0)
            {
                l.Children.Add(Farbig(T.X("Das fehlt noch", "Still missing"), "Warnung"));
                foreach (var i in fehlt)
                    l.Children.Add(Fehlt(i, null));
                var holbar = fehlt.Select(i => Modwacht.Katalog.Suche(i)).Where(x => x != null).ToList();
                if (holbar.Count > 1)
                {
                    var b = Bau.Knopf(
                        T.X("Alle fehlenden installieren", "Install all missing"),
                        () => _ = Einbauhilfe.Einbauen(app, holbar),
                        T.X("Holt alles, was dieser Spielweise fehlt.", "Gets everything this play style is missing."),
                        "plus"
                    );
                    b.HorizontalAlignment = HorizontalAlignment.Left;
                    b.IsEnabled = !Laeuft;
                    l.Children.Add(b);
                }
                l.Children.Add(new Border { Height = 12 });
            }
            l.Children.Add(Farbig(T.X("Diese Mods sind dabei an", "These mods are on"), "GoldHell"));
            foreach (var m in da.Where(m => ziel.Contains(m.Id)).OrderBy(m => m.Anzeigename, StringComparer.CurrentCultureIgnoreCase))
                l.Children.Add(Bau.Stapel(Bau.Text(m.Anzeigename), Bau.Text(m.Kurz, "KleinerText", 8)));
            if (ziel.Count == 0)
                l.Children.Add(Bau.Text(T.X("Keine. Das Spiel läuft ohne Mods.", "None. The game runs without mods."), "LeiserText"));
            d.Children.Add(Bau.Rollen(l));
            return d;
        }

        static TextBlock Farbig(string t, string f)
        {
            var x = Bau.Text(t, "Text", 6);
            x.Foreground = Bau.Farbe(f);
            return x;
        }

        FrameworkElement Fehlt(string id, string version)
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var b = Modwacht.Katalog.Suche(id);
            Button k = null;
            if (b != null && (version == null || ModListe.Vergleiche(b.Angebot.Version, version) >= 0))
            {
                k = Bau.Knopf(
                    T.X("Installieren", "Install"),
                    () => _ = Einbauhilfe.Einbauen(app, new[] { b }),
                    T.X("Lädt den Mod, prüft ihn und baut ihn ein.", "Downloads the mod, checks it and installs it."),
                    "plus"
                );
                AutomationProperties.SetName(k, T.X("Installieren: ", "Install: ") + b.Name);
                k.IsEnabled = !Laeuft && Modwacht.Lauf == null;
            }
            else if (!id.StartsWith("ancaria-"))
                k = Bau.Knopf(
                    T.X("Projektseite", "Project page"),
                    () => app.Oeffnen(ModTexte.Mods),
                    T.X(
                        "Öffnet die Seite der Mods im Browser. Dort steht, wie du sie bekommst.",
                        "Opens the mods' page in the browser. It explains how to get them."
                    ),
                    "link"
                );
            if (k != null)
            {
                k.Padding = new Thickness(12, 6, 12, 7);
                k.VerticalAlignment = VerticalAlignment.Center;
                k.Margin = new Thickness(12, 0, 0, 0);
                DockPanel.SetDock(k, Dock.Right);
                d.Children.Add(k);
            }
            d.Children.Add(
                Bau.Stapel(
                    Bau.Text((ModTexte.Name(id) ?? b?.Name ?? id) + (version != null ? " " + version : "")),
                    Bau.Text(ModTexte.Kurz(id) ?? id, "KleinerText")
                )
            );
            return d;
        }

        async void Einstellen(Spielweise w)
        {
            var o = app.Spielordner;
            var g = app.Gemerkt;
            if (
                await Aendern(
                    () => Ancaria.Kern.Startzentrale.Spielweisen.Umstellen(g, w, o, da),
                    "„" + w.Name + T.X("“ ist eingestellt.", "” is set up.")
                )
            ) { }
            gewaehlt = w.Id;
            Zeigen();
        }

        void Umbenennen(Spielweise w)
        {
            var n = app.Eingabe(
                T.X("Umbenennen", "Rename"),
                T.X("Wie soll die Spielweise heißen?", "What should the play style be called?"),
                w.Name,
                T.X("Umbenennen", "Rename")
            );
            if (n == null || n == w.Name)
                return;
            if (Ancaria.Kern.Startzentrale.Spielweisen.Automatisch(w))
            {
                var alt = w.Id;
                w.Id = "eigen-" + Guid.NewGuid().ToString("N").Substring(0, 10);
                w.Text = "";
                if (app.Gemerkt.AktivIn(app.Spielordner) == alt)
                    app.Gemerkt.AktivSetzen(app.Spielordner, w.Id);
            }
            w.Name = Frei(n);
            gewaehlt = w.Id;
            app.Gemerkt.Schreiben();
            Zeigen();
            app.Meldung(T.X("Heißt jetzt „", "Now called “") + w.Name + T.X("“.", "”."));
        }

        void Weg(Spielweise w)
        {
            if (
                !app.Frage(
                    T.X("Spielweise löschen?", "Delete play style?"),
                    "„"
                        + w.Name
                        + T.X(
                            "“ verschwindet von der Startseite. Die Mods bleiben installiert und an, wie sie sind.",
                            "” disappears from the start page. The mods stay installed and on as they are."
                        ),
                    T.X("Löschen", "Delete"),
                    T.X("Abbrechen", "Cancel")
                )
            )
                return;
            app.Gemerkt.Spielweisen.Remove(w);
            if (app.Gemerkt.AktivIn(app.Spielordner) == w.Id)
                app.Gemerkt.AktivSetzen(app.Spielordner, null);
            app.Gemerkt.Schreiben();
            gewaehlt = null;
            Zeigen();
            app.Meldung(T.X("Gelöscht.", "Deleted."));
        }

        void Kopieren(string code)
        {
            if (Bau.AblageSetzen(code))
                app.Meldung(
                    T.X(
                        "Der Code ist kopiert. Füg ihn mit Strg+V in deine Nachricht ein.",
                        "The code is copied. Paste it into your message with Ctrl+V."
                    )
                );
            else
                app.Hinweis(
                    T.X("Kopieren hat nicht geklappt", "Copying did not work"),
                    T.X(
                        "Ein anderes Programm hält die Zwischenablage fest. Versuch es gleich noch einmal.",
                        "Another program is holding the clipboard. Please try again in a moment."
                    )
                );
        }

        FrameworkElement Code()
        {
            var alle = Ancaria.Kern.Startzentrale.Spielweisen.Feste(da).Concat(app.Gemerkt.Spielweisen).ToList();
            var l = new StackPanel();
            var wahl = new ComboBox { Margin = new Thickness(0, 0, 10, 0), MinWidth = 230 };
            AutomationProperties.SetName(wahl, T.X("Welche Mods?", "Which mods?"));
            wahl.Items.Add(new ComboBoxItem { Content = T.X("Mods, die gerade an sind", "Mods that are on now") });
            foreach (var w in alle)
                wahl.Items.Add(new ComboBoxItem { Content = w.Name, Tag = w });
            var feld = new TextBox
            {
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 14,
                MaxHeight = 74,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 10, 0, 0),
            };
            AutomationProperties.SetName(feld, T.X("Dein Code", "Your code"));
            void Neu()
            {
                var w = (wahl.SelectedItem as ComboBoxItem)?.Tag as Spielweise;
                feld.Text = Paketcode.Packen(
                    w == null ? Paketcode.AusSpiel("", da, z, z.Angeschaltet(da)) : Paketcode.AusSpielweise(w, da, z)
                );
            }
            wahl.SelectionChanged += (o, e) => Neu();
            wahl.SelectedIndex = 0;
            l.Children.Add(
                Bau.Karte(
                    Bau.Stapel(
                        Bau.Text(T.X("Dein Code", "Your code"), "Zwischentitel", 2),
                        Bau.Text(
                            T.X(
                                "Schick ihn deinem Freund. Darin stehen Mods, Versionen und Einstellungen, aber keine Tasten und keine Namen.",
                                "Send it to your friend. It holds mods, versions and settings, but no keys and no names."
                            ),
                            "LeiserText",
                            12
                        ),
                        Bau.Zeile(
                            wahl,
                            Bau.Knopf(
                                T.X("Code kopieren", "Copy code"),
                                () => Kopieren(feld.Text),
                                T.X("Kopiert den Code in die Zwischenablage.", "Copies the code to the clipboard."),
                                "kopieren",
                                "Hauptknopf"
                            )
                        ),
                        feld
                    ),
                    new Thickness(0, 0, 0, 14)
                )
            );
            var ein = new TextBox
            {
                Text = codeText,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 14,
                MinHeight = 40,
                MaxHeight = 74,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            };
            AutomationProperties.SetName(ein, T.X("Code von deinem Freund", "Your friend's code"));
            var erg = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            ein.TextChanged += (o, e) =>
            {
                codeText = ein.Text;
                Vergleich(erg);
            };
            var hol = Bau.Knopf(
                T.X("Einfügen", "Paste"),
                () =>
                {
                    var t = Bau.AblageLesen();
                    if (!Paketcode.SiehtSoAus(t))
                    {
                        app.Meldung(
                            T.X("In der Zwischenablage steckt kein Paket-Code.", "There is no package code on the clipboard."),
                            true
                        );
                        return;
                    }
                    ein.Text = t.Trim();
                },
                T.X("Nimmt den Code aus der Zwischenablage.", "Takes the code from the clipboard."),
                "einfuegen"
            );
            hol.Margin = new Thickness(10, 0, 0, 0);
            hol.VerticalAlignment = VerticalAlignment.Top;
            var dz = new DockPanel();
            DockPanel.SetDock(hol, Dock.Right);
            dz.Children.Add(hol);
            dz.Children.Add(ein);
            l.Children.Add(
                Bau.Karte(
                    Bau.Stapel(
                        Bau.Text(T.X("Code von deinem Freund", "Your friend's code"), "Zwischentitel", 2),
                        Bau.Text(
                            T.X(
                                "Einfügen, dann siehst du, was bei dir anders ist. Es wird noch nichts geändert.",
                                "Paste it to see what is different on your side. Nothing is changed yet."
                            ),
                            "LeiserText",
                            12
                        ),
                        dz,
                        erg
                    )
                )
            );
            Vergleich(erg);
            return Bau.Rollen(l);
        }

        void Vergleich(StackPanel erg)
        {
            erg.Children.Clear();
            if (codeText.Trim().Length == 0)
                return;
            Paket p;
            try
            {
                p = Paketcode.Auspacken(codeText);
            }
            catch (HinweisFehler e)
            {
                erg.Children.Add(Farbig(e.Message, "Warnung"));
                return;
            }
            var v = Paketcode.Vergleichen(p, da, z, out var mehr);
            int gut = v.Count(x => x.Lage == Paketcode.Lage.Passt);
            bool alles = gut == v.Count && mehr.Count == 0;
            if (p.Name.Length > 0)
                erg.Children.Add(Bau.Text("„" + p.Name + "“", "Zwischentitel", 4));
            erg.Children.Add(
                Farbig(
                    alles ? T.X("Alles gleich. Ihr habt dieselben Mods.", "All the same. You both have the same mods.")
                        : v.Count == 0 ? T.X("In diesem Paket sind keine Mods.", "There are no mods in this package.")
                        : gut + T.X(" von ", " of ") + v.Count + T.X(" Mods sind gleich. Der Rest:", " mods are the same. The rest:"),
                    alles ? "Gut" : "GoldHell"
                )
            );
            var kn = Bau.Umbruch();
            var nimm = Bau.Knopf(
                T.X("Als Spielweise speichern", "Save as play style"),
                () =>
                {
                    var n = app.Eingabe(
                        T.X("Als Spielweise speichern", "Save as play style"),
                        T.X(
                            "Unter diesem Namen erscheint das Paket auf der Startseite.",
                            "The package appears on the start page under this name."
                        ),
                        p.Name.Length > 0 ? p.Name : T.X("Paket von einem Freund", "A friend's package"),
                        T.X("Speichern", "Save")
                    );
                    if (n == null)
                        return;
                    var w = Ancaria.Kern.Startzentrale.Spielweisen.AusPaket(p, Frei(n));
                    app.Gemerkt.Spielweisen.Add(w);
                    app.Gemerkt.Schreiben();
                    gewaehlt = w.Id;
                    app.Meldung(
                        "„"
                            + w.Name
                            + T.X(
                                "“ ist gespeichert. Mit Einstellen oder Spielen wird sie aktiv.",
                                "” is saved. Apply or play it to make it active."
                            )
                    );
                    reiter["weisen"].IsChecked = true;
                },
                T.X(
                    "Speichert Mods und Einstellungen deines Freundes als eigene Karte.",
                    "Saves your friend's mods and settings as a card of its own."
                ),
                "plus",
                "Hauptknopf"
            );
            kn.Children.Add(nimm);
            kn.Margin = new Thickness(0, 6, 0, 14);
            erg.Children.Add(kn);
            foreach (var x in v)
            {
                string t = x.Satz,
                    f = x.Lage == Paketcode.Lage.Fehlt || x.Lage == Paketcode.Lage.ZuAlt ? "Warnung"
                    : x.Lage == Paketcode.Lage.Passt ? "Gut"
                    : "GoldHell";
                if (x.Lage == Paketcode.Lage.Fehlt || x.Lage == Paketcode.Lage.ZuAlt)
                {
                    var z1 = (DockPanel)Fehlt(x.Id, x.Dort);
                    var s = (StackPanel)z1.Children[z1.Children.Count - 1];
                    ((TextBlock)s.Children[1]).Text = t;
                    ((TextBlock)s.Children[1]).Foreground = Bau.Farbe(f);
                    erg.Children.Add(z1);
                }
                else
                {
                    var u = Bau.Text(t, "KleinerText", 8);
                    u.Foreground = Bau.Farbe(f);
                    erg.Children.Add(Bau.Stapel(Bau.Text(x.Name + " " + x.Hier), u));
                }
            }
            if (mehr.Count > 0)
            {
                erg.Children.Add(Farbig(T.X("Nur bei dir an", "Only on at your side"), "GoldHell"));
                erg.Children.Add(Bau.Text(string.Join(", ", mehr.Select(m => m.Anzeigename)), "LeiserText"));
            }
        }
    }
}
