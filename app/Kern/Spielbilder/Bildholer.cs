using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Spielbilder
{
    public sealed class Bildholer
    {
        public const int Fassung = 2;
        readonly string spiel,
            paket,
            ziel;
        readonly Action<double> fort;
        readonly CancellationToken halt;
        Dictionary<string, object> plan;
        TexturArchiv tex;
        public readonly List<string> Fehlt = new List<string>();

        public Bildholer(string spiel, string paket, string ziel, Action<double> fort, CancellationToken halt)
        {
            this.spiel = spiel;
            this.paket = paket;
            this.ziel = ziel;
            this.fort = fort ?? (x => { });
            this.halt = halt;
        }

        public static string Mangel(string spiel)
        {
            if (string.IsNullOrEmpty(spiel) || !Directory.Exists(spiel))
                return "ordner";
            foreach (var n in new[] { "texture.pak", "models.pak" })
            {
                var f = new FileInfo(Path.Combine(spiel, "PAK", n));
                if (!f.Exists)
                    return n;
                if (f.Length < 1 << 20)
                    return n;
            }
            return null;
        }

        public void Los()
        {
            plan = Js.Lesen(File.ReadAllText(Path.Combine(paket, "bauplan.json")));
            foreach (var o in new[] { "tex", "bildchen", "bilder" })
                Directory.CreateDirectory(Path.Combine(ziel, o));
            using (tex = new TexturArchiv(Path.Combine(spiel, "PAK", "texture.pak")))
            {
                Modelle();
                fort(.35);
                Texturen();
                fort(.8);
                Bilder();
                fort(1);
            }
        }

        string Z(params string[] p) => Path.Combine(new[] { ziel }.Concat(p).ToArray());

        static int I(object o) => Convert.ToInt32(o);

        static object[] A(object o) => (object[])o;

        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;

        void Modelle()
        {
            using (var pak = new ModellPak(Path.Combine(spiel, "PAK", "models.pak")))
            {
                var f = new Figuren(pak);
                var liste = plan.Liste("modelle").Select(D).ToList();
                var netze = new Figuren.Netzwerk[liste.Count];
                int fertig = 0;
                Parallel.For(
                    0,
                    liste.Count,
                    new ParallelOptions { CancellationToken = halt, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) },
                    i =>
                    {
                        var m = liste[i];
                        var flick = m.TryGetValue("f", out var x) ? D(x) : null;
                        var name = (string)(flick != null && flick.TryGetValue("aus", out var a) ? a : m["n"]);
                        try
                        {
                            if (pak.Hat(name))
                            {
                                var n = f.Lies(name);
                                if (n != null && flick != null)
                                {
                                    if ((string)flick["h"] == Figuren.Kennung(n))
                                        Figuren.Ausbessern(n, flick);
                                    else if (flick.ContainsKey("w"))
                                        n = null;
                                }
                                netze[i] = n;
                            }
                        }
                        catch (Exception e) when (!(e is OperationCanceledException) && !(e is OutOfMemoryException)) { }
                        fort(.3 * Interlocked.Increment(ref fertig) / liste.Count);
                    }
                );
                var modelle = new Dictionary<string, object>();
                for (int i = 0; i < liste.Count; i++)
                {
                    var n = (string)liste[i]["n"];
                    if (netze[i] == null)
                    {
                        Fehlt.Add(n);
                        continue;
                    }
                    var m = f.Schreibe(netze[i], A(liste[i]["t"]));
                    if (liste[i].TryGetValue("l", out var l))
                        m["licht"] = l;
                    modelle[n] = m;
                }
                if (modelle.Count < liste.Count / 2)
                    throw new InvalidDataException("models.pak");
                var helden = new List<object>();
                foreach (var h in plan.Liste("helden").Select(D))
                {
                    if (!modelle.TryGetValue((string)h["body"], out var k))
                        continue;
                    var kn = new HashSet<string>((string[])D(k)["bn"]);
                    var bew = new Dictionary<string, object>();
                    foreach (var b in D(h["bew"]))
                    {
                        halt.ThrowIfCancellationRequested();
                        var w = f.Bewegung((string)b.Value, kn);
                        if (w != null)
                            bew[b.Key] = w;
                        else
                            Fehlt.Add((string)b.Value);
                    }
                    h["bew"] = bew;
                    if (h.TryGetValue("unter", out var u) && !modelle.ContainsKey((string)u))
                        h.Remove("unter");
                    helden.Add(h);
                }
                var aus = plan.Where(p => p.Key != "modelle" && p.Key != "texturen" && p.Key != "leib" && p.Key != "bilder")
                    .ToDictionary(p => p.Key, p => p.Value);
                aus["helden"] = helden;
                aus["modelle"] = modelle;
                aus["dinge"] = plan.Liste("dinge").Select(D).Where(d => modelle.ContainsKey((string)d["m"])).ToList();
                Namen(aus);
                File.WriteAllBytes(Z("alles.bin"), f.Daten());
                File.WriteAllText(Z("alles.json"), Js.Schreiben(aus));
            }
        }

        void Namen(Dictionary<string, object> aus)
        {
            Karte.Spieltexte t;
            try
            {
                t = new Karte.Spieltexte(spiel);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return;
            }
            string N(string k, string sonst)
            {
                var s = t.Hole(Ancaria.Kern.Karte.Spieltexte.Schluessel(k).ToString());
                return string.IsNullOrWhiteSpace(s)
                    ? sonst
                    : string.Join(" ", s.Replace("<t>", " ").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            }
            var sets = new Dictionary<string, string>();
            foreach (var s in plan.Liste("sets").Select(D))
            {
                var alt = (string)s["n"];
                s["n"] = N("SetName" + I(s["nr"]), alt);
                if (!sets.ContainsKey(alt))
                    sets[alt] = (string)s["n"];
                var tn = A(s["tn"]);
                s["tn"] = A(s["t"]).Select((x, i) => N(I(x).ToString(), i < tn.Length ? (string)tn[i] : "")).ToArray();
            }
            foreach (var d in ((IEnumerable<Dictionary<string, object>>)aus["dinge"]))
            {
                if ((string)d["n"] != "")
                    d["n"] = N(I(d["i"]).ToString(), (string)d["n"]);
                if (sets.TryGetValue((string)d["g"], out var g))
                    d["g"] = g;
            }
        }

        int Nummer(string nr, string name)
        {
            int i = int.Parse(nr);
            return string.Equals(tex.Name(i), name, StringComparison.OrdinalIgnoreCase) ? i : tex.Nummer(name);
        }

        void Texturen()
        {
            var t = D(plan["texturen"]);
            int fertig = 0;
            Parallel.ForEach(
                t,
                new ParallelOptions { CancellationToken = halt, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) },
                p =>
                {
                    int i = Nummer(p.Key, (string)p.Value);
                    var b = i < 0 ? null : tex.Bild(i);
                    if (b == null)
                        lock (Fehlt)
                            Fehlt.Add((string)p.Value);
                    else
                        File.WriteAllBytes(Z("tex", p.Key + ".webp"), b.Png());
                    fort(.35 + .4 * Interlocked.Increment(ref fertig) / t.Count);
                }
            );
            var s = Hol("GLADIATOR_BELT_LEATHER.TGA");
            if (t.TryGetValue("7203", out var n) && Nummer("7203", (string)n) is int g && g >= 0)
                s = tex.Bild(g);
            if (s != null)
                File.WriteAllBytes(Z("tex", "900001.webp"), Schurz(s).Png());
        }

        Rohbild Hol(string name)
        {
            int i = tex.Nummer(name);
            return i < 0 ? null : tex.Bild(i);
        }

        static Rohbild Schurz(Rohbild stoff)
        {
            var q = stoff.Skaliert(1024, 1024);
            for (int i = 0; i < q.D.Length; i += 4)
            {
                double hell = Math.Max(0, Math.Min(1, ((q.D[i] + q.D[i + 1] + q.D[i + 2]) / 3.0 - 105) / 60));
                q.D[i] = Malen.Byte(q.D[i] * (1.02 - .22 * hell));
                q.D[i + 1] = Malen.Byte(q.D[i + 1] * (.86 - .19 * hell));
                q.D[i + 2] = Malen.Byte(q.D[i + 2] * (.7 - .2 * hell));
            }
            var g = new Rohbild(1024, 138);
            var seite = q.Teil(0, 364, 290, 502);
            var vorn = q.Teil(290, 364, 540, 502);
            var glatt = q.Teil(0, 368, 280, 433);
            var hinten = new Rohbild(280, 138);
            hinten.Legen(glatt, 0, 4);
            hinten.Legen(glatt, 0, 71);
            g.Legen(vorn, 387, 0);
            g.Legen(seite, 637, 0);
            g.Legen(seite.Gespiegelt(true, false), 97, 0);
            var rest = hinten.Teil(0, 0, 97, 138);
            g.Legen(rest, 927, 0);
            g.Legen(rest.Gespiegelt(true, false), 0, 0);
            for (int y = 0; y < 138; y++)
            {
                int rand = Math.Min(y, 137 - y);
                double f = Math.Max(0, Math.Min(1, .3 + rand / 7.0)) * (rand > 3 && rand < 7 ? 1.3 : 1);
                for (int x = 0; x < 1024; x++)
                {
                    int o = 4 * (y * 1024 + x);
                    for (int k = 0; k < 3; k++)
                        g.D[o + k] = Malen.Byte(g.D[o + k] * f);
                    g.D[o + 3] = 255;
                }
            }
            var aus = new Rohbild(1024, 1024);
            for (int i = 0; i < aus.D.Length; i += 4)
            {
                aus.D[i] = 40;
                aus.D[i + 1] = 28;
                aus.D[i + 2] = 20;
            }
            aus.Legen(q.Teil(0, 560, 1024, 1024), 0, 560);
            for (int y = 0; y < 166; y++)
                aus.Legen(g.Teil(0, Math.Max(0, Math.Min(137, y - 12)), 1024, Math.Max(0, Math.Min(137, y - 12)) + 1), 0, y);
            return aus;
        }

        void Bilder()
        {
            var l = plan.Liste("bilder").Select(D).ToList();
            int fertig = 0;
            foreach (var b in l)
            {
                halt.ThrowIfCancellationRequested();
                var name = (string)b["z"];
                Rohbild r = null;
                int breit = b.TryGetValue("b", out var bb) ? I(bb) : 0;
                if (b.TryGetValue("q", out var q))
                {
                    r = Hol((string)q);
                    if (r != null)
                    {
                        var k = b.TryGetValue("box", out var bx)
                            ? A(bx).Select(v => Convert.ToDouble(v) * r.B / 256).ToArray()
                            : new double[] { 0, 0, r.B, r.H };
                        r = r.Skaliert(breit, (int)Math.Round((k[3] - k[1]) * breit / (k[2] - k[0])), k[0], k[1], k[2], k[3]);
                    }
                }
                else if (b.TryGetValue("tafel", out var tf))
                    r = Tafel(A(tf).Select(z => A(z).Cast<string>().ToArray()).ToArray(), b.ContainsKey("vorn"), breit);
                else
                    switch ((string)b["art"])
                    {
                        case "logo":
                            r = Logo();
                            r = r?.Skaliert(breit, r.H * breit / r.B);
                            break;
                        case "karte":
                            r = Karte();
                            break;
                        case "leder":
                            r = Leder();
                            break;
                        case "tab_leer":
                            r = LeereZunge()?.Skaliert(breit, breit * 101 / 64);
                            break;
                        case "form_schild":
                            r = Schild();
                            break;
                        case "form_einband_l":
                            r = Einband("einband_l");
                            break;
                        case "form_einband_r":
                            r = Einband("einband_r");
                            break;
                        case "form_deckel":
                            r = Deckel();
                            break;
                    }
                if (r == null)
                {
                    Fehlt.Add(name);
                    r = new Rohbild(4, 4);
                }
                r.Ablegen(Z("bilder", name));
                fort(.8 + .2 * ++fertig / l.Count);
            }
        }

        Rohbild Tafel(string[][] n, bool vorn, int breit)
        {
            var g = new Rohbild(256 * n[0].Length, 256 * n.Length);
            bool da = false;
            for (int i = 3; i < g.D.Length; i += 4)
                g.D[i] = 255;
            for (int y = 0; y < n.Length; y++)
            for (int x = 0; x < n[y].Length; x++)
            {
                var t = Hol(n[y][x]);
                if (t == null)
                    continue;
                da = true;
                if (t.B != 256)
                    t = t.Skaliert(256, 256);
                if (!vorn || y < n.Length - 1)
                {
                    g.Legen(t.Deckend(), 256 * x, 256 * y);
                    continue;
                }
                int o = 256 * y;
                if (x == 0)
                    Auslauf(g, o);
                g.Auflegen(t, 256 * x, o);
            }
            return da ? g.Skaliert(breit, g.H * breit / g.B) : null;
        }

        static void Auslauf(Rohbild g, int o)
        {
            var f = new float[3][];
            for (int k = 0; k < 3; k++)
            {
                var r = new float[g.B * 3];
                for (int x = 0; x < g.B; x++)
                {
                    float s = 0;
                    for (int j = 1; j <= 25; j++)
                        s += g.D[4 * ((o - j) * g.B + x) + k];
                    r[x] = r[g.B + x] = r[2 * g.B + x] = s / 25;
                }
                f[k] = Malen.Weich(r, g.B, 3, 15);
            }
            for (int j = 0; j + o < g.H; j++)
            {
                double m = Math.Max(0, 150 - j) / 255.0;
                for (int x = 0; x < g.B; x++)
                {
                    int z = 4 * ((o + j) * g.B + x);
                    for (int k = 0; k < 3; k++)
                        g.D[z + k] = Malen.Byte(f[k][g.B + x] * m + (k == 1 ? 8 : 6) * (1 - m));
                }
            }
        }

        Rohbild LeereZunge()
        {
            var t = Hol("GUI_BOOK_TABS.TGA")?.Skaliert(256, 404, 64, 153, 128, 254);
            if (t == null)
                return null;
            int unten = (int)(404 * .62),
                oben = (int)(404 * .09),
                s = 404 - unten;
            var u = t.Teil(0, unten, 256, 404);
            int n = 0;
            for (int y = unten; y > oben; y -= s, n++)
            {
                var k = n % 2 == 0 ? u.Gespiegelt(false, true) : u;
                int von = Math.Max(y - s, oben);
                t.Legen(k.Teil(0, von - (y - s), 256, s), 0, von);
            }
            return t;
        }

        Rohbild Logo()
        {
            var datei = Path.Combine(spiel, "Gold.jpg");
            Rohbild Eigener() => Malen.Lies(Path.Combine(paket, "roh", "schriftzug.png"));
            if (!File.Exists(datei))
                return Eigener();
            Rohbild q;
            try
            {
                q = Malen.Lies(datei);
            }
            catch (ArgumentException)
            {
                return Eigener();
            }
            int x0 = q.B,
                y0 = q.H,
                x1 = 0,
                y1 = 0;
            for (int y = 0; y < q.H; y++)
            for (int x = 0; x < q.B; x++)
            {
                int o = 4 * (y * q.B + x);
                double r = q.D[o] / 255.0,
                    g = q.D[o + 1] / 255.0,
                    b = q.D[o + 2] / 255.0,
                    al = Math.Max(0, Math.Min(1, (1 - Math.Min(r, Math.Min(g, b)) - .05) / .45));
                if (al <= 0)
                {
                    q.D[o + 3] = 0;
                    continue;
                }
                double F(double v) => Math.Max(0, Math.Min(1, (v - (1 - al)) / Math.Max(al, 1e-3)));
                r = F(r);
                g = F(g);
                b = F(b);
                double hi = Math.Max(r, Math.Max(g, b)),
                    lo = Math.Min(r, Math.Min(g, b)),
                    k = Math.Max(Math.Min(1, (hi - lo) * 3.2), al > .6 ? Math.Max(0, Math.Min(1, (hi - .93) / .07)) : 0);
                if (hi >= .45)
                {
                    r = r * k + .05 * (1 - k);
                    g = g * k + .03 * (1 - k);
                    b = b * k + .02 * (1 - k);
                }
                q.D[o] = Malen.Byte(r * 255);
                q.D[o + 1] = Malen.Byte(g * 255);
                q.D[o + 2] = Malen.Byte(b * 255);
                q.D[o + 3] = Malen.Byte(al * 255);
                if (al * 255 > 20)
                {
                    x0 = Math.Min(x0, x);
                    x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y);
                    y1 = Math.Max(y1, y);
                }
            }
            return x1 <= x0
                ? Eigener()
                : q.Teil(Math.Max(0, x0 - 10), Math.Max(0, y0 - 10), Math.Min(q.B, x1 + 11), Math.Min(q.H, y1 + 11));
        }

        Rohbild Karte()
        {
            var g = new Rohbild(2048, 2048);
            bool da = false;
            for (int i = 0; i < g.D.Length; i += 4)
            {
                g.D[i] = 22;
                g.D[i + 1] = 11;
                g.D[i + 2] = 6;
                g.D[i + 3] = 255;
            }
            for (int z = 0; z < 8; z++)
            for (int s = 0; s < 8; s++)
            {
                var t = Hol("UI_WORLDMAPX" + z + s + ".TGA");
                if (t == null || t.B != 256 || t.H != 256)
                    continue;
                da = true;
                for (int i = 0; i < t.D.Length; i += 4)
                    t.D[i + 3] = 255;
                g.Legen(t, 256 * s, 256 * z);
            }
            return da ? g.Skaliert(1500, 1500) : null;
        }

        Rohbild Leder()
        {
            var t = Hol("GUI_MAIN_ORNAMENT.TGA")?.Skaliert(768, 768);
            if (t != null)
                for (int i = 0; i < t.D.Length; i++)
                    t.D[i] = i % 4 == 3 ? (byte)255 : Malen.Byte(t.D[i] * .62);
            return t;
        }

        const int P = 34;
        const double EL = 7.4,
            ER = 104.6,
            EO = .9,
            EU = 59.5,
            M = 56;

        Rohbild Eigen(string n)
        {
            var f = Malen.Lies(Path.Combine(paket, "roh", n + ".jpg"));
            var d = Malen.Lies(Path.Combine(paket, "roh", n + ".png"));
            for (int i = 3; i < f.D.Length; i += 4)
                f.D[i] = d.D[i - 3];
            return f;
        }

        Rohbild Ecke(double gr)
        {
            var e = Hol("GUI_MAIN_12.TGA");
            if (e == null)
                return null;
            double s = e.B / 256.0;
            int n = (int)Math.Round(gr * P);
            e = e.Skaliert(n, n, 147.75 * s, 57.25 * s, 188.75 * s, 98.25 * s);
            double[] ton = { 1.02, .90, .70 };
            for (int i = 0; i < e.D.Length; i += 4)
            {
                double l = Math.Pow(Math.Min(1, (e.D[i] + e.D[i + 1] + e.D[i + 2]) / 765.0 * 1.22), .88) * 255;
                for (int k = 0; k < 3; k++)
                    e.D[i + k] = Malen.Byte(l * ton[k] + e.D[i + k] * .12);
            }
            return e;
        }

        static void MitSchatten(Rohbild u, Rohbild e, int x, int y)
        {
            if (e == null)
                return;
            int r = 14,
                b = e.B + 2 * r,
                h = e.H + 2 * r;
            var s = new float[b * h];
            for (int j = 0; j < e.H; j++)
            for (int i = 0; i < e.B; i++)
                s[(j + r + 4) * b + i + r + 3] = e.D[4 * (j * e.B + i) + 3] / 255f;
            s = Malen.Weich(s, b, h, 3.2);
            Dunkler(u, s, b, h, x - r, y - r, .72, 1);
            u.Auflegen(e, x, y);
        }

        static void Dunkler(Rohbild u, float[] s, int b, int h, int x0, int y0, double stark, double mal)
        {
            for (int j = Math.Max(0, -y0); j < h && j + y0 < u.H; j++)
            for (int i = Math.Max(0, -x0); i < b && i + x0 < u.B; i++)
            {
                double f = 1 - stark * Math.Min(1, s[j * b + i] * mal);
                int o = 4 * ((j + y0) * u.B + i + x0);
                for (int k = 0; k < 3; k++)
                    u.D[o + k] = Malen.Byte(u.D[o + k] * f);
            }
        }

        static int R(double v) => (int)Math.Round(v * P);

        Rohbild Einband(string n)
        {
            var b = Eigen(n);
            bool links = n.EndsWith("_l");
            const double gr = 4.9,
                o = .16;
            var e = Ecke(gr);
            if (e == null)
                return b;
            foreach (var unten in new[] { false, true })
                MitSchatten(
                    b,
                    e.Gespiegelt(links, unten),
                    R(links ? EL - o : ER + o - gr) - (links ? 0 : R(M)),
                    R(unten ? EU + o - gr : EO - o)
                );
            return b;
        }

        Rohbild Schild()
        {
            var q = Hol("GUI_MAIN_12.TGA");
            if (q == null)
                return null;
            double s = q.B / 256.0;
            int h = (int)Math.Round(2.5 * P),
                w = (int)Math.Round(h * 438 / 124.0),
                m = w / 2,
                mehr = 60 + R(1.9);
            var f = q.Skaliert(w, h, 31.5 * s, 143.5 * s, 141 * s, 174.5 * s);
            var g = new Rohbild(w - 60 + mehr, h);
            g.Legen(f.Teil(0, 0, m - 30, h), 0, 0);
            g.Legen(f.Skaliert(mehr, h, m - 30, 0, m + 30, h), m - 30, 0);
            g.Legen(f.Teil(m + 30, 0, w, h), m - 30 + mehr, 0);
            for (int i = 0; i < g.D.Length; i += 4)
            {
                g.D[i] = Malen.Byte(g.D[i] * 1.10 + 4);
                g.D[i + 1] = Malen.Byte(g.D[i + 1] * .99 + 4);
                g.D[i + 2] = Malen.Byte(g.D[i + 2] * .82 + 4);
            }
            return g;
        }

        Rohbild Deckel()
        {
            var b = Eigen("deckel");
            double mx = M + 2.3 + (ER - M - 2.3) / 2,
                my = (EO + EU) / 2,
                g = 38.6;
            var orn = Hol("GUI_MAIN_ORNAMENT.TGA")?.Skaliert(1024, 1024);
            if (orn != null)
            {
                var gr = new float[1 << 20];
                for (int i = 0; i < gr.Length; i++)
                    gr[i] = .299f * orn.D[4 * i] + .587f * orn.D[4 * i + 1] + .114f * orn.D[4 * i + 2];
                var f = Malen.Weich(gr, 1024, 1024, .8);
                var w16 = Malen.Weich(gr, 1024, 1024, 16);
                for (int i = 0; i < gr.Length; i++)
                    gr[i] = Math.Max(0, Math.Min(1, (f[i] - w16[i]) / 26 + .18f));
                int n = R(g),
                    x0 = (int)((mx - g / 2 - M) * P),
                    y0 = (int)((my - g / 2 + 1) * P);
                var w = new float[n * n];
                var kreis = new float[n * n];
                Parallel.For(0, n, y =>
                {
                    for (int x = 0; x < n; x++)
                    {
                        double u = (x + .5) / n,
                            v = (y + .5) / n,
                            d = Math.Sqrt((u - .5) * (u - .5) + (v - .5) * (v - .5)),
                            t = Math.Max(0, Math.Min(1, (.485 - d) / .023));
                        t = t * t * (3 - 2 * t);
                        if (t <= 0)
                            continue;
                        double px = u * 975 + 24,
                            py = v * 975 + 24;
                        int i = (int)px,
                            j = (int)py;
                        px -= i;
                        py -= j;
                        int o = j * 1024 + i;
                        w[y * n + x] = (float)(
                            t * ((gr[o] * (1 - px) + gr[o + 1] * px) * (1 - py) + (gr[o + 1024] * (1 - px) + gr[o + 1025] * px) * py)
                        );
                        kreis[y * n + x] = (float)t;
                    }
                });
                var hoch = Malen.Weich(w, n, n, 1.1);
                var wo = Malen.Wolke(n, n, 3 * P, 960, 5);
                double lx = -.46,
                    ly = -.62,
                    lz = .64,
                    ll = Math.Sqrt(lx * lx + ly * ly + lz * lz);
                lx /= ll;
                ly /= ll;
                lz /= ll;
                double hx = lx,
                    hy = ly,
                    hz = lz + 1,
                    hl = Math.Sqrt(hx * hx + hy * hy + hz * hz);
                hx /= hl;
                hy /= hl;
                hz /= hl;
                double[] gold =  { 192, 134, 62 },
                    glanz =  { 1, .93, .8 };
                Parallel.For(1, n - 1, y =>
                {
                    for (int x = 1; x < n - 1; x++)
                    {
                        int q = y * n + x,
                            o = 4 * ((y + y0) * b.B + x + x0);
                        double k = kreis[q];
                        if (k <= 0 || y + y0 < 0 || y + y0 >= b.H || x + x0 >= b.B)
                            continue;
                        double nx = -(hoch[q + 1] - hoch[q - 1]) / 2 * .085 * P,
                            ny = -(hoch[q + n] - hoch[q - n]) / 2 * .085 * P,
                            nl = Math.Sqrt(nx * nx + ny * ny + 1),
                            hell = Math.Max(0, (nx * lx + ny * ly + lz) / nl),
                            L = .34 + .95 * hell / lz,
                            sp = .17 * 255 * (Math.Pow(Math.Max(0, (nx * hx + ny * hy + hz) / nl), 14) - Math.Pow(hz, 14)),
                            m = w[q] * Math.Max(.08, Math.Min(.8, .42 + wo[q] * 1.2)),
                            auf = (1 - .38 * k * (1 - w[q])) / (1 - .38 * k);
                        for (int c = 0; c < 3; c++)
                            b.D[o + c] = Malen.Byte((b.D[o + c] / 1.29 * auf * (1 - m) + gold[c] * m) * L + sp * glanz[c]);
                    }
                });
            }
            var l = Logo();
            if (l != null)
            {
                int lb = 27 * P;
                l = l.Skaliert(lb, lb * l.H / l.B);
                int rand = 70,
                    sb = lb + 2 * rand,
                    sh = l.H + 2 * rand,
                    x = (int)Math.Round((mx - M) * P - lb / 2.0),
                    y = (int)Math.Round((my + 1) * P - l.H / 2.0);
                var s = new float[sb * sh];
                for (int j = 0; j < l.H; j++)
                for (int i = 0; i < lb; i++)
                    s[(j + rand) * sb + i + rand] = l.D[4 * (j * lb + i) + 3] / 255f;
                Dunkler(b, Malen.Weich(s, sb, sh, .55 * P), sb, sh, x - rand, y - rand, .75, 1.5);
                Dunkler(b, Malen.Weich(s, sb, sh, 4), sb, sh, x - rand + 5, y - rand + 7, .7, 1);
                b.Auflegen(l, x, y);
            }
            const double eg = 6.6,
                ox = .16;
            var e = Ecke(eg);
            if (e != null)
                foreach (var unten in new[] { false, true })
                {
                    int y = R(unten ? EU + ox - eg : EO - ox);
                    MitSchatten(b, e.Gespiegelt(false, unten), R(ER + ox - eg) - R(M), y);
                    MitSchatten(b, e.Gespiegelt(true, unten), R(2.55), y);
                }
            return b;
        }
    }
}
