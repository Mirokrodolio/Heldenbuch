using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Ancaria.Zentrale
{
    public static class Bau
    {
        public static object Q(string schluessel) => Application.Current.FindResource(schluessel);

        public static Brush Farbe(string n) => (Brush)Q(n);

        public static readonly DependencyProperty HinweisProperty = DependencyProperty.RegisterAttached(
            "Hinweis",
            typeof(string),
            typeof(Bau),
            new PropertyMetadata(null)
        );

        public static string GetHinweis(DependencyObject o) => (string)o.GetValue(HinweisProperty);

        public static void SetHinweis(DependencyObject o, string t) => o.SetValue(HinweisProperty, t);

        public static T Mit<T>(this T e, string hinweis)
            where T : DependencyObject
        {
            SetHinweis(e, hinweis);
            if (hinweis != null)
                System.Windows.Automation.AutomationProperties.SetHelpText(e, hinweis);
            return e;
        }

        public static Path Symbol(string name, double gr = 20, Brush farbe = null, double strich = 1.7)
        {
            var g = Application.Current.TryFindResource("S." + name) as Geometry ?? (Geometry)Q("S.sonst");
            var p = new Path
            {
                Data = g,
                Width = gr,
                Height = gr,
                Stretch = Stretch.None,
                StrokeThickness = strich,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            double feld = name == "siegel" ? 100 : 24;
            p.Width = p.Height = feld;
            p.LayoutTransform = new ScaleTransform(gr / feld, gr / feld);
            if (farbe != null)
                p.Stroke = farbe;
            else
                p.SetBinding(
                    Shape.StrokeProperty,
                    new System.Windows.Data.Binding("(TextElement.Foreground)")
                    {
                        RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.Self),
                    }
                );
            return p;
        }

        public static TextBlock Text(string t, string stil = "Text", double unten = 0) =>
            new TextBlock
            {
                Text = t,
                Style = (Style)Q(stil),
                Margin = new Thickness(0, 0, 0, unten),
            };

        public static TextBlock Text(string t, string stil, Thickness rand) =>
            new TextBlock
            {
                Text = t,
                Style = (Style)Q(stil),
                Margin = rand,
            };

        public static StackPanel Stapel(params UIElement[] k)
        {
            var s = new StackPanel();
            foreach (var e in k)
                if (e != null)
                    s.Children.Add(e);
            return s;
        }

        public static StackPanel Zeile(params UIElement[] k)
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var e in k)
                if (e != null)
                    s.Children.Add(e);
            return s;
        }

        public static WrapPanel Umbruch(params UIElement[] k)
        {
            var s = new WrapPanel();
            foreach (var e in k)
                if (e != null)
                    s.Children.Add(e);
            return s;
        }

        public static Border Karte(UIElement innen, Thickness? rand = null) =>
            new Border
            {
                Style = (Style)Q("Karte"),
                Child = innen,
                Margin = rand ?? new Thickness(0),
            };

        public static Button Knopf(string text, Action tu, string hinweis = null, string symbol = null, string stil = null)
        {
            var b = new Button();
            if (stil != null)
                b.Style = (Style)Q(stil);
            System.Windows.Automation.AutomationProperties.SetName(b, text);
            b.Content =
                symbol == null
                    ? (object)new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis }
                    : Zeile(
                        Symbol(symbol, 18),
                        new TextBlock
                        {
                            Text = text,
                            Margin = new Thickness(9, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                        }
                    );
            if (tu != null)
                b.Click += (o, e) =>
                {
                    e.Handled = true;
                    tu();
                };
            return b.Mit(hinweis);
        }

        public static Button Kachel(string symbol, string titel, string satz, Action tu, string hinweis = null)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var s = Symbol(symbol, 28, Farbe("Gold"), 1.4);
            s.Margin = new Thickness(0, 0, 14, 0);
            g.Children.Add(s);
            var t = Stapel(
                new TextBlock
                {
                    Text = titel,
                    FontFamily = (FontFamily)Q("TitelSchrift"),
                    FontSize = 17,
                    Foreground = Farbe("Schrift"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                },
                new TextBlock
                {
                    Text = satz,
                    FontSize = 13,
                    Foreground = Farbe("Leise"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 2, 0, 0),
                }
            );
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            g.SizeChanged += (o, e) =>
            {
                bool eng = g.ActualWidth < 172;
                var a = (TextBlock)t.Children[0];
                a.TextWrapping = eng ? TextWrapping.Wrap : TextWrapping.NoWrap;
                a.FontSize = eng ? 15 : 17;
                t.Children[1].Visibility = eng ? Visibility.Collapsed : Visibility.Visible;
                s.Margin = new Thickness(0, 0, eng ? 10 : 14, 0);
            };
            var b = new Button
            {
                Content = g,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(16, 6, 12, 6),
                Background = Farbe("Glas"),
            };
            System.Windows.Automation.AutomationProperties.SetName(b, titel);
            b.Click += (o, e) => tu();
            return b.Mit(hinweis ?? satz);
        }

        public static Border Chip(string text, string farbe = "Leise", string punkt = null)
        {
            var t = new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = Farbe(farbe),
                VerticalAlignment = VerticalAlignment.Center,
            };
            var z = Zeile(
                punkt == null
                    ? null
                    : new Ellipse
                    {
                        Width = 8,
                        Height = 8,
                        Fill = Farbe(punkt),
                        Margin = new Thickness(0, 1, 7, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                t
            );
            return new Border { Style = (Style)Q("Chip"), Child = z };
        }

        public static Grid Kopf(string titel, string satz, params UIElement[] rechts)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 18) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(Stapel(Text(titel, "Titel", 4), satz == null ? null : Text(satz, "LeiserText")));
            if (rechts.Length > 0)
            {
                var r = Zeile(rechts);
                r.VerticalAlignment = VerticalAlignment.Center;
                r.Margin = new Thickness(20, 0, 0, 0);
                Grid.SetColumn(r, 1);
                g.Children.Add(r);
            }
            return g;
        }

        public static ScrollViewer Rollen(UIElement innen, double rechts = 10) =>
            new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = new Border { Padding = new Thickness(0, 0, rechts, 0), Child = innen },
                Focusable = false,
                PanningMode = PanningMode.VerticalOnly,
            };

        public static Func<string> AblageLesen = () =>
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : "";
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                return "";
            }
        };
        public static Func<string, bool> AblageSetzen = t =>
        {
            for (int i = 0; i < 6; i++)
                try
                {
                    Clipboard.SetDataObject(t, true);
                    return true;
                }
                catch (System.Runtime.InteropServices.COMException)
                {
                    System.Threading.Thread.Sleep(60);
                }
            return false;
        };

        public static void Einblenden(UIElement e, int ms = 160)
        {
            if (!SystemParameters.ClientAreaAnimation || Hauptfenster.OhneBewegung)
            {
                e.Opacity = 1;
                return;
            }
            e.BeginAnimation(
                UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new QuadraticEase() }
            );
        }
    }

    public sealed class Kartenreihe : Panel
    {
        public double Mindestbreite = 205,
            Luecke = 14,
            Hoehe = 340,
            ErsteBreiter = 1;
        public int HoechstensSpalten = 99,
            MindestensSpalten = 1;

        int Spalten(double w) =>
            Math.Max(
                1,
                Math.Min(Math.Min(HoechstensSpalten, Math.Max(MindestensSpalten, Kinder)), (int)((w + Luecke) / (Mindestbreite + Luecke)))
            );

        int Kinder => InternalChildren.Cast<UIElement>().Count(e => e.Visibility != Visibility.Collapsed);

        Rect[] Plan(double w)
        {
            int n = Kinder,
                s = Spalten(w);
            var r = new Rect[n];
            double faktor = n <= s ? ErsteBreiter : 1,
                einzel = (w - Luecke * (s - 1)) / (n <= s ? n - 1 + faktor + (s - n) : s);
            double x = 0,
                y = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0 && i % s == 0)
                {
                    x = 0;
                    y += Hoehe + Luecke;
                }
                double b = Math.Max(1, i == 0 ? einzel * faktor : einzel);
                r[i] = new Rect(x, y, b, Hoehe);
                x += b + Luecke;
            }
            return r;
        }

        protected override Size MeasureOverride(Size g)
        {
            double w = double.IsInfinity(g.Width) ? 900 : g.Width;
            var p = Plan(w);
            int i = 0;
            foreach (UIElement e in InternalChildren)
                if (e.Visibility != Visibility.Collapsed)
                    e.Measure(p[i++].Size);
            return new Size(w, p.Length == 0 ? 0 : p[p.Length - 1].Bottom);
        }

        protected override Size ArrangeOverride(Size g)
        {
            var p = Plan(g.Width);
            int i = 0;
            foreach (UIElement e in InternalChildren)
                if (e.Visibility != Visibility.Collapsed)
                    e.Arrange(p[i++]);
            return g;
        }
    }
}
