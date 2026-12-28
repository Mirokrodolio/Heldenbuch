using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Ancaria.Kern;
using Ancaria.Kern.Installer;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale.Seiten
{
    public sealed class StartSeite : ISeite
    {
        public string Id => "start";
        public int Reihenfolge => 0;
        public string Titel => T.X("Spielen", "Play");
        public string Untertitel =>
            T.X(
                "Such dir aus, wie du spielen willst. Vor jedem Start werden deine Spielstände gesichert.",
                "Choose how you want to play. Your saves are backed up before every start."
            );

        public FrameworkElement Erzeugen(IApp app) => new StartAnsicht((IAppMehr)app);
    }

    public sealed class StartAnsicht : Grid
    {
        readonly IAppMehr app;
        readonly StackPanel kopf = new StackPanel(),
            updates = new StackPanel();
        readonly Kartenreihe karten = new Kartenreihe { ErsteBreiter = 1.35 };
        readonly Kartenreihe kacheln = new Kartenreihe
        {
            Hoehe = 66,
            Mindestbreite = 140,
            Luecke = 14,
        };
        readonly ScrollViewer rolle;
        bool arbeitet,
            zaehlen = true;
        int gesichert = -1;
        string grosser;
        Sicherungen.Offen offen;
        readonly List<TextBlock> saetze = new List<TextBlock>();

        public StartAnsicht(IAppMehr app)
        {
            this.app = app;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Children.Add(Bau.Stapel(kopf, updates));
            rolle = Bau.Rollen(karten, 8);
            SetRow(rolle, 1);
            Children.Add(rolle);
            kacheln.Margin = new Thickness(0, 14, 8, 0);
            SetRow(kacheln, 2);
            Children.Add(kacheln);
            rolle.SizeChanged += (o, e) => Hoehe();
            app.SpielordnerGeaendert += () =>
            {
                gesichert = -1;
                grosser = null;
                offen = null;
                zaehlen = true;
                Neu();
            };
            app.InfoGeaendert += () =>
            {
                zaehlen = true;
                Neu();
            };
            bool erstes = true;
            Loaded += (o, e) =>
            {
                if (!erstes)
                {
                    zaehlen = true;
                    Neu();
                }
                erstes = false;
                Modwacht.Geaendert -= UpdateZeile;
                Modwacht.Geaendert += UpdateZeile;
                UpdateZeile();
                Modwacht.Anfangen(app);
            };
            Unloaded += (o, e) => Modwacht.Geaendert -= UpdateZeile;
            app.SpielordnerGeaendert += () =>
            {
                if (IsLoaded)
                    Modwacht.Anfangen(app);
            };
            app.InfoGeaendert += () =>
            {
                if (IsLoaded && app.Info?.Laeuft == false)
                    _ = Modwacht.Automatisch(app);
            };
            Neu();
        }

        void Hoehe()
        {
            double v = rolle.ActualHeight;
            if (v < 50)
                return;
            int n = karten.Children.Count;
            karten.Mindestbreite = n == 5 ? 172 : 205;
            karten.ErsteBreiter = n == 5 ? 1.12 : 1.35;
            int s = Math.Max(1, (int)((rolle.ActualWidth - 8 + karten.Luecke) / (karten.Mindestbreite + karten.Luecke)));
            bool eng = n > s;
            double h = !eng ? Math.Max(300, Math.Min(v - 2, 900)) : Math.Max(236, Math.Min((v - karten.Luecke) / 2 - 2, 420));
            foreach (var x in saetze)
                x.Visibility = eng ? Visibility.Collapsed : Visibility.Visible;
            if (Math.Abs(h - karten.Hoehe) > 0.5)
                karten.Hoehe = h;
            karten.InvalidateMeasure();
        }

        void Neu()
        {
            kopf.Children.Clear();
            karten.Children.Clear();
            saetze.Clear();
            kacheln.Children.Clear();
            var i = app.Info;
            List<ModInfo> da = new List<ModInfo>();
            GearZustand z = null;
            HinweisFehler kaputt = null;
            if (i != null)
            {
                da = ModListe.VomSpiel(i.Ordner);
                try
                {
                    z = GearZustand.Lesen(i.Ordner);
                }
                catch (HinweisFehler e)
                {
                    kaputt = e;
                }
            }

            var lage = Bau.Umbruch();
            void C(string t, string f = "Leise", string p = null, string h = null)
            {
                var c = Bau.Chip(t, f, p);
                c.Margin = new Thickness(0, 0, 8, 6);
                if (h != null)
                    c.Mit(h);
                lage.Children.Add(c);
            }
            if (i == null)
                C(T.X("Sacred Gold nicht gefunden", "Sacred Gold not found"), "Warnung", "Warnung");
            else
            {
                C(
                    i.Laeuft ? T.X("Das Spiel läuft gerade", "The game is running") : T.X("Bereit", "Ready"),
                    "Schrift",
                    i.Laeuft ? "Tuerkis" : "Gut"
                );
                C("Sacred Gold " + i.Version + ", " + i.SpracheText, "Leise", null, i.Ordner);
                C(
                    i.Bild != null ? "SacredBild " + i.Bild : T.X("SacredBild fehlt", "SacredBild is missing"),
                    i.Bild != null ? "Leise" : "Warnung",
                    null,
                    T.X(
                        "SacredBild sorgt für hohe Auflösung und einen ruhigen Lauf.",
                        "SacredBild brings high resolution and a smooth game."
                    )
                );
                C(
                    i.Gear != null ? "Sacred Gear " + i.Gear : T.X("Sacred Gear fehlt", "Sacred Gear is missing"),
                    i.Gear != null ? "Leise" : "Warnung",
                    null,
                    T.X("Sacred Gear lädt die Mods.", "Sacred Gear loads the mods.")
                );
                if (grosser != null)
                    C(
                        T.X("Ungewöhnlich großer Spielstand: ", "Unusually large save: ") + new StandInfo { Datei = grosser }.Titel,
                        "Warnung",
                        "Warnung",
                        T.X("Mehr dazu auf der Seite Spielstände.", "More about this on the Saves page.")
                    );
            }
            var gut =
                i != null && gesichert >= 0
                    ? Bau.Text(
                        gesichert == 0 ? T.X("Noch keine Sicherung", "No backup yet")
                            : gesichert == 1 ? T.X("1 Sicherung vorhanden", "1 backup available")
                            : gesichert + T.X(" Sicherungen vorhanden", " backups available"),
                        "Text"
                    )
                    : null;
            if (gut != null)
            {
                gut.Foreground = Bau.Farbe(gesichert == 0 ? "Leise" : "Gut");
                gut.FontSize = 14;
            }
            var k = Bau.Kopf(
                T.X("Wie willst du spielen?", "How do you want to play?"),
                null,
                gut == null ? new UIElement[0] : new UIElement[] { gut }
            );
            k.Margin = new Thickness(0, 0, 8, 2);
            kopf.Children.Add(k);
            lage.Margin = new Thickness(0, 0, 0, 10);
            kopf.Children.Add(lage);
            if (i == null)
            {
                OhneSpiel();
            }
            else
            {
                kopf.Children.Add(RettungMeldung.Fuer(app));
                if (offen != null)
                    kopf.Children.Add(
                        Kasten(
                            T.X(
                                "Das letzte Zurückholen wurde unterbrochen. Ein Teil deiner Spielstände ist von damals, ein Teil von jetzt.",
                                "The last restore was interrupted. Some of your saves are from then, some from now."
                            ),
                            T.X("Zu Ende bringen", "Finish it"),
                            ZuEnde
                        )
                    );
                if (kaputt != null)
                    kopf.Children.Add(
                        kaputt is GesperrtFehler
                            ? Kasten(kaputt.Message, T.X("Noch einmal versuchen", "Try again"), Neu)
                            : Kasten(kaputt.Message, T.X("Reparieren", "Repair"), async () =>
                            {
                                if (await ModsAnsicht.Reparieren(app))
                                    Neu();
                            })
                    );
                else if (!i.ModsMoeglich)
                    kopf.Children.Add(
                        Kasten(
                            T.X(
                                "Es fehlt etwas, damit Mods laufen. Das Spiel selbst kannst du trotzdem starten.",
                                "Something is missing for mods to run. You can still start the game itself."
                            ),
                            T.X("Jetzt einbauen", "Install now"),
                            () => ModsAnsicht.GrundlageEinbauen(app)
                        )
                    );
                var aktiv = app.Gemerkt.AktivIn(i.Ordner);
                var alle = Spielweisen.Feste(da).Concat(app.Gemerkt.Spielweisen).ToList();
                if (alle.All(w => w.Id != aktiv))
                    aktiv = null;
                if (aktiv == null && z != null && z.GabEs && z.Angeschaltet(da).Count > 0)
                {
                    var passt = alle.FirstOrDefault(w => Spielweisen.Abweichung(w, da, z) == 0);
                    if (passt != null)
                        aktiv = passt.Id;
                    else
                        karten.Children.Add(
                            Karte(
                                new Spielweise
                                {
                                    Id = "jetzt",
                                    Name = T.X("So wie jetzt", "As it is now"),
                                    Text = T.X(
                                        "Startet mit den Mods, die gerade an sind. Es wird nichts verstellt.",
                                        "Starts with the mods that are on right now. Nothing is changed."
                                    ),
                                    Bild = 4,
                                },
                                da,
                                z,
                                true
                            )
                        );
                }
                foreach (var w in alle.OrderByDescending(w => w.Id == aktiv))
                    karten.Children.Add(Karte(w, da, z, w.Id == aktiv));
            }
            void K(string s, string t, string u, string seite, object mit = null)
            {
                if (!app.HatSeite(seite))
                    return;
                kacheln.Children.Add(Bau.Kachel(s, t, u, () => app.Zeige(seite, mit)));
            }
            K("einfuegen", T.X("Code einfügen", "Paste a code"), T.X("Mods wie dein Freund", "Same mods as your friend"), "mods", "code");
            K("einladen", T.X("Freund einladen", "Invite a friend"), T.X("Zusammen spielen", "Play together"), "einladen");
            K("sicherung", T.X("Spielstände", "Saves"), T.X("Sichern, zurückholen", "Back up and restore"), "sicherung");
            K("schatzkammer", T.X("Schatzkammer", "Treasury"), T.X("Sachen aller Helden", "All heroes' items"), "schatzkammer");
            K("hilfe", T.X("Hilfe bei Fehlern", "Help with problems"), T.X("Prüfen und Bericht", "Check and report"), "hilfe");
            Hoehe();
            if (i != null && zaehlen && !arbeitet)
            {
                zaehlen = false;
                Zaehlen(i.Ordner);
            }
        }

        void UpdateZeile()
        {
            updates.Children.Clear();
            if (app.Info == null)
                return;
            if (Modwacht.Lauf != null && !Modwacht.Lauf.Fragt)
            {
                var b = Einbauhilfe.Balken();
                b.Margin = new Thickness(0, 0, 8, 12);
                updates.Children.Add(b);
                return;
            }
            var offen = Modwacht.Offen;
            bool sacra = Modwacht.Sacra.Update;
            if (offen.Count == 0 && !sacra && Modwacht.Nachricht == null)
                return;
            var z = new DockPanel { Margin = new Thickness(0, 0, 8, 10) };
            var r = Bau.Zeile();
            void K(string t, Action tu, string h, bool an = true)
            {
                var b = Bau.Knopf(t, tu, h, null, "Flachknopf");
                b.Padding = new Thickness(10, 3, 10, 4);
                b.IsEnabled = an;
                r.Children.Add(b);
            }
            if (offen.Count == 0 && !sacra)
            {
                K(T.X("Ansehen", "Show"), () => app.Zeige("mods", "da"), T.X("Zeigt deine Mods.", "Shows your mods."));
                K(
                    T.X("Gut", "OK"),
                    () =>
                    {
                        Modwacht.Nachricht = null;
                        UpdateZeile();
                    },
                    T.X("Blendet diese Zeile aus.", "Hides this line.")
                );
            }
            else
            {
                K(T.X("Ansehen", "Show"), () => app.Zeige("mods", "updates"), T.X("Zeigt, was sich ändert.", "Shows what changes."));
                if (offen.Any(n => n.Sperre == null))
                    K(
                        T.X("Alle einbauen", "Install all"),
                        () => _ = Einbauhilfe.AlleUpdates(app),
                        T.X(
                            "Baut alle Updates ein. Deine Spielstände werden vorher gesichert.",
                            "Installs all updates. Your saves are backed up first."
                        ),
                        !app.Info.Laeuft
                    );
            }
            DockPanel.SetDock(r, Dock.Right);
            z.Children.Add(r);
            var s = Bau.Symbol("holen", 17, Bau.Farbe("Gold"));
            s.Margin = new Thickness(2, 0, 10, 0);
            DockPanel.SetDock(s, Dock.Left);
            z.Children.Add(s);
            var namen = offen.Select(n => n.Eintrag.Name).Concat(sacra ? new[] { "Sacra Ancaria" } : new string[0]).ToList();
            var t = Bau.Text(
                namen.Count == 0
                    ? Modwacht.Nachricht
                    : (namen.Count == 1 ? T.X("1 Update: ", "1 update: ") : namen.Count + T.X(" Updates: ", " updates: "))
                        + string.Join(", ", namen.Take(4))
                        + (namen.Count > 4 ? T.X(" und mehr", " and more") : ""),
                "LeiserText"
            );
            t.VerticalAlignment = VerticalAlignment.Center;
            t.TextWrapping = TextWrapping.NoWrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            z.Children.Add(t);
            updates.Children.Add(z);
        }

        async void Zaehlen(string o)
        {
            string g = null;
            Sicherungen.Offen u = null;
            var n = await Task.Run(() =>
            {
                try
                {
                    if (!Hauptfenster.OhneBewegung && !Spiel.Laeuft(o))
                        GearZustand.Aufheben(o);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                g = StandInfo.Gross(StandInfo.Alle(o)).FirstOrDefault()?.Datei;
                u = Sicherungen.Unterbrochen(o);
                return Sicherungen.Alle().Count(s => s.Info != null && Dateien.Gleich(s.Info.Spielordner, o));
            });
            if (arbeitet || o != app.Spielordner || n == gesichert && g == grosser && u == null && offen == null)
                return;
            gesichert = n;
            grosser = g;
            offen = u;
            Neu();
        }

        async void ZuEnde()
        {
            var o = app.Spielordner;
            if (await app.Arbeite(T.X("Spielstände werden zurückgeholt …", "Restoring saves …"), () => Sicherungen.ZuEndeBringen(o)))
                app.Meldung(T.X("Fertig. Die Spielstände sind zurückgeholt.", "Done. The saves are restored."));
            zaehlen = true;
            offen = null;
            Neu();
        }

        Border Kasten(string text, string knopf, Action tu)
        {
            var b = Bau.Knopf(knopf, tu);
            b.Margin = new Thickness(16, 0, 0, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Bau.Text(text);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            SetColumn(b, 1);
            g.Children.Add(b);
            var r = Bau.Karte(g, new Thickness(0, 0, 8, 14));
            r.BorderBrush = Bau.Farbe("Warnung");
            r.Padding = new Thickness(16, 10, 12, 10);
            return r;
        }

        void OhneSpiel()
        {
            kopf.Children.Add(
                Kasten(
                    T.X(
                        "Zeig mir, wo Sacred Gold liegt. Danach sind die Spielweisen bereit.",
                        "Show me where Sacred Gold is. After that the play styles are ready."
                    ),
                    T.X("Spielordner suchen", "Find game folder"),
                    app.SpielordnerWaehlen
                )
            );
            foreach (var w in Spielweisen.Feste(new List<ModInfo>()))
                karten.Children.Add(Karte(w, null, null, false));
        }

        FrameworkElement Karte(Spielweise w, List<ModInfo> da, GearZustand z, bool aktiv)
        {
            int nr = w.Bild >= 0 ? w.Bild : 4 + Math.Abs(w.Id.GetHashCode() % 3);
            var g = new Grid { ClipToBounds = true };
            var bild = new Rectangle
            {
                Fill = Bilder.Karte(app.Spielordner, nr),
                RenderTransformOrigin = new Point(0.5, 0.3),
                RenderTransform = new ScaleTransform(1, 1),
            };
            g.Children.Add(bild);
            if (app.Spielordner == null)
            {
                var s = Bau.Symbol(
                    new[] { "start", "sicherung", "sonst", "suche", "mods" }[nr % 5],
                    120,
                    new SolidColorBrush(Color.FromArgb(0x70, 0xF3, 0xD3, 0xA2)),
                    0.8
                );
                s.VerticalAlignment = VerticalAlignment.Top;
                s.Margin = new Thickness(0, 46, 0, 0);
                g.Children.Add(s);
            }
            var v = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            v.GradientStops.Add(new GradientStop(Color.FromArgb(0x70, 3, 14, 14), 0));
            v.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 3, 14, 14), 0.16));
            v.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 3, 14, 14), 0.26));
            v.GradientStops.Add(new GradientStop(Color.FromArgb(0xD8, 3, 14, 14), 0.56));
            v.GradientStops.Add(new GradientStop(Color.FromArgb(0xF7, 3, 14, 14), 0.8));
            g.Children.Add(new Rectangle { Fill = v });
            var titel = Bau.Text(w.Name, "Titel", 5);
            titel.FontSize = aktiv ? 29 : 25;
            titel.TextTrimming = TextTrimming.WordEllipsis;
            titel.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            titel.LineHeight = aktiv ? 34 : 30;
            titel.MaxHeight = titel.LineHeight * 2 + 5;
            titel.Padding = new Thickness(0, 5, 0, 0);
            var satz = Bau.Text(w.Text.Length > 0 ? w.Text : T.X("Deine eigene Zusammenstellung.", "Your own selection."), "Text", 7);
            satz.FontSize = 14.5;
            satz.MaxHeight = 122;
            satz.TextTrimming = TextTrimming.WordEllipsis;
            saetze.Add(satz);
            UIElement stand = null;
            if (da != null && w.Id != "jetzt")
            {
                var fehlt = Spielweisen.Fehlend(w, da).Where(id => !id.StartsWith("ancaria-") || Beilage(id) != null || !w.Fest).ToList();
                int an = Spielweisen.Ziel(w, da).Count,
                    ab = aktiv && z != null ? Spielweisen.Abweichung(w, da, z) : 0;
                var t = aktiv ? T.X("Zuletzt gespielt, ", "Last played, ") : "";
                var l = Bau.Text(t + Anzahl(ab > 0 && z != null ? z.Angeschaltet(da).Count : an), "Text");
                l.FontSize = 13.5;
                l.Foreground = Bau.Farbe(aktiv ? "Gut" : "Leise");
                var st = Bau.Stapel(l);
                stand = st;
                if (ab > 0 && w.Fest)
                {
                    var b = Bau.Knopf(
                        T.X("Angepasst. Zurücksetzen", "Changed by you. Reset"),
                        () => Spielen(w, true, false),
                        T.X(
                            "Schaltet wieder genau die Mods dieser Spielweise ein, ohne das Spiel zu starten.",
                            "Turns on exactly the mods of this play style again without starting the game."
                        ),
                        null,
                        "Flachknopf"
                    );
                    b.Padding = new Thickness(0, 2, 0, 2);
                    b.FontSize = 13;
                    b.HorizontalAlignment = HorizontalAlignment.Left;
                    st.Children.Add(b);
                }
                if (fehlt.Count > 0)
                {
                    var b = Bau.Knopf(
                        fehlt.Count == 1
                            ? T.X("1 Mod fehlt noch", "1 mod is missing")
                            : fehlt.Count + T.X(" Mods fehlen noch", " mods are missing"),
                        () => app.Zeige("mods", "fehlt:" + w.Id),
                        T.X("Zeigt, was fehlt und wie du es bekommst: ", "Shows what is missing and how to get it: ")
                            + string.Join(", ", fehlt.Select(x => ModTexte.Name(x) ?? x)),
                        null,
                        "Flachknopf"
                    );
                    b.Foreground = Bau.Farbe("Warnung");
                    b.Padding = new Thickness(0, 2, 0, 2);
                    b.FontSize = 13.5;
                    b.HorizontalAlignment = HorizontalAlignment.Left;
                    st.Children.Add(b);
                }
            }
            else if (w.Id == "jetzt")
            {
                var l = Bau.Text(Anzahl(z.Angeschaltet(da).Count), "Text");
                l.FontSize = 13.5;
                l.Foreground = Bau.Farbe("Gut");
                stand = l;
            }
            var los = Bau.Knopf(
                T.X("Spielen", "Play"),
                () => Spielen(w, false, true),
                T.X(
                    "Sichert deine Spielstände, stellt die Mods ein und startet Sacred.",
                    "Backs up your saves, sets the mods and starts Sacred."
                ),
                "spielen",
                "Hauptknopf"
            );
            System.Windows.Automation.AutomationProperties.SetName(los, T.X("Spielen: ", "Play: ") + w.Name);
            los.HorizontalAlignment = HorizontalAlignment.Left;
            los.FontSize = 17;
            los.Padding = new Thickness(aktiv ? 30 : 20, 8, aktiv ? 34 : 24, 9);
            los.Margin = new Thickness(0, 13, 0, 0);
            los.IsEnabled = da != null && !app.Info.Laeuft && !arbeitet;
            var u = Bau.Stapel(titel, satz, stand, los);
            u.VerticalAlignment = VerticalAlignment.Bottom;
            u.Margin = new Thickness(18, 0, 16, 18);
            g.Children.Add(u);
            if (!w.Fest && w.Id != "jetzt" && da != null)
            {
                var st = Bau.Knopf(
                    "",
                    () => app.Zeige("mods", "weise:" + w.Id),
                    T.X("Umbenennen, löschen oder als Code verschicken.", "Rename, delete or send as a code."),
                    null
                );
                st.Content = Bau.Symbol("stift", 17);
                System.Windows.Automation.AutomationProperties.SetName(st, T.X("Bearbeiten: ", "Edit: ") + w.Name);
                st.Padding = new Thickness(8);
                st.HorizontalAlignment = HorizontalAlignment.Right;
                st.VerticalAlignment = VerticalAlignment.Top;
                st.Margin = new Thickness(10);
                g.Children.Add(st);
            }
            var r = new Border
            {
                BorderBrush = Bau.Farbe(aktiv ? "Gold" : "Linie"),
                BorderThickness = new Thickness(1),
                Child = g,
                Background = Bau.Farbe("Tief"),
                SnapsToDevicePixels = true,
            }.Mit(satz.Text);
            r.MouseEnter += (o, e) =>
            {
                r.BorderBrush = Bau.Farbe("GoldHell");
                Zoom(bild, 1.045);
            };
            r.MouseLeave += (o, e) =>
            {
                r.BorderBrush = Bau.Farbe(aktiv ? "Gold" : "Linie");
                Zoom(bild, 1);
            };
            return r;
        }

        public static string Anzahl(int n) =>
            n == 0 ? T.X("ohne Mods", "no mods")
            : n == 1 ? T.X("1 Mod", "1 mod")
            : n + T.X(" Mods", " mods");

        static void Zoom(UIElement e, double f)
        {
            if (!SystemParameters.ClientAreaAnimation || Hauptfenster.OhneBewegung)
                return;
            var s = (ScaleTransform)e.RenderTransform;
            var a = new DoubleAnimation(f, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            };
            s.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            s.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        static List<ModInfo> beilage;

        static ModInfo Beilage(string id)
        {
            if (beilage == null)
            {
                var q = ModEinbau.Quelle();
                beilage = q == null ? new List<ModInfo>() : ModListe.Lesen(q).Where(m => !m.Test && !m.Kaputt).ToList();
            }
            return beilage.FirstOrDefault(m => m.Id == id);
        }

        public async void Spielen(Spielweise w, bool genau, bool starten)
        {
            if (arbeitet)
                return;
            var o = app.Spielordner;
            if (o == null)
            {
                app.SpielordnerWaehlen();
                return;
            }
            if (Spiel.Laeuft(o))
            {
                app.Meldung(T.X("Das Spiel läuft schon.", "The game is already running."), true);
                app.SpielNeuLesen();
                return;
            }
            if (!Spiel.Ordner(o))
            {
                app.SpielNeuLesen();
                return;
            }
            arbeitet = true;
            try
            {
                string offenes = null;
                await app.Arbeite(T.X("Einen Moment …", "One moment …"), () =>
                {
                    try
                    {
                        Einbau.VorDemStart(o);
                    }
                    catch (Exception e) when (e is HinweisFehler || e is IOException || e is UnauthorizedAccessException)
                    {
                        offenes = e.Message;
                    }
                });
                if (
                    offenes != null
                    && starten
                    && !app.Frage(
                        T.X("Ein Einbau ist noch nicht fertig", "An installation is not finished yet"),
                        offenes,
                        T.X("Trotzdem spielen", "Play anyway"),
                        T.X("Abbrechen", "Cancel")
                    )
                )
                    return;
                if (app.Info.ModsMoeglich && w.Id != "jetzt")
                    try
                    {
                        GearZustand.Lesen(o);
                    }
                    catch (GesperrtFehler)
                    {
                        throw;
                    }
                    catch (HinweisFehler)
                    {
                        if (!await ModsAnsicht.Reparieren(app))
                            return;
                    }
                var da = ModListe.VomSpiel(o);
                var gear = app.Info.ModsMoeglich;
                var eingebaut = new List<string>();
                if (gear && w.Id != "jetzt" && starten)
                {
                    var fehlt = Spielweisen.Fehlend(w, da);
                    var dabei = fehlt.Select(Beilage).Where(m => m != null).ToList();
                    if (dabei.Any(m => !app.Gemerkt.Abgelehnt.Contains(m.Id)))
                    {
                        int was = app.Auswahl(
                            T.X("Fehlende Mods einbauen?", "Install missing mods?"),
                            T.X("Diese Mods gehören zu „", "These mods belong to “")
                                + w.Name
                                + T.X("“ und liegen der Zentrale bei:\n\n", "” and come with this program:\n\n")
                                + string.Join(", ", dabei.Select(m => m.Anzeigename))
                                + T.X(
                                    "\n\nSie werden in den Ordner mods kopiert. Das lässt sich auf der Seite Mods rückgängig machen.",
                                    "\n\nThey are copied into the mods folder. You can undo this on the Mods page."
                                ),
                            T.X("Abbrechen", "Cancel"),
                            T.X("Ohne sie spielen", "Play without them"),
                            T.X("Einbauen und spielen", "Install and play")
                        );
                        if (was < 1)
                            return;
                        if (was == 2)
                        {
                            if (!await app.Arbeite(T.X("Mods werden eingebaut …", "Installing mods …"), () =>
                                {
                                    var k = Katalog.Laden();
                                    Einbau.Ausfuehren(
                                        o,
                                        Einbau.Planen(o, k, dabei.Select(m => k.Suche(m.Id, Quelle.Beilage)).Where(e => e != null)),
                                        new Ancaria.Kern.Quellen.Holer()
                                    );
                                }))
                                return;
                            da = ModListe.VomSpiel(o);
                            eingebaut.AddRange(dabei.Select(m => m.Id));
                        }
                        else
                        {
                            app.Gemerkt.Abgelehnt = app.Gemerkt.Abgelehnt.Union(dabei.Select(m => m.Id)).ToList();
                            app.Gemerkt.Schreiben();
                        }
                    }
                    else if (
                        !w.Fest
                        && fehlt.Count > 0
                        && dabei.Count == 0
                        && !app.Frage(
                            T.X("Es fehlen Mods", "Some mods are missing"),
                            T.X(
                                "Zu dieser Spielweise gehören Mods, die nicht installiert sind:\n\n",
                                "This play style uses mods that are not installed:\n\n"
                            ) + string.Join(", ", fehlt.Select(x => ModTexte.Name(x) ?? x)),
                            T.X("Trotzdem spielen", "Play anyway"),
                            T.X("Abbrechen", "Cancel")
                        )
                    )
                        return;
                }
                Neu();
                Sicherung s = null;
                Exception f = null;
                await app.Arbeite(T.X("Spielstände werden gesichert …", "Backing up saves …"), () =>
                {
                    try
                    {
                        s = Sicherungen.Anlegen(o, "start", "", w.Name);
                        Sicherungen.Aufraeumen(o);
                    }
                    catch (Exception e)
                    {
                        f = e;
                    }
                });
                if (app.WirdGeschlossen)
                    return;
                if (
                    f != null
                    && !app.Frage(
                        T.X("Die Sicherung hat nicht geklappt", "The backup did not work"),
                        f.Message
                            + "\n\n"
                            + (starten ? T.X("Trotzdem spielen?", "Play anyway?") : T.X("Trotzdem weitermachen?", "Continue anyway?")),
                        T.X("Ja, weiter", "Yes, continue"),
                        T.X("Abbrechen", "Cancel")
                    )
                )
                    return;
                var g = app.Gemerkt;
                if (gear && w.Id != "jetzt")
                {
                    bool ok = await app.Arbeite(T.X("Mods werden eingestellt …", "Setting up mods …"), () =>
                    {
                        if (genau || g.AktivIn(o) != w.Id)
                        {
                            Spielweisen.Umstellen(g, w, o, da);
                            return;
                        }
                        Spielweisen.Aufheben(g, o, da);
                        if (eingebaut.Count > 0)
                        {
                            var y = GearZustand.Lesen(o);
                            var an = y.Angeschaltet(da);
                            an.UnionWith(eingebaut);
                            y.Setzen(da, ModListe.MitBedarf(an, da.Where(x => !x.Kaputt)));
                            y.Schreiben(o);
                        }
                        g.Schreiben();
                    });
                    if (!ok || app.WirdGeschlossen)
                        return;
                }
                if (!starten)
                {
                    app.Meldung(T.X("Fertig. „", "Done. “") + w.Name + T.X("“ ist zurückgesetzt.", "” has been reset."));
                    return;
                }
                Ancaria.Kern.Rettung.Rueckblick.Gestartet(o, w.Name, Spiel.Starten(o));
                app.Meldung(
                    s != null
                        ? T.X("Spielstände gesichert. Sacred startet, viel Spaß!", "Saves backed up. Sacred is starting, have fun!")
                        : T.X("Sacred startet, viel Spaß!", "Sacred is starting, have fun!")
                );
            }
            catch (Exception e)
            {
                app.Hinweis(T.X("Das hat nicht geklappt", "That did not work"), e.Message);
            }
            finally
            {
                arbeitet = false;
                offen = null;
                await Task.Delay(300);
                app.SpielNeuLesen();
            }
        }
    }
}
