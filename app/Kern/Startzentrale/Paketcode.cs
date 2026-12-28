using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Startzentrale
{
    public sealed class Paket
    {
        public string Name = "";
        public List<PaketMod> Mods = new List<PaketMod>();
        public List<string> Reihenfolge = new List<string>();
    }

    public sealed class PaketMod
    {
        public string Id,
            Version;
        public Dictionary<string, object> Einstellungen = new Dictionary<string, object>();
    }

    public static class Paketcode
    {
        public const string Vorsatz = "ANC1-";

        static readonly string[] Bekannt = (
            "sacred-theme better-saveload key-bindings autosave item-compare lootfilter improved-shops art-bars beastmaster town-portal layout minimap lootlog drop-tuning shared-stash no-global-cooldown spell-tuning spawn-rate balance-editor region-counter companions bounty world-events sessiontracker enhanced-chat name-editor sprite-browser auction-house questhelper damagemeter custom-classes npc-example achievements buildsharer serverfeed realms twitch_integration twi_sacred buffwatch item-effects weapon-veils sector-tools cheat-menu hello "
            + "ancaria-menue ancaria-bugfix ancaria-arena ancaria-lupe ancaria-nachschub ancaria-schatten ancaria-album ancaria-deutsch ancaria-questreihe ancaria-einladung ancaria-chronik ancaria-handykarte"
        ).Split(' ');
        static readonly Regex Heikel = new Regex(
            "token|pass|secret|key|auth|login|channel|kanal|user|name|mail|host|server|address|adresse|url|ip$",
            RegexOptions.IgnoreCase
        );

        public static Paket AusSpiel(string name, IEnumerable<ModInfo> da, GearZustand z, ICollection<string> an)
        {
            var p = new Paket { Name = Kuerzen(name) };
            foreach (var m in da.Where(m => !m.Kaputt && !m.Test && an.Contains(m.Id)))
            {
                var e = new PaketMod { Id = m.Id, Version = m.Version };
                if (!m.Id.StartsWith("twi", StringComparison.OrdinalIgnoreCase) && m.Id != "realms")
                    foreach (var s in z.Einstellungen(m.Id))
                        if (Teilbar(m, s.Key, s.Value))
                            e.Einstellungen[s.Key] = s.Value;
                p.Mods.Add(e);
            }
            p.Reihenfolge = z.Reihenfolge.Where(an.Contains).ToList();
            return p;
        }

        public static Paket AusSpielweise(Spielweise w, List<ModInfo> da, GearZustand z)
        {
            var p = AusSpiel(w.Name, da, z, Spielweisen.Ziel(w, da));
            if (w.Fest)
                return p;
            foreach (var e in w.Mods)
            {
                var m = p.Mods.FirstOrDefault(x => x.Id == e.Id);
                var i = da.FirstOrDefault(x => x.Id == e.Id && !x.Kaputt);
                if (m == null)
                {
                    if (ModInfo.IdGut(e.Id))
                        p.Mods.Add(new PaketMod { Id = e.Id, Version = e.Version ?? "" });
                    continue;
                }
                if (e.Einstellungen != null && i != null && !e.Id.StartsWith("twi", StringComparison.OrdinalIgnoreCase) && e.Id != "realms")
                    m.Einstellungen = (e.AusCode ? Angenommen(i, e.Einstellungen) : e.Einstellungen)
                        .Where(x => Teilbar(i, x.Key, x.Value))
                        .ToDictionary(x => x.Key, x => x.Value);
            }
            if (w.Reihenfolge != null)
                p.Reihenfolge = w.Reihenfolge.Where(x => p.Mods.Any(m => m.Id == x)).ToList();
            return p;
        }

        static bool Teilbar(ModInfo m, string id, object wert) =>
            (
                wert is bool
                || wert is int
                || wert is long
                || wert is decimal
                || wert is double
                || wert is string t && t.Length <= 60 && m.Einstellungsarten.TryGetValue(id, out var a) && a == "choice"
            ) && !(wert is string && Heikel.IsMatch(id));

        public static bool Privat(ModInfo m, string id, object wert) =>
            m.Id.StartsWith("twi", StringComparison.OrdinalIgnoreCase) || m.Id == "realms" || !Teilbar(m, id, wert);

        public static Dictionary<string, object> Angenommen(ModInfo m, Dictionary<string, object> fremd)
        {
            var r = new Dictionary<string, object>();
            foreach (var e in fremd)
            {
                if (Privat(m, e.Key, e.Value))
                    continue;
                bool zahl = !(e.Value is bool) && !(e.Value is string);
                m.Werte.TryGetValue(e.Key, out var w);
                switch (m.Einstellungsarten.TryGetValue(e.Key, out var art) ? art : null)
                {
                    case "bool":
                        if (e.Value is bool)
                            r[e.Key] = e.Value;
                        break;
                    case "text":
                        break;
                    case "choice":
                        if (w?.Wahl == null || w.Wahl.Count == 0 || w.Wahl.Any(x => Gleich(x, e.Value)))
                            r[e.Key] = e.Value;
                        break;
                    case "number":
                        if (zahl)
                        {
                            var y = Convert.ToDouble(e.Value);
                            var g = Math.Max(w?.Min ?? y, Math.Min(w?.Max ?? y, y));
                            r[e.Key] =
                                g == y ? e.Value
                                : g == Math.Floor(g) && Math.Abs(g) < 1e9 ? (int)g
                                : (object)g;
                        }
                        break;
                    default:
                        r[e.Key] = e.Value;
                        break;
                }
            }
            return r;
        }

        static string Kuerzen(string n)
        {
            n = Regex.Replace(n ?? "", @"[\p{C}]", "").Trim();
            return n.Length > 40 ? n.Substring(0, 40) : n;
        }

        public static string Packen(Paket p)
        {
            var a = new MemoryStream();
            void B(int b) => a.WriteByte((byte)b);
            void Z(long n)
            {
                while (n > 127)
                {
                    B((int)(n & 127) | 128);
                    n >>= 7;
                }
                B((int)n);
            }
            void S(string s)
            {
                var u = Encoding.UTF8.GetBytes(s);
                Z(u.Length);
                a.Write(u, 0, u.Length);
            }
            void Id(string s)
            {
                int i = Array.IndexOf(Bekannt, s);
                if (i >= 0)
                    Z(i + 1);
                else
                {
                    Z(0);
                    S(s);
                }
            }
            S(Kuerzen(p.Name));
            Z(p.Mods.Count);
            foreach (var m in p.Mods.OrderBy(m => m.Id, StringComparer.Ordinal))
            {
                Id(m.Id);
                var t = Regex.Match(m.Version ?? "", @"\A(\d{1,6})\.(\d{1,6})\.(\d{1,6})\z");
                if (t.Success && t.Groups.Cast<Group>().Skip(1).All(g => g.Value == "0" || g.Value[0] != '0'))
                {
                    B(3);
                    for (int i = 1; i < 4; i++)
                        Z(int.Parse(t.Groups[i].Value));
                }
                else
                {
                    B(0);
                    S(m.Version ?? "");
                }
                S(
                    m.Einstellungen.Count == 0
                        ? ""
                        : Js.Schreiben(new SortedDictionary<string, object>(m.Einstellungen, StringComparer.Ordinal))
                );
            }
            Z(p.Reihenfolge.Count);
            foreach (var o in p.Reihenfolge)
                Id(o);
            var roh = a.ToArray();
            byte[] klein;
            using (var m = new MemoryStream())
            {
                using (var d = new DeflateStream(m, CompressionLevel.Optimal, true))
                    d.Write(roh, 0, roh.Length);
                klein = m.ToArray();
            }
            var kopf = klein.Length < roh.Length ? new byte[] { 1 } : new byte[] { 0 };
            var alles = kopf.Concat(klein.Length < roh.Length ? klein : roh).ToArray();
            var c = Crc(alles);
            return Vorsatz
                + Convert
                    .ToBase64String(alles.Concat(new[] { (byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c }).ToArray())
                    .TrimEnd('=')
                    .Replace('/', '-');
        }

        public static bool SiehtSoAus(string t) => t != null && t.IndexOf(Vorsatz, StringComparison.OrdinalIgnoreCase) >= 0;

        public static Paket Auspacken(string text)
        {
            HinweisFehler Nein(string de, string en) => new HinweisFehler(T.X(de, en));
            int o = (text ?? "").IndexOf(Vorsatz, StringComparison.OrdinalIgnoreCase);
            if (o < 0)
                throw Nein("Das ist kein Paket-Code. Er fängt mit „ANC1-“ an.", "This is not a package code. It starts with “ANC1-”.");

            byte[] d = null;
            var k = "";
            var teile = Regex.Split(text.Substring(o + Vorsatz.Length), @"[\s\u200B`*>]+").Where(t => t.Length > 0).Take(400).ToList();
            foreach (var t in teile)
            {
                var g = Regex.Match(t, @"\A[A-Za-z0-9+\-]*").Value;
                k += g.Replace('-', '/');
                if (k.Length > 60000)
                    throw Nein("Der Code ist zu lang.", "The code is too long.");
                if (k.Length % 4 != 1)
                    try
                    {
                        var v = Convert.FromBase64String(k + new string('=', (4 - k.Length % 4) % 4));
                        if (
                            v.Length > 6
                            && Crc(v.Take(v.Length - 4).ToArray())
                                == (
                                    (uint)v[v.Length - 4] << 24 | (uint)v[v.Length - 3] << 16 | (uint)v[v.Length - 2] << 8 | v[v.Length - 1]
                                )
                        )
                        {
                            d = v;
                            break;
                        }
                    }
                    catch (FormatException) { }
                if (g.Length < t.Length)
                    break;
            }
            if (d == null)
                throw Nein(
                    "Der Code ist unvollständig oder hat einen Tippfehler. Bitte noch einmal ganz kopieren.",
                    "The code is incomplete or has a typo. Please copy all of it again."
                );
            var roh = d.Skip(1).Take(d.Length - 5).ToArray();
            if (d[0] == 1)
                using (var m = new MemoryStream(roh))
                using (var z = new DeflateStream(m, CompressionMode.Decompress))
                using (var a = new MemoryStream())
                {
                    var b = new byte[4096];
                    int n;
                    while ((n = z.Read(b, 0, b.Length)) > 0)
                    {
                        a.Write(b, 0, n);
                        if (a.Length > 1 << 20)
                            throw Nein("Der Code ist zu groß.", "The code is too large.");
                    }
                    roh = a.ToArray();
                }
            else if (d[0] != 0)
                throw Nein("Dieser Code stammt aus einer neueren Zentrale.", "This code comes from a newer version of this program.");
            int p = 0;
            int B() => p < roh.Length ? roh[p++] : throw new EndOfStreamException();
            int Z()
            {
                long n = 0;
                int s = 0,
                    x;
                do
                {
                    x = B();
                    n |= (long)(x & 127) << s;
                    s += 7;
                } while ((x & 128) != 0 && s < 35);
                return n > int.MaxValue ? throw new EndOfStreamException() : (int)n;
            }
            string S()
            {
                int n = Z();
                if (n > roh.Length - p)
                    throw new EndOfStreamException();
                var s = Encoding.UTF8.GetString(roh, p, n);
                p += n;
                return s;
            }
            string Id()
            {
                int i = Z();
                var s =
                    i == 0 ? S()
                    : i <= Bekannt.Length ? Bekannt[i - 1]
                    : throw Nein("Dieser Code stammt aus einer neueren Zentrale.", "This code comes from a newer version of this program.");
                return ModInfo.IdGut(s) ? s : throw new EndOfStreamException();
            }
            try
            {
                var r = new Paket { Name = Kuerzen(S()) };
                int n = Z();
                if (n > 500)
                    throw new EndOfStreamException();
                for (int i = 0; i < n; i++)
                {
                    var m = new PaketMod { Id = Id() };
                    m.Version = B() == 3 ? Z() + "." + Z() + "." + Z() : Kuerzen(S());
                    var e = S();
                    if (e.Length > 0)
                        foreach (var x in Js.Lesen(e))
                            if (
                                x.Value is bool
                                || x.Value is int
                                || x.Value is long
                                || x.Value is decimal
                                || x.Value is double
                                || x.Value is string
                            )
                                m.Einstellungen[x.Key] = x.Value;
                    if (r.Mods.All(y => y.Id != m.Id))
                        r.Mods.Add(m);
                }
                n = Z();
                for (int i = 0; i < n && i < 500; i++)
                    r.Reihenfolge.Add(Id());
                return r;
            }
            catch (Exception e)
                when (e is EndOfStreamException || e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                throw Nein("Der Inhalt des Codes ist nicht lesbar.", "The content of the code cannot be read.");
            }
        }

        static uint Crc(byte[] d)
        {
            uint c = ~0u;
            foreach (var b in d)
            {
                c ^= b;
                for (int i = 0; i < 8; i++)
                    c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1;
            }
            return ~c;
        }

        public enum Lage
        {
            Passt,
            Fehlt,
            ZuAlt,
            Neuer,
            Anders,
            Aus,
        }

        public sealed class Zeile
        {
            public string Id,
                Hier,
                Dort;
            public Lage Lage;
            public ModInfo Mod;
            public List<string> Unterschiede = new List<string>(),
                Weg = new List<string>();

            public string Satz
            {
                get
                {
                    string L(List<string> l) =>
                        l.Count < 4
                            ? string.Join(", ", l)
                            : string.Join(", ", l.Take(3)) + T.X(" und " + (l.Count - 3) + " weitere", " and " + (l.Count - 3) + " more");
                    var anders =
                        Unterschiede.Count == 0
                            ? null
                            : (
                                Unterschiede.Count < 4
                                    ? T.X("Anders eingestellt: ", "Set up differently: ")
                                    : Unterschiede.Count + T.X(" Einstellungen sind anders: ", " settings are different: ")
                            ) + L(Unterschiede);
                    var weg = Weg.Count == 0 ? null : T.X("Das übernehme ich nicht: ", "I do not take this over: ") + L(Weg);
                    var t =
                        Lage == Lage.Fehlt ? T.X("Fehlt bei dir", "You do not have it")
                        : Lage == Lage.ZuAlt
                            ? T.X("Bei dir zu alt: ", "Yours is too old: ") + Hier + T.X(", dein Freund hat ", ", your friend has ") + Dort
                        : Lage == Lage.Neuer
                            ? T.X("Bei dir neuer: ", "Yours is newer: ") + Hier + T.X(", dein Freund hat ", ", your friend has ") + Dort
                        : Lage == Lage.Aus ? T.X("Da, aber ausgeschaltet", "Installed but turned off")
                        : Lage == Lage.Passt ? T.X("Gleich", "Same")
                        : null;
                    return string.Join(". ", new[] { t, anders, weg }.Where(x => x != null));
                }
            }
            public string Name => Mod?.Anzeigename ?? ModTexte.Name(Id) ?? Id;
        }

        public static List<Zeile> Vergleichen(Paket p, List<ModInfo> da, GearZustand z, out List<ModInfo> zuviel)
        {
            var an = z.Angeschaltet(da);
            var l = new List<Zeile>();
            foreach (var m in p.Mods)
            {
                var hier = da.FirstOrDefault(x => x.Id == m.Id && !x.Kaputt);
                var r = new Zeile
                {
                    Id = m.Id,
                    Dort = m.Version,
                    Hier = hier?.Version,
                    Mod = hier,
                };
                l.Add(r);
                if (hier == null)
                {
                    r.Lage = Lage.Fehlt;
                    continue;
                }
                int v = ModListe.Vergleiche(hier.Version, m.Version);
                var meine = z.Einstellungen(m.Id);
                object Vor(string s) => hier.Vorgaben.TryGetValue(s, out var x) ? x : null;
                void Dazu(List<string> wo, string s)
                {
                    var n = hier.Wertname(s) ?? T.X("unbekannte Einstellung", "unknown setting");
                    if (!wo.Contains(n))
                        wo.Add(n);
                }
                var gilt = Angenommen(hier, m.Einstellungen);
                foreach (var e in m.Einstellungen)
                {
                    bool nimmt = gilt.TryGetValue(e.Key, out var neu);
                    if (!Gleich(meine.TryGetValue(e.Key, out var w) ? w : Vor(e.Key), nimmt ? neu : e.Value))
                        Dazu(nimmt ? r.Unterschiede : r.Weg, e.Key);
                }
                foreach (var e in meine)
                    if (
                        !m.Einstellungen.ContainsKey(e.Key)
                        && Teilbar(hier, e.Key, e.Value)
                        && !Privat(hier, e.Key, e.Value)
                        && !Gleich(Vor(e.Key), e.Value)
                    )
                        Dazu(r.Unterschiede, e.Key);
                r.Lage =
                    v < 0 ? Lage.ZuAlt
                    : v > 0 ? Lage.Neuer
                    : r.Unterschiede.Count + r.Weg.Count > 0 ? Lage.Anders
                    : an.Contains(m.Id) ? Lage.Passt
                    : Lage.Aus;
            }
            zuviel = da.Where(m => an.Contains(m.Id) && !m.Test && p.Mods.All(x => x.Id != m.Id)).ToList();
            int Rang(Lage x) =>
                x == Lage.Fehlt ? 0
                : x == Lage.ZuAlt ? 1
                : x == Lage.Neuer ? 2
                : x == Lage.Anders ? 3
                : x == Lage.Aus ? 4
                : 5;
            return l.OrderBy(x => Rang(x.Lage)).ThenBy(x => x.Name).ToList();
        }

        static bool Gleich(object a, object b)
        {
            try
            {
                if (a is string || b is string || a is bool || b is bool)
                    return Equals(a, b);
                return Math.Abs(Convert.ToDouble(a) - Convert.ToDouble(b)) < 1e-9;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
