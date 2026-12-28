using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Packer;

namespace Ancaria.Zentrale.Seiten
{
    static class PackerBau
    {
        public static Brush F(string n) => (Brush)Application.Current.FindResource(n);

        public static TextBlock T1(string t, string stil = "Text", double unten = 0, string farbe = null)
        {
            var b = new TextBlock
            {
                Text = t,
                Style = (Style)Application.Current.FindResource(stil),
                Margin = new Thickness(0, 0, 0, unten),
            };
            if (farbe != null)
                b.Foreground = F(farbe);
            return b;
        }

        public static Border Karte(UIElement innen, double unten = 14) =>
            new Border
            {
                Background = F("Flaeche"),
                BorderBrush = F("Linie"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(18, 14, 18, 16),
                Margin = new Thickness(0, 0, 0, unten),
                Child = innen,
            };

        public static Button Knopf(string t, Action tu, bool haupt = false)
        {
            var b = new Button { Content = t, Margin = new Thickness(0, 0, 10, 8) };
            if (haupt)
                b.Style = (Style)Application.Current.FindResource("Hauptknopf");
            AutomationProperties.SetName(b, t);
            b.Click += (o, e) => tu();
            return b;
        }

        public static WrapPanel Reihe(params UIElement[] k)
        {
            var w = new WrapPanel();
            foreach (var x in k)
                w.Children.Add(x);
            return w;
        }

        public static StackPanel Stapel(params UIElement[] k)
        {
            var s = new StackPanel();
            foreach (var x in k)
                if (x != null)
                    s.Children.Add(x);
            return s;
        }

        public static TextBox Feld(string name, string text, double breite)
        {
            var f = new TextBox
            {
                Text = text,
                MaxWidth = breite,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            if (Application.Current.Resources[typeof(TextBox)] == null)
            {
                f.Background = F("Tief");
                f.Foreground = F("Schrift");
                f.CaretBrush = F("Schrift");
                f.BorderBrush = F("Linie");
                f.FontSize = 15;
                f.Padding = new Thickness(8, 6, 8, 6);
            }
            AutomationProperties.SetName(f, name);
            return f;
        }

        public static CheckBox Haken(string text, bool an)
        {
            var c = new CheckBox
            {
                IsChecked = an,
                Margin = new Thickness(0, 6, 0, 6),
                VerticalContentAlignment = VerticalAlignment.Center,
                Content = new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("Text") },
            };
            AutomationProperties.SetName(c, text);
            return c;
        }

        public static ScrollViewer Rollen(UIElement innen) =>
            new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = new Border { Padding = new Thickness(0, 0, 12, 0), Child = innen },
                Focusable = false,
            };

        public static void Zeige(string ordner)
        {
            try
            {
                Ancaria.Kern.Startzentrale.Zeigen.Los(ordner);
            }
            catch (Exception e) when (e is Ancaria.Kern.Startzentrale.HinweisFehler || e is System.ComponentModel.Win32Exception) { }
        }

        public static string Ordner(Window w, string titel, string start)
        {
            using (
                var d = new System.Windows.Forms.FolderBrowserDialog
                {
                    Description = titel,
                    ShowNewFolderButton = false,
                    SelectedPath = start ?? "",
                }
            )
                return d.ShowDialog(new Griff(w)) == System.Windows.Forms.DialogResult.OK ? d.SelectedPath : null;
        }

        sealed class Griff : System.Windows.Forms.IWin32Window
        {
            public Griff(Window w)
            {
                Handle = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            }

            public IntPtr Handle { get; }
        }

        public static UIElement Meldung(Meldung m)
        {
            var farbe =
                m.Stufe == Stufe.Gut ? "Gut"
                : m.Stufe == Stufe.Hinweis ? "Leise"
                : "Warnung";
            var z =
                m.Stufe == Stufe.Gut ? "✓"
                : m.Stufe == Stufe.Hinweis ? "·"
                : m.Stufe == Stufe.Warnung ? "!"
                : "✕";
            return Zeile(
                z,
                farbe,
                m.Text,
                m.Stufe == Stufe.Fehler ? "Schrift"
                    : m.Stufe == Stufe.Warnung ? "Schrift"
                    : "Leise"
            );
        }

        public static UIElement Zeile(string zeichen, string farbe, string text, string schrift = "Schrift")
        {
            var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(
                new TextBlock
                {
                    Text = zeichen,
                    Foreground = F(farbe),
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                }
            );
            var t = T1(text, "Text", 0, schrift);
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            return g;
        }
    }

    public sealed class PackerSeite : ISeite
    {
        public string Id => "packer";
        public int Reihenfolge => 60;
        public string Titel => T.X("Mod packen", "Pack a mod");
        public string Untertitel =>
            T.X(
                "Aus geänderten Spieldateien oder einem Karten-Editor-Projekt einen kleinen Mod machen.",
                "Turn changed game files or a map editor project into a small mod."
            );

        public FrameworkElement Erzeugen(IApp app) => new PackerAnsicht(app);
    }

    public sealed class PackerAnsicht : Grid
    {
        readonly IApp app;
        string original;
        string[] eingabe = new string[0];
        bool kennungSelbst;
        readonly TextBlock eingabeText = PackerBau.T1("", "LeiserText"),
            originalText = PackerBau.T1("", "LeiserText"),
            zielText = PackerBau.T1("", "LeiserText"),
            stand = PackerBau.T1("", "LeiserText");
        readonly TextBox name,
            kennung,
            version,
            autor,
            text;
        readonly CheckBox nummern;
        readonly Button los,
            halt;
        CancellationTokenSource abbruch;
        readonly StackPanel ergebnis = new StackPanel();
        readonly ScrollViewer rolle;
        public static string Zielordner => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ancaria-Mods");

        public PackerAnsicht(IApp app)
        {
            this.app = app;
            original = app.Spielordner;
            app.SpielordnerGeaendert += () =>
            {
                original = app.Spielordner;
                Zeigen();
            };
            name = PackerBau.Feld(T.X("Name des Mods", "Name of the mod"), "", 380);
            kennung = PackerBau.Feld(T.X("Ordnername", "Folder name"), "", 380);
            version = PackerBau.Feld("Version", "0.1.0", 110);
            autor = PackerBau.Feld(T.X("Autor", "Author"), "", 240);
            text = PackerBau.Feld(T.X("Beschreibung", "Description"), "", 700);
            nummern = PackerBau.Haken(
                T.X(
                    "Freie Nummern vergeben, damit sich der Mod mit anderen verträgt (empfohlen)",
                    "Assign free numbers so that the mod gets along with others (recommended)"
                ),
                true
            );
            name.TextChanged += (o, e) =>
            {
                if (!kennungSelbst)
                {
                    kennung.Text = name.Text.Trim().Length == 0 ? "" : Modangaben.MacheKennung(name.Text);
                    kennungSelbst = false;
                }
                Zeigen();
            };
            kennung.TextChanged += (o, e) =>
            {
                if (kennung.IsKeyboardFocused)
                    kennungSelbst = kennung.Text.Length > 0;
                Zeigen();
            };
            los = PackerBau.Knopf(
                T.X("Mod packen", "Pack the mod"),
                () =>
                {
                    var _ = Packen();
                },
                true
            );
            halt = PackerBau.Knopf(T.X("Abbrechen", "Cancel"), () =>
            {
                abbruch?.Cancel();
                halt.IsEnabled = false;
            });
            halt.Visibility = Visibility.Collapsed;
            var eins = PackerBau.Karte(
                PackerBau.Stapel(
                    PackerBau.T1(T.X("1. Was hast du geändert?", "1. What did you change?"), "Zwischentitel"),
                    PackerBau.T1(
                        T.X(
                            "Nimm den Ordner mit den geänderten Dateien, einzelne Dateien, eine ZIP-Datei oder den Export des W77-Karteneditors. Du kannst sie auch hierher ziehen.",
                            "Take the folder with the changed files, single files, a ZIP file or the export of the W77 map editor. You can also drag them here."
                        ),
                        "Text",
                        10
                    ),
                    PackerBau.Reihe(
                        PackerBau.Knopf(T.X("Ordner wählen", "Choose folder"), OrdnerWaehlen),
                        PackerBau.Knopf(T.X("Dateien oder ZIP wählen", "Choose files or ZIP"), DateienWaehlen),
                        PackerBau.Knopf(T.X("Editor hat direkt ins Spiel gespeichert", "Editor saved straight into the game"), () =>
                        {
                            if (app.Spielordner != null)
                                Eingabe(app.Spielordner);
                            else
                                app.Meldung(
                                    T.X("Zeig der Zentrale zuerst deinen Spielordner.", "First show the hub your game folder."),
                                    true
                                );
                        })
                    ),
                    eingabeText
                )
            );
            var zwei = PackerBau.Karte(
                PackerBau.Stapel(
                    PackerBau.T1(T.X("2. Womit vergleichen?", "2. Compare with what?"), "Zwischentitel"),
                    PackerBau.T1(
                        T.X(
                            "Mit deinem unveränderten Spiel. Der Packer liest es nur.",
                            "With your unchanged game. The packer only reads it."
                        ),
                        "Text",
                        10
                    ),
                    PackerBau.Reihe(PackerBau.Knopf(T.X("Anderes Original wählen", "Choose another original"), () =>
                        {
                            var o = PackerBau.Ordner(
                                app.Fenster,
                                T.X("Ordner mit dem unveränderten Spiel", "Folder with the unchanged game"),
                                original
                            );
                            if (o != null)
                            {
                                original = o;
                                Zeigen();
                            }
                        })),
                    originalText
                )
            );
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            Action<string, UIElement> zeile = (t, f) =>
            {
                int r = g.RowDefinitions.Count;
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var b = PackerBau.T1(t, "LeiserText");
                b.VerticalAlignment = VerticalAlignment.Center;
                b.Margin = new Thickness(0, 5, 10, 5);
                SetRow(b, r);
                g.Children.Add(b);
                var h = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                h.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = ((FrameworkElement)f).MaxWidth });
                h.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.0001, GridUnitType.Star) });
                h.Children.Add(f);
                SetRow(h, r);
                SetColumn(h, 1);
                g.Children.Add(h);
            };
            zeile("Name", name);
            zeile(T.X("Ordnername", "Folder name"), kennung);
            zeile(T.X("Autor", "Author"), autor);
            zeile("Version", version);
            zeile(T.X("Beschreibung", "Description"), text);
            var drei = PackerBau.Karte(
                PackerBau.Stapel(
                    PackerBau.T1(T.X("3. Wie heißt dein Mod?", "3. What is your mod called?"), "Zwischentitel"),
                    g,
                    nummern,
                    zielText,
                    new Border { Height = 10 },
                    PackerBau.Reihe(los, halt),
                    stand
                )
            );
            var alles = PackerBau.Stapel(
                PackerBau.T1(T.X("Mod packen", "Pack a mod"), "Titel", 4),
                PackerBau.T1(
                    T.X(
                        "Heraus kommt ein kleiner Ordner nur mit deinen Änderungen, dazu eine ZIP-Datei zum Weitergeben. Dein Spiel bleibt unberührt.",
                        "The result is a small folder with only your changes, plus a ZIP file to share. Your game is not touched."
                    ),
                    "LeiserText",
                    16
                ),
                eins,
                zwei,
                drei,
                ergebnis
            );
            rolle = PackerBau.Rollen(alles);
            Children.Add(rolle);
            Background = Brushes.Transparent;
            AllowDrop = true;
            DragOver += (o, e) =>
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Drop += (o, e) =>
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] p && p.Length > 0)
                    Eingabe(p);
            };
            if (app.Uebergabe is string u && (File.Exists(u) || Directory.Exists(u)))
                Eingabe(u);
            if (app.Uebergabe is string[] us)
                Eingabe(us);
            Zeigen();
        }

        void OrdnerWaehlen()
        {
            var o = PackerBau.Ordner(app.Fenster, T.X("Ordner mit den geänderten Dateien", "Folder with the changed files"), null);
            if (o != null)
                Eingabe(o);
        }

        void DateienWaehlen()
        {
            var d = new Microsoft.Win32.OpenFileDialog
            {
                Multiselect = true,
                Title = T.X("Geänderte Dateien oder ZIP", "Changed files or ZIP"),
                Filter = T.X(
                    "Spieldateien und ZIP|*.pak;*.bin;*.res;*.keyx;*.wldx;*.zip;sacred.exe|Alle Dateien|*.*",
                    "Game files and ZIP|*.pak;*.bin;*.res;*.keyx;*.wldx;*.zip;sacred.exe|All files|*.*"
                ),
            };
            if (d.ShowDialog(app.Fenster) == true)
                Eingabe(d.FileNames);
        }

        public void Eingabe(params string[] pfade)
        {
            eingabe = pfade.Select(Path.GetFullPath).ToArray();
            ergebnis.Children.Clear();
            stand.Text = "";
            if (name.Text.Length == 0 && pfade.Length == 1 && !GleicherOrdner(pfade[0], app.Spielordner))
                name.Text = (
                    Directory.Exists(pfade[0]) ? Path.GetFileName(pfade[0].TrimEnd('\\')) : Path.GetFileNameWithoutExtension(pfade[0])
                ).Replace('_', ' ');
            Zeigen();
        }

        static bool GleicherOrdner(string a, string b) =>
            a != null && b != null && string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

        static bool OriginalGut(string o) => o != null && File.Exists(Path.Combine(o, "PAK\\Weapon.pak"));

        void Zeigen()
        {
            eingabeText.Text =
                eingabe.Length == 0 ? T.X("Noch nichts gewählt.", "Nothing chosen yet.")
                : GleicherOrdner(eingabe[0], original)
                    ? T.X(
                        "Gewählt: das Spiel selbst. Verglichen wird mit den Sicherungen (.bak), die der Editor angelegt hat.",
                        "Chosen: the game itself. It is compared with the backups (.bak) the editor made."
                    )
                : T.X("Gewählt: ", "Chosen: ") + string.Join("\n", eingabe.Take(6)) + (eingabe.Length > 6 ? "\n..." : "");
            originalText.Text =
                original == null ? T.X("Noch kein Spielordner bekannt.", "No game folder known yet.")
                : OriginalGut(original) ? T.X("Original: ", "Original: ") + original
                : T.X("Hier fehlen die Spieldateien: ", "The game files are missing here: ") + original;
            originalText.Foreground = PackerBau.F(original != null && !OriginalGut(original) ? "Warnung" : "Leise");
            bool kg = Modangaben.KennungGueltig(kennung.Text);
            zielText.Text =
                kennung.Text.Length == 0 ? ""
                : kg ? T.X("Gespeichert wird in ", "It is saved in ") + Path.Combine(Zielordner, kennung.Text)
                : T.X(
                    "Der Ordnername darf nur Buchstaben, Ziffern, - und _ enthalten und nicht con, aux oder nul heißen.",
                    "The folder name may only contain letters, digits, - and _ and must not be con, aux or nul."
                );
            zielText.Foreground = PackerBau.F(kennung.Text.Length > 0 && !kg ? "Warnung" : "Leise");
            los.IsEnabled = !laeuft && eingabe.Length > 0 && OriginalGut(original) && name.Text.Trim().Length > 0 && kg;
            los.Opacity = los.IsEnabled ? 1 : 0.45;
        }

        bool laeuft;
        public string Ziel;

        public async Task Packen()
        {
            if (laeuft)
                return;
            laeuft = true;
            Zeigen();
            ergebnis.Children.Clear();
            abbruch = new CancellationTokenSource();
            halt.IsEnabled = true;
            halt.Visibility = Visibility.Visible;
            var ziel = Ziel ?? Zielordner;
            var mods = app.Spielordner == null ? null : Path.Combine(app.Spielordner, "mods");
            var p = new Packauftrag
            {
                Original = original,
                Geaendert = eingabe,
                Ziel = ziel,
                ModsOrdner = mods,
                NummernUmziehen = nummern.IsChecked == true,
                Abbruch = abbruch.Token,
                Mod = new Modangaben
                {
                    Kennung = kennung.Text,
                    Name = name.Text.Trim(),
                    Version = version.Text.Trim().Length == 0 ? "0.1.0" : version.Text.Trim(),
                    Autor = autor.Text.Trim(),
                    Beschreibung = text.Text.Trim(),
                },
            };
            var d = Dispatcher;
            Packergebnis r = null;
            string fehler = null;
            bool abgebrochen = false;
            stand.Text = T.X("Ich vergleiche ...", "Comparing ...");
            try
            {
                r = await Task.Run(() =>
                    Paket.Packe(p, t => d.BeginInvoke(new Action(() => stand.Text = T.X("Ich lese ", "Reading ") + t + " ...")))
                );
            }
            catch (OperationCanceledException)
            {
                abgebrochen = true;
            }
            catch (Exception e)
            {
                fehler = e.Message;
            }
            laeuft = false;
            halt.Visibility = Visibility.Collapsed;
            stand.Text = "";
            Zeigen();
            if (abgebrochen)
            {
                stand.Text = T.X("Abgebrochen. Es wurde nichts gespeichert.", "Cancelled. Nothing was saved.");
                return;
            }
            if (fehler != null)
            {
                ergebnis.Children.Add(
                    PackerBau.Karte(
                        PackerBau.Stapel(
                            PackerBau.T1(T.X("Das hat nicht geklappt", "That did not work"), "Zwischentitel"),
                            PackerBau.Zeile("✕", "Warnung", fehler)
                        )
                    )
                );
                app.Meldung(fehler, true);
                Hin();
                return;
            }
            Ergebnis(r, mods);
            app.Meldung(
                r.Geschrieben
                    ? T.X("Mod gepackt: ", "Mod packed: ") + p.Mod.Name
                    : T.X("Keine Unterschiede gefunden.", "No differences found.")
            );
            Hin();
        }

        void Hin() =>
            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    if (ergebnis.Children.Count > 0)
                        rolle.ScrollToVerticalOffset(ergebnis.TranslatePoint(new Point(0, 0), (UIElement)rolle.Content).Y);
                }),
                System.Windows.Threading.DispatcherPriority.Loaded
            );

        void Ergebnis(Packergebnis r, string mods)
        {
            var s = new StackPanel();
            if (r.Geschrieben)
            {
                s.Children.Add(PackerBau.T1(T.X("Fertig gepackt", "Packed"), "Zwischentitel"));
                s.Children.Add(PackerBau.T1(T.X("Im Mod: ", "In the mod: ") + string.Join(", ", r.Inhalt.Zusammenfassung()), "Text", 8));
            }
            foreach (var m in r.Inhalt.Meldungen.OrderByDescending(m => m.Stufe))
                s.Children.Add(PackerBau.Meldung(m));
            if (r.Geschrieben)
            {
                var ordner = r.Ordner;
                s.Children.Add(new Border { Height = 12 });
                var knoepfe = PackerBau.Reihe(
                    PackerBau.Knopf(T.X("Mod-Ordner zeigen", "Show the mod folder"), () => PackerBau.Zeige(Path.GetDirectoryName(ordner)))
                );
                if (mods != null && Directory.Exists(mods))
                    knoepfe.Children.Insert(
                        0,
                        PackerBau.Knopf(T.X("In mein Spiel legen", "Put it into my game"), () => Einbauen(ordner, mods), true)
                    );
                knoepfe.Children.Add(
                    PackerBau.Knopf(T.X("Passt er zu meinen anderen Mods?", "Does it fit my other mods?"), () => app.Zeige("konflikte"))
                );
                s.Children.Add(knoepfe);
                s.Children.Add(
                    PackerBau.T1(
                        T.X("Ordner: ", "Folder: ")
                            + r.Ordner
                            + (r.Zip != null ? "\nZIP: " + r.Zip + " (" + (new FileInfo(r.Zip).Length + 1023) / 1024 + " KB)" : ""),
                        "LeiserText"
                    )
                );
            }
            ergebnis.Children.Add(PackerBau.Karte(s));
        }

        void Einbauen(string ordner, string mods)
        {
            var ziel = Path.Combine(mods, Path.GetFileName(ordner));
            if (Directory.Exists(ziel))
            {
                if (!File.Exists(Path.Combine(ziel, Modordner.Paketdatei)))
                {
                    app.Meldung(
                        T.X(
                            "Im Spiel gibt es schon einen anderen Mod mit diesem Ordnernamen. Wähle einen anderen Namen.",
                            "The game already has another mod with this folder name. Choose another name."
                        ),
                        true
                    );
                    return;
                }
                if (
                    !app.Frage(
                        T.X("Mod ersetzen?", "Replace the mod?"),
                        T.X(
                            "Dieser Mod liegt schon im Spiel. Soll die neue Fassung ihn ersetzen?",
                            "This mod is already in the game. Should the new version replace it?"
                        ),
                        T.X("Ersetzen", "Replace"),
                        T.X("Abbrechen", "Cancel")
                    )
                )
                    return;
            }
            try
            {
                Modordner.Einbauen(ordner, ziel);
                app.Meldung(
                    T.X(
                        "Der Mod liegt jetzt im Spiel. Er wirkt ab dem nächsten Start.",
                        "The mod is now in the game. It takes effect the next time you start it."
                    )
                );
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                app.Meldung(e.Message, true);
            }
        }
    }
}
