using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public sealed class Stelle
    {
        public string Name,
            Funktion;
        public int X1,
            Y1,
            X2,
            Y2,
            Ebene;
    }

    public static class Ausloeser
    {
        public const int OpBetreten = 0x27,
            OpFlaeche = 4,
            OpFlaecheWeg = 5,
            OpFlaecheSchalten = 49;
        static readonly Regex vorsatz = new Regex(@"^OMO-?\d+", RegexOptions.CultureInvariant);

        static string Name(byte[] d, Befehl b) =>
            Skript.Argumente(d, b).Where(a => a.Art == Argart.Text).Select(a => Skript.Text(d, a)).FirstOrDefault() ?? "";

        static string Funktion(IEnumerable<Funktion> l, string name) =>
            l.Select(f => f.Name)
                .FirstOrDefault(n =>
                    n.EndsWith(name, StringComparison.Ordinal)
                    && vorsatz.Match(n) is Match m
                    && m.Success
                    && Regex.IsMatch(n.Substring(0, n.Length - name.Length), @"^OMO-?\d+$")
                );

        static bool Held(Skriptaenderung k) => k.Ordner.IndexOf("\\TYPE_NPC_", StringComparison.OrdinalIgnoreCase) >= 0;

        public static byte[] Trenne(Skriptaenderung k, List<Stelle> stellen, out byte[] weg)
        {
            weg = new byte[0];
            if (!Held(k))
                return k.Start;
            var d = k.Start;
            var alle = Skript.Befehle(d).ToList();
            var mein = new Dictionary<string, Stelle>();
            foreach (var b in alle.Where(b => b.Op == OpBetreten))
            {
                var n = Name(d, b);
                var f = Funktion(k.Funktionen, n);
                if (n != "" && f != null)
                    mein[n] = new Stelle { Name = n, Funktion = f };
            }
            if (mein.Count == 0)
                return d;
            var fest = new HashSet<string>();
            foreach (var n in mein.Keys)
            {
                var flaechen = alle.Where(b => b.Op == OpFlaeche && Name(d, b) == n).ToList();
                var p =
                    flaechen.Count == 1
                        ? Skript.Argumente(d, flaechen[0]).Where(a => a.Art == Argart.Position).Select(a => a.Ort).ToList()
                        : new List<int>();
                if (p.Count < 1 || p.Count > 2)
                {
                    fest.Add(n);
                    continue;
                }
                Func<int, int, int> z = (i, o) => Bin.I32(d, p[Math.Min(i, p.Count - 1)] + o);
                var s = mein[n];
                s.X1 = Math.Min(z(0, 0), z(1, 0));
                s.X2 = Math.Max(z(0, 0), z(1, 0));
                s.Y1 = Math.Min(z(0, 4), z(1, 4));
                s.Y2 = Math.Max(z(0, 4), z(1, 4));
                s.Ebene = z(0, 8);
            }
            foreach (var f in k.Funktionen)
            foreach (var b in Skript.Befehle(f.Code))
                if (b.Op == OpFlaecheWeg || b.Op == OpFlaecheSchalten || b.Op == OpFlaeche)
                    fest.Add(Name(f.Code, b));
            var bleibt = new Schreiber();
            var fort = new Schreiber();
            foreach (var b in alle)
                (
                    ((b.Op == OpBetreten || b.Op == OpFlaeche) && Name(d, b) is string n && mein.ContainsKey(n) && !fest.Contains(n))
                        ? fort
                        : bleibt
                ).Bytes(d, b.Ort, b.Laenge);
            foreach (var s in mein.Values)
                if (!fest.Contains(s.Name) && !stellen.Any(x => x.Funktion == s.Funktion))
                    stellen.Add(s);
            weg = fort.Fertig();
            return bleibt.Fertig();
        }

        public static List<string> Unsicher(Aenderung a)
        {
            var l = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var k in a.Skripte.Values.Where(Held))
            {
                var b = Trenne(k, new List<Stelle>(), out _);
                foreach (var n in Skript.Befehle(b).Where(x => x.Op == OpBetreten).Select(x => Name(b, x)))
                    if (Funktion(k.Funktionen, n) != null)
                        l.Add(n);
            }
            return l.ToList();
        }

        public static List<Tuple<string, Installiert, string, byte[]>> Falsche(IEnumerable<Installiert> mods, Spieldaten s)
        {
            var r = new List<Tuple<string, Installiert, string, byte[]>>();
            var l = mods.Where(m => m.Daten.Skripte.Count > 0).ToList();
            foreach (
                var o in l.Where(m => m.Daten.Skripte.Values.Any(k => Skript.Befehle(k.Selbst).Any(b => b.Op == OpBetreten)))
                    .SelectMany(m => m.Daten.Skripte.Keys)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            )
            {
                var orig = s.Satz(o);
                if (orig == null)
                    continue;
                var platz = new Dictionary<string, int>();
                int n = 0;
                foreach (var f in orig.Funktionen)
                {
                    n++;
                    if (!platz.ContainsKey(f.Name))
                        platz[f.Name] = n;
                }
                foreach (var m in l)
                    if (m.Daten.Skripte.TryGetValue(o, out var k))
                    {
                        foreach (var f in k.Funktionen)
                            if (!platz.ContainsKey(f.Name))
                                platz[f.Name] = ++n;
                        if (k.HatEinrichten)
                            n++;
                    }
                foreach (var m in l)
                    if (m.Daten.Skripte.TryGetValue(o, out var k))
                        foreach (var b in Skript.Befehle(k.Selbst).Where(b => b.Op == OpBetreten))
                        {
                            var name = Name(k.Selbst, b);
                            var f = Funktion(k.Funktionen, name) ?? Funktion(orig.Funktionen, name);
                            var z = Skript.Argumente(k.Selbst, b).Where(a => a.Marke == 0x0B).ToList();
                            if (f == null || z.Count == 0 || z[0].Wert == platz[f])
                                continue;
                            var neu = Bin.Teil(k.Selbst, b.Ort, b.Laenge);
                            Bin.Setze32(neu, z[0].Ort - b.Ort, (uint)platz[f]);
                            r.Add(Tuple.Create(o, m, name, neu));
                        }
            }
            return r;
        }

        public static string Lua(List<Stelle> l) =>
            l.Count == 0
                ? ""
                : @"
-- Stellen auf der Karte, die beim Betreten etwas ausloesen (Tore, Treppen). Der Mod ruft ihre Funktion beim Namen, weil Gear die Nummern im Startcode nicht umrechnet.
-- Spots of the map that trigger something when entered (portals, stairs). The mod calls their function by name because Gear does not adjust the numbers in the start code.
local STELLEN = {
"
                    + string.Concat(
                        l.Select(s =>
                            "    {"
                            + s.X1
                            + ", "
                            + s.Y1
                            + ", "
                            + s.X2
                            + ", "
                            + s.Y2
                            + ", "
                            + s.Ebene
                            + ", '"
                            + s.Funktion.Replace("\\", "\\\\").Replace("'", "\\'")
                            + "'},\n"
                        )
                    )
                    + @"}
local drin
gear.on('savegame.changed', function() drin = nil end)
gear.task(function()
    local T = gear.world.TILE
    local function pruefe()      -- in welchen Stellen steht der Held?
        local h = gear.world.hero() if not h then return end
        local x, y, ebene = h:position() if not x then return end
        local r = {} x, y = x / T, y / T
        for i, s in ipairs(STELLEN) do r[i] = ebene == s[5] and x > s[1] - 0.3 and x < s[3] + 1.3 and y > s[2] - 0.3 and y < s[4] + 1.3 end
        return r
    end
    while true do
        gear.wait(0.05)
        local jetzt = pruefe()
        if jetzt and drin then
            for i, s in ipairs(STELLEN) do
                if jetzt[i] and not drin[i] then gear.script.call(s[6]) gear.wait(0.3) jetzt = pruefe() break end
            end
        end
        drin = jetzt
    end
end)
";
    }
}
