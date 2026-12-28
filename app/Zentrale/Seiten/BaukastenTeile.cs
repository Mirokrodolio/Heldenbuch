using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Baukasten;

namespace Ancaria.Zentrale.Seiten
{
    static class BkTeile
    {
        public static object Q(string n, object sonst = null) => Application.Current?.TryFindResource(n) ?? sonst;

        public static Brush Farbe(string n) => (Brush)Q(n, Brushes.White);

        public static TextBlock Text(string t, string stil = "Text", double unten = 0) =>
            new TextBlock
            {
                Text = t,
                Style = (Style)Q(stil),
                Margin = new Thickness(0, 0, 0, unten),
            };

        public static TextBlock Klein(string t, string farbe = "Leise") =>
            new TextBlock
            {
                Text = t,
                FontSize = 13,
                Foreground = Farbe(farbe),
                TextWrapping = TextWrapping.Wrap,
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

        public static Border Karte(UIElement innen, double rand = 16) =>
            new Border
            {
                Background = Farbe("Flaeche"),
                BorderBrush = Farbe("Linie"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(rand),
                Child = innen,
            };

        public static ScrollViewer Rollen(UIElement innen) =>
            new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
                Content = new Border { Padding = new Thickness(0, 0, 12, 0), Child = innen },
            };

        public static Button Knopf(string text, Action tu, string hinweis = null, string symbol = null, bool haupt = false)
        {
            var t = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
            var b = new Button { Content = symbol == null ? (object)t : Zeile(Symbol(symbol, 18), t) };
            if (symbol != null)
                t.Margin = new Thickness(9, 0, 0, 0);
            if (haupt)
                b.Style = (Style)Q("Hauptknopf");
            if (hinweis != null)
                b.ToolTip = hinweis;
            System.Windows.Automation.AutomationProperties.SetName(b, text);
            b.Click += (o, e) =>
            {
                e.Handled = true;
                tu();
            };
            return b;
        }

        public static Button Mini(object inhalt, string name, Action tu)
        {
            var b = new Button
            {
                Content = inhalt,
                Padding = new Thickness(8, 3, 8, 3),
                MinWidth = 34,
                MinHeight = 34,
                ToolTip = name,
            };
            System.Windows.Automation.AutomationProperties.SetName(b, name);
            b.Click += (o, e) =>
            {
                e.Handled = true;
                tu();
            };
            return b;
        }

        static readonly Dictionary<string, string> Zeichen = new Dictionary<string, string>
        {
            ["haendler"] = "M4,9 L6,4 H18 L20,9 M4,9 V20 H20 V9 M4,9 H20 M9,20 V14 H15 V20 M8,4 L7.5,9 M16,4 L16.5,9 M12,4 V9",
            ["gespraech"] = "M4,5 H20 V16 H12 L7,20 V16 H4 Z M8,9 H16 M8,12.2 H13",
            ["boss"] = "M4,18 H20 M4,18 L3,8 L8,12 L12,5 L16,12 L21,8 L20,18 M4,21 H20",
            ["quest"] = "M6,3 H15 L19,7 V21 H6 Z M15,3 V7 H19 M12.5,10 V15.5 M12.5,17.8 V18.2",
            ["beute"] = "M3,11 H21 V20 H3 Z M3,11 V9 A5,5 0 0 1 8,4 H16 A5,5 0 0 1 21,9 V11 M10.5,11 V14.5 H13.5 V11",
            ["gegnerwerte"] = "M4,20 V13 H8 V20 M10,20 V8 H14 V20 M16,20 V4 H20 V20 M3,20 H21",
            ["text"] = "M4,19 L10,5 L16,19 M6.2,14 H13.8 M17,19 H21 M19,9 V19",
            ["fenster"] = "M3,5 H21 V19 H3 Z M3,9 H21 M6,13 H18 M6,16 H13",
            ["reisepunkt"] = "M12,21 C8,15.5 6,12.5 6,9.5 A6,6 0 0 1 18,9.5 C18,12.5 16,15.5 12,21 Z M12,7.3 A2.3,2.3 0 1 1 11.99,7.3 Z",
            ["leer"] = "M6,3 H15 L19,7 V21 H6 Z M15,3 V7 H19",
            ["kopieren"] = "M12,4 V15 M7,10.5 L12,15.5 L17,10.5 M4,20 H20",
            ["starten"] = "M7,4.5 L19,12 L7,19.5 Z",
            ["log"] = "M4,6 H20 M4,11 H20 M4,16 H14",
            ["zip"] = "M12,3 L20.5,7.5 V16.5 L12,21 L3.5,16.5 V7.5 Z M3.5,7.5 L12,12 L20.5,7.5 M12,12 V21",
            ["ordner"] = "M3,6 H9.5 L11.5,8.5 H21 V19 H3 Z",
            ["einfuegen"] = "M8,5 H5 V21 H19 V5 H16 M8.5,3 H15.5 V7 H8.5 Z",
            ["plus"] = "M12,5 V19 M5,12 H19",
            ["weg"] = "M6,6 L18,18 M18,6 L6,18",
            ["suche"] = "M10.5,4 A6.5,6.5 0 1 1 10.49,4 Z M15.3,15.3 L20.5,20.5",
            ["stift"] = "M4,20 L5,16 L16,5 L19,8 L8,19 Z M14,7 L17,10",
            ["buch"] = "M4,5 H10 A2,2 0 0 1 12,7 A2,2 0 0 1 14,5 H20 V19 H14 A2,2 0 0 0 12,21 A2,2 0 0 0 10,19 H4 Z M12,7 V21",
        };

        public static UIElement Symbol(string n, double gr = 20, string farbe = null)
        {
            var p = new Path
            {
                Data = Geometry.Parse(Zeichen[n]),
                Width = 24,
                Height = 24,
                StrokeThickness = 1.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                LayoutTransform = new ScaleTransform(gr / 24, gr / 24),
                VerticalAlignment = VerticalAlignment.Center,
            };
            if (farbe != null)
                p.Stroke = Farbe(farbe);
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

        static readonly Regex LuaTeile = new Regex(
            @"(?<k>--[^\n]*)|(?<s>'(?:\\.|[^'\\\n])*'|""(?:\\.|[^""\\\n])*"")|(?<z>\b\d+(?:\.\d+)?\b)|(?<w>\b(?:local|function|end|if|then|else|elseif|return|for|in|do|while|not|and|or|nil|true|false)\b)|(?<g>\bgear(?:\.\w+)*)",
            RegexOptions.Compiled
        );
        static readonly Regex XmlTeile = new Regex(@"(?<k><!--[\s\S]*?-->)|(?<s>""[^""]*"")|(?<w></?[\w-]+|/?>)", RegexOptions.Compiled);

        public static Paragraph Farbig(string code, string datei)
        {
            var p = new Paragraph { Margin = new Thickness(0) };
            int i = 0;
            var r =
                datei.EndsWith(".lua") ? LuaTeile
                : datei.EndsWith(".rml") ? XmlTeile
                : null;
            Brush B(string h) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(h));
            Brush kom = B("#A68F6B"),
                str = B("#E3B77C"),
                zahl = B("#F0997B"),
                wort = B("#E2B25E"),
                gear = B("#A9D8F0");
            if (r != null)
                foreach (Match m in r.Matches(code))
                {
                    if (m.Index > i)
                        p.Inlines.Add(new Run(code.Substring(i, m.Index - i)));
                    i = m.Index + m.Length;
                    p.Inlines.Add(
                        new Run(m.Value)
                        {
                            Foreground =
                                m.Groups["k"].Success ? kom
                                : m.Groups["s"].Success ? str
                                : m.Groups["z"].Success ? zahl
                                : m.Groups["w"].Success ? wort
                                : gear,
                        }
                    );
                }
            p.Inlines.Add(new Run(code.Substring(i)));
            return p;
        }
    }

    sealed class BkRaster : Panel
    {
        public double Mindest = 250,
            Luecke = 12;

        int Spalten(double b) => Math.Max(1, Math.Min(5, (int)((b + Luecke) / (Mindest + Luecke))));

        protected override Size MeasureOverride(Size g)
        {
            double b = double.IsInfinity(g.Width) ? 900 : g.Width;
            int s = Spalten(b);
            double w = (b - Luecke * (s - 1)) / s,
                h = 0;
            foreach (UIElement e in InternalChildren)
            {
                e.Measure(new Size(w, double.PositiveInfinity));
                h = Math.Max(h, e.DesiredSize.Height);
            }
            int z = (InternalChildren.Count + s - 1) / s;
            return new Size(b, Math.Max(0, z * (h + Luecke) - Luecke));
        }

        protected override Size ArrangeOverride(Size g)
        {
            int s = Spalten(g.Width),
                n = InternalChildren.Count,
                z = Math.Max(1, (n + s - 1) / s);
            double w = (g.Width - Luecke * (s - 1)) / s,
                h = (g.Height + Luecke) / z - Luecke;
            for (int i = 0; i < n; i++)
                InternalChildren[i].Arrange(new Rect((i % s) * (w + Luecke), (i / s) * (h + Luecke), w, Math.Max(0, h)));
            return g;
        }
    }

    sealed class BkFormular : StackPanel
    {
        public static Func<string> Ablage = () =>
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
        readonly Vorlage v;
        readonly Werte w;
        readonly Spieldaten d;
        public event Action Geaendert;
        readonly List<Tuple<Feld, FrameworkElement>> bedingt = new List<Tuple<Feld, FrameworkElement>>();
        readonly Dictionary<string, TextBlock> fehler = new Dictionary<string, TextBlock>();
        readonly Dictionary<string, FrameworkElement> stellen = new Dictionary<string, FrameworkElement>();

        public BkFormular(Vorlage v, Werte w, Spieldaten d)
        {
            this.v = v;
            this.w = w;
            this.d = d;
            Bauen();
        }

        void Bauen()
        {
            Children.Clear();
            bedingt.Clear();
            fehler.Clear();
            stellen.Clear();
            var eigene = v.Felder.ToList();
            Reihe(this, eigene, f => w[f.Id], (f, s) => w[f.Id] = s, f => f.Id);
            Children.Add(
                new Border
                {
                    Height = 1,
                    Background = BkTeile.Farbe("Linie"),
                    Margin = new Thickness(0, 6, 0, 16),
                }
            );
            Reihe(this, new List<Feld> { Vorlagen.Modname, Vorlagen.Autor }, f => w[f.Id], (f, s) => w[f.Id] = s, f => f.Id);
            Sichtbarkeit();
        }

        void Neu()
        {
            Sichtbarkeit();
            Geaendert?.Invoke();
        }

        void Sichtbarkeit()
        {
            foreach (var b in bedingt)
                b.Item2.Visibility = Bauer.Sichtbar(b.Item1, w) ? Visibility.Visible : Visibility.Collapsed;
        }

        static bool Schmal(Feld f) => f.Art == Feldart.Zahl || f.Art == Feldart.Auswahl;

        void Reihe(Panel ziel, List<Feld> felder, Func<Feld, string> lies, Action<Feld, string> schreib, Func<Feld, string> wo)
        {
            for (int i = 0; i < felder.Count; i++)
            {
                if (
                    Schmal(felder[i])
                    && i + 1 < felder.Count
                    && Schmal(felder[i + 1])
                    && felder[i].Nur == null
                    && felder[i + 1].Nur == null
                )
                {
                    var g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition());
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                    g.ColumnDefinitions.Add(new ColumnDefinition());
                    var a = Eins(felder[i], lies, schreib, wo);
                    var b = Eins(felder[++i], lies, schreib, wo);
                    Grid.SetColumn(b, 2);
                    g.Children.Add(a);
                    g.Children.Add(b);
                    ziel.Children.Add(g);
                    continue;
                }
                ziel.Children.Add(Eins(felder[i], lies, schreib, wo));
            }
        }

        FrameworkElement Eins(Feld f, Func<Feld, string> lies, Action<Feld, string> schreib, Func<Feld, string> wo)
        {
            var s = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
            string id = wo(f);
            void Setze(string t)
            {
                if (lies(f) == t)
                    return;
                schreib(f, t);
                Neu();
            }
            if (f.Art != Feldart.Schalter)
                s.Children.Add(
                    new TextBlock
                    {
                        Text =
                            f.Name
                            + (f.Englisch ? T.X(", englisch", ", English") : "")
                            + (
                                f.Pflicht ? ""
                                : f.Art == Feldart.Text || f.Art == Feldart.Gegenstand || f.Art == Feldart.Mehrzeilig
                                    ? T.X("  (kann leer bleiben)", "  (can stay empty)")
                                : ""
                            ),
                        FontSize = 15,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = BkTeile.Farbe("Schrift"),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, 5),
                    }
                );
            FrameworkElement e;
            switch (f.Art)
            {
                case Feldart.Zahl:
                    e = Zahl(f, lies(f), Setze);
                    break;
                case Feldart.Schalter:
                {
                    var c = new CheckBox
                    {
                        Content = f.Name,
                        IsChecked = lies(f) == "1",
                        Foreground = BkTeile.Farbe("Schrift"),
                        FontSize = 15,
                    };
                    c.Click += (o, x) => Setze(c.IsChecked == true ? "1" : "0");
                    e = c;
                    break;
                }
                case Feldart.Auswahl:
                case Feldart.Taste:
                {
                    var c = new ComboBox { MinHeight = 36, FontSize = 15 };
                    foreach (var a in f.Auswahl)
                        c.Items.Add(
                            new ComboBoxItem
                            {
                                Content = a.Value,
                                Tag = a.Key,
                                IsSelected = a.Key == lies(f),
                            }
                        );
                    c.SelectionChanged += (o, x) =>
                    {
                        if (c.SelectedItem is ComboBoxItem i)
                            Setze((string)i.Tag);
                    };
                    e = c;
                    break;
                }
                case Feldart.Kreatur:
                case Feldart.Gegenstand:
                case Feldart.Spieltext:
                    e = new BkSuche(f, d, lies(f), Setze);
                    break;
                case Feldart.Ort:
                    e = OrtFeld(lies(f), Setze);
                    break;
                case Feldart.Liste:
                    e = Liste(f);
                    break;
                default:
                {
                    var t = new TextBox
                    {
                        Text = lies(f),
                        MaxLength = f.Laenge,
                        MinHeight = 36,
                        FontSize = 15,
                    };
                    if (f.Art == Feldart.Mehrzeilig)
                    {
                        t.AcceptsReturn = true;
                        t.TextWrapping = TextWrapping.Wrap;
                        t.MinHeight = 64;
                        t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                        t.MaxHeight = 160;
                    }
                    t.TextChanged += (o, x) => Setze(t.Text.Replace("\r\n", "\n"));
                    e = t;
                    break;
                }
            }
            System.Windows.Automation.AutomationProperties.SetName(e, f.Name);
            if (
                e is Panel p
                && f.Art != Feldart.Liste
                && (p.Children.OfType<TextBox>().FirstOrDefault() ?? (p.Children[0] as Panel)?.Children.OfType<TextBox>().FirstOrDefault())
                    is TextBox tb
                && !(e is BkSuche)
            )
                System.Windows.Automation.AutomationProperties.SetName(tb, f.Name);
            s.Children.Add(e);
            stellen[id] = s;
            if (!string.IsNullOrEmpty(f.Hilfe))
            {
                var h = BkTeile.Klein(f.Hilfe);
                h.Margin = new Thickness(0, 5, 0, 0);
                s.Children.Add(h);
            }
            var m = BkTeile.Klein("", "Warnung");
            m.Margin = new Thickness(0, 5, 0, 0);
            m.Visibility = Visibility.Collapsed;
            s.Children.Add(m);
            fehler[id] = m;
            if (f.Nur != null)
                bedingt.Add(Tuple.Create(f, (FrameworkElement)s));
            return s;
        }

        static FrameworkElement Zahl(Feld f, string wert, Action<string> setze)
        {
            var t = new TextBox
            {
                Text = wert,
                Width = 96,
                MinHeight = 36,
                FontSize = 15,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            t.TextChanged += (o, e) => setze(t.Text.Trim());
            void Um(int r)
            {
                double.TryParse(
                    t.Text.Replace(',', '.'),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out double z
                );
                z = r > 0 && z < f.Schritt && f.Min > 0 && z == f.Min ? f.Schritt : z + r * f.Schritt;
                z = Math.Round(Math.Max(f.Min, Math.Min(f.Max, z)), 3);
                t.Text = z.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            var a = BkTeile.Mini("−", T.X("Weniger", "Less"), () => Um(-1));
            var b = BkTeile.Mini("+", T.X("Mehr", "More"), () => Um(1));
            a.Margin = new Thickness(0, 0, 4, 0);
            b.Margin = new Thickness(4, 0, 8, 0);
            t.PreviewMouseWheel += (o, e) =>
            {
                if (t.IsKeyboardFocused)
                {
                    Um(e.Delta > 0 ? 1 : -1);
                    e.Handled = true;
                }
            };
            return BkTeile.Zeile(
                a,
                t,
                b,
                new TextBlock
                {
                    Text = f.Einheit,
                    Foreground = BkTeile.Farbe("Leise"),
                    FontSize = 15,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            );
        }

        static FrameworkElement OrtFeld(string wert, Action<string> setze)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = new TextBox
            {
                Text = wert,
                MinHeight = 36,
                FontSize = 15,
            };
            var sagt = BkTeile.Klein("");
            sagt.Margin = new Thickness(0, 5, 0, 0);
            void Sag()
            {
                var o = Ort.Lies(t.Text);
                sagt.Foreground = BkTeile.Farbe(o == null ? "Leise" : "Gut");
                sagt.Text =
                    t.Text.Trim() == "" ? T.X("Noch kein Ort eingetragen.", "No place yet.")
                    : o == null ? T.X("Das sieht nicht wie ein Ort aus.", "This does not look like a place.")
                    : T.X("Erkannt: Kartenfeld ", "Recognised: map tile ")
                        + (int)(o.X / Ort.Feld)
                        + ", "
                        + (int)(o.Y / Ort.Feld)
                        + (o.Ebene == 0 ? T.X(", im Freien", ", outdoors") : T.X(", Ebene ", ", layer ") + o.Ebene);
            }
            t.TextChanged += (o, e) =>
            {
                Sag();
                setze(t.Text.Trim());
            };
            Sag();
            var k = BkTeile.Knopf(
                T.X("Einfügen", "Paste"),
                () =>
                {
                    if (Ort.Lies(Ablage()) is Ort o)
                    {
                        t.Text = o.ToString();
                        Sag();
                        return;
                    }
                    sagt.Foreground = BkTeile.Farbe("Warnung");
                    sagt.Text = T.X(
                        "In der Zwischenablage steht kein Ort. Öffne im Spiel die Modder-Lupe, zeig auf den Boden und kopiere die Position.",
                        "There is no place on the clipboard. Open the modder's lens in the game, point at the ground and copy the position."
                    );
                },
                T.X("Fügt den Ort ein, den du in der Modder-Lupe kopiert hast.", "Pastes the place you copied in the modder's lens."),
                "einfuegen"
            );
            k.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(k, 1);
            g.Children.Add(t);
            g.Children.Add(k);
            return BkTeile.Stapel(g, sagt);
        }

        FrameworkElement Liste(Feld f)
        {
            var aussen = new StackPanel();
            var l = w.Liste(f.Id);
            void Male()
            {
                aussen.Children.Clear();
                foreach (var k in fehler.Keys.Where(k => k.StartsWith(f.Id + "#")).ToList())
                {
                    fehler.Remove(k);
                    stellen.Remove(k);
                }
                for (int i = 0; i < l.Count; i++)
                {
                    var z = l[i];
                    int n = i;
                    var innen = new StackPanel();
                    var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                    var weg = BkTeile.Mini(BkTeile.Symbol("weg", 14), T.X("Entfernen", "Remove"), () =>
                    {
                        l.RemoveAt(n);
                        Male();
                        Neu();
                    });
                    DockPanel.SetDock(weg, Dock.Right);
                    kopf.Children.Add(weg);
                    kopf.Children.Add(
                        new TextBlock
                        {
                            Text = f.ZeileName + " " + (i + 1),
                            Foreground = BkTeile.Farbe("Tuerkis"),
                            FontSize = 14,
                            VerticalAlignment = VerticalAlignment.Center,
                        }
                    );
                    innen.Children.Add(kopf);

                    Reihe(
                        innen,
                        f.Unterfelder.Where(u => u.Gilt(z) && !(u.Englisch && (!z.TryGetValue(u.Id, out var en) || en == ""))).ToList(),
                        u => z.TryGetValue(u.Id, out var s) ? s : "",
                        (u, s) =>
                        {
                            z[u.Id] = s;
                            if (u.Id == "art" && f.Unterfelder.Any(q => q.Bei != null))
                            {
                                Male();
                                return;
                            }
                            if (
                                f.Id == "texte"
                                && u.Id == "text"
                                && (!z.TryGetValue("neu", out var alt) || alt == "")
                                && BkSuche.TextZu(d, s) is Spieltext st
                            )
                            {
                                z["neu"] = st.Text;
                                Male();
                            }
                        },
                        u => f.Id + "#" + (n + 1) + "." + u.Id
                    );
                    var b = new Border
                    {
                        BorderBrush = BkTeile.Farbe("Linie"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(12, 8, 8, 0),
                        Margin = new Thickness(0, 0, 0, 10),
                        Child = innen,
                    };
                    aussen.Children.Add(b);
                }
                if (l.Count < f.MaxZeilen)
                {
                    var p = BkTeile.Knopf(
                        f.ZeileName + T.X(" hinzufügen", ": add one"),
                        () =>
                        {
                            l.Add(Bauer.NeueZeile(f));
                            Male();
                            Neu();
                        },
                        null,
                        "plus"
                    );
                    p.HorizontalAlignment = HorizontalAlignment.Left;
                    aussen.Children.Add(p);
                }
            }
            Male();
            return aussen;
        }

        public void Zeige(List<Hinweis> h, bool hin)
        {
            foreach (var p in fehler)
            {
                var m = h.Where(x => x.Feld == p.Key).Select(x => Regex.Replace(x.Text, "^[„“][^“”]*[“”]: ", "")).ToList();
                p.Value.Text = string.Join("\n", m);
                p.Value.Visibility = m.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            if (hin && h.Count > 0 && stellen.TryGetValue(h[0].Feld, out var e))
                e.BringIntoView();
        }
    }

    sealed class BkSuche : StackPanel
    {
        readonly Feld f;
        readonly Spieldaten d;
        readonly Action<string> setze;
        string wert;
        readonly Button knopf;
        readonly StackPanel klappe = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 6, 0, 0) };
        readonly TextBox feld = new TextBox { MinHeight = 36, FontSize = 15 };
        readonly ListBox liste = new ListBox { MaxHeight = 236, MinHeight = 60 };
        readonly DispatcherTimer uhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };

        public BkSuche(Feld f, Spieldaten d, string wert, Action<string> setze)
        {
            this.f = f;
            this.d = d;
            this.wert = wert;
            this.setze = setze;
            knopf = new Button
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                MinHeight = 38,
                Padding = new Thickness(12, 6, 12, 6),
            };
            knopf.Click += (o, e) => Klappen(klappe.Visibility != Visibility.Visible);
            Children.Add(knopf);
            liste.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
            liste.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
            liste.Margin = new Thickness(0, 4, 0, 0);
            klappe.Children.Add(feld);
            klappe.Children.Add(liste);
            Children.Add(klappe);
            System.Windows.Automation.AutomationProperties.SetName(feld, T.X("Suchen", "Search"));
            uhr.Tick += (o, e) =>
            {
                uhr.Stop();
                Suchen();
            };
            feld.TextChanged += (o, e) =>
            {
                uhr.Stop();
                uhr.Start();
            };
            liste.PreviewMouseLeftButtonUp += (o, e) =>
            {
                for (
                    var x = e.OriginalSource as DependencyObject;
                    x != null;
                    x = x is Visual ? VisualTreeHelper.GetParent(x) : LogicalTreeHelper.GetParent(x)
                )
                    if (x is ListBoxItem i)
                    {
                        Nimm((string)i.Tag);
                        return;
                    }
            };
            feld.PreviewKeyDown += (o, e) =>
            {
                if (e.Key == Key.Down && Erster() is ListBoxItem i1)
                {
                    i1.IsSelected = true;
                    i1.Focus();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter)
                {
                    uhr.Stop();
                    Suchen();
                    if (Erster() is ListBoxItem i2)
                        Nimm((string)i2.Tag);
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    Klappen(false);
                    e.Handled = true;
                }
            };
            liste.KeyDown += (o, e) =>
            {
                if (e.Key == Key.Enter && liste.SelectedItem is ListBoxItem i)
                {
                    Nimm((string)i.Tag);
                    e.Handled = true;
                }
            };
            Zeigen();
        }

        public static Spieltext TextZu(Spieldaten d, string wert)
        {
            if (d == null || string.IsNullOrEmpty(wert) || wert.Length < 3)
                return null;
            string s = wert.Substring(2);
            if (wert[0] == 'n')
                return int.TryParse(s, out int n) ? d.Texte.FirstOrDefault(t => t.Nummer == n) : null;
            return uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out uint k)
                ? d.Texte.FirstOrDefault(t => t.Schluessel == k)
                : null;
        }

        void Zeigen()
        {
            string name = null,
                dazu = "";
            if (wert != "")
            {
                if (f.Art == Feldart.Spieltext)
                    name = TextZu(d, wert)?.Text ?? wert;
                else
                {
                    int.TryParse(wert, out int n);
                    var e = f.Art == Feldart.Kreatur ? d?.Kreatur(n) : d?.Gegenstand(n);
                    name = e?.Name ?? T.X("Nummer ", "Number ") + wert;
                    dazu = f.Gruppe ? T.X("alle mit diesem Namen", "all with this name") : Dazu(e, wert);
                }
            }
            var z = new DockPanel();
            var p = BkTeile.Symbol("suche", 16, "Leise");
            DockPanel.SetDock(p, Dock.Right);
            z.Children.Add(p);
            if (dazu != "")
            {
                var t2 = new TextBlock
                {
                    Text = dazu,
                    FontSize = 13,
                    Foreground = BkTeile.Farbe("Leise"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 12, 0),
                };
                DockPanel.SetDock(t2, Dock.Right);
                z.Children.Add(t2);
            }
            z.Children.Add(
                new TextBlock
                {
                    Text = (name ?? T.X("Hier klicken und auswählen", "Click here to choose")).Replace("\n", " "),
                    Foreground = BkTeile.Farbe(name == null ? "Leise" : "Schrift"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0),
                }
            );
            knopf.Content = z;
            System.Windows.Automation.AutomationProperties.SetName(knopf, f.Name + ": " + (name ?? "-"));
        }

        static string Dazu(Eintrag e, string wert) =>
            e == null
                ? ""
                : (string.IsNullOrEmpty(e.Art) ? "" : e.Art + (e.Stufe > 0 ? T.X(", Stufe ", ", level ") + e.Stufe : "") + "  ·  ")
                    + T.X("Nr. ", "no. ")
                    + e.Id;

        public void Klappen(bool auf)
        {
            klappe.Visibility = auf ? Visibility.Visible : Visibility.Collapsed;
            if (!auf)
                return;
            Suchen();
            feld.Focus();
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => klappe.BringIntoView()));
        }

        public void Tippen(string s)
        {
            Klappen(true);
            feld.Text = s;
            uhr.Stop();
            Suchen();
        }

        ListBoxItem Erster() => liste.Items.OfType<ListBoxItem>().FirstOrDefault(x => x.IsEnabled && (string)x.Tag != "");

        void Nimm(string s)
        {
            wert = s;
            Klappen(false);
            Zeigen();
            setze(s);
        }

        void Suchen()
        {
            liste.Items.Clear();
            string s = feld.Text.Trim();
            if (d == null)
            {
                Leer(
                    T.X(
                        "Wähle zuerst deinen Spielordner. Dann kann ich in den Spieldaten suchen.",
                        "Choose your game folder first. Then I can search the game's data."
                    )
                );
                return;
            }
            if (!f.Pflicht && wert != "")
                Neu("", T.X("Nichts", "Nothing"), T.X("Auswahl leeren", "clear the choice"));
            if (f.Art == Feldart.Spieltext)
            {
                if (s.Length < 2)
                {
                    Leer(T.X("Tippe ein Wort aus dem Text, zum Beispiel Silberwolf.", "Type a word of the text, such as wolf."));
                    return;
                }
                foreach (var t in d.SucheTexte(s, 60))
                    Neu(t.Nummer != null ? "n:" + t.Nummer : "k:" + t.Schluessel.ToString("x"), t.Text.Replace("\n", " "), "");
            }
            else
            {
                var alle = f.Art == Feldart.Kreatur ? d.Kreaturen : d.Gegenstaende;
                IEnumerable<Eintrag> r =
                    s == ""
                        ? (
                            f.Vorschlaege != null && f.Vorschlaege.Length > 0
                                ? f.Vorschlaege.Select(i => d.Kreatur(i)).Where(e => e != null)
                                : Enumerable.Empty<Eintrag>()
                        )
                        : Spieldaten.Suche(alle, s, 80);
                if (f.Gruppe)
                    r = r.GroupBy(e => e.Name).Select(g => g.First());
                foreach (var e in r)
                    Neu(e.Id.ToString(), e.Name, Dazu(e, wert));
                if (s == "" && liste.Items.Count == 0)
                    Leer(T.X("Tippe einen Namen, zum Beispiel Heiltrank.", "Type a name, such as potion."));
            }
            if (liste.Items.Count == 0)
                Leer(T.X("Nichts gefunden. Versuch ein kürzeres Wort.", "Nothing found. Try a shorter word."));
        }

        void Leer(string t) =>
            liste.Items.Add(
                new ListBoxItem
                {
                    Content = BkTeile.Klein(t),
                    IsEnabled = false,
                    Tag = "",
                }
            );

        void Neu(string w, string name, string dazu)
        {
            var z = new DockPanel();
            if (dazu != "")
            {
                var t = new TextBlock
                {
                    Text = dazu,
                    FontSize = 13,
                    Foreground = BkTeile.Farbe("Leise"),
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                DockPanel.SetDock(t, Dock.Right);
                z.Children.Add(t);
            }
            z.Children.Add(
                new TextBlock
                {
                    Text = name,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = f.Art == Feldart.Spieltext ? TextWrapping.Wrap : TextWrapping.NoWrap,
                    MaxHeight = 44,
                    Foreground = BkTeile.Farbe("Schrift"),
                }
            );
            liste.Items.Add(
                new ListBoxItem
                {
                    Content = z,
                    Tag = w,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Cursor = Cursors.Hand,
                }
            );
        }
    }
}
