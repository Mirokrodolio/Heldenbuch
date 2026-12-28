using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;
using Ancaria.Kern.Werkbank;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class WerkbankAssistent : DockPanel
    {
        readonly IAppMehr app;
        int schritt = 1;
        string ordner,
            ziel,
            netz = "",
            neuDe = "",
            neuEn = "";
        bool ersetzen;
        ModPaket paket;
        Ausgabe fertig;

        public WerkbankAssistent(IAppMehr app, string ordner)
        {
            this.app = app;
            LastChildFill = true;
            Background = Brushes.Transparent;
            WbTeile.Ziehen(this, app, Nimm);
            if (ordner != null && File.Exists(System.IO.Path.Combine(ordner, "mod.lua")))
                Loaded += Erst;
            this.ordner = ordner;
            Neu();
        }

        void Erst(object o, RoutedEventArgs e)
        {
            Loaded -= Erst;
            Nimm(ordner);
        }

        void Nimm(string p)
        {
            ordner = p;
            ersetzen = false;
            fertig = null;
            neuDe = neuEn = "";
            ziel = WerkbankMerkzettel.Lesen().ZielFuer(p);
            Pruefen();
        }

        async void Pruefen()
        {
            var o = ordner;
            var z = ziel;
            var s = app.Spielordner;
            var e = ersetzen;
            ModPaket p = null;
            string h = null;
            if (!await app.Arbeite(T.X("Dein Mod wird geprüft …", "Checking your mod …"), () =>
                {
                    p = Veroeffentlicher.Pruefen(o, z, s, e);
                    h = Veroeffentlicher.Heimat(z);
                }))
            {
                if (schritt == 2 && paket == null)
                    schritt = 1;
                Neu();
                return;
            }
            if (o != ordner)
                return;
            paket = p;
            if (netz == "")
                netz = h ?? "";
            schritt = 2;
            Neu();
        }

        async void Bauen()
        {
            var a = new Auftrag
            {
                Ordner = ordner,
                Ziel = ziel,
                Netz = netz,
                NeuDe = neuDe,
                NeuEn = neuEn,
                Spiel = app.Spielordner,
                Ersetzen = ersetzen,
            };
            Ausgabe r = null;
            if (!await app.Arbeite(T.X("Das Paket wird gebaut …", "Building the package …"), () =>
                {
                    r = Veroeffentlicher.Bauen(a);
                    WerkbankMerkzettel.Lesen().Benutzt(a.Ordner, a.Ziel);
                }))
                return;
            fertig = r;
            schritt = 4;
            Neu();
            app.Meldung(T.X("Fertig gepackt. Hochgeladen wurde nichts.", "Packed. Nothing was uploaded."));
        }

        void Neu()
        {
            Children.Clear();
            var leiste = Leiste();
            SetDock(leiste, Dock.Top);
            Children.Add(leiste);
            var unten = Unten();
            if (unten != null)
            {
                SetDock(unten, Dock.Bottom);
                Children.Add(unten);
            }
            Children.Add(
                Bau.Rollen(
                    schritt == 1 ? Schritt1()
                    : schritt == 2 ? Schritt2()
                    : schritt == 3 ? Schritt3()
                    : Schritt4()
                )
            );
        }

        FrameworkElement Leiste()
        {
            var g = new Grid { Margin = new Thickness(0, 0, 10, 14) };
            var n = new[]
            {
                T.X("Mod aussuchen", "Choose mod"),
                T.X("Prüfen", "Check"),
                T.X("Beschreiben", "Describe"),
                T.X("Hochladen", "Upload"),
            };
            for (int i = 0; i < 4; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition());
                bool jetzt = i + 1 == schritt,
                    war = i + 1 < schritt;
                var kreis = new Grid
                {
                    Width = 26,
                    Height = 26,
                    Margin = new Thickness(0, 0, 9, 0),
                };
                kreis.Children.Add(
                    new Ellipse
                    {
                        Stroke = Bau.Farbe(
                            jetzt ? "Gold"
                            : war ? "Tuerkis"
                            : "Linie"
                        ),
                        StrokeThickness = 1.4,
                        Fill = Bau.Farbe(jetzt ? "Auswahl" : "Tief"),
                    }
                );
                if (war)
                    kreis.Children.Add(Bau.Symbol("haken", 15, Bau.Farbe("Tuerkis"), 2.4));
                else
                    kreis.Children.Add(
                        new TextBlock
                        {
                            Text = (i + 1).ToString(),
                            FontSize = 14,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Foreground = Bau.Farbe(jetzt ? "GoldHell" : "Leise"),
                        }
                    );
                var z = new DockPanel();
                z.Children.Add(kreis);
                z.Children.Add(
                    new TextBlock
                    {
                        Text = n[i],
                        FontSize = 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Bau.Farbe(jetzt ? "Schrift" : "Leise"),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                    }
                );
                Grid.SetColumn(z, i);
                g.Children.Add(z);
            }
            return g;
        }

        FrameworkElement Unten()
        {
            if (schritt == 1)
                return null;
            var d = new DockPanel { Margin = new Thickness(0, 12, 10, 2), LastChildFill = false };
            var z = Bau.Knopf(
                T.X("Zurück", "Back"),
                () =>
                {
                    schritt = schritt == 4 ? 3 : schritt - 1;
                    if (schritt == 3)
                    {
                        ersetzen = true;
                    }
                    Neu();
                },
                null,
                "zurueck"
            );
            d.Children.Add(z);
            Button w =
                schritt == 2
                    ? Bau.Knopf(
                        T.X("Weiter", "Next"),
                        () =>
                        {
                            schritt = 3;
                            Neu();
                        },
                        paket.Geht ? null : T.X("Erst die roten Punkte beheben.", "Fix the red points first."),
                        null,
                        "Hauptknopf"
                    )
                : schritt == 3
                    ? Bau.Knopf(
                        T.X("Paket bauen", "Build the package"),
                        Bauen,
                        T.X(
                            "Schreibt ZIP, Liste und Texte in den Zielordner. Hochgeladen wird nichts.",
                            "Writes the ZIP, the list and the texts into the target folder. Nothing is uploaded."
                        ),
                        "packer",
                        "Hauptknopf"
                    )
                : Bau.Knopf(T.X("Nächster Mod", "Next mod"), () =>
                {
                    schritt = 1;
                    paket = null;
                    fertig = null;
                    ersetzen = false;
                    Neu();
                });
            if (schritt == 2)
                w.IsEnabled = paket.Geht;
            SetDock(w, Dock.Right);
            d.Children.Add(w);
            return d;
        }

        FrameworkElement Schritt1() =>
            Bau.Stapel(
                Bau.Text(
                    T.X("Welchen Mod möchtest du weitergeben?", "Which mod do you want to share?"),
                    "Zwischentitel",
                    new Thickness(0, 0, 0, 4)
                ),
                Bau.Text(
                    T.X(
                        "Du brauchst dafür kein Konto. Die Zentrale prüft und packt nur. Hochladen tust du am Ende selbst.",
                        "You do not need an account for this. This program only checks and packs. You do the uploading yourself at the end."
                    ),
                    "LeiserText",
                    new Thickness(0, 0, 0, 14)
                ),
                WbTeile.Wahl(app, ordner, Nimm)
            );

        FrameworkElement Schritt2()
        {
            var s = new StackPanel();
            s.Children.Add(WbTeile.ModKopf(paket.Mod.Name + (paket.Mod.Kaputt ? "" : "  " + paket.Mod.Version), ordner, () =>
                {
                    schritt = 1;
                    Neu();
                }));
            int rot = paket.Befunde.Count(b => b.Stufe == Stufe.Fehler),
                gelb = paket.Befunde.Count(b => b.Stufe == Stufe.Achtung);
            var satz =
                rot > 0
                    ? (
                        rot == 1
                            ? T.X("Eine Sache musst du noch ändern.", "One thing needs to be changed.")
                            : rot + T.X(" Dinge musst du noch ändern.", " things need to be changed.")
                    )
                : gelb > 0
                    ? (
                        gelb == 1
                            ? T.X("Es geht. Schau dir vorher noch einen Punkt an.", "Good to go. Have a look at one point first.")
                            : T.X("Es geht. Schau dir vorher noch ", "Good to go. Have a look at ")
                                + gelb
                                + T.X(" Punkte an.", " points first.")
                    )
                : T.X("Alles in Ordnung.", "Everything is fine.");
            var oben = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var rechts = Bau.Zeile(
                Bau.Knopf(T.X("Ordner öffnen", "Open folder"), () => app.Oeffnen(ordner), ordner, "ordner"),
                Bau.Knopf(
                    T.X("Noch einmal prüfen", "Check again"),
                    Pruefen,
                    T.X("Nachdem du etwas geändert hast.", "After you have changed something.")
                )
            );
            ((Button)rechts.Children[1]).Margin = new Thickness(10, 0, 0, 0);
            SetDock(rechts, Dock.Right);
            oben.Children.Add(rechts);
            var t = Bau.Text(satz);
            t.FontSize = 17;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, 0, 14, 0);
            t.Foreground = Bau.Farbe(
                rot > 0 ? "Warnung"
                : gelb > 0 ? "GoldHell"
                : "Gut"
            );
            oben.Children.Add(t);
            s.Children.Add(oben);
            var l = new StackPanel();
            int nr = 0;
            foreach (var b in paket.Befunde)
                l.Children.Add(
                    new Border
                    {
                        BorderBrush = Bau.Farbe("Linie"),
                        BorderThickness = new Thickness(0, nr++ == 0 ? 0 : 1, 0, 0),
                        Padding = new Thickness(0, 10, 0, 11),
                        Child = Zeile(b),
                    }
                );
            var k = Bau.Karte(l, new Thickness(0));
            k.Padding = new Thickness(16, 3, 16, 3);
            s.Children.Add(k);
            return s;
        }

        FrameworkElement Zeile(Befund b)
        {
            var farbe =
                b.Stufe == Stufe.Fehler ? "Rot"
                : b.Stufe == Stufe.Achtung ? "Gold"
                : b.Stufe == Stufe.Hinweis ? "Leise"
                : "Gut";
            var d = new DockPanel();
            var z = Bau.Symbol(
                b.Stufe == Stufe.Gut ? "haken"
                    : b.Stufe == Stufe.Fehler ? "weg"
                    : b.Stufe == Stufe.Achtung ? "konflikte"
                    : "hilfe",
                20,
                Bau.Farbe(farbe == "Rot" ? "Warnung" : farbe),
                1.9
            );
            if (b.Stufe == Stufe.Fehler)
                z.Data = Geometry.Parse("M6,6 L18,18 M18,6 L6,18");
            z.VerticalAlignment = VerticalAlignment.Top;
            z.Margin = new Thickness(0, 1, 13, 0);
            AutomationProperties.SetName(
                z,
                b.Stufe == Stufe.Fehler ? T.X("Fehler", "Error")
                    : b.Stufe == Stufe.Achtung ? T.X("Achtung", "Attention")
                    : "OK"
            );
            d.Children.Add(z);
            var s = Bau.Stapel(Bau.Text(b.Titel), b.Rat == null ? null : Bau.Text(b.Rat, "KleinerText"));
            int max = b.Stufe == Stufe.Hinweis ? 3 : 5;
            var st = new StackPanel { Margin = new Thickness(0, 5, 0, 0) };
            void Fuellen(int n)
            {
                st.Children.Clear();
                foreach (var x in b.Stellen.Take(n))
                {
                    var t = new TextBlock
                    {
                        Text = x,
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 13,
                        Foreground = Bau.Farbe("Leise"),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                    };
                    t.ToolTip = x;
                    st.Children.Add(t);
                }
                if (b.Stellen.Count > n)
                {
                    var m = Bau.Knopf(
                        (b.Stellen.Count - n) + T.X(" weitere zeigen", " more"),
                        () => Fuellen(int.MaxValue),
                        null,
                        null,
                        "Flachknopf"
                    );
                    m.HorizontalAlignment = HorizontalAlignment.Left;
                    m.Padding = new Thickness(0, 3, 6, 3);
                    st.Children.Add(m);
                }
            }
            if (b.Stellen.Count > 0)
            {
                Fuellen(max);
                s.Children.Add(st);
            }
            if (b.Art == "version-alt")
            {
                var v = paket.Vorschlag;
                var kn = Bau.Umbruch(
                    Bau.Knopf(
                        T.X("Version ", "Set version ") + v + T.X(" eintragen", ""),
                        () =>
                        {
                            try
                            {
                                ModPruefung.VersionSetzen(ordner, v);
                                app.Meldung(T.X("In mod.lua steht jetzt Version ", "mod.lua now says version ") + v + ".");
                            }
                            catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                            {
                                app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), e.Message);
                            }
                            Pruefen();
                        },
                        T.X("Ändert nur die Zahl in deiner mod.lua.", "Only changes the number in your mod.lua."),
                        "stift"
                    ),
                    paket.Mod.Version == paket.LetzteVersion
                        ? Bau.Knopf(
                            T.X("Noch nicht hochgeladen, neu packen", "Not uploaded yet, pack again"),
                            () =>
                            {
                                ersetzen = true;
                                Pruefen();
                            },
                            T.X(
                                "Ersetzt das Paket dieser Version. Nur richtig, wenn es noch niemand hat.",
                                "Replaces the package of this version. Only right if nobody has it yet."
                            )
                        )
                        : null
                );
                foreach (FrameworkElement x in kn.Children)
                    x.Margin = new Thickness(0, 9, 10, 2);
                s.Children.Add(kn);
            }
            d.Children.Add(s);
            return d;
        }

        FrameworkElement Schritt3()
        {
            bool erste = paket.LetzteVersion == null;
            var s = new StackPanel();
            s.Children.Add(
                Bau.Text(
                    erste
                        ? T.X("Die erste Fassung", "The first version")
                        : T.X("Was ist neu in Version ", "What is new in version ") + paket.Mod.Version + "?",
                    "Zwischentitel",
                    new Thickness(0, 0, 0, 4)
                )
            );
            s.Children.Add(
                Bau.Text(
                    erste
                        ? T.X(
                            "Hier darfst du etwas dazu schreiben, musst aber nicht.",
                            "You may write something here, but you do not have to."
                        )
                        : T.X(
                            "Ein Satz je Zeile. Spieler sehen das vor dem Update. Eine Sprache reicht.",
                            "One sentence per line. Players see this before they update. One language is enough."
                        ),
                    "LeiserText",
                    new Thickness(0, 0, 0, 12)
                )
            );
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            void F(int sp, string n, string w, Action<string> setz)
            {
                var f = WbTeile.Feld(T.X("Was ist neu, ", "What is new, ") + n, w, 4);
                f.TextChanged += (o, e) => setz(f.Text);
                var x = Bau.Stapel(Bau.Text(n, "KleinerText", 5), f);
                Grid.SetColumn(x, sp);
                g.Children.Add(x);
            }
            F(0, "Deutsch", neuDe, x => neuDe = x);
            F(2, "English", neuEn, x => neuEn = x);
            s.Children.Add(g);
            s.Children.Add(
                Bau.Text(
                    T.X("Wo liegt dein Mod im Netz?", "Where is your mod on the internet?"),
                    "Zwischentitel",
                    new Thickness(0, 20, 0, 4)
                )
            );
            s.Children.Add(
                Bau.Text(
                    T.X(
                        "Die Adresse deines GitHub-Repos, zum Beispiel https://github.com/dein-name/sacred-mods. Hast du noch keins, lass das Feld leer. Im nächsten Schritt steht, wie es geht.",
                        "The address of your GitHub repo, for example https://github.com/your-name/sacred-mods. If you do not have one yet, leave this empty. The next step explains how."
                    ),
                    "LeiserText",
                    new Thickness(0, 0, 0, 8)
                )
            );
            var a = WbTeile.Feld(T.X("Adresse des Repos", "Address of the repo"), netz);
            var link = Bau.Text("", "KleinerText", new Thickness(0, 6, 0, 0));
            void L()
            {
                var z = Veroeffentlicher.ListenAdresse(netz);
                link.Text =
                    netz.Trim() == "" ? ""
                    : z == null
                        ? T.X(
                            "Diese Adresse verstehe ich nicht. Sie beginnt mit https:// und zeigt auf dein Repo.",
                            "I do not understand this address. It starts with https:// and points at your repo."
                        )
                    : T.X("Link für Spieler: ", "Link for players: ") + z;
                link.Foreground = Bau.Farbe(netz.Trim() != "" && z == null ? "Warnung" : "Leise");
            }
            a.TextChanged += (o, e) =>
            {
                netz = a.Text;
                L();
            };
            L();
            s.Children.Add(a);
            s.Children.Add(link);
            var zd = new DockPanel { Margin = new Thickness(0, 20, 0, 0) };
            var zb = Bau.Knopf(
                T.X("Ändern", "Change"),
                () =>
                {
                    using (
                        var d = new System.Windows.Forms.FolderBrowserDialog
                        {
                            SelectedPath = Directory.Exists(ziel) ? ziel : "",
                            Description = T.X(
                                "Ordner für die fertigen Dateien. Hast du dein Repo schon auf dem PC, nimm dessen Ordner.",
                                "Folder for the finished files. If you have your repo on this PC, use its folder."
                            ),
                        }
                    )
                        if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                        {
                            ziel = d.SelectedPath;
                            Pruefen();
                        }
                },
                T.X(
                    "Einen anderen Ordner nehmen, zum Beispiel dein Repo auf dem PC. Danach wird neu geprüft.",
                    "Use another folder, for example your repo on this PC. Your mod is then checked again."
                ),
                null,
                "Flachknopf"
            );
            SetDock(zb, Dock.Right);
            zd.Children.Add(zb);
            var zt = Bau.Text(T.X("Fertige Dateien landen in: ", "Finished files go to: ") + ziel, "KleinerText");
            zt.VerticalAlignment = VerticalAlignment.Center;
            zd.Children.Add(zt);
            s.Children.Add(zd);
            return s;
        }

        FrameworkElement Schritt4()
        {
            var r = fertig;
            var s = new StackPanel();
            s.Children.Add(
                Bau.Text(
                    T.X("Fertig gepackt: ", "Packed: ") + r.Paket.Mod.Name + " " + r.Paket.Mod.Version,
                    "Zwischentitel",
                    new Thickness(0, 0, 0, 3)
                )
            );
            s.Children.Add(
                Bau.Text(
                    Dateien.Groesse(r.Groesse)
                        + ", "
                        + (
                            r.Versionen == 1
                                ? T.X("die erste Fassung in deiner Liste.", "the first version in your list.")
                                : r.Versionen
                                    + T.X(
                                        " Fassungen in deiner Liste. Ältere bleiben, damit Spieler zurück können.",
                                        " versions in your list. Older ones stay so that players can go back."
                                    )
                        ),
                    "LeiserText",
                    new Thickness(0, 0, 0, 12)
                )
            );
            if (r.Link != null)
            {
                var d = new DockPanel();
                var b = Bau.Knopf(
                    T.X("Kopieren", "Copy"),
                    () => Kopieren(r.Link, T.X("Der Link ist kopiert.", "The link is copied.")),
                    T.X("Kopiert den Link in die Zwischenablage.", "Copies the link to the clipboard."),
                    "kopieren",
                    "Hauptknopf"
                );
                b.VerticalAlignment = VerticalAlignment.Center;
                b.Margin = new Thickness(16, 0, 0, 0);
                SetDock(b, Dock.Right);
                d.Children.Add(b);
                var t = new TextBox
                {
                    Text = r.Link,
                    IsReadOnly = true,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 14,
                };
                AutomationProperties.SetName(t, T.X("Link für Spieler", "Link for players"));
                d.Children.Add(Bau.Stapel(Bau.Text(T.X("Dein Link für Spieler", "Your link for players"), "Text", 5), t));
                s.Children.Add(WbTeile.Kasten(d, "Gold"));
                s.Children.Add(
                    Bau.Text(
                        T.X(
                            "Er geht, sobald du hochgeladen hast. Spieler fügen ihn in der Ancaria-Zentrale oder im Gear Mod Manager als Quelle ein.",
                            "It works as soon as you have uploaded. Players add it as a source in Ancaria-Zentrale or in the Gear Mod Manager."
                        ),
                        "KleinerText",
                        new Thickness(2, 0, 0, 16)
                    )
                );
            }
            s.Children.Add(Bau.Text(T.X("So lädst du ihn hoch", "How to upload it"), "Zwischentitel", new Thickness(0, 0, 0, 8)));
            int n = 0;
            foreach (var x in Veroeffentlicher.Schritte(r))
            {
                var d = new DockPanel { Margin = new Thickness(0, 0, 0, 9) };
                d.Children.Add(
                    new TextBlock
                    {
                        Text = ++n + ".",
                        Width = 24,
                        FontSize = 15,
                        Foreground = Bau.Farbe("Gold"),
                    }
                );
                d.Children.Add(Bau.Text(x));
                s.Children.Add(d);
            }
            var k = Bau.Umbruch(
                Bau.Knopf(
                    T.X("Ordner mit den Dateien öffnen", "Open the folder with the files"),
                    () => app.Oeffnen(r.Hochladen),
                    r.Hochladen,
                    "ordner"
                ),
                Bau.Knopf(
                    r.Link != null && r.Link.StartsWith("https://raw.githubusercontent.com/")
                        ? T.X("Mein Repo öffnen", "Open my repo")
                        : T.X("GitHub öffnen", "Open GitHub"),
                    () =>
                        app.Oeffnen(
                            r.Link != null && r.Link.StartsWith("https://raw.githubusercontent.com/")
                                ? Regex.Replace(r.Link, @"^https://raw\.githubusercontent\.com/([^/]+/[^/]+)/.*$", "https://github.com/$1")
                                : "https://github.com/new"
                        ),
                    T.X("Öffnet die Seite in deinem Browser.", "Opens the page in your browser."),
                    "link"
                ),
                Bau.Knopf(
                    T.X("Text kopieren (Deutsch)", "Copy text (German)"),
                    () => Kopieren(File.ReadAllText(r.TextDe), T.X("Der deutsche Text ist kopiert.", "The German text is copied.")),
                    T.X(
                        "Fertiger Beitrag für Forum oder Discord, mit Link und Einbau-Hinweis.",
                        "Finished post for a forum or Discord, with link and install note."
                    ),
                    "kopieren"
                ),
                Bau.Knopf(
                    T.X("Text kopieren (Englisch)", "Copy text (English)"),
                    () => Kopieren(File.ReadAllText(r.TextEn), T.X("Der englische Text ist kopiert.", "The English text is copied.")),
                    T.X("Derselbe Beitrag auf Englisch.", "The same post in English."),
                    "kopieren"
                )
            );
            foreach (FrameworkElement x in k.Children)
                x.Margin = new Thickness(0, 0, 10, 10);
            k.Margin = new Thickness(0, 8, 0, 0);
            s.Children.Add(k);
            s.Children.Add(Bau.Text("SHA-256 " + r.Sha256, "KleinerText", new Thickness(0, 6, 0, 0)));
            return s;
        }

        void Kopieren(string t, string ok)
        {
            if (Bau.AblageSetzen(t))
                app.Meldung(ok);
            else
                app.Meldung(
                    T.X(
                        "Die Zwischenablage ist gerade belegt. Versuch es noch einmal.",
                        "The clipboard is busy right now. Please try again."
                    ),
                    true
                );
        }
    }
}
