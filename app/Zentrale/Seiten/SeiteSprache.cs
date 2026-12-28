using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Uebersetzen;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class SeiteSprache : ISeite
    {
        public string Id => "sprache";
        public int Reihenfolge => 85;
        public string Titel => T.X("Mods auf Deutsch", "Mods in German");
        public string Untertitel =>
            T.X("Stellt die Texte deiner Mods auf Deutsch um und wieder zurück.", "Switches the texts of your mods to German and back.");

        public FrameworkElement Erzeugen(IApp app) => new Ansicht(app);

        sealed class Ansicht : Grid
        {
            readonly IApp _app;
            readonly StackPanel _liste = new StackPanel();
            readonly TextBlock _stand,
                _hinweis;
            readonly Button _an,
                _aus;
            readonly CheckBox _gear;
            bool _beschaeftigt,
                _nochmal;

            public Ansicht(IApp app)
            {
                _app = app;
                for (int i = 0; i < 3; i++)
                    RowDefinitions.Add(new RowDefinition { Height = i == 2 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
                var kopf = new StackPanel { MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
                Children.Add(kopf);
                kopf.Children.Add(Text(T.X("Mods auf Deutsch", "Mods in German"), "Titel", 6));
                kopf.Children.Add(
                    Text(
                        T.X(
                            "Fast alle Mods sprechen Englisch. Hier stellst du ihre Namen, Einstellungen und Fenster auf Deutsch um. Vorher wird jede Datei gesichert, und mit einem Klick ist alles wieder wie vorher.",
                            "Almost all mods speak English. Here you switch their names, settings and windows to German. Every file is backed up first, and one click brings everything back."
                        ),
                        "LeiserText",
                        14
                    )
                );
                var knoepfe = new WrapPanel();
                kopf.Children.Add(knoepfe);
                _an = Knopf(T.X("Alle Mods auf Deutsch umstellen", "Switch all mods to German"), "Hauptknopf");
                _an.Click += async (o, e) => await Umstellen(null);
                knoepfe.Children.Add(_an);
                _aus = Knopf(T.X("Alles zurück auf Englisch", "Everything back to English"), null);
                _aus.Click += async (o, e) => await Zurueck(null);
                knoepfe.Children.Add(_aus);
                _gear = new CheckBox
                {
                    IsChecked = true,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 0, 8),
                    Foreground = (Brush)FindRes("Schrift"),
                    FontSize = 15,
                    Content = T.X("Auch das Mod-Fenster im Spiel (F11)", "The mod window in the game (F11) too"),
                    ToolTip = T.X(
                        "Diese Texte stecken in der Datei SacredGear.dll. Auch sie wird vorher gesichert. Das Spiel muss dafür beendet sein.",
                        "These texts are inside SacredGear.dll. It is backed up first too. The game must be closed for this."
                    ),
                };
                knoepfe.Children.Add(_gear);
                var mitte = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
                SetRow(mitte, 1);
                Children.Add(mitte);
                _stand = Text("", "Text", 0);
                mitte.Children.Add(_stand);
                _hinweis = Text("", "LeiserText", 0);
                mitte.Children.Add(_hinweis);
                var rolle = new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    Content = _liste,
                };
                SetRow(rolle, 2);
                Children.Add(rolle);
                app.SpielordnerGeaendert += async () => await Lade();
                Loaded += async (o, e) => await Lade();
            }

            object FindRes(string n) => _app.Fenster?.TryFindResource(n) ?? Application.Current.TryFindResource(n);

            TextBlock Text(string t, string stil, double unten) =>
                new TextBlock
                {
                    Text = t,
                    Style = (Style)FindRes(stil),
                    Margin = new Thickness(0, 0, 0, unten),
                };

            Button Knopf(string t, string stil)
            {
                var k = new Button { Content = t, Margin = new Thickness(0, 0, 12, 8) };
                if (stil != null)
                    k.Style = (Style)FindRes(stil);
                System.Windows.Automation.AutomationProperties.SetName(k, t);
                return k;
            }

            bool Bereit(out string ordner)
            {
                ordner = _app.Spielordner;
                return !string.IsNullOrEmpty(ordner) && Directory.Exists(Path.Combine(ordner, "mods"));
            }

            static bool SpielLaeuft(string ordner)
            {
                foreach (var n in new[] { "sacred", Ancaria.Kern.Startzentrale.Spiel.Kopie })
                foreach (var p in Process.GetProcessesByName(n))
                    try
                    {
                        if (
                            string.Equals(
                                Path.GetDirectoryName(p.MainModule.FileName),
                                Path.GetFullPath(ordner).TrimEnd('\\'),
                                StringComparison.OrdinalIgnoreCase
                            )
                        )
                            return true;
                    }
                    catch (Exception) { }
                return false;
            }

            async Task Lade() => await Arbeite(p => p.Pruefe(), null);

            async Task Umstellen(string mod)
            {
                bool g = mod == null ? _gear.IsChecked == true : mod == Sprachpaket.Gear;
                await Arbeite(
                    p => p.Anwenden(mod == null ? null : new[] { mod }, g),
                    T.X(
                        "Fertig. Beim nächsten Spielstart sind die Texte deutsch.",
                        "Done. The texts are German from the next start of the game."
                    )
                );
            }

            async Task Zurueck(string mod) =>
                await Arbeite(
                    p =>
                    {
                        var m = p.Zuruecknehmen(mod == null ? null : new[] { mod });
                        var l = p.Pruefe();
                        foreach (var z in m)
                            (
                                l.FirstOrDefault(x => z.StartsWith(x.Mod + "/", StringComparison.OrdinalIgnoreCase)) ?? l.FirstOrDefault()
                            )?.Fehler.Add(z);
                        return l;
                    },
                    T.X("Fertig. Die Dateien sind wieder wie vorher.", "Done. The files are as they were.")
                );

            async Task Arbeite(Func<Sprachpaket, List<ModStand>> tu, string fertig)
            {
                string ordner;
                if (_beschaeftigt)
                {
                    _nochmal = true;
                    return;
                }
                if (!Bereit(out ordner))
                {
                    _stand.Text = T.X(
                        "Wähle zuerst auf der Startseite deinen Spielordner. Er braucht einen Ordner „mods“.",
                        "First choose your game folder on the start page. It needs a folder “mods”."
                    );
                    _hinweis.Text = "";
                    _liste.Children.Clear();
                    _an.IsEnabled = _aus.IsEnabled = false;
                    return;
                }
                _beschaeftigt = true;
                _an.IsEnabled = _aus.IsEnabled = false;
                if (fertig != null)
                    _stand.Text = T.X("Einen Moment ...", "One moment ...");
                List<ModStand> l = null;
                bool laeuft = false;
                Exception fehler = null;
                await Task.Run(() =>
                {
                    try
                    {
                        laeuft = SpielLaeuft(ordner);
                        l = tu(new Sprachpaket(ordner));
                    }
                    catch (Exception e)
                    {
                        fehler = e;
                    }
                });
                _beschaeftigt = false;
                if (fehler != null)
                {
                    _stand.Text = T.X("Das ging nicht: ", "That did not work: ") + fehler.Message;
                    _an.IsEnabled = _aus.IsEnabled = true;
                    return;
                }
                Zeige(l, laeuft);
                if (_nochmal)
                {
                    _nochmal = false;
                    await Lade();
                    return;
                }
                if (fertig != null)
                    _app.Meldung(
                        l.Any(x => x.Fehler.Count > 0)
                            ? T.X(
                                "Fertig, aber nicht alles ging. Siehe die roten Zeilen.",
                                "Done, but not everything worked. See the red lines."
                            )
                            : fertig,
                        l.Any(x => x.Fehler.Count > 0)
                    );
            }

            void Zeige(List<ModStand> l, bool laeuft)
            {
                int de = l.Count(x => x.Zustand == Zustand.Deutsch),
                    alt = l.Count(x => x.Zustand == Zustand.Veraltet),
                    en = l.Count(x => x.Zustand == Zustand.Englisch),
                    ohne = l.Count(x => x.Zustand == Zustand.OhneTabelle);
                var teile = new List<string>();
                if (de > 0)
                    teile.Add(de + T.X(" auf Deutsch", " in German"));
                if (alt > 0)
                    teile.Add(alt + T.X(" nach einem Update neu umstellen", " to switch again after an update"));
                if (en > 0)
                    teile.Add(en + T.X(" noch englisch", " still English"));
                if (ohne > 0)
                    teile.Add(ohne + T.X(" ohne Übersetzung von uns", " without a translation from us"));
                _stand.Text =
                    l.Count == 0
                        ? T.X("In diesem Spielordner sind keine Mods.", "There are no mods in this game folder.")
                        : string.Join("  ·  ", teile);
                _hinweis.Text = laeuft
                    ? T.X(
                        "Sacred läuft gerade. Die neuen Texte siehst du nach dem nächsten Start; das Mod-Fenster (F11) lässt sich nur bei beendetem Spiel umstellen.",
                        "Sacred is running. You see the new texts after the next start; the mod window (F11) can only be switched while the game is closed."
                    )
                    : T.X(
                        "Nach dem Update eines Mods ist er wieder englisch: Komm dann einfach noch einmal hierher.",
                        "After an update a mod is English again: just come back here."
                    );
                _an.Content =
                    alt > 0 && en == 0
                        ? T.X("Geänderte Mods neu umstellen", "Switch the changed mods again")
                        : T.X("Alle Mods auf Deutsch umstellen", "Switch all mods to German");
                _an.IsEnabled = alt + en > 0;
                _aus.IsEnabled = de + alt > 0;
                _gear.IsEnabled = l.Any(x => x.Mod == Sprachpaket.Gear);
                _liste.Children.Clear();
                foreach (
                    var x in l.OrderBy(x =>
                            x.Mod == Sprachpaket.Gear ? 0
                            : x.Zustand == Zustand.OhneTabelle ? 2
                            : 1
                        )
                        .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                )
                    _liste.Children.Add(Zeile(x));
            }

            FrameworkElement Zeile(ModStand x)
            {
                var g = new Grid { MinHeight = 46 };
                foreach (var b in new[] { 3.0, 2.2, 0 })
                    g.ColumnDefinitions.Add(
                        new ColumnDefinition { Width = b == 0 ? new GridLength(150) : new GridLength(b, GridUnitType.Star) }
                    );
                var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                name.Children.Add(Text(x.Name, "Text", 0));
                if (!string.IsNullOrEmpty(x.Version))
                    name.Children.Add(
                        new TextBlock
                        {
                            Text = (x.Mod == Sprachpaket.Gear ? "Sacred Gear " : x.Mod + " ") + x.Version,
                            FontSize = 12,
                            Foreground = (Brush)FindRes("Leise"),
                        }
                    );
                g.Children.Add(name);
                string z,
                    farbe;
                switch (x.Zustand)
                {
                    case Zustand.Deutsch:
                        z = T.X("Deutsch", "German") + "  ·  " + x.Texte + (x.Texte == 1 ? T.X(" Text", " text") : T.X(" Texte", " texts"));
                        farbe = "Gut";
                        break;
                    case Zustand.Veraltet:
                        z = T.X("Geändert, neu umstellen", "Changed, switch again");
                        farbe = "Warnung";
                        break;
                    case Zustand.OhneTabelle:
                        z = T.X("Keine Übersetzung nötig oder vorhanden", "No translation needed or available");
                        farbe = "Leise";
                        break;
                    default:
                        z = T.X("Englisch  ·  Übersetzung bereit", "English  ·  translation ready");
                        farbe = "Leise";
                        break;
                }
                var mitte = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                SetColumn(mitte, 1);
                g.Children.Add(mitte);
                mitte.Children.Add(
                    new TextBlock
                    {
                        Text = z,
                        FontSize = 14,
                        Foreground = (Brush)FindRes(farbe),
                        TextWrapping = TextWrapping.Wrap,
                    }
                );
                var mehr = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 6) };
                int offen = x.Offen.Count + x.Fehlt.Count;
                if (offen > 0)
                {
                    var auf = new TextBlock
                    {
                        FontSize = 13,
                        Cursor = System.Windows.Input.Cursors.Hand,
                        Foreground = (Brush)FindRes("Tuerkis"),
                        TextDecorations = TextDecorations.Underline,
                        TextWrapping = TextWrapping.Wrap,
                        Text = T.X("Andere Version: Unterschiede zeigen", "Another version: show the differences"),
                    };
                    auf.MouseLeftButtonUp += (o, e) =>
                        mehr.Visibility = mehr.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                    mitte.Children.Add(auf);
                    if (x.Offen.Count > 0)
                        mehr.Children.Add(
                            new TextBlock
                            {
                                Foreground = (Brush)FindRes("Leise"),
                                FontSize = 13,
                                TextWrapping = TextWrapping.Wrap,
                                Text = T.X("Noch englisch: ", "Still English: ") + string.Join("  |  ", x.Offen.Distinct()),
                            }
                        );
                    if (x.Fehlt.Count > 0)
                        mehr.Children.Add(
                            new TextBlock
                            {
                                Foreground = (Brush)FindRes("Leise"),
                                FontSize = 13,
                                TextWrapping = TextWrapping.Wrap,
                                Margin = new Thickness(0, 4, 0, 0),
                                Text =
                                    T.X(
                                        "Gibt es in dieser Version nicht, dort fehlt also nichts: ",
                                        "Not in this version, so nothing is missing: "
                                    ) + string.Join("  |  ", x.Fehlt.Distinct()),
                            }
                        );
                }
                if (x.Zustand != Zustand.OhneTabelle)
                {
                    bool an = x.Zustand != Zustand.Deutsch;
                    var k = new Button
                    {
                        Content = an ? T.X("Auf Deutsch", "To German") : T.X("Auf Englisch", "To English"),
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(8, 5, 10, 5),
                    };
                    System.Windows.Automation.AutomationProperties.SetName(k, x.Name + ": " + k.Content);
                    k.Click += async (o, e) =>
                    {
                        if (an)
                            await Umstellen(x.Mod);
                        else
                            await Zurueck(x.Mod);
                    };
                    SetColumn(k, 2);
                    g.Children.Add(k);
                }
                var alles = new StackPanel();
                alles.Children.Add(g);
                alles.Children.Add(mehr);
                foreach (var f in x.Fehler)
                    alles.Children.Add(
                        new TextBlock
                        {
                            Text = f,
                            FontSize = 13,
                            TextWrapping = TextWrapping.Wrap,
                            Foreground = (Brush)FindRes("Warnung"),
                            Margin = new Thickness(0, 0, 0, 6),
                        }
                    );
                return new Border
                {
                    BorderBrush = (Brush)FindRes("Linie"),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = alles,
                };
            }
        }
    }
}
