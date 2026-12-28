using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ancaria.Kern.Packer
{
    public static class Mischer
    {
        public static void Mische(Quelle q, IList<Aenderung> mods, string ziel, Action<string> stand = null)
        {
            stand = stand ?? (t => { });
            Action<string, byte[]> s = (n, d) =>
            {
                stand(n);
                Bin.SchreibeDatei(Path.Combine(ziel, n), d);
            };
            foreach (var p in new[] { Satzpak.Waffen, Satzpak.Kreaturen })
            {
                var l = mods.Select(m => p == Satzpak.Waffen ? m.Waffen : m.Kreaturen).Where(x => x.Count > 0).ToList();
                if (l.Count == 0)
                    continue;
                var d = q.Lies(p.Datei);
                var kopf = Bin.Teil(d, 0, 0x100);
                var saetze = new List<byte[]>();
                var ort = new Dictionary<uint, int>();
                for (int i = 0, n = (int)Bin.U32(d, 4); i < n; i++)
                {
                    var x = Bin.Teil(d, 0x100 + (long)i * p.Groesse, p.Groesse);
                    var t = Bin.U32(x, p.Schluessel);
                    if (p.LetzterGilt || !ort.ContainsKey(t))
                        ort[t] = i;
                    saetze.Add(x);
                }
                foreach (var m in l)
                foreach (var x in m)
                    if (ort.TryGetValue(x.Key, out var i))
                        saetze[i] = x.Value;
                    else
                    {
                        ort[x.Key] = saetze.Count;
                        saetze.Add(x.Value);
                    }
                s(p.Datei, p.Schreibe(kopf, saetze));
            }
            foreach (var sp in mods.SelectMany(m => m.Texte.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            {
                var n = "scripts\\" + sp + "\\global.res";
                var t = q.Hat(n) ? Texttabelle.Lies(q.Lies(n), n) : new SortedDictionary<uint, List<Texteintrag>>();
                foreach (var m in mods)
                    if (m.Texte.TryGetValue(sp, out var x))
                        foreach (var e in x)
                            t[e.Key] = e.Value;
                s(n, Texttabelle.Schreibe(t));
            }
            foreach (var o in mods.SelectMany(m => m.Skripte.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            {
                if (!q.Hat(o + "\\StartCode.bin"))
                    continue;
                var a = Skriptsatz.Lies(q, o);
                var start = new Schreiber().Bytes(a.Start);
                var qu = new Schreiber().Bytes(a.Quests);
                var po = new Schreiber().Bytes(a.Pool);
                var platz = new Dictionary<string, int>();
                for (int i = 0; i < a.Funktionen.Count; i++)
                    if (!platz.ContainsKey(a.Funktionen[i].Name))
                        platz[a.Funktionen[i].Name] = i;
                foreach (var m in mods)
                {
                    if (!m.Skripte.TryGetValue(o, out var x))
                        continue;
                    foreach (var f in x.Funktionen)
                        if (platz.TryGetValue(f.Name, out var i))
                            a.Funktionen[i] = f;
                        else
                        {
                            platz[f.Name] = a.Funktionen.Count;
                            a.Funktionen.Add(f);
                        }
                    var st = (byte[])x.Start.Clone();
                    foreach (var b in Skript.Befehle(st))
                        if (
                            b.Op == Skript.OpDialoge
                            && b.Laenge == 84
                            && Bin.U32(st, b.Ort + 4) == 0xFFFFFFFF
                            && platz.TryGetValue("Dialog:" + Bin.Name(st, b.Ort + 8, 64), out var k)
                        )
                            Bin.Setze32(st, b.Ort + 4 + 68, (uint)k + 1);
                    start.Bytes(st);
                    qu.Bytes(x.Quests);
                    po.Bytes(x.Pool);
                    foreach (var z in x.Questsaetze)
                    {
                        int id = Skriptsatz.QuestNr(z);
                        if (id == 0)
                            continue;
                        if (!a.HatQuests)
                        {
                            a.HatQuests = true;
                            a.Questsaetze.Add(new byte[Skriptsatz.Questsatz]);
                        }
                        int j = a.Questsaetze.FindIndex(y => Skriptsatz.QuestNr(y) == id);
                        if (j >= 0)
                            a.Questsaetze[j] = z;
                        else
                            a.Questsaetze.Add(z);
                    }
                }
                a.Tabellen(out var code, out var tab);
                s(o + "\\StartCode.bin", start.Fertig());
                s(o + "\\FunkCode.bin", code);
                s(o + "\\Vectoren.bin", tab);
                s(o + "\\QuestCode.bin", qu.Fertig());
                s(o + "\\questpoolcode.bin", po.Fertig());
            }
            if (mods.Any(m => m.Balance != null))
            {
                var a = q.Lies("bin\\Balance.bin");
                var r = (byte[])a.Clone();
                foreach (var m in mods)
                    if (m.Balance != null && m.Balance.Length == a.Length)
                        for (int i = 0; i < a.Length; i++)
                            if (m.Balance[i] != a[i])
                                r[i] = m.Balance[i];
                s("bin\\Balance.bin", r);
            }
            Verzeichnisse(q, mods, "PAK\\mixed.pak", "MIX", m => m.Bildgruppen, s);
            Verzeichnisse(q, mods, "PAK\\sndProfiles.pak", "SPF", m => m.Klangprofile, s);
            if (mods.Any(m => m.Klaenge.Count > 0))
                using (var e = q.Strom("PAK\\sound.pak"))
                {
                    var v = Verzeichnispak.Verzeichnis(e, "SND", "sound.pak", out var kopf);
                    var k = new SortedDictionary<int, Klang>();
                    foreach (var m in mods)
                    foreach (var x in m.Klaenge)
                        k[x.Key] = x.Value;
                    int n = Math.Max(v.Length, k.Keys.Max() + 1);
                    stand("PAK\\sound.pak");
                    Directory.CreateDirectory(Path.Combine(ziel, "PAK"));
                    using (var f = File.Create(Path.Combine(ziel, "PAK\\sound.pak")))
                    {
                        Bin.Setze32(kopf, 4, (uint)n);
                        f.Write(kopf, 0, 0x100);
                        var dir = new byte[n * 12];
                        f.Write(dir, 0, dir.Length);
                        for (int i = 0; i < n; i++)
                        {
                            byte[] d;
                            uint art;
                            if (k.TryGetValue(i, out var x))
                            {
                                d = x.Daten;
                                art = x.Art;
                            }
                            else
                            {
                                d = Verzeichnispak.Inhalt(e, v[i]);
                                art = v[i].Art;
                            }
                            Bin.Setze32(dir, i * 12, art);
                            Bin.Setze32(dir, i * 12 + 4, d.Length > 0 ? (uint)f.Position : 0);
                            Bin.Setze32(dir, i * 12 + 8, (uint)d.Length);
                            f.Write(d, 0, d.Length);
                        }
                        f.Position = 0x100;
                        f.Write(dir, 0, dir.Length);
                    }
                }
            Welt(q, mods, ziel, stand);
            foreach (var m in mods)
            foreach (var p in m.Zusatzpaks)
            {
                var n = m.Paknamen.TryGetValue(p.Key, out var x) ? x : p.Key;
                if (n.IndexOf("ITEMS99", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    if (!File.Exists(Path.Combine(ziel, n)))
                        s(n, p.Value);
                    continue;
                }
                var alt = File.Exists(Path.Combine(ziel, "PAK\\Items.pak"))
                    ? File.ReadAllBytes(Path.Combine(ziel, "PAK\\Items.pak"))
                    : q.Lies("PAK\\Items.pak");
                List<KeyValuePair<uint, byte[]>> l;
                byte[] kopf;
                using (var e = new MemoryStream(alt))
                {
                    var v = Verzeichnispak.Verzeichnis(e, "ITM", "Items.pak", out kopf);
                    l = v.Select(y => new KeyValuePair<uint, byte[]>(y.Art, Verzeichnispak.Inhalt(e, y))).ToList();
                }
                using (var e = new MemoryStream(p.Value))
                    foreach (var y in Verzeichnispak.Verzeichnis(e, "ITM", n, out _))
                    {
                        var d = Verzeichnispak.Inhalt(e, y);
                        if (d.Length != 128 || d[0x37] == 0)
                            continue;
                        int t = Bin.U16(d, 0x76);
                        Bin.Setze16(d, 0x76, 0);
                        while (l.Count <= t)
                            l.Add(new KeyValuePair<uint, byte[]>(0, new byte[0]));
                        l[t] = new KeyValuePair<uint, byte[]>(y.Art, d);
                    }
                s("PAK\\Items.pak", Verzeichnispak.Schreibe(kopf, l));
            }
            foreach (var m in mods)
                if (m.Bewegungen != null)
                {
                    stand("scripts\\custommotion.txt");
                    Directory.CreateDirectory(Path.Combine(ziel, "scripts"));
                    using (var f = new FileStream(Path.Combine(ziel, "scripts\\custommotion.txt"), FileMode.Append))
                        f.Write(m.Bewegungen, 0, m.Bewegungen.Length);
                }
        }

        static void Verzeichnisse(
            Quelle q,
            IList<Aenderung> mods,
            string n,
            string kennung,
            Func<Aenderung, SortedDictionary<int, byte[]>> f,
            Action<string, byte[]> s
        )
        {
            if (!mods.Any(m => f(m).Count > 0))
                return;
            List<KeyValuePair<uint, byte[]>> l;
            byte[] kopf;
            using (var e = q.Strom(n))
            {
                var v = Verzeichnispak.Verzeichnis(e, kennung, n, out kopf);
                l = v.Select(x => new KeyValuePair<uint, byte[]>(x.Art, Verzeichnispak.Inhalt(e, x))).ToList();
            }
            foreach (var m in mods)
            foreach (var x in f(m))
            {
                while (l.Count <= x.Key)
                    l.Add(new KeyValuePair<uint, byte[]>(99, new byte[16]));
                l[x.Key] = new KeyValuePair<uint, byte[]>(l[x.Key].Key, x.Value);
            }
            s(n, Verzeichnispak.Schreibe(kopf, l));
        }

        static void Welt(Quelle q, IList<Aenderung> mods, string ziel, Action<string> stand)
        {
            var obj = new SortedDictionary<uint, byte[]>();
            var fel = new SortedDictionary<uint, Sektor>();
            foreach (var m in mods)
            {
                foreach (var o in m.Objekte)
                    obj[o.Key] = o.Value;
                foreach (var f in m.Sektoren)
                    fel[f.Key] = f.Value;
            }
            if (obj.Count > 0)
            {
                stand("World\\Static.PAK");
                var d = q.Lies("World\\Static.PAK");
                int n = (int)Bin.U32(d, 4),
                    ges = Math.Max(n, (int)obj.Keys.Max() + 1),
                    schub = (ges - n) * 12;
                var r = new byte[d.Length + schub + (ges - n) * 64];
                Buffer.BlockCopy(d, 0, r, 0, 0x100);
                Bin.Setze32(r, 4, (uint)ges);
                for (int i = 0; i < ges; i++)
                {
                    int e = 0x100 + i * 12;
                    if (i < n)
                    {
                        Buffer.BlockCopy(d, e, r, e, 12);
                        Bin.Setze32(r, e + 4, Bin.U32(d, e + 4) + (uint)schub);
                    }
                    else
                    {
                        Bin.Setze32(r, e, 134);
                        Bin.Setze32(r, e + 4, (uint)(d.Length + schub + (i - n) * 64));
                        Bin.Setze32(r, e + 8, 64);
                    }
                }
                Buffer.BlockCopy(d, 0x100 + n * 12, r, 0x100 + ges * 12, d.Length - 0x100 - n * 12);
                foreach (var o in obj)
                    Buffer.BlockCopy(o.Value, 0, r, (int)Bin.U32(r, 0x100 + (int)o.Key * 12 + 4), 64);
                Bin.SchreibeDatei(Path.Combine(ziel, "World\\Static.PAK"), r);
            }
            if (fel.Count > 0)
            {
                stand("World\\sectors.wldx");
                var k = q.Lies("World\\sectors.keyx");
                int n = (int)Bin.U32(k, 4);
                var ort = new Dictionary<uint, int>();
                for (int i = 0; i < n; i++)
                    ort[Bin.U32(k, 0x100 + i * Sektor.Groesse + 0x24)] = 0x100 + i * Sektor.Groesse;
                var neu = new Schreiber();
                int dazu = 0;
                Directory.CreateDirectory(Path.Combine(ziel, "World"));
                using (var f = File.Create(Path.Combine(ziel, "World\\sectors.wldx")))
                {
                    using (var e = q.Strom("World\\sectors.wldx"))
                        e.CopyTo(f, 1 << 20);
                    uint letzte = ort.Keys.Max();
                    var zellen = new HashSet<uint>(ort.Values.Select(o => Bin.U32(k, o + 0x20)));
                    foreach (var x in fel.Values)
                    {
                        if (!ort.ContainsKey(x.Nr))
                        {
                            if (!Sektor.NimmtGear(x, letzte, zellen))
                                continue;
                            letzte = x.Nr;
                            zellen.Add(x.Zelle);
                        }
                        var s = (byte[])x.Satz.Clone();
                        Bin.Setze32(s, 0xEC, (uint)f.Position);
                        Bin.Setze32(s, 0xF0, (uint)x.Strom.Length);
                        f.Write(x.Strom, 0, x.Strom.Length);
                        if (ort.TryGetValue(x.Nr, out var o))
                            Buffer.BlockCopy(s, 0, k, o, s.Length);
                        else
                        {
                            neu.Bytes(s);
                            dazu++;
                        }
                    }
                }
                Bin.Setze32(k, 4, (uint)(n + dazu));
                Bin.SchreibeDatei(Path.Combine(ziel, "World\\sectors.keyx"), new Schreiber().Bytes(k).Bytes(neu.Fertig()).Fertig());
            }
        }

        static bool Draussen(string p) => p.Contains("..") || p.Contains(":") || p.StartsWith("\\") || p.StartsWith("/");

        public static void Flicken(Quelle q, string modordner, string ziel, Action<string> unlesbar = null)
        {
            var o = Path.Combine(modordner, "overlay.txt");
            if (!File.Exists(o))
                return;
            foreach (var z in File.ReadAllLines(o))
            {
                var w = Regex.Match(z, @"^\s*([^#=]+?)\s*=\s*(?:patch:)?\s*(.*?)\s*$");
                if (!w.Success || Draussen(w.Groups[1].Value) || Draussen(w.Groups[2].Value))
                    continue;
                var g = Regex.Match(z, @"^\s*([^#=]+?)\s*=\s*(?!patch:)(\S.*?)\s*$");
                if (g.Success && File.Exists(Path.Combine(modordner, g.Groups[2].Value)))
                {
                    Bin.SchreibeDatei(Path.Combine(ziel, g.Groups[1].Value), File.ReadAllBytes(Path.Combine(modordner, g.Groups[2].Value)));
                    continue;
                }
                var m = Regex.Match(z, @"^\s*([^#=]+?)\s*=\s*patch:\s*(.+?)\s*$");
                if (!m.Success)
                    continue;
                var fl = Path.Combine(modordner, m.Groups[2].Value);
                var t = File.Exists(fl) ? File.ReadAllText(fl) : "";
                var d = q.Lies(m.Groups[1].Value);
                var k = Regex.Match(t, @"size = (\d+), crc32 = (\d+)");
                if (d == null || !k.Success || int.Parse(k.Groups[1].Value) != d.Length || uint.Parse(k.Groups[2].Value) != Bin.Crc32(d))
                {
                    if (unlesbar == null)
                        throw new InvalidDataException(m.Groups[1].Value);
                    unlesbar(m.Groups[1].Value);
                    continue;
                }
                var r = new Schreiber();
                int bei = 0;
                foreach (Match e in Regex.Matches(t, @"\{(\d+),'([0-9a-f]*)'(?:,(\d+))?\}"))
                {
                    int ort = int.Parse(e.Groups[1].Value);
                    var h = e.Groups[2].Value;
                    r.Bytes(d, bei, ort - bei);
                    var b = new byte[h.Length / 2];
                    for (int i = 0; i < b.Length; i++)
                        b[i] = Convert.ToByte(h.Substring(i * 2, 2), 16);
                    r.Bytes(b);
                    bei = ort + (e.Groups[3].Success ? int.Parse(e.Groups[3].Value) : b.Length);
                }
                r.Bytes(d, bei, d.Length - bei);
                Bin.SchreibeDatei(Path.Combine(ziel, m.Groups[1].Value), r.Fertig());
            }
        }
    }
}
