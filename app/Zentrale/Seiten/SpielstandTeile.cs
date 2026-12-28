using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ancaria.Kern;
using Ancaria.Kern.Spielstand;

namespace Ancaria.Zentrale.Seiten
{
    static class Sp
    {
        static ResourceDictionary stil;
        public static ResourceDictionary Stil =>
            stil
            ?? (
                stil = new ResourceDictionary
                {
                    Source = new Uri("/" + typeof(Sp).Assembly.GetName().Name + ";component/Seiten/SpielstandStil.xaml", UriKind.Relative),
                }
            );

        public static Grid Seite()
        {
            var g = new Grid();
            g.Resources.MergedDictionaries.Add(Stil);
            if (Application.Current?.Resources.Contains(typeof(ScrollBar)) != true)
                g.Resources[typeof(ScrollBar)] = Stil["SpLeiste"];
            return g;
        }

        public static Style S(string n) => (Style)(Stil.Contains(n) ? Stil[n] : Application.Current.FindResource(n));

        public static Brush F(string n) => (Brush)(Stil.Contains(n) ? Stil[n] : Application.Current.FindResource(n));

        public static Brush Guetefarbe(Guete g) =>
            F(
                g == Guete.Set ? "SpSet"
                : g == Guete.Einzelstueck ? "SpEinzel"
                : g == Guete.Selten ? "SpSelten"
                : g == Guete.Magisch ? "SpMagisch"
                : "Schrift"
            );

        public static TextBlock Text(string t, string stil = "Text", double oben = 0, double groesse = 0, Brush farbe = null)
        {
            var b = new TextBlock
            {
                Text = t,
                Style = S(stil),
                Margin = new Thickness(0, oben, 0, 0),
            };
            if (groesse > 0)
                b.FontSize = groesse;
            if (farbe != null)
                b.Foreground = farbe;
            return b;
        }

        public static TextBlock Kurz(string t, double groesse = 15, Brush farbe = null, double oben = 0) =>
            new TextBlock
            {
                Text = t,
                FontSize = groesse,
                Foreground = farbe ?? F("Schrift"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap,
                Margin = new Thickness(0, oben, 0, 0),
            };

        public static StackPanel Stapel(params UIElement[] k)
        {
            var s = new StackPanel();
            foreach (var e in k)
                if (e != null)
                    s.Children.Add(e);
            return s;
        }

        public static Border Schild(string t, Brush farbe) =>
            new Border
            {
                BorderBrush = farbe,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(9, 2, 9, 3),
                Margin = new Thickness(0, 0, 8, 6),
                Child = new TextBlock
                {
                    Text = t,
                    FontSize = 13,
                    Foreground = farbe,
                },
            };

        public static WrapPanel Schilder(params Border[] k)
        {
            var w = new WrapPanel { Margin = new Thickness(0, 8, 0, 4) };
            foreach (var e in k)
                if (e != null)
                    w.Children.Add(e);
            return w;
        }

        public static Button Link(string t, Action tu)
        {
            var b = new Button
            {
                Style = S("SpLink"),
                Content = t,
                Margin = new Thickness(0, 8, 0, 0),
            };
            AutomationProperties.SetName(b, t);
            b.Click += (o, e) => tu();
            return b;
        }

        public static Button Knopf(string t, Action tu, bool haupt = false)
        {
            var b = new Button { Content = t };
            if (haupt)
                b.Style = S("Hauptknopf");
            AutomationProperties.SetName(b, t);
            b.Click += (o, e) => tu();
            return b;
        }

        public static TextBox Suche(string hinweis, Action geaendert)
        {
            var b = new TextBox { Style = S("SpSuche"), Tag = hinweis };
            AutomationProperties.SetName(b, hinweis);
            b.TextChanged += (o, e) => geaendert();
            b.PreviewKeyDown += (o, e) =>
            {
                if (e.Key == Key.Escape && b.Text.Length > 0)
                {
                    b.Clear();
                    e.Handled = true;
                }
            };
            return b;
        }

        public static RadioButton Reiter(string gruppe, string t, object zahl, bool an, Action tu)
        {
            var r = new RadioButton
            {
                Style = S("SpReiter"),
                GroupName = gruppe,
                Content = t,
                Tag = zahl?.ToString(),
                IsChecked = an,
            };
            AutomationProperties.SetName(r, zahl == null ? t : t + " " + zahl);
            r.Checked += (o, e) => tu();
            return r;
        }

        public static Border Rahmen(UIElement innen, Brush rand = null, double oben = 14) =>
            new Border
            {
                BorderBrush = rand ?? F("Linie"),
                Background = F("SpFeld"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(16, 12, 16, 14),
                Margin = new Thickness(0, oben, 0, 0),
                Child = innen,
            };

        public static ScrollViewer Rollen(UIElement innen) =>
            new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = new Border { Padding = new Thickness(0, 0, 14, 8), Child = innen },
                Focusable = false,
            };

        public static Grid Kopf(string titel, string satz, Button rechts)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(Stapel(Text(titel, "Titel"), Text(satz, "LeiserText")));
            if (rechts != null)
            {
                rechts.VerticalAlignment = VerticalAlignment.Top;
                rechts.Margin = new Thickness(18, 4, 0, 0);
                Grid.SetColumn(rechts, 1);
                g.Children.Add(rechts);
            }
            return g;
        }

        public static FrameworkElement Hinweis(string titel, string text, Button knopf = null)
        {
            var s = Stapel(Text(titel, "Zwischentitel"), Text(text, "LeiserText"), knopf);
            if (knopf != null)
            {
                knopf.HorizontalAlignment = HorizontalAlignment.Left;
                knopf.Margin = new Thickness(0, 14, 0, 0);
            }
            s.MaxWidth = 560;
            s.HorizontalAlignment = HorizontalAlignment.Left;
            s.Margin = new Thickness(0, 24, 0, 0);
            return s;
        }

        public static FrameworkElement OhneSpiel(IApp app) =>
            Hinweis(
                T.X("Noch kein Spielordner", "No game folder yet"),
                T.X(
                    "Sag der Zentrale zuerst, wo Sacred Gold liegt. Danach erscheinen hier deine Spielstände.",
                    "First tell the app where Sacred Gold is. Your saves will then appear here."
                ),
                Knopf(T.X("Zur Startseite", "Go to the start page"), () => app.Zeige("start"))
            );

        public static BitmapSource Bild(ushort[] b)
        {
            if (b == null)
                return null;
            var p = new byte[b.Length * 4];
            for (int i = 0; i < b.Length; i++)
            {
                int v = b[i];
                p[4 * i] = (byte)((v & 15) * 17);
                p[4 * i + 1] = (byte)((v >> 4 & 15) * 17);
                p[4 * i + 2] = (byte)((v >> 8 & 15) * 17);
                p[4 * i + 3] = 255;
            }
            var s = BitmapSource.Create(Stand.BildBreite, Stand.BildHoehe, 96, 96, PixelFormats.Bgr32, null, p, Stand.BildBreite * 4);
            s.Freeze();
            return s;
        }

        public static string Tag(DateTime z) =>
            z.ToString(T.Deutsch ? "d.M.yyyy, HH:mm" : "d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        public static async void Hintergrund<TWert>(Func<TWert> tu, Action<TWert> fertig, Action<string> fehler)
        {
            try
            {
                var w = await Task.Run(tu);
                fertig(w);
            }
            catch (LeseFehler e)
            {
                fehler(e.Message);
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                fehler(T.X("Damit habe ich nicht gerechnet: ", "Something unexpected happened: ") + e.Message);
            }
        }
    }
}
