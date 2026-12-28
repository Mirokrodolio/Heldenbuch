using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class WerkbankSeite : ISeite
    {
        public string Id => "werkbank";
        public int Reihenfolge => 55;
        public string Titel => T.X("Werkbank", "Workbench");
        public string Untertitel =>
            T.X(
                "Eigene Mods anfangen, im Spiel ausprobieren und weitergeben.",
                "Start your own mods, try them in the game and share them."
            );

        public WerkbankSeite()
        {
            Zeichen.Laden();
        }

        public FrameworkElement Erzeugen(IApp app) => new WerkbankAnsicht((IAppMehr)app);

        public static string Web(string name)
        {
            var o = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 6 && o != null; i++)
            {
                var d = Path.Combine(o, "web", name, "index.html");
                if (File.Exists(d))
                    return d;
                o = Path.GetDirectoryName(o.TrimEnd('\\'));
            }
            return null;
        }
    }

    static class Zeichen
    {
        static readonly Dictionary<string, string> Alle = new Dictionary<string, string>
        {
            {
                "werkbank",
                "M8,6 H21 V9 C17,9 15.5,10.5 15.5,13 H18 V17.5 H7 V13 H9.5 C9.5,10.8 6.5,10.2 3,7.5 H8 Z M10,17.5 V20 M15,17.5 V20"
            },
            { "hochladen", "M12,16 V4.5 M7,9.5 L12,4.5 L17,9.5 M4,16 V20 H20 V16" },
            { "live", "M2.5,12.5 H7 L9.5,6 L14,19 L16.8,12.5 H21.5" },
            {
                "kochbuch",
                "M12,6 C9.5,4.2 6.5,4 3.5,4.6 V19 C6.5,18.4 9.5,18.6 12,20.4 C14.5,18.6 17.5,18.4 20.5,19 V4.6 C17.5,4 14.5,4.2 12,6 Z M12,6 V20.4"
            },
            { "baustelle", "M9,4 L7,20 M17,4 L15,20 M4.5,9 H20 M4,15 H19.5" },
            { "nachschlagewerk", "M5,4 H17 A2,2 0 0 1 19,6 V20 H7 A2,2 0 0 1 5,18 Z M5,18 A2,2 0 0 1 7,16 H19 M9,8 H15" },
            { "karte", "M3,6 L9,4 L15,6 L21,4 V18 L15,20 L9,18 L3,20 Z M9,4 V18 M15,6 V20" },
        };

        public static void Laden()
        {
            var r = Application.Current?.Resources;
            if (r == null)
                return;
            foreach (var x in Alle)
                if (Application.Current.TryFindResource("S." + x.Key) == null)
                {
                    var g = Geometry.Parse(x.Value);
                    g.Freeze();
                    r["S." + x.Key] = g;
                }
        }
    }

    public sealed class WerkbankAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly ContentControl inhalt = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Focusable = false,
        };
        readonly Dictionary<string, RadioButton> reiter = new Dictionary<string, RadioButton>();
        WerkbankAssistent assistent;
        WerkbankLive live;

        public WerkbankAnsicht(IAppMehr app)
        {
            this.app = app;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            var k = Bau.Kopf(T.X("Werkbank", "Workbench"), null);
            k.Margin = new Thickness(0, 0, 0, 4);
            Children.Add(k);
            var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-16, 0, 0, 0) };
            foreach (
                var x in new[]
                {
                    new[]
                    {
                        "start",
                        T.X("Übersicht", "Overview"),
                        T.X("Was du mit Mods alles machen kannst.", "Everything you can do with mods."),
                    },
                    new[]
                    {
                        "live",
                        T.X("Live-Werkstatt", "Live workshop"),
                        T.X("Deinen Mod ändern und sofort im Spiel sehen.", "Change your mod and see it in the game right away."),
                    },
                    new[]
                    {
                        "veroeffentlichen",
                        T.X("Mod veröffentlichen", "Publish a mod"),
                        T.X(
                            "Prüft deinen Mod und packt ihn so, dass andere Updates bekommen.",
                            "Checks your mod and packs it so that others get updates."
                        ),
                    },
                }
            )
            {
                var b = new RadioButton
                {
                    Style = (Style)Bau.Q("Reiter"),
                    Content = x[1],
                    GroupName = "WerkbankReiter",
                };
                AutomationProperties.SetName(b, x[1]);
                b.Mit(x[2]);
                var id = x[0];
                b.Checked += (o, e) => Zeigen(id);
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
            SetRow(inhalt, 2);
            inhalt.Margin = new Thickness(0, 0, 8, 0);
            Children.Add(inhalt);
            var u = (app.Uebergabe as string ?? "start").Split(new[] { '|' }, 2);
            var wo = reiter.ContainsKey(u[0]) ? u[0] : "start";
            if (u.Length > 1)
            {
                if (wo == "live")
                    live = new WerkbankLive(app, u[1]);
                else if (wo == "veroeffentlichen")
                    assistent = new WerkbankAssistent(app, u[1]);
            }
            reiter[wo].IsChecked = true;
            app.SpielordnerGeaendert += () =>
            {
                live = null;
                assistent = null;
                if (reiter.First(x => x.Value.IsChecked == true).Key is string jetzt)
                    Zeigen(jetzt);
            };
            app.InfoGeaendert += () =>
            {
                if (IsLoaded && reiter["start"].IsChecked == true)
                    Zeigen("start");
            };
        }

        void Zeigen(string wo) =>
            inhalt.Content =
                wo == "live" ? live ?? (live = new WerkbankLive(app, null))
                : wo == "veroeffentlichen" ? assistent ?? (assistent = new WerkbankAssistent(app, null))
                : (object)Uebersicht();

        sealed class Karte
        {
            public string Bild,
                Titel,
                Satz,
                Knopf;
            public Action Tu;
        }

        List<Karte> Karten()
        {
            var l = new List<Karte>();
            void Seite(string id, string bild, string titel, string satz, string knopf)
            {
                if (app.HatSeite(id))
                    l.Add(
                        new Karte
                        {
                            Bild = bild,
                            Titel = titel,
                            Satz = satz,
                            Knopf = knopf,
                            Tu = () => app.Zeige(id),
                        }
                    );
            }
            void Web(string name, string titel, string satz, string knopf)
            {
                var d = WerkbankSeite.Web(name);
                if (d != null)
                    l.Add(
                        new Karte
                        {
                            Bild = name,
                            Titel = titel,
                            Satz = satz,
                            Knopf = knopf,
                            Tu = () => app.Oeffnen(d),
                        }
                    );
            }
            Seite(
                "baukasten",
                "baukasten",
                T.X("Einen eigenen Mod anfangen", "Start your own mod"),
                T.X("Vorlage aussuchen, ausfüllen, fertig. Ohne zu programmieren.", "Pick a template, fill it in, done. No programming."),
                T.X("Baukasten öffnen", "Open the mod builder")
            );
            Seite(
                "packer",
                "packer",
                T.X("Geänderte Spieldateien packen", "Pack changed game files"),
                T.X(
                    "Macht aus deinen Änderungen einen kleinen Mod. Die Dateien des Spiels bleiben, wie sie sind.",
                    "Turns your changes into a small mod. The game's files stay as they are."
                ),
                T.X("Packer öffnen", "Open the packer")
            );
            l.Add(
                new Karte
                {
                    Bild = "live",
                    Titel = T.X("Beim Basteln zusehen", "Watch while you build"),
                    Satz = T.X(
                        "Speichern, und die Änderung ist im Spiel. Fehler siehst du mit Datei, Zeile und Erklärung.",
                        "Save, and the change is in the game. Errors show the file, the line and an explanation."
                    ),
                    Knopf = T.X("Live-Werkstatt öffnen", "Open the live workshop"),
                    Tu = () => reiter["live"].IsChecked = true,
                }
            );
            Lupe(l);
            Seite(
                "konflikte",
                "konflikte",
                T.X("Streiten sich zwei Mods?", "Do two mods clash?"),
                T.X(
                    "Zeigt, welche Mods dasselbe ändern und wer am Ende gewinnt.",
                    "Shows which mods change the same thing and which one wins."
                ),
                T.X("Konflikte ansehen", "Look at conflicts")
            );
            l.Add(
                new Karte
                {
                    Bild = "hochladen",
                    Titel = T.X("Meinen Mod weitergeben", "Share my mod"),
                    Satz = T.X(
                        "Prüft und packt deinen Mod. Du lädst ihn hoch, und Spieler bekommen jedes Update von allein angezeigt.",
                        "Checks and packs your mod. You upload it, and players are shown every update."
                    ),
                    Knopf = T.X("Mod veröffentlichen", "Publish a mod"),
                    Tu = () => reiter["veroeffentlichen"].IsChecked = true,
                }
            );
            Web(
                "kochbuch",
                T.X("Rezepte zum Abschreiben", "Recipes to copy"),
                T.X(
                    "Kurze Beispiele mit Erklärung: ein Fenster, eine Taste, eine Person, die spricht.",
                    "Short examples with explanations: a window, a key, a person who talks."
                ),
                T.X("Kochbuch öffnen", "Open the cookbook")
            );
            Web(
                "baustelle",
                T.X("Eigene Nummern aussuchen", "Pick your own numbers"),
                T.X(
                    "Gegenstände und Quests brauchen freie Nummern. Hier siehst du, was schon vergeben ist.",
                    "Items and quests need free numbers. See here what is already taken."
                ),
                T.X("Nummernliste öffnen", "Open the number list")
            );
            Web(
                "nachschlagewerk",
                T.X("Werte nachschlagen", "Look up values"),
                T.X("Alle Gegenstände, Sets, Gegner und Künste mit ihren Zahlen.", "All items, sets, enemies and arts with their numbers."),
                T.X("Nachschlagewerk öffnen", "Open the reference")
            );
            if (WerkbankSeite.Web("karte") != null)
                Web(
                    "karte",
                    T.X("Einen Ort finden", "Find a place"),
                    T.X("Die Weltkarte mit Kartenfeldern.", "The world map with its map fields."),
                    T.X("Karte öffnen", "Open the map")
                );
            else
                Seite(
                    "handykarte",
                    "karte",
                    T.X("Wo steht mein Held?", "Where is my hero?"),
                    T.X(
                        "Die Weltkarte mit deinem Helden, live auf dem Handy neben dir.",
                        "The world map with your hero, live on the phone next to you."
                    ),
                    T.X("Handykarte öffnen", "Open the phone map")
                );
            return l;
        }

        void Lupe(List<Karte> l)
        {
            const string id = "ancaria-lupe";
            var hier = ModListe.VomSpiel(app.Spielordner).FirstOrDefault(m => m.Id == id && !m.Kaputt);
            var bei = hier == null && app.Spielordner != null ? Holen.Beilagen().FirstOrDefault(m => m.Id == id) : null;
            if (hier == null && bei == null)
                return;
            l.Add(
                new Karte
                {
                    Bild = "suche",
                    Titel = T.X("Im Spiel nachsehen, was das ist", "See in the game what that is"),
                    Satz = T.X(
                        "Die Modder-Lupe zeigt Nummer, Name und Ort von allem unter der Maus.",
                        "The modder's magnifier shows number, name and place of whatever is under the mouse."
                    ),
                    Knopf = hier == null ? T.X("Lupe einbauen", "Install the magnifier") : T.X("So benutzt du sie", "How to use it"),
                    Tu = async () =>
                    {
                        if (hier == null)
                        {
                            if (!await Einbauen(app, bei))
                                return;
                            app.Meldung(T.X("Die Modder-Lupe ist eingebaut und an.", "The modder's magnifier is installed and on."));
                            Zeigen("start");
                            return;
                        }
                        bool an;
                        try
                        {
                            an = GearZustand.Lesen(app.Spielordner).An(hier);
                        }
                        catch (HinweisFehler)
                        {
                            an = true;
                        }
                        app.Hinweis(
                            T.X("Modder-Lupe", "Modder's magnifier"),
                            (
                                an
                                    ? ""
                                    : T.X(
                                        "Sie ist gerade aus. Schalte sie auf der Seite Mods ein.\n\n",
                                        "It is off right now. Switch it on on the Mods page.\n\n"
                                    )
                            )
                                + T.X(
                                    "Lade im Spiel einen Spielstand und drück F4. Zeig dann mit der Maus auf etwas. Mit F4 geht die Lupe wieder zu.",
                                    "Load a save in the game and press F4. Then point the mouse at something. F4 closes the magnifier again."
                                )
                        );
                    },
                }
            );
        }

        internal static async System.Threading.Tasks.Task<bool> Einbauen(IAppMehr app, ModInfo m)
        {
            var o = app.Spielordner;
            var ok = await app.Arbeite(T.X("Wird eingebaut …", "Installing …"), () =>
            {
                var an = GearZustand.Lesen(o).Angeschaltet(ModListe.VomSpiel(o));
                ModEinbau.Einbauen(o, m);
                an.Add(m.Id);
                var d = ModListe.VomSpiel(o);
                var z = GearZustand.Lesen(o);
                z.Setzen(d, ModListe.MitBedarf(an, d.Where(x => !x.Kaputt)));
                z.Schreiben(o);
            });
            app.SpielNeuLesen();
            return ok;
        }

        static IEnumerable<string[]> Fremde() =>
            new[]
            {
                new[]
                {
                    "Gear Mod Manager",
                    T.X(
                        "Mods einbauen, aktualisieren und sortieren, von kirides. Liest dieselben Mod-Listen wie die Zentrale. Englisch.",
                        "Installs, updates and sorts mods, by kirides. Reads the same mod lists as this program."
                    ),
                    ModTexte.Verwalter,
                },
                new[]
                {
                    T.X("Karteneditor W77", "Map editor W77"),
                    T.X(
                        "Gelände, Nebenquests, Gegenstände und Personen in einem Fenster. Englisch. Vorsicht: Beim Einbauen ersetzt er Spieldateien und ändert die sacred.exe. Nur mit einer Kopie des Spiels benutzen.",
                        "Terrain, side quests, items and people in one window. Careful: installing replaces game files and changes sacred.exe. Only use it with a copy of the game."
                    ),
                    "https://www.reddit.com/comments/1ym9th5",
                },
                new[]
                {
                    "Name Editor",
                    T.X(
                        "Heldennamen mit Farben und kleinen Bildern, von kirides. Ein Mod mit Fenster im Spiel. Englisch.",
                        "Hero names with colours and little pictures, by kirides. A mod with a window in the game."
                    ),
                    ModTexte.Mods + "/blob/main/docs/mods/name-editor.md",
                },
                new[]
                {
                    T.X("Eigene Klassen", "Custom classes"),
                    T.X(
                        "Klassen sind kleine Textdateien. Die Seite von kirides erklärt den Aufbau. Den dort erwähnten Klassen-Editor haben wir nirgends zum Herunterladen gefunden (Dezember 2026).",
                        "Classes are small text files. The page by kirides explains how they are built. We could not find the class editor it mentions anywhere for download (December 2026)."
                    ),
                    ModTexte.Mods + "/blob/main/docs/mods/custom-classes.md",
                },
                new[]
                {
                    "open-grn-converter",
                    T.X(
                        "Macht aus Sacred-Modellen (GRN) Dateien für Blender und zurück. Laut Autor ein Versuch. Ob das Spiel veränderte Modelle lädt, haben wir nicht geprüft. Englisch.",
                        "Turns Sacred models (GRN) into files for Blender and back. An experiment, says its author. We have not checked whether the game loads changed models."
                    ),
                    "https://github.com/karolak6612/open-grn-converter",
                },
            };

        static void Oben(DependencyObject o)
        {
            while (o != null && !(o is ContentPresenter))
                o = VisualTreeHelper.GetChildrenCount(o) == 0 ? null : VisualTreeHelper.GetChild(o, 0);
            if (o is ContentPresenter c)
                c.VerticalAlignment = VerticalAlignment.Stretch;
        }

        FrameworkElement Uebersicht()
        {
            var s = new StackPanel();
            s.Children.Add(
                Bau.Text(T.X("Was möchtest du machen?", "What would you like to do?"), "Zwischentitel", new Thickness(0, 0, 0, 10))
            );
            var g = new UniformGrid { Margin = new Thickness(-6, 0, -6, 0) };
            g.SizeChanged += (o, e) =>
            {
                int n = Math.Max(1, (int)(g.ActualWidth / 290));
                if (g.Columns != n)
                    g.Columns = n;
            };
            g.Columns = 2;
            foreach (var x in Karten())
            {
                var y = x;
                var d = new DockPanel();
                var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
                var bild = Bau.Symbol(x.Bild, 26, Bau.Farbe("Gold"), 1.5);
                bild.Margin = new Thickness(0, 0, 12, 0);
                bild.VerticalAlignment = VerticalAlignment.Top;
                kopf.Children.Add(bild);
                kopf.Children.Add(
                    new TextBlock
                    {
                        Text = x.Titel,
                        FontFamily = (FontFamily)Bau.Q("TitelSchrift"),
                        FontSize = 18,
                        TextWrapping = TextWrapping.Wrap,
                        VerticalAlignment = VerticalAlignment.Center,
                    }
                );
                DockPanel.SetDock(kopf, Dock.Top);
                d.Children.Add(kopf);
                var fuss = new TextBlock
                {
                    Text = x.Knopf,
                    FontSize = 14,
                    Foreground = Bau.Farbe("Tuerkis"),
                    Margin = new Thickness(0, 10, 0, 0),
                };
                DockPanel.SetDock(fuss, Dock.Bottom);
                d.Children.Add(fuss);
                d.Children.Add(Bau.Text(x.Satz, "KleinerText"));
                var b = new Button
                {
                    Content = d,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch,
                    Padding = new Thickness(16, 14, 16, 14),
                    Margin = new Thickness(6),
                    Background = Bau.Farbe("Glas"),
                };
                AutomationProperties.SetName(b, x.Knopf);
                b.Click += (o, e) => y.Tu();
                b.Mit(x.Knopf + ".");
                b.Loaded += (o, e) => Oben(b);
                g.Children.Add(b);
            }
            s.Children.Add(g);
            s.Children.Add(Bau.Text(T.X("Werkzeuge von anderen", "Tools by others"), "Zwischentitel", new Thickness(0, 22, 0, 2)));
            s.Children.Add(
                Bau.Text(
                    T.X(
                        "Die Zentrale öffnet nur die Webseite. Herunterladen und starten entscheidest du selbst.",
                        "This program only opens the web page. Downloading and starting is up to you."
                    ),
                    "KleinerText",
                    new Thickness(0, 0, 0, 10)
                )
            );
            var liste = new StackPanel();
            int nr = 0;
            foreach (var x in Fremde())
            {
                var ziel = x[2];
                var z = new DockPanel();
                var b = Bau.Knopf(T.X("Seite öffnen", "Open page"), () => app.Oeffnen(ziel), ziel, "link");
                AutomationProperties.SetName(b, x[0] + ": " + T.X("Seite öffnen", "Open page"));
                b.VerticalAlignment = VerticalAlignment.Center;
                b.Margin = new Thickness(18, 0, 0, 0);
                DockPanel.SetDock(b, Dock.Right);
                z.Children.Add(b);
                z.Children.Add(Bau.Stapel(Bau.Text(x[0]), Bau.Text(x[1], "KleinerText")));
                liste.Children.Add(
                    new Border
                    {
                        BorderBrush = Bau.Farbe("Linie"),
                        BorderThickness = new Thickness(0, nr++ == 0 ? 0 : 1, 0, 0),
                        Padding = new Thickness(0, 11, 0, 12),
                        Child = z,
                    }
                );
            }
            var karte = Bau.Karte(liste, new Thickness(0, 0, 0, 8));
            karte.Padding = new Thickness(18, 4, 16, 4);
            s.Children.Add(karte);
            return Bau.Rollen(s);
        }
    }

    static class WbTeile
    {
        public static Func<IAppMehr, string> OrdnerFragen = app =>
        {
            var d = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "mod.lua|mod.lua",
                Title = T.X("Zeig mir die mod.lua deines Mods", "Show me the mod.lua of your mod"),
                CheckFileExists = true,
            };
            var m = app.Spielordner == null ? null : Path.Combine(app.Spielordner, "mods");
            if (m != null && Directory.Exists(m))
                d.InitialDirectory = m;
            return d.ShowDialog(app.Fenster) == true ? Path.GetDirectoryName(d.FileName) : null;
        };

        public static FrameworkElement Wahl(IAppMehr app, string gewaehlt, Action<string> nimm)
        {
            var s = new StackPanel();
            var orte = new List<string>();
            void Dazu(string p)
            {
                if (p != null && File.Exists(Path.Combine(p, "mod.lua")) && !orte.Any(x => Dateien.Gleich(x, p)))
                    orte.Add(p);
            }
            Dazu(gewaehlt);
            foreach (var x in Ancaria.Kern.Werkbank.WerkbankMerkzettel.Lesen().Mods)
                Dazu(x.Ordner);
            foreach (var m in ModListe.VomSpiel(app.Spielordner))
                if (!m.Kaputt && !m.Id.StartsWith("ancaria-") && ModTexte.Name(m.Id) == null && !m.Test)
                    Dazu(m.Pfad);
            foreach (var p in orte.Take(8))
            {
                var q = p;
                var m = ModListe.Einer(p);
                var d = new DockPanel();
                var v = Bau.Text(m.Kaputt ? "" : m.Version, "KleinerText");
                v.VerticalAlignment = VerticalAlignment.Center;
                v.Margin = new Thickness(14, 0, 0, 0);
                DockPanel.SetDock(v, Dock.Right);
                d.Children.Add(v);
                var pf = Bau.Text(p, "KleinerText");
                pf.TextWrapping = TextWrapping.NoWrap;
                pf.TextTrimming = TextTrimming.CharacterEllipsis;
                d.Children.Add(Bau.Stapel(Bau.Text(m.Name), pf));
                var b = new Button
                {
                    Content = d,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Padding = new Thickness(14, 8, 14, 9),
                    Margin = new Thickness(0, 0, 0, 8),
                    Background = Bau.Farbe("Glas"),
                };
                if (gewaehlt != null && Dateien.Gleich(p, gewaehlt))
                    b.BorderBrush = Bau.Farbe("Gold");
                AutomationProperties.SetName(b, m.Name);
                b.Mit(T.X("Diesen Mod nehmen: ", "Use this mod: ") + p);
                b.Click += (o, e) => nimm(q);
                s.Children.Add(b);
            }
            var such = Bau.Knopf(
                orte.Count == 0
                    ? T.X("Mod-Ordner aussuchen", "Choose the mod folder")
                    : T.X("Anderen Ordner aussuchen", "Choose another folder"),
                () =>
                {
                    var p = OrdnerFragen(app);
                    if (p != null)
                        nimm(p);
                },
                T.X("Zeig auf die Datei mod.lua im Ordner deines Mods.", "Point at the file mod.lua in the folder of your mod."),
                "ordner"
            );
            such.HorizontalAlignment = HorizontalAlignment.Left;
            such.Margin = new Thickness(0, 6, 0, 0);
            s.Children.Add(such);
            s.Children.Add(
                Bau.Text(
                    T.X("Du kannst den Ordner auch einfach hier hineinziehen.", "You can also just drag the folder in here."),
                    "KleinerText",
                    new Thickness(0, 10, 0, 0)
                )
            );
            return s;
        }

        public static void Ziehen(UIElement e, IAppMehr app, Action<string> nimm)
        {
            e.AllowDrop = true;
            e.DragOver += (o, a) =>
            {
                a.Effects = a.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                a.Handled = true;
            };
            e.Drop += (o, a) =>
            {
                if (!(a.Data.GetData(DataFormats.FileDrop) is string[] l) || l.Length == 0)
                    return;
                a.Handled = true;
                var p = Directory.Exists(l[0]) ? l[0] : Path.GetDirectoryName(l[0]);
                if (File.Exists(Path.Combine(p, "mod.lua")))
                    nimm(p);
                else
                    app.Meldung(T.X("In diesem Ordner liegt keine mod.lua.", "There is no mod.lua in this folder."), true);
            };
        }

        public static Border Kasten(UIElement innen, string rand = null)
        {
            var k = Bau.Karte(innen, new Thickness(0, 0, 0, 12));
            k.Padding = new Thickness(16, 12, 16, 13);
            if (rand != null)
                k.BorderBrush = Bau.Farbe(rand);
            return k;
        }

        public static TextBox Feld(string name, string wert, int zeilen = 1)
        {
            var f = new TextBox { Text = wert ?? "" };
            if (zeilen > 1)
            {
                f.AcceptsReturn = true;
                f.TextWrapping = TextWrapping.Wrap;
                f.VerticalContentAlignment = VerticalAlignment.Top;
                f.Height = 18 + zeilen * 20;
                f.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            }
            AutomationProperties.SetName(f, name);
            return f;
        }

        public static FrameworkElement ModKopf(string titel, string ordner, Action anderer)
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var b = Bau.Knopf(T.X("Anderer Mod", "Another mod"), anderer, T.X("Zurück zur Auswahl.", "Back to the selection."), "zurueck");
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Margin = new Thickness(16, 0, 0, 0);
            DockPanel.SetDock(b, Dock.Right);
            d.Children.Add(b);
            var t = new TextBlock
            {
                Text = titel,
                FontFamily = (FontFamily)Bau.Q("TitelSchrift"),
                FontSize = 20,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            var p = Bau.Text(ordner, "KleinerText");
            p.TextWrapping = TextWrapping.NoWrap;
            p.TextTrimming = TextTrimming.CharacterEllipsis;
            d.Children.Add(Bau.Stapel(t, p));
            return d;
        }
    }
}
