using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public sealed class Luatabelle
    {
        public readonly Dictionary<string, object> Felder = new Dictionary<string, object>();
        public readonly List<object> Liste = new List<object>();

        public string Text(string n) => Felder.TryGetValue(n, out var v) ? v as string : null;

        public Luatabelle Tabelle(string n) => Felder.TryGetValue(n, out var v) ? v as Luatabelle : null;

        public static Luatabelle Lies(string t)
        {
            var l = new Leser { t = t };
            Luatabelle erste = null;
            long arbeit = 0;
            foreach (Match m in Regex.Matches(l.OhneKommentare(), @"\breturn\s*\{"))
            {
                l.p = m.Index + m.Length - 1;
                var w = l.Tab();
                if ((arbeit += l.p - m.Index) > 5000000)
                    return erste ?? w;
                if (l.t.Substring(Math.Min(l.p, l.t.Length)).Trim(' ', '\t', '\r', '\n', ';').Length == 0)
                    return w;
                erste = erste ?? w;
            }
            return erste;
        }

        sealed class Leser
        {
            public string t;
            public int p;

            public string OhneKommentare()
            {
                var w = new StringBuilder();
                for (int i = 0; i < t.Length; )
                {
                    char c = t[i];
                    if (c == '\'' || c == '"')
                    {
                        int e = i + 1;
                        while (e < t.Length && t[e] != c)
                            e += t[e] == '\\' ? 2 : 1;
                        e = Math.Min(t.Length, e + 1);
                        w.Append(t, i, e - i);
                        i = e;
                    }
                    else if (c == '[' && Lang(i, out int a, out int ende))
                    {
                        w.Append(t, i, ende - i);
                        i = ende;
                    }
                    else if (c == '-' && i + 1 < t.Length && t[i + 1] == '-')
                    {
                        int e;
                        if (i + 2 < t.Length && t[i + 2] == '[' && Lang(i + 2, out a, out e)) { }
                        else
                        {
                            e = t.IndexOf('\n', i);
                            if (e < 0)
                                e = t.Length;
                        }
                        i = e;
                        w.Append(' ');
                    }
                    else
                    {
                        w.Append(c);
                        i++;
                    }
                }
                return t = w.ToString();
            }

            bool Lang(int i, out int anfang, out int ende)
            {
                anfang = ende = 0;
                int g = i + 1;
                while (g < t.Length && t[g] == '=')
                    g++;
                if (g >= t.Length || t[g] != '[')
                    return false;
                var zu = "]" + new string('=', g - i - 1) + "]";
                anfang = g + 1;
                int e = t.IndexOf(zu, anfang, StringComparison.Ordinal);
                if (e < 0)
                    return false;
                ende = e + zu.Length;
                return true;
            }

            void Leer()
            {
                while (p < t.Length && char.IsWhiteSpace(t[p]))
                    p++;
            }

            public object Wert()
            {
                Leer();
                if (p >= t.Length)
                    return null;
                char c = t[p];
                object r = null;
                int anfang = p;
                if (c == '{')
                    r = Tab();
                else if (c == '\'' || c == '"')
                    r = Str(c);
                else if (c == '[' && Lang(p, out int a, out int e))
                {
                    r = t.Substring(a, e - a).TrimEnd(']', '=');
                    p = e;
                }
                else if (
                    Regex.Match(t.Substring(p, Math.Min(80, t.Length - p)), @"^([A-Za-z_]\w*)\s*[,;}]") is Match nm
                    && nm.Success
                    && Regex.Match(t.Substring(0, p), @"\blocal\s+" + nm.Groups[1].Value + @"\s*=\s*(?=[{'""])") is Match vm
                    && vm.Success
                )
                {
                    int da = p + nm.Groups[1].Length;
                    p = vm.Index + vm.Length;
                    r = Wert();
                    p = da;
                    Leer();
                    return r;
                }
                else
                {
                    var m = Regex.Match(
                        t.Substring(p, Math.Min(60, t.Length - p)),
                        @"^(-?0[xX][0-9a-fA-F]+|-?\d+(\.\d+)?|true\b|false\b|nil\b)"
                    );
                    if (m.Success)
                    {
                        p += m.Length;
                        var s = m.Value;
                        r =
                            s == "true" ? true
                            : s == "false" ? false
                            : s == "nil" ? null
                            : s.IndexOf('x') > 0 || s.IndexOf('X') > 0
                                ? (object)(double)Convert.ToInt64(s.Substring(s.IndexOf('0') + 2), 16)
                            : double.Parse(s, CultureInfo.InvariantCulture);
                    }
                }
                Leer();
                if (p < t.Length && t[p] != ',' && t[p] != ';' && t[p] != '}')
                {
                    var erstes = r;
                    Ueberspringen();
                    return erstes is string && t.Substring(anfang, p - anfang).Contains("..") ? erstes
                        : r is string || r is Luatabelle ? r
                        : null;
                }
                return r;
            }

            void Ueberspringen()
            {
                int tief = 0;
                while (p < t.Length)
                {
                    char c = t[p];
                    if (tief == 0 && (c == ',' || c == ';' || c == '}'))
                        return;
                    if (c == '\'' || c == '"')
                    {
                        Str(c);
                        continue;
                    }
                    if (c == '(' || c == '{' || c == '[')
                        tief++;
                    else if (c == ')' || c == '}' || c == ']')
                        tief--;
                    else if (char.IsLetter(c) || c == '_')
                    {
                        int a = p;
                        while (p < t.Length && (char.IsLetterOrDigit(t[p]) || t[p] == '_'))
                            p++;
                        var w = t.Substring(a, p - a);
                        if (w == "function" || w == "do" || w == "then")
                            tief++;
                        else if (w == "end")
                            tief--;
                        else if (w == "elseif")
                            tief--;
                        continue;
                    }
                    p++;
                }
            }

            string Str(char q)
            {
                var rest = new StringBuilder();
                p++;
                while (p < t.Length && t[p] != q)
                {
                    if (t[p] == '\\' && p + 1 < t.Length)
                    {
                        p++;
                        char c = t[p];
                        if (char.IsDigit(c))
                        {
                            int n = 0,
                                k = 0;
                            while (k < 3 && p < t.Length && char.IsDigit(t[p]))
                            {
                                n = n * 10 + t[p] - '0';
                                p++;
                                k++;
                            }
                            rest.Append((char)n);
                            continue;
                        }
                        rest.Append(
                            c == 'n' ? '\n'
                            : c == 't' ? '\t'
                            : c == 'r' ? '\r'
                            : c
                        );
                        p++;
                    }
                    else
                        rest.Append(t[p++]);
                }
                p++;
                return rest.ToString();
            }

            public Luatabelle Tab()
            {
                var r = new Luatabelle();
                p++;
                while (true)
                {
                    Leer();
                    if (p >= t.Length)
                        return r;
                    if (t[p] == '}')
                    {
                        p++;
                        return r;
                    }
                    if (t[p] == ',' || t[p] == ';')
                    {
                        p++;
                        continue;
                    }
                    int vorher = p;
                    var m = Regex.Match(t.Substring(p, Math.Min(200, t.Length - p)), @"^([A-Za-z_]\w*)\s*=(?!=)");
                    string name = null;
                    if (m.Success)
                    {
                        name = m.Groups[1].Value;
                        p += m.Length;
                    }
                    else if (t[p] == '[' && !Lang(p, out _, out _))
                    {
                        p++;
                        var k = Wert2();
                        Leer();
                        if (p < t.Length && t[p] == ']')
                            p++;
                        Leer();
                        if (p < t.Length && t[p] == '=')
                            p++;
                        name = Convert.ToString(k, CultureInfo.InvariantCulture);
                    }
                    var v = Wert();
                    if (name != null)
                        r.Felder[name] = v;
                    else if (v != null)
                        r.Liste.Add(v);
                    if (p == vorher)
                        p++;
                }
            }

            object Wert2()
            {
                Leer();
                if (p < t.Length && (t[p] == '\'' || t[p] == '"'))
                    return Str(t[p]);
                int a = p;
                while (p < t.Length && t[p] != ']')
                    p++;
                return t.Substring(a, p - a).Trim();
            }
        }
    }

    public sealed class Overlayregel
    {
        public string Ziel,
            Quelle;
        public bool Flicken,
            Harmlos;
    }

    public sealed class Modtaste
    {
        public string Id,
            Name,
            Taste;
    }

    public sealed class Installiert
    {
        public string Ordner,
            Pfad,
            Kennung,
            Name,
            Version,
            Autor;
        public bool An;
        public Aenderung Daten = new Aenderung();
        public List<Overlayregel> Regeln = new List<Overlayregel>();
        public List<Modtaste> Tasten = new List<Modtaste>();
        public SortedSet<int> Gegenstandsnummern = new SortedSet<int>();
        public List<string> Braucht = new List<string>(),
            VertraegtNicht = new List<string>();
        public string Fehler;
        public bool VomPacker;

        public bool DatenAn;

        public override string ToString() => Name;

        public bool HatDaten => !Daten.Leer || Regeln.Count > 0;
    }

    public static class Modbestand
    {
        static readonly HashSet<string> erstan = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sacred-theme",
            "key-bindings",
            "better-saveload",
        };
        static readonly HashSet<string> mitgeliefert = new HashSet<string>(
            "achievements art-bars auction-house autosave balance-editor beastmaster better-saveload bounty buffwatch buildsharer companions custom-classes damagemeter drop-tuning enhanced-chat hello improved-shops item-compare key-bindings layout lootfilter lootlog minimap name-editor no-global-cooldown npc-example questhelper realms region-counter sacred-theme serverfeed sessiontracker shared-stash spawn-rate spell-tuning sprite-browser town-portal twi_sacred twitch_integration world-events".Split(
                ' '
            ),
            StringComparer.OrdinalIgnoreCase
        );

        static string Zweisprachig(string id, string s)
        {
            int i = id != null && id.StartsWith("ancaria-", StringComparison.Ordinal) ? s.IndexOf(" / ", StringComparison.Ordinal) : -1;
            return i < 0 ? s : T.X(s.Substring(0, i), s.Substring(i + 3)).Trim();
        }

        public static List<Installiert> Lies(string mods, Action<string> stand = null)
        {
            var r = new List<Installiert>();
            if (!Directory.Exists(mods))
                return r;
            var zustand = Zustand(mods);
            bool datei = zustand != null;
            zustand = zustand ?? new Dictionary<string, object>();
            foreach (var d in Directory.GetDirectories(mods).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
            {
                var ml = Path.Combine(d, "mod.lua");
                if (!File.Exists(ml))
                    continue;
                var n = Path.GetFileName(d);
                stand?.Invoke(n);
                var m = new Installiert
                {
                    Ordner = n,
                    Pfad = d,
                    Kennung = n,
                    Name = n,
                    VomPacker = File.Exists(Path.Combine(d, Modordner.Paketdatei)),
                };
                r.Add(m);
                Luatabelle t = null;
                try
                {
                    t = Luatabelle.Lies(File.ReadAllText(ml));
                }
                catch (Exception e)
                    when (e is IOException
                        || e is ArgumentException
                        || e is FormatException
                        || e is OverflowException
                        || e is UnauthorizedAccessException
                    )
                {
                    m.Fehler = e.Message;
                }
                if (t == null)
                {
                    m.Fehler = m.Fehler ?? T.X("mod.lua ist nicht lesbar", "mod.lua cannot be read");
                }
                else
                {
                    m.Kennung = t.Text("id") ?? n;
                    m.Name = Startzentrale.ModTexte.Name(m.Kennung) ?? Zweisprachig(m.Kennung, t.Text("name") ?? m.Kennung);
                    m.Version = t.Text("version") ?? "";
                    m.Autor = t.Text("author") ?? "";
                    if (t.Tabelle("requires") is Luatabelle q)
                        m.Braucht.AddRange(q.Liste.OfType<string>());
                    if (t.Tabelle("incompatible") is Luatabelle u)
                        m.VertraegtNicht.AddRange(u.Liste.OfType<string>());
                }
                var z = zustand.TryGetValue(m.Kennung, out var zo) ? zo as Dictionary<string, object> : null;
                bool an = !(t != null && t.Felder.TryGetValue("enabled", out var ev) && ev is bool eb && !eb);
                if (!datei && mitgeliefert.Contains(m.Kennung))
                    an = erstan.Contains(m.Kennung);
                if (z != null && z.TryGetValue("enabled", out var za) && za is bool zb)
                    an = zb;
                m.An = an;
                m.DatenAn = an;
                if (!n.Equals(m.Kennung, StringComparison.Ordinal))
                {
                    bool aus = t != null && t.Felder.TryGetValue("enabled", out var ow) && ow is bool ob && !ob;
                    m.DatenAn =
                        zustand.TryGetValue(n, out var zn)
                        && zn is Dictionary<string, object> dn
                        && dn.TryGetValue("enabled", out var ez)
                        && ez is bool eo
                            ? eo
                            : !aus;
                }
                var eigene = z != null && z.TryGetValue("keys", out var zk) ? zk as Dictionary<string, object> : null;
                if (t?.Tabelle("keys") is Luatabelle kt)
                    foreach (var k in kt.Liste.OfType<Luatabelle>())
                    {
                        var id = k.Text("id");
                        if (id == null)
                            continue;
                        var taste = k.Text("default") ?? "";
                        if (eigene != null && eigene.TryGetValue(id, out var ek) && ek is string es)
                            taste = es;
                        m.Tasten.Add(
                            new Modtaste
                            {
                                Id = id,
                                Name = Zweisprachig(m.Kennung, k.Text("label") ?? id),
                                Taste = Normal(taste),
                            }
                        );
                    }
                try
                {
                    m.Daten = Modordner.Lies(d);
                    Regeln(m);
                    Luanummern(m);
                }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
                {
                    m.Fehler = e.Message;
                }
            }
            return r;
        }

        static Dictionary<string, object> Zustand(string mods)
        {
            var p = Path.Combine(mods, "gear_mods.json");
            if (!File.Exists(p))
                return null;
            try
            {
                return Json.Lies(File.ReadAllText(p)) is Dictionary<string, object> j && j.TryGetValue("mods", out var m)
                    ? m as Dictionary<string, object>
                    : null;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is IOException)
            {
                return null;
            }
        }

        public static string Normal(string t)
        {
            var l = t.ToLowerInvariant().Replace(" ", "").Split('+').Where(x => x.Length > 0).ToList();
            if (l.Count == 0)
                return "";
            var k = l[l.Count - 1];
            var v = new[] { "ctrl", "alt", "shift" }.Where(x => l.Take(l.Count - 1).Contains(x));
            return string.Join("+", v.Concat(new[] { k }));
        }

        static void Regeln(Installiert m)
        {
            var p = Path.Combine(m.Pfad, "overlay.txt");
            if (!File.Exists(p))
                return;
            foreach (var z in File.ReadAllLines(p))
            {
                var s = z.Trim();
                int g = s.IndexOf('=');
                if (s.StartsWith("#") || g < 1)
                    continue;
                var ziel = s.Substring(0, g).Trim().Replace('/', '\\').ToLowerInvariant();
                var q = s.Substring(g + 1).Trim();
                bool f = q.StartsWith("patch:", StringComparison.OrdinalIgnoreCase);
                if (f)
                    q = q.Substring(6).Trim();
                m.Regeln.Add(
                    new Overlayregel
                    {
                        Ziel = ziel,
                        Quelle = q,
                        Flicken = f,
                        Harmlos = Regex.IsMatch(ziel, @"\\defpos\.bin$"),
                    }
                );
            }
        }

        static void Luanummern(Installiert m)
        {
            foreach (var f in Directory.GetFiles(m.Pfad, "*.lua", SearchOption.AllDirectories))
            {
                if (new FileInfo(f).Length > 2 << 20)
                    continue;
                var t = File.ReadAllText(f);
                if (!t.Contains("define_type"))
                    continue;
                foreach (Match x in Regex.Matches(t, @"(?<![\w.])61[5-9]\d(?![\w.])"))
                    m.Gegenstandsnummern.Add(int.Parse(x.Value));
            }
        }
    }
}
