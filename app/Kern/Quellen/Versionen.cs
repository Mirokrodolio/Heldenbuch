using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Quellen
{
    public static class Versionen
    {
        enum Sorte
        {
            Zahlen,
            Datum,
            Lauf,
        }

        sealed class Teil
        {
            public Sorte Sorte;
            public List<ulong> Zahlen = new List<ulong>();
            public int Reife = 4;
            public ulong ReifeNr;
        }

        static readonly Regex Jahr = new Regex(
                @"(?<!\d)(20\d\d)[-._]?(0[1-9]|1[0-2])[-._]?(0[1-9]|[12]\d|3[01])(?:[-._T ]?([01]\d|2[0-3])[-:.]?([0-5]\d)(?:[-:.]?([0-5]\d))?)?(?!\d)"
            ),
            Tag = new Regex(@"(?<!\d)(0?[1-9]|[12]\d|3[01])([-._]?)(0?[1-9]|1[0-2])\2(20\d\d)(?!\d)"),
            Lauf = new Regex(@"(?i)(?:nightly|build|snapshot|run|ci)[-._ ]?(\d+)"),
            Punkte = new Regex(
                @"(?i)(?<![\d.])v?(\d{1,9}(?:\.\d{1,9})+|(?<=v)\d{1,9})(?:[-._ ]?(alpha|beta|preview|pre|rc|dev)(?:[-._ ]?(\d{1,6})(?!\d))?|([a-z])(?![a-z0-9]))?"
            ),
            Nackt = new Regex(@"\A[vV]?(\d{1,18})\z");

        static Teil Zerlegen(string s)
        {
            if (string.IsNullOrWhiteSpace(s) || s.Length > 200)
                return null;
            Match m;
            ulong Z(Group g) => g.Success && ulong.TryParse(g.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
            if ((m = Jahr.Match(s)).Success)
                return new Teil
                {
                    Sorte = Sorte.Datum,
                    Zahlen = { Z(m.Groups[1]), Z(m.Groups[2]), Z(m.Groups[3]), Z(m.Groups[4]), Z(m.Groups[5]), Z(m.Groups[6]) },
                };
            if ((m = Tag.Match(s)).Success && (m.Groups[2].Length > 0 || m.Length == 8))
                return new Teil { Sorte = Sorte.Datum, Zahlen = { Z(m.Groups[4]), Z(m.Groups[3]), Z(m.Groups[1]) } };
            if ((m = Lauf.Match(s)).Success && !Punkte.IsMatch(s))
                return new Teil { Sorte = Sorte.Lauf, Zahlen = { Z(m.Groups[1]) } };
            if ((m = Punkte.Match(s)).Success)
            {
                var t = new Teil
                {
                    Sorte = Sorte.Zahlen,
                    Zahlen = m.Groups[1].Value.Split('.').Select(x => ulong.Parse(x, CultureInfo.InvariantCulture)).ToList(),
                };
                var r = m.Groups[2].Value.ToLowerInvariant();
                if (r == "dev")
                    t.Reife = 0;
                else if (r == "alpha")
                    t.Reife = 1;
                else if (r == "beta" || r == "pre" || r == "preview")
                    t.Reife = 2;
                else if (r == "rc")
                    t.Reife = 3;
                else if (m.Groups[4].Success)
                {
                    t.Reife = 5;
                    t.ReifeNr = m.Groups[4].Value.ToLowerInvariant()[0];
                }
                if (t.Reife < 4)
                    t.ReifeNr = Z(m.Groups[3]);
                return t;
            }
            if ((m = Nackt.Match(s.Trim())).Success)
                return new Teil { Sorte = Sorte.Zahlen, Zahlen = { Z(m.Groups[1]) } };
            return null;
        }

        public static int? Vergleiche(string a, string b)
        {
            if (string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                return 0;
            var x = Zerlegen(a);
            var y = Zerlegen(b);
            if (x == null || y == null || x.Sorte != y.Sorte)
                return null;
            for (int i = 0; i < Math.Max(x.Zahlen.Count, y.Zahlen.Count); i++)
            {
                var c = (i < x.Zahlen.Count ? x.Zahlen[i] : 0).CompareTo(i < y.Zahlen.Count ? y.Zahlen[i] : 0);
                if (c != 0)
                    return c;
            }
            return x.Reife != y.Reife ? x.Reife.CompareTo(y.Reife) : x.ReifeNr.CompareTo(y.ReifeNr);
        }

        public static bool Neuer(Angebot jetzt, Fassung da)
        {
            if (jetzt == null || da == null)
                return false;
            var c =
                string.IsNullOrWhiteSpace(jetzt.Version) || string.IsNullOrWhiteSpace(da.Version)
                    ? null
                    : Vergleiche(jetzt.Version, da.Version);
            if (c != null && c != 0)
                return c > 0;
            if (jetzt.AusQuelltext)
                return false;
            bool Beide(string p, string q) => !string.IsNullOrEmpty(p) && !string.IsNullOrEmpty(q);
            if (
                Beide(jetzt.Sha256, da.Sha256) && jetzt.Sha256.Equals(da.Sha256, StringComparison.OrdinalIgnoreCase)
                || Beide(jetzt.Md5, da.Md5) && jetzt.Md5.Equals(da.Md5, StringComparison.OrdinalIgnoreCase)
            )
                return false;
            return jetzt.Datum != null
                && da.Datum != null
                && (jetzt.Datum.Value.ToUniversalTime() - da.Datum.Value.ToUniversalTime()).TotalMinutes > 1;
        }

        public static string AusText(string s)
        {
            if (string.IsNullOrEmpty(s))
                return null;
            s = Regex.Replace(s, @"(?i)\.(zip|7z|rar|tar\.gz|tgz|exe)\z", "");
            Match m;
            if ((m = Jahr.Match(s)).Success || (m = Tag.Match(s)).Success && (m.Groups[2].Length > 0 || m.Length == 8))
                return m.Value;
            if ((m = Punkte.Match(s)).Success)
                return m.Value.TrimStart('v', 'V').TrimEnd('-', '.', '_', ' ');
            return (m = Lauf.Match(s)).Success ? m.Value : null;
        }

        public static string OhneVersion(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return name;
            var s = Regex.Replace(name, @" *\(\d+\)$", "");
            s = Regex
                .Replace(
                    s,
                    @"[-._ ]+(?:v\d+(?:[-._]\d+)*|\d+(?:[-._]\d+)+)(?:[-._ ]?(?:alpha|beta|rc|dev|pre)[-._]?\d*)?$",
                    "",
                    RegexOptions.IgnoreCase
                )
                .Trim(' ', '-', '_', '.');
            if (s.IndexOf(' ') < 0)
                s = s.Replace('_', ' ').Trim();
            return s == "" ? name : s;
        }

        public static string Muster(string name) =>
            Regex.Replace(
                Regex.Replace(
                    name.ToLowerInvariant(),
                    @"(?<![a-z])v?\d+(?:[-._]?\d+)*(?:[-._]?(?:alpha|beta|rc|dev|pre)(?:[-._]?\d+)?)?",
                    "#"
                ),
                @"#(?:[-._ ]*#)+",
                "#"
            );
    }
}
