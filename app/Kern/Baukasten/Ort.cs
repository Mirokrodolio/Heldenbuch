using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Baukasten
{
    public sealed class Ort
    {
        public const double Feld = 53.665631459994955;
        public int X,
            Y,
            Ebene;
        public int? Typ;
        public bool WarKartenfeld;

        public override string ToString() =>
            X.ToString(CultureInfo.InvariantCulture)
            + ", "
            + Y.ToString(CultureInfo.InvariantCulture)
            + ", "
            + Ebene.ToString(CultureInfo.InvariantCulture);

        public static Ort Lies(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            string t = text.Replace('\u00A0', ' ');
            var o = new Ort();
            int? x = Wert(t, "x|pos_?x"),
                y = Wert(t, "y|pos_?y"),
                e = Wert(t, "layer|ebene") ?? Wert(t, "z|level"),
                typ = Wert(t, "type|typ|nummer|number|nr|id");

            var zeile = Regex.Match(
                t,
                @"\bx\s*,\s*y\s*(?:,\s*\w+\s*)?=\s*(-?\d+)[\d.]*\s*,\s*(-?\d+)[\d.]*(?:\s*,\s*(-?\d+))?",
                RegexOptions.IgnoreCase
            );
            if (zeile.Success)
            {
                x = Zahl(zeile.Groups[1].Value);
                y = Zahl(zeile.Groups[2].Value);
                e = zeile.Groups[3].Success ? Zahl(zeile.Groups[3].Value) : null;
            }
            if (x == null || y == null)
            {
                var spawn = Regex.Match(t, @"spawn\s*\(\s*([^,()]+?)\s*,\s*(-?\d+)[\d.]*\s*,\s*(-?\d+)");
                if (spawn.Success)
                {
                    x = Zahl(spawn.Groups[2].Value);
                    y = Zahl(spawn.Groups[3].Value);
                    if (int.TryParse(spawn.Groups[1].Value.Trim(' ', '\''), out int st))
                        typ = st;
                }
            }
            if (x == null || y == null)
            {
                var ort = Regex.Match(t, @"(?:ort|place|position|pos)\b[^\d-]*(-?\d+)[^\d-]+(-?\d+)", RegexOptions.IgnoreCase);
                if (ort.Success)
                {
                    x = Zahl(ort.Groups[1].Value);
                    y = Zahl(ort.Groups[2].Value);
                }
            }
            if (x == null || y == null)
            {
                var z = Regex
                    .Matches(t, @"-?\d+(?:\.\d+)?")
                    .Cast<Match>()
                    .Select(m => Zahl(m.Value))
                    .Where(v => v != null)
                    .Select(v => v.Value)
                    .ToList();
                if (z.Count == 2 || z.Count == 3)
                {
                    x = z[0];
                    y = z[1];
                    if (z.Count == 3 && e == null)
                        e = z[2];
                }
            }
            if (x == null || y == null)
                return null;
            o.X = x.Value;
            o.Y = y.Value;
            o.Ebene = e ?? 0;
            o.Typ = typ;
            if (o.X > 0 && o.Y > 0 && o.X < 6500 && o.Y < 6500)
            {
                o.X = (int)Math.Round(o.X * Feld);
                o.Y = (int)Math.Round(o.Y * Feld);
                o.WarKartenfeld = true;
            }
            if (o.X <= 0 || o.Y <= 0 || o.X > 400000 || o.Y > 400000 || o.Ebene < 0 || o.Ebene > 64)
                return null;
            return o;
        }

        static int? Zahl(string s) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && Math.Abs(d) < 1e8
                ? (int)Math.Round(d)
                : (int?)null;

        static int? Wert(string t, string namen)
        {
            var m = Regex.Match(t, @"(?<![\w])[""']?(?:" + namen + @")[""']?\s*[:=]?\s*(-?\d+(?:\.\d+)?)", RegexOptions.IgnoreCase);
            return m.Success ? Zahl(m.Groups[1].Value) : null;
        }
    }
}
