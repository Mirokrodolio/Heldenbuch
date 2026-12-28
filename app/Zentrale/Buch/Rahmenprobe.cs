using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Wpf;

namespace Ancaria.Zentrale
{
    sealed class Rahmenprobe
    {
        readonly Buchfenster f;
        readonly WebView2 web;
        readonly Buchrahmen r;
        readonly List<string> l = new List<string>();
        Buchrahmen.P maus;
        bool taste;
        Buchrahmen.R platz = new Buchrahmen.R
        {
            l = -12000,
            o = 0,
            r = -12000 + 3840,
            u = 2088,
        };

        public Rahmenprobe(Buchfenster b, WebView2 w, Buchrahmen a)
        {
            f = b;
            web = w;
            r = a;
        }

        [System.Runtime.InteropServices.DllImport("user32")]
        static extern IntPtr WindowFromPoint(Buchrahmen.P p);

        [System.Runtime.InteropServices.DllImport("user32")]
        static extern IntPtr GetAncestor(IntPtr h, uint w);

        bool Buch() => GetAncestor(WindowFromPoint(maus), 2) == new System.Windows.Interop.WindowInteropHelper(f).Handle;

        void Ist(string n, bool ok, object g = null) => l.Add((ok ? "PASS " : "FAIL ") + n + (g == null ? "" : ": " + g));

        async Task<string> Js(string s) => await web.ExecuteScriptAsync(s);

        void Zeig(double x, double y)
        {
            var o = r.Ort;
            maus = new Buchrahmen.P { x = (int)(o.l + x / 112 * o.B), y = (int)(o.o + y / 62 * o.H) };
        }

        bool Passt()
        {
            var o = r.Ort;
            return Math.Abs(o.B / (double)o.H - Buchrahmen.Verhaeltnis) < .006;
        }

        async Task Ziehe(int ecke, int dx, int dy)
        {
            Zeig(ecke == 5 || ecke == 8 ? 104 : 8, ecke > 5 ? 59 : 1);
            taste = true;
            r.Groesse(ecke);
            await Task.Delay(120);
            for (int i = 1; i <= 5; i++)
            {
                maus.x += dx / 5;
                maus.y += dy / 5;
                await Task.Delay(40);
            }
            taste = false;
            await Task.Delay(150);
        }

        public async Task<List<string>> Los()
        {
            try
            {
                Ist("Fenster ohne Rahmen", r.Frei && f.WindowStyle == WindowStyle.None);
                r.Zeiger = () => maus;
                r.Taste = () => taste;
                r.Flaeche = x => platz;
                if (File.Exists(r.Merkdatei))
                    File.Delete(r.Merkdatei);
                foreach (
                    var (n, x, y, buch) in new[]
                    {
                        ("Mitte der Seite", 30.0, 30.0, true),
                        ("Rand oben links neben dem Buch", 3, 3, false),
                        ("Einband oben", 40, 2, true),
                        ("neben dem Buch rechts unten", 109, 58, false),
                        ("Registerzunge rechts", 108, 12.5, true),
                        ("zwischen den Zungen", 108, 10.5, false),
                        ("links, wo noch keine Zunge haengt", 4, 12.5, false),
                    }
                )
                {
                    Zeig(x, y);
                    r.Fuehlen();
                    Ist(
                        "Klick " + n + " geht " + (buch ? "ans Buch" : "ans Fenster dahinter"),
                        r.Durch != buch && Buch() == buch,
                        $"Windows sagt {(Buch() ? "Buch" : "dahinter")}"
                    );
                }
                await Js("TU.k('grafik')");
                await Task.Delay(900);
                Zeig(4, 7.5);
                r.Fuehlen();
                Ist("Umgeblaetterte Zunge links ist anklickbar", !r.Durch);
                Zeig(108, 48);
                r.Fuehlen();
                Ist("Zunge Spielen ist anklickbar", !r.Durch);
                taste = true;
                Zeig(3, 58);
                r.Fuehlen();
                Ist("Mit gedrueckter Taste bleibt das Buch am Zug", !r.Durch);
                taste = false;
                r.Fuehlen();
                Ist("Danach wieder durchlaessig", r.Durch);
                r.Einpassen(true);
                await Ziehe(8, -1500, -800);
                var a = r.Ort;
                await Ziehe(8, 400, 200);
                var b = r.Ort;
                Ist("Ecke rechts unten: groesser, Gegenecke bleibt", b.B > a.B + 300 && b.l == a.l && b.o == a.o && Passt(), $"{a} -> {b}");
                await Ziehe(4, 300, 150);
                var c = r.Ort;
                Ist("Ecke links oben: kleiner, Gegenecke bleibt", c.B < b.B - 200 && c.r == b.r && c.u == b.u && Passt(), c);
                await Ziehe(5, -200, 150);
                Ist("Ecke rechts oben: Verhaeltnis bleibt", Passt() && r.Ort.B < c.B, r.Ort);
                await Ziehe(8, -9000, -9000);
                Ist("Kleiner als lesbar geht nicht", r.Ort.B >= 840 && Passt(), r.Ort);
                await Ziehe(8, 9000, 9000);
                Ist("Groesser als der Bildschirm geht nicht", r.Ort.B <= 3900 && Passt(), r.Ort);
                r.Einpassen(true);
                a = r.Ort;
                Ist("Ort gemerkt", File.Exists(r.Merkdatei), File.Exists(r.Merkdatei) ? File.ReadAllText(r.Merkdatei) : "fehlt");
                await Ziehe(8, -900, -500);
                a = r.Ort;
                r.Grossmachen();
                b = r.Ort;
                Ist("Doppelklick: so gross wie der Bildschirm", b.B > 3700 && b.o >= -40 && b.u <= 2088 + 40 && Passt(), b);
                r.Grossmachen();
                Ist("Noch einmal: wie vorher", r.Ort.ToString() == a.ToString(), r.Ort);
                platz = new Buchrahmen.R
                {
                    l = -9000,
                    o = 100,
                    r = -9000 + 1920,
                    u = 1100,
                };
                r.Einpassen(true);
                b = r.Ort;
                Ist(
                    "Anderer Bildschirm (1920 x 1000): ganz drauf",
                    b.l >= -9040 && b.r <= -9000 + 1960 && b.o >= 80 && b.u <= 1120 && Passt(),
                    b
                );
                platz = new Buchrahmen.R
                {
                    l = -12000,
                    o = 0,
                    r = -12000 + 3840,
                    u = 2088,
                };
                File.WriteAllText(r.Merkdatei, "50000 -9000 2400 0");
                r.Zurueck();
                b = r.Ort;
                Ist(
                    "Gemerkter Ort liegt nirgends mehr: kommt zurueck",
                    b.l >= -12040 && b.r <= -12000 + 3880 && b.o >= -40 && b.u <= 2128,
                    b
                );
                File.WriteAllText(r.Merkdatei, "kaputt");
                r.Zurueck();
                Ist("Kaputte Merkdatei stoert nicht", true);
                File.WriteAllText(r.Merkdatei, "-11800 120 2600 0");
                r.Zurueck();
                Ist("Start am alten Ort", r.Ort.l == -11800 && r.Ort.o == 120 && r.Ort.B == 2600, r.Ort);
                var kern = int.Parse(await Js("(()=>{window.__n=0;const f=()=>{__n++;requestAnimationFrame(f)};f();return 1})()"));
                await Task.Delay(1000);
                await Js("window.__n=0");
                await Task.Delay(1000);
                l.Add("INFO Bilder je Sekunde in Ruhe " + await Js("__n"));
                foreach (var k in new[] { "helden", "mods", "einst", "spielen" })
                {
                    l.Add(
                        "INFO Umblaettern nach "
                            + k
                            + ": "
                            + await Js(
                                $"(async()=>0,(()=>{{window.__z=[];let a=performance.now();const t=a;const f=()=>{{const n=performance.now();__z.push(n-a);a=n;if(n-t<520)requestAnimationFrame(f)}};TU.k('{k}');window.__r=performance.now()-t;requestAnimationFrame(f);return 1}})())"
                            )
                    );
                    await Task.Delay(800);
                    l.Add(
                        "     Rechnen vorweg "
                            + await Js("Math.round(__r)")
                            + " ms, Bilder "
                            + await Js("__z.length")
                            + ", laengster Abstand "
                            + await Js("Math.round(Math.max(...__z.slice(1)))")
                            + " ms, erster "
                            + await Js("Math.round(__z[0])")
                            + " ms"
                    );
                }
                r.Merken = false;
                f.Probe = true;
                var s = System.Diagnostics.Stopwatch.StartNew();
                bool weg = false;
                f.Closed += (o, e) =>
                {
                    weg = true;
                    l.Add($"PASS Schliessen: Buch klappt zu, Fenster weg nach {s.ElapsedMilliseconds} ms");
                };
                await Js("(()=>{const x=S();if(!x)return 0;x.gold+=5;return 1})()");
                f.Close();
                await Task.Delay(700);
                Ist(
                    "Ungespeicherte Aenderung: Buch fragt erst",
                    !weg && await Js("document.querySelector('#frage').classList.contains('da')") == "true"
                );
                await Js("document.querySelector('#frage [data-antwort=\"0\"]').click()");
                await Task.Delay(2200);
                Ist("Offen lassen: Buch bleibt offen", !weg);
                f.Close();
                await Task.Delay(500);
                s.Restart();
                await Js("document.querySelector('#frage [data-antwort=\"1\"]').click()");
                for (int i = 0; i < 40 && !weg; i++)
                    await Task.Delay(50);
                if (!weg)
                    Ist("Schliessen", false);
            }
            catch (Exception e)
            {
                Ist("Durchlauf", false, e);
            }
            return l;
        }
    }
}
