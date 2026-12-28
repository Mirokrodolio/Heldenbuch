using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Karte;

namespace Ancaria.Zentrale
{
    public sealed class HandykarteSeite : ISeite
    {
        public string Id => "handykarte";
        public int Reihenfolge => 80;
        public string Titel => T.X("Handykarte", "Phone map");
        public string Untertitel =>
            T.X("Zeigt live auf dem Handy, wo dein Held gerade ist.", "Shows live on your phone where your hero is.");

        IApp app;
        KartenServer server;
        bool startet;
        Button knopf,
            kopieren,
            ansehen,
            zuMods;
        WrapPanel netze;
        Heimnetz.Adresse netz;
        TextBlock grund,
            adresse,
            standSpiel,
            standHandy,
            modText,
            netzText,
            vpnText;
        Border code,
            stand,
            modHinweis;
        StackPanel netzwahl,
            rechts,
            leer;

        Brush P(string n) => (Brush)app.Fenster.FindResource(n);

        TextBlock Text(string t, string stil = "Text", double unten = 0) =>
            new TextBlock
            {
                Text = t,
                Style = (Style)app.Fenster.FindResource(stil),
                Margin = new Thickness(0, 0, 0, stil == "Zwischentitel" ? 10 : unten),
            };

        Border Kasten(UIElement inhalt, double unten = 14) =>
            new Border
            {
                Child = inhalt,
                Background = P("Flaeche"),
                BorderBrush = P("Linie"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(20, 16, 20, 18),
                Margin = new Thickness(0, 0, 0, unten),
            };

        public FrameworkElement Erzeugen(IApp a)
        {
            app = a;
            var links = new StackPanel();
            var schritte = new StackPanel();
            schritte.Children.Add(Text(T.X("So geht es", "How it works"), "Zwischentitel"));
            Schritt(
                schritte,
                "1",
                T.X("Schalte den Mod „Handykarte“ ein und starte das Spiel.", "Switch on the mod “Phone map” and start the game.")
            );
            Schritt(
                schritte,
                "2",
                T.X(
                    "Starte hier die Karte. Dein Handy muss im selben WLAN sein wie dieser PC.",
                    "Start the map here. Your phone must be in the same Wi-Fi as this PC."
                )
            );
            Schritt(
                schritte,
                "3",
                T.X("Öffne die Kamera am Handy und halte sie auf den Code.", "Open the camera on your phone and point it at the code.")
            );
            knopf = new Button
            {
                Style = (Style)app.Fenster.FindResource("Hauptknopf"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 12, 0, 0),
                Padding = new Thickness(26, 12, 26, 12),
                FontSize = 17,
            };
            knopf.Click += (s, e) =>
            {
                if (server == null)
                    Starte();
                else
                    Beende();
            };
            schritte.Children.Add(knopf);
            links.Children.Add(Kasten(schritte));

            var modInhalt = new StackPanel();
            modText = Text("", "Text", 10);
            modInhalt.Children.Add(modText);
            zuMods = new Button { Content = T.X("Zu den Mods", "Go to the mods"), HorizontalAlignment = HorizontalAlignment.Left };
            zuMods.Click += (s, e) => app.Zeige("mods");
            modInhalt.Children.Add(zuMods);
            modHinweis = Kasten(modInhalt);
            modHinweis.BorderBrush = P("Warnung");
            links.Children.Add(modHinweis);

            var wand = new StackPanel();
            wand.Children.Add(Text(T.X("Beim ersten Mal fragt Windows nach", "Windows asks the first time"), "Zwischentitel"));
            wand.Children.Add(
                Text(
                    T.X(
                        "Es erscheint ein Fenster der Windows-Firewall. Erlaube den Zugriff für private Netzwerke, sonst kommt dein Handy nicht durch. Erlaube ihn nur in deinem eigenen WLAN zu Hause.",
                        "A Windows Firewall window appears. Allow access for private networks, otherwise your phone cannot get through. Only allow it in your own Wi-Fi at home."
                    ),
                    "LeiserText",
                    10
                )
            );
            wand.Children.Add(
                Text(
                    T.X(
                        "Die Karte ist nur in deinem Heimnetz zu sehen, und nur mit dem Schlüssel in der Adresse. Er ist bei jedem Start neu. Es geht nichts ins Internet, und das Handy kann im Spiel nichts verändern.",
                        "The map can only be seen in your home network, and only with the key in the address. The key is new every time. Nothing goes to the internet, and the phone cannot change anything in the game."
                    ),
                    "LeiserText"
                )
            );
            vpnText = Text(
                T.X(
                    "Auf diesem PC läuft gerade ein VPN. Findet dein Handy die Karte nicht, erlaube im VPN-Programm den Zugriff auf das lokale Netz oder schalte es kurz aus.",
                    "A VPN is running on this PC. If your phone cannot find the map, allow access to the local network in the VPN program or switch it off for a while."
                )
            );
            vpnText.Foreground = P("Warnung");
            vpnText.Margin = new Thickness(0, 10, 0, 0);
            wand.Children.Add(vpnText);
            links.Children.Add(Kasten(wand));

            netzwahl = new StackPanel();
            netzText = Text(
                T.X(
                    "Dieser PC hat mehrere Netzwerke. Klappt es nicht, nimm ein anderes:",
                    "This PC has several networks. If it does not work, choose another one:"
                ),
                "LeiserText",
                6
            );
            netze = new WrapPanel();
            netzwahl.Children.Add(netzText);
            netzwahl.Children.Add(netze);
            links.Children.Add(netzwahl);

            code = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 16),
            };
            adresse = new TextBlock
            {
                FontFamily = new FontFamily("Consolas"),
                FontSize = 15,
                Foreground = P("Schrift"),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12),
            };
            kopieren = new Button { Content = T.X("Adresse kopieren", "Copy the address"), Margin = new Thickness(0, 0, 8, 8) };
            kopieren.Click += (s, e) => Kopiere();
            ansehen = new Button
            {
                Content = T.X("Hier im Browser ansehen", "Look at it in the browser here"),
                Margin = new Thickness(0, 0, 0, 8),
            };
            ansehen.Click += (s, e) =>
            {
                if (server != null)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(server.Adresse) { UseShellExecute = true });
            };
            var reihe = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
            reihe.Children.Add(kopieren);
            reihe.Children.Add(ansehen);
            rechts = new StackPanel();
            rechts.Children.Add(code);
            rechts.Children.Add(adresse);
            rechts.Children.Add(reihe);
            standSpiel = Text("", "Text", 4);
            standHandy = Text("");
            var st = new StackPanel();
            st.Children.Add(standSpiel);
            st.Children.Add(standHandy);
            stand = new Border
            {
                Child = st,
                BorderBrush = P("Linie"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 12, 0, 0),
                Margin = new Thickness(0, 10, 0, 0),
            };
            rechts.Children.Add(stand);
            leer = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var l1 = Text(T.X("Die Karte ist aus", "The map is off"), "Zwischentitel");
            l1.TextAlignment = TextAlignment.Center;
            grund = Text("", "LeiserText");
            grund.TextAlignment = TextAlignment.Center;
            leer.Children.Add(l1);
            leer.Children.Add(grund);
            var platz = new Grid();
            platz.Children.Add(leer);
            platz.Children.Add(rechts);
            var tafel = Kasten(platz, 0);
            tafel.VerticalAlignment = VerticalAlignment.Top;
            tafel.MinHeight = 330;

            var gitter = new Grid();
            gitter.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            gitter.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            gitter.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 330 });
            Grid.SetColumn(tafel, 2);
            gitter.Children.Add(links);
            gitter.Children.Add(tafel);
            var alles = new StackPanel { Margin = new Thickness(0, 0, 12, 12) };
            alles.Children.Add(Text(T.X("Karte auf dem Handy", "Map on your phone"), "Titel"));
            alles.Children.Add(
                Text(
                    T.X(
                        "Leg dein Handy neben die Tastatur: Es zeigt die Weltkarte, deinen Helden, Leben, Portale und laufende Aufträge.",
                        "Put your phone next to the keyboard: it shows the world map, your hero, health, portals and running quests."
                    ),
                    "LeiserText",
                    18
                )
            );
            alles.Children.Add(gitter);

            app.SpielordnerGeaendert += () =>
            {
                fehler = null;
                Beende();
                Zeige();
            };
            app.Fenster.Closed += (s, e) => Beende();
            app.Fenster.Activated += (s, e) =>
            {
                if (server == null)
                {
                    Netze();
                    Zeige();
                }
            };
            Netze();
            Zeige();
            return new ScrollViewer
            {
                Content = alles,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            };
        }

        void Schritt(Panel p, string nr, string text)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var kreis = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                BorderBrush = P("Tuerkis"),
                BorderThickness = new Thickness(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock
                {
                    Text = nr,
                    Foreground = P("Schrift"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            var t = Text(text);
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            g.Children.Add(kreis);
            g.Children.Add(t);
            p.Children.Add(g);
        }

        void Netze()
        {
            var l = Heimnetz.Adressen();
            netz = l.FirstOrDefault(x => netz != null && x.Ip.Equals(netz.Ip)) ?? l.FirstOrDefault();
            netze.Children.Clear();
            foreach (var x in l)
            {
                var k = new Button
                {
                    Content = x.Name + "  " + x.Ip,
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = new Thickness(14, 7, 14, 7),
                    Tag = x,
                };
                k.Click += (o, e) =>
                {
                    netz = x;
                    Netzfarben();
                };
                netze.Children.Add(k);
            }
            Netzfarben();
            vpnText.Visibility = Heimnetz.VpnAktiv() ? Visibility.Visible : Visibility.Collapsed;
            netzwahl.Visibility = l.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        }

        void Netzfarben()
        {
            foreach (Button k in netze.Children)
            {
                k.BorderBrush = P(k.Tag == netz ? "Tuerkis" : "Linie");
                k.Background = P(k.Tag == netz ? "Linie" : "Tief");
            }
        }

        async void Starte()
        {
            if (startet)
                return;
            fehler = null;
            if (app.Spielordner == null)
            {
                Fehler(T.X("Wähle zuerst deinen Spielordner aus.", "Choose your game folder first."));
                return;
            }

            bool nurHier = Environment.GetEnvironmentVariable("ANCARIA_KARTE_NUR_HIER") == "1";
            if (!nurHier && netz == null)
                Netze();
            var ip = nurHier ? IPAddress.Loopback : netz?.Ip;
            if (ip == null)
            {
                Fehler(T.X("Dieser PC ist gerade mit keinem Heimnetz verbunden.", "This PC is not connected to a home network right now."));
                return;
            }
            var s = new KartenServer(app.Spielordner, ip);
            startet = true;
            knopf.IsEnabled = false;
            knopf.Content = T.X("Startet …", "Starting …");
            try
            {
                await Task.Run(() => s.Starte());
                server = s;
                s.Gewechselt += () => app.Fenster.Dispatcher.BeginInvoke(new Action(Stand));
            }
            catch (Exception e)
            {
                s.Dispose();
                Fehler(T.X("Die Karte ließ sich nicht starten: ", "The map could not be started: ") + e.Message);
            }
            finally
            {
                startet = false;
                knopf.IsEnabled = true;
            }
            if (server != null && !app.Fenster.IsLoaded)
                Beende();
            Zeige();
        }

        string fehler;

        void Fehler(string text)
        {
            fehler = text;
            app.Meldung(text, true);
            Zeige();
        }

        void Beende()
        {
            var s = server;
            server = null;
            if (s == null)
                return;
            s.Dispose();
            Zeige();
        }

        void Kopiere()
        {
            if (server == null)
                return;
            try
            {
                Clipboard.SetText(server.Adresse);
                app.Meldung(T.X("Adresse kopiert.", "Address copied."));
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                app.Meldung(
                    T.X("Die Zwischenablage ist gerade belegt. Versuch es noch einmal.", "The clipboard is busy. Try again."),
                    true
                );
            }
        }

        void Zeige()
        {
            bool an = server != null;
            knopf.Content = an ? T.X("Karte beenden", "Stop the map") : T.X("Karte starten", "Start the map");
            netze.IsEnabled = !an;
            rechts.Visibility = an ? Visibility.Visible : Visibility.Collapsed;
            leer.Visibility = an ? Visibility.Collapsed : Visibility.Visible;
            if (an)
            {
                code.Child = Male(QrCode.Erzeuge(server.Adresse), 236);
                adresse.Text = server.Adresse;
            }
            else
                code.Child = null;
            grund.Text = fehler
                ?? T.X(
                    "Sobald du sie startest, erscheint hier der Code für dein Handy.",
                    "As soon as you start it, the code for your phone appears here."
                );
            grund.Foreground = P(fehler == null ? "Leise" : "Warnung");
            string mod = app.Spielordner == null ? null : System.IO.Path.Combine(app.Spielordner, "mods", "ancaria-handykarte", "mod.lua");
            modHinweis.Visibility = mod == null || File.Exists(mod) ? Visibility.Collapsed : Visibility.Visible;
            modText.Text = T.X(
                "Der Mod „Handykarte“ ist in deinem Spielordner noch nicht vorhanden. Ohne ihn erfährt die Karte nicht, wo dein Held ist.",
                "The mod “Phone map” is not in your game folder yet. Without it the map does not know where your hero is."
            );
            Stand();
        }

        void Stand()
        {
            if (server == null)
                return;
            string held = server.Held;
            int n = server.Handys;
            standSpiel.Text =
                held != null ? T.X("Spiel verbunden: ", "Game connected: ") + held
                : server.SpielVerbunden ? T.X("Spiel verbunden, noch kein Held geladen.", "Game connected, no hero loaded yet.")
                : T.X("Warte auf das Spiel …", "Waiting for the game …");
            standSpiel.Foreground = P(held != null ? "Gut" : "Leise");
            standHandy.Text =
                n == 0 ? T.X("Noch kein Handy verbunden.", "No phone connected yet.")
                : n == 1 ? T.X("1 Gerät zeigt die Karte.", "1 device shows the map.")
                : n + T.X(" Geräte zeigen die Karte.", " devices show the map.");
            standHandy.Foreground = P(n > 0 ? "Gut" : "Leise");
        }

        static UIElement Male(bool[,] q, double kante)
        {
            int n = q.GetLength(0);
            double f = kante / (n + 8);
            var g = new GeometryGroup { FillRule = FillRule.Nonzero };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                if (!q[x, y])
                    continue;
                int von = x;
                while (x + 1 < n && q[x + 1, y])
                    x++;
                g.Children.Add(new RectangleGeometry(new Rect((von + 4) * f, (y + 4) * f, (x - von + 1) * f + .15, f + .15)));
            }
            g.Freeze();
            var c = new Canvas { Width = kante, Height = kante };
            c.Children.Add(new System.Windows.Shapes.Path { Data = g, Fill = Brushes.Black });
            return c;
        }
    }
}
