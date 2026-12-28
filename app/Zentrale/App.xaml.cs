using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ancaria.Kern;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Zentrale
{
    public partial class App : Application
    {
        public static Action<string> MeldungStatt;

        public static string Wert(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        static System.Threading.Mutex offen;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var a = e.Args;
            var d = Wert(a, "--daten");
            if (d != null)
                Ablage.Setzen(d);
            if (Wert(a, "--testnetz") != null)
                Ancaria.Kern.Quellen.Holer.Testserver = Wert(a, "--testnetz");
            DispatcherUnhandledException += (o, x) =>
            {
                x.Handled = true;
                if (MainWindow is Hauptfenster f && f.IsLoaded)
                    f.Hinweis(T.X("Da ging etwas schief", "Something went wrong"), x.Exception.Message);
                else if (MainWindow is Buchfenster b && b.IsLoaded)
                    b.Hinweis(x.Exception.Message);
                else if (MeldungStatt != null)
                    MeldungStatt(x.Exception.ToString());
                else
                {
                    MessageBox.Show(
                        T.X(
                            "Da ging etwas schief, das Programm geht jetzt zu. Öffne es einfach noch einmal.\n\nTechnische Meldung: ",
                            "Something went wrong and the program closes now. Just open it again.\n\nTechnical message: "
                        ) + x.Exception.Message,
                        "Ancaria-Zentrale"
                    );
                    Shutdown(1);
                }
            };
            if (MeldungStatt != null)
                return;
            var bild = Wert(a, "--bild");
            if (bild != null)
                Hauptfenster.OhneBewegung = true;
            else
            {
                bool frei = Allein.Nehmen();
                for (int i = 0; !frei && i < 50 && a.Contains("--neustart"); i++)
                {
                    System.Threading.Thread.Sleep(200);
                    frei = Allein.Nehmen();
                }
                if (!frei)
                {
                    Allein.Rufen();
                    Shutdown(0);
                    return;
                }
            }
            offen = new System.Threading.Mutex(false, "Heldenbuch-offen");
            if (bild == null)
                Ancaria.Kern.Buch.Selbst.Aufraeumen(AppDomain.CurrentDomain.BaseDirectory);
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            if (bild == null && Wert(a, "--seite") == null && !a.Contains("--einfach") && Buchfenster.Moeglich())
            {
                var b = new Buchfenster(a);
                MainWindow = b;
                Allein.Hoeren(() => Dispatcher.BeginInvoke(new Action(b.NachVorn)));
                b.Show();
                return;
            }
            var w = new Hauptfenster(a);
            MainWindow = w;
            if (bild == null)
            {
                if (int.TryParse(Wert(a, "--kurz"), out var kurz))
                {
                    w.ShowActivated = false;
                    var k = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(kurz) };
                    k.Tick += (o, x) =>
                    {
                        k.Stop();
                        Shutdown(0);
                    };
                    k.Start();
                }
                Allein.Hoeren(() =>
                    Dispatcher.BeginInvoke(
                        new Action(() =>
                        {
                            if (!w.ShowActivated)
                                return;
                            if (w.WindowState == WindowState.Minimized)
                                w.WindowState = WindowState.Normal;
                            w.Activate();
                        })
                    )
                );
                w.Show();
                Spielwuensche.Anschliessen(w);
                return;
            }
            var g = (Wert(a, "--groesse") ?? "1240x800").Split('x').Select(double.Parse).ToArray();
            w.Unsichtbar(g[0], g[1]);
            w.Show();
            if (a.Contains("--wunsch"))
                Spielwuensche.Anschliessen(w, true);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(Wert(a, "--warten"), out var ms) ? ms : 900) };
            t.Tick += (o, x) =>
            {
                t.Stop();
                w.Malen(bild);
                Shutdown(0);
            };
            t.Start();
        }
    }
}
