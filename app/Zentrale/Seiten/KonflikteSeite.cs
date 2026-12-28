using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Packer;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class KonflikteSeite : ISeite
    {
        public string Id => "konflikte";
        public int Reihenfolge => 65;
        public string Titel => T.X("Konflikte", "Conflicts");
        public string Untertitel =>
            T.X(
                "Zeigt, welche deiner Mods sich in die Quere kommen und wer gewinnt.",
                "Shows which of your mods get in each other's way and which one wins."
            );

        public FrameworkElement Erzeugen(IApp app) => new KonflikteAnsicht(app);
    }

    public sealed class KonflikteAnsicht : Grid
    {
        readonly IApp app;
        readonly StackPanel inhalt = new StackPanel();
        readonly TextBlock stand = PackerBau.T1("", "LeiserText", 10);
        readonly CheckBox harmlos;
        readonly Button ausgleich,
            pruefen;
        Konfliktbericht bericht;
        bool laeuft;
        string geprueft;
        const int Hoechstens = 60;

        public KonflikteAnsicht(IApp app)
        {
            this.app = app;
            harmlos = PackerBau.Haken(T.X("Auch Harmloses zeigen", "Show harmless ones too"), false);
            harmlos.Checked += (o, e) => Zeigen();
            harmlos.Unchecked += (o, e) => Zeigen();
            pruefen = PackerBau.Knopf(T.X("Neu prüfen", "Check again"), () =>
            {
                var _ = Pruefen();
            });
            ausgleich = PackerBau.Knopf(
                "",
                () =>
                {
                    var _ = AusgleichBauen();
                },
                true
            );
            ausgleich.Visibility = Visibility.Collapsed;
            harmlos.Margin = new Thickness(6, 8, 0, 6);
            Children.Add(
                PackerBau.Rollen(
                    PackerBau.Stapel(
                        PackerBau.T1(T.X("Kommen sich deine Mods in die Quere?", "Do your mods get in each other's way?"), "Titel", 4),
                        PackerBau.T1(
                            T.X(
                                "Geprüft werden alle eingeschalteten Mods: Gegenstände, Kreaturen, Texte, Quests, Karte, Dateien und Tasten.",
                                "All mods that are switched on are checked: items, creatures, texts, quests, map, files and keys."
                            ),
                            "LeiserText",
                            14
                        ),
                        PackerBau.Reihe(ausgleich, pruefen, harmlos),
                        stand,
                        inhalt
                    )
                )
            );
            app.SpielordnerGeaendert += () =>
            {
                var _ = Pruefen();
            };
            Loaded += (o, e) =>
            {
                if (!laeuft && (bericht == null || geprueft != app.Spielordner))
                {
                    var _ = Pruefen();
                }
            };
        }

        string Mods => app.Spielordner == null ? null : Path.Combine(app.Spielordner, "mods");

        public async Task Pruefen()
        {
            if (laeuft)
                return;
            var spiel = app.Spielordner;
            if (spiel == null || !Directory.Exists(Mods))
            {
                bericht = null;
                inhalt.Children.Clear();
                ausgleich.Visibility = Visibility.Collapsed;
                stand.Text =
                    spiel == null
                        ? T.X("Zeig der Zentrale zuerst deinen Spielordner.", "First show the hub your game folder.")
                        : T.X("In diesem Spiel gibt es noch keinen Ordner für Mods.", "This game has no folder for mods yet.");
                return;
            }
            laeuft = true;
            pruefen.IsEnabled = false;
            var d = Dispatcher;
            string fehler = null;
            Konfliktbericht b = null;
            var mods = Mods;
            try
            {
                b = await Task.Run(() =>
                {
                    using (var q = Quelle.Oeffnen(true, spiel))
                        return Konflikte.Pruefe(
                            Modbestand.Lies(mods, t =>
                                d.BeginInvoke(new Action(() => stand.Text = T.X("Ich lese ", "Reading ") + t + " ..."))
                            ),
                            new Spieldaten(q)
                        );
                });
            }
            catch (Exception e)
            {
                fehler = e.Message;
            }
            laeuft = false;
            pruefen.IsEnabled = true;
            geprueft = spiel;
            bericht = b;
            if (fehler != null)
            {
                inhalt.Children.Clear();
                stand.Text = fehler;
                app.Meldung(fehler, true);
                return;
            }
            await Dispatcher.InvokeAsync(Zeigen, System.Windows.Threading.DispatcherPriority.Background);
        }

        async Task AusgleichBauen()
        {
            if (bericht == null || laeuft)
                return;
            laeuft = true;
            var b = bericht;
            var spiel = app.Spielordner;
            var mods = Mods;
            int n = 0;
            string fehler = null;
            try
            {
                n = await Task.Run(() =>
                {
                    using (var q = Quelle.Oeffnen(true, spiel))
                        return Ausgleich.Baue(mods, b.Mods, new Spieldaten(q));
                });
            }
            catch (Exception e)
            {
                fehler = e.Message;
            }
            laeuft = false;
            if (fehler != null)
            {
                app.Meldung(fehler, true);
                return;
            }
            app.Meldung(
                n == 0
                    ? T.X(
                        "Es gibt nichts mehr zu vereinen. Der Ausgleich-Mod ist entfernt.",
                        "There is nothing left to combine. The balance mod has been removed."
                    )
                    : T.X(
                        "Der Ausgleich-Mod liegt im Spiel und wirkt ab dem nächsten Start.",
                        "The balance mod is in the game and takes effect the next time you start it."
                    )
            );
            await Pruefen();
        }

        void Zeigen()
        {
            inhalt.Children.Clear();
            if (bericht == null)
                return;
            var k = bericht.Konflikte;
            int schwer = k.Count(x => x.Gewicht == Gewicht.Schwer),
                mittel = k.Count(x => x.Gewicht == Gewicht.Mittel),
                leicht = k.Count - schwer - mittel;
            int an = bericht.Mods.Count(m => m.An);
            stand.Text =
                an
                + T.X(an == 1 ? " Mod ist an. " : " Mods sind an. ", an == 1 ? " mod is on. " : " mods are on. ")
                + (
                    schwer + mittel == 0
                        ? T.X("Keine Konflikte.", "No conflicts.")
                        : string.Join(
                            ", ",
                            new[]
                            {
                                schwer > 0
                                    ? schwer
                                        + T.X(
                                            "-mal vertragen sie sich nicht",
                                            schwer == 1 ? " time they do not work together" : " times they do not work together"
                                        )
                                    : null,
                                mittel > 0
                                    ? mittel + T.X("-mal gilt nur einer", mittel == 1 ? " time only one counts" : " times only one counts")
                                    : null,
                            }.Where(x => x != null)
                        ) + "."
                )
                + (
                    leicht > 0
                        ? " "
                            + leicht
                            + T.X(
                                leicht == 1 ? " Überschneidung ist harmlos." : " Überschneidungen sind harmlos.",
                                leicht == 1 ? " overlap is harmless." : " overlaps are harmless."
                            )
                        : ""
                );
            bool noetig = bericht.AusgleichVeraltet || bericht.Vereinbar > 0 && !bericht.Mods.Any(m => m.An && Ausgleich.Ist(m));
            ausgleich.Visibility = noetig ? Visibility.Visible : Visibility.Collapsed;
            ausgleich.Content = bericht.AusgleichVeraltet
                ? T.X("Ausgleich-Mod neu bauen", "Rebuild the balance mod")
                : T.X("Änderungen vereinen (Ausgleich-Mod bauen)", "Combine the changes (build a balance mod)");
            System.Windows.Automation.AutomationProperties.SetName(ausgleich, (string)ausgleich.Content);
            bool ruhig = schwer + mittel == 0 && !bericht.AusgleichVeraltet;
            var rat = PackerBau.Stapel(
                PackerBau.T1(ruhig ? T.X("Alles in Ordnung", "All fine") : T.X("Das kannst du tun", "What you can do"), "Zwischentitel")
            );
            foreach (var t in bericht.Rat)
                rat.Children.Add(PackerBau.Zeile(ruhig ? "✓" : "→", ruhig ? "Gut" : "Tuerkis", t));
            inhalt.Children.Add(PackerBau.Karte(rat));
            foreach (
                var g in k.Where(x => harmlos.IsChecked == true || x.Gewicht != Gewicht.Harmlos)
                    .GroupBy(x => x.Bereich)
                    .OrderBy(g => g.Min(x => x.Gewicht))
                    .ThenBy(g => g.Key, StringComparer.CurrentCulture)
            )
            {
                var titel = PackerBau.T1(g.Key + " (" + g.Count() + ")", "Zwischentitel");
                titel.Margin = new Thickness(0, 10, 0, 6);
                inhalt.Children.Add(titel);
                foreach (var x in g.Take(Hoechstens))
                    inhalt.Children.Add(KonfliktKarte(x));
                if (g.Count() > Hoechstens)
                    inhalt.Children.Add(
                        PackerBau.T1(
                            T.X("... und ", "... and ")
                                + (g.Count() - Hoechstens)
                                + T.X(" weitere in diesem Bereich.", " more in this area."),
                            "LeiserText",
                            10
                        )
                    );
            }
            if (bericht.Hinweise.Count > 0)
            {
                var h = PackerBau.Stapel(PackerBau.T1(T.X("Nicht lesbar", "Not readable"), "Zwischentitel"));
                foreach (var t in bericht.Hinweise.Take(20))
                    h.Children.Add(PackerBau.Zeile("!", "Warnung", t));
                inhalt.Children.Add(PackerBau.Karte(h));
            }
        }

        static UIElement KonfliktKarte(Konflikt x)
        {
            var farbe =
                x.Gewicht == Gewicht.Schwer ? "Rot"
                : x.Gewicht == Gewicht.Mittel ? "Warnung"
                : "Gut";
            var s = new StackPanel();
            var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var marke = new TextBlock
            {
                Text = x.Kurz,
                FontSize = 13,
                Foreground = PackerBau.F(x.Gewicht == Gewicht.Schwer ? "Warnung" : farbe),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
            };
            DockPanel.SetDock(marke, Dock.Right);
            kopf.Children.Add(marke);
            var was = PackerBau.T1(x.Was);
            was.FontWeight = FontWeights.SemiBold;
            kopf.Children.Add(was);
            s.Children.Add(kopf);
            foreach (var m in x.Mods)
                s.Children.Add(
                    PackerBau.Zeile(
                        m.Mod == x.Sieger ? "✓" : "·",
                        m.Mod == x.Sieger ? "Gut" : "Leise",
                        m.Mod.Name
                            + ": "
                            + m.Was
                            + (m.Mod == x.Sieger && x.Gewicht != Gewicht.Harmlos ? T.X("  (gilt)", "  (counts)") : ""),
                        m.Mod == x.Sieger || x.Sieger == null ? "Schrift" : "Leise"
                    )
                );
            var f = PackerBau.T1(x.Folge, "LeiserText");
            f.Margin = new Thickness(0, 6, 0, 0);
            s.Children.Add(f);
            return new Border
            {
                Background = PackerBau.F("Flaeche"),
                BorderBrush = PackerBau.F(farbe),
                BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(16, 10, 16, 12),
                Margin = new Thickness(0, 0, 0, 8),
                Child = s,
            };
        }
    }
}
