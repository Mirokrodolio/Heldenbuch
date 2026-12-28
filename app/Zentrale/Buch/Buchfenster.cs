using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Ancaria.Kern;
using Ancaria.Kern.Buch;
using Ancaria.Kern.Spielbilder;
using Ancaria.Kern.Startzentrale;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Ancaria.Zentrale
{
    public sealed class Buchfenster : Window
    {
        const string Haus = "https://buch.ancaria/";
        readonly WebView2 web = new WebView2();
        readonly Buchrahmen rahmen;
        readonly Buchdienst dienst;
        readonly string[] args;
        Hauptfenster werkzeug;
        static string Paket => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "buch");
        readonly Buchseiten seiten = new Buchseiten(Paket);

        public static bool Moeglich()
        {
            if (!File.Exists(Path.Combine(Paket, "index.html")))
                return false;
            try
            {
                return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
            }
            catch (Exception e) when (e is WebView2RuntimeNotFoundException || e is DllNotFoundException || e is BadImageFormatException)
            {
                return false;
            }
        }

        public Buchfenster(string[] a)
        {
            args = a;
            var spiel = App.Wert(a, "--spiel");
            Title = "Ancaria";
            Background = new SolidColorBrush(Color.FromRgb(22, 11, 6));
            Icon = Hauptfenster.Emblem();
            MinWidth = 900;
            MinHeight = 560;
            rahmen = new Buchrahmen(this, a);
            Content = web;
            dienst = new Buchdienst(spiel)
            {
                Buchordner = seiten.Ordner,
                Seiten = seiten,
                Umziehen = o => Dispatcher.BeginInvoke(new Action(() => Seitenordner(o))),
                Einfach = () => Dispatcher.BeginInvoke(new Action(Schlicht)),
                OrdnerFragen = () => (string)Dispatcher.Invoke(new Func<string>(OrdnerWaehlen)),
                Werkzeug = s => Dispatcher.BeginInvoke(new Action(() => WerkzeugAuf(s))),
                Oeffnen = Zeigen.Los,
                Nachricht = d => Dispatcher.BeginInvoke(new Action(() => Senden(d))),
                DateiFragen = (t, f, v) => (string)Dispatcher.Invoke(new Func<string>(() => DateiWaehlen(t, f, v))),
                OrdnerSuchen = t => (string)Dispatcher.Invoke(new Func<string>(() => Seiten.Ordnerfrage.Zeigen(this, t))),
                DateienFragen = (t, f) =>
                    (string[])
                        Dispatcher.Invoke(
                            new Func<string[]>(() =>
                            {
                                var d = new Microsoft.Win32.OpenFileDialog
                                {
                                    CheckFileExists = true,
                                    Multiselect = true,
                                    Title = t,
                                    Filter = f,
                                };
                                return d.ShowDialog(this) == true ? d.FileNames : null;
                            })
                        ),
                Zumachen = () =>
                    Dispatcher.BeginInvoke(
                        new Action(() =>
                        {
                            sicher = true;
                            Close();
                        })
                    ),
                Dochnicht = () => sicher = false,
                Fenster = w =>
                    Dispatcher.BeginInvoke(
                        new Action(() =>
                        {
                            if (!ShowInTaskbar)
                                return;
                            if (w == "zu" && !dienst.Beschaeftigt)
                            {
                                leise = true;
                                Close();
                            }
                            else
                                WindowState = WindowState.Minimized;
                        })
                    ),
                AblageSetzen = t => (bool)Dispatcher.Invoke(new Func<bool>(() => Bau.AblageSetzen(t))),
                AblageLesen = () => (string)Dispatcher.Invoke(new Func<string>(Bau.AblageLesen)),
            };
            T.Deutsch = Buchdienst.Deutsch(App.Wert(a, "--sprache"), dienst.Spielordner);
            SourceInitialized += (o, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                var frei = rahmen.Anlegen(h, a);
                web.DefaultBackgroundColor = frei ? System.Drawing.Color.Transparent : System.Drawing.Color.FromArgb(22, 11, 6);
                if (frei)
                {
                    if (ShowInTaskbar)
                        rahmen.Zurueck();
                    return;
                }
                int an = 1,
                    farbe = 0x060B16,
                    hell = 0x86BEE6;
                DwmSetWindowAttribute(h, 20, ref an, 4);
                DwmSetWindowAttribute(h, 35, ref farbe, 4);
                DwmSetWindowAttribute(h, 36, ref hell, 4);
            };
            Application.Current.SessionEnding += (o, e) => sicher = true;
            var bild = App.Wert(a, "--buchbild");
            if (bild != null)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                var g = App.Wert(a, "--groesse")?.Split('x').Select(double.Parse).ToArray();
                MinWidth = MinHeight = 0;
                Left = -12000;
                Top = 0;
                Width = g?[0] ?? 1600;
                Height = g?[1] ?? (rahmen.Frei ? 1600 / Buchrahmen.Verhaeltnis : 1040);
                ShowActivated = false;
                ShowInTaskbar = false;
            }
            Loaded += async (o, e) =>
            {
                try
                {
                    await Aufschlagen();
                    if (bild != null)
                        await Bild(bild);
                }
                catch (Exception x)
                {
                    if (bild != null)
                    {
                        File.WriteAllText(bild + ".txt", x.ToString());
                        Application.Current.Shutdown(1);
                        return;
                    }
                    MessageBox.Show(
                        T.X(
                            "Das Heldenbuch ließ sich nicht öffnen. Es kommt das einfache Fenster.",
                            "The hero book could not be opened. You get the simple window."
                        )
                            + "\n\n"
                            + x.Message,
                        "Ancaria"
                    );
                    Schlicht();
                }
            };
        }

        string DateiWaehlen(string titel, string filter, string vorschlag)
        {
            Microsoft.Win32.FileDialog d =
                vorschlag == null
                    ? new Microsoft.Win32.OpenFileDialog { CheckFileExists = true }
                    : (Microsoft.Win32.FileDialog)
                        new Microsoft.Win32.SaveFileDialog { FileName = vorschlag, DefaultExt = Path.GetExtension(vorschlag) };
            d.Title = titel;
            d.Filter = filter;
            return d.ShowDialog(this) == true ? d.FileName : null;
        }

        bool sicher;

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!sicher && bereit && web.CoreWebView2 != null && (ShowInTaskbar || Probe))
            {
                e.Cancel = true;
                if (stumm == null)
                {
                    stumm = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
                    stumm.Tick += (o, x) =>
                    {
                        stumm.Stop();
                        sicher = true;
                        Close();
                    };
                }
                stumm.Stop();
                stumm.Start();
                Senden(
                    new Dictionary<string, object>
                    {
                        ["ereignis"] = "zu",
                        ["verbunden"] = dienst.Verbunden,
                        ["einladung"] = dienst.Einladend,
                        ["karte"] = dienst.Kartig,
                        ["leise"] = leise,
                    }
                );
                leise = false;
            }
            base.OnClosing(e);
        }

        bool bereit,
            leise;
        System.Windows.Threading.DispatcherTimer stumm;
        internal bool Probe;

        void Fensterwunsch(Dictionary<string, object> j)
        {
            switch (j["fenster"] as string)
            {
                case "bereit":
                    bereit = true;
                    break;
                case "gehoert":
                    stumm?.Stop();
                    break;
                case "zu":
                    Close();
                    break;
                case "zeigen":
                    NachVorn();
                    break;
                case string was:
                    rahmen.Nachricht(was, j);
                    break;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            stumm?.Stop();
            dienst.Schliessen();
            base.OnClosed(e);
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int was, ref int wert, int laenge);

        async Task Aufschlagen()
        {
            var u = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Ablage.Einstellungen, "buchfenster"));
            await web.EnsureCoreWebView2Async(u);
            var c = web.CoreWebView2;
            var s = c.Settings;
            s.AreDevToolsEnabled =
                s.AreDefaultContextMenusEnabled =
                s.IsStatusBarEnabled =
                s.IsZoomControlEnabled =
                s.AreBrowserAcceleratorKeysEnabled =
                s.IsPasswordAutosaveEnabled =
                s.IsGeneralAutofillEnabled =
                s.AreHostObjectsAllowed =
                s.IsSwipeNavigationEnabled =
                    false;
            var da = await Task.Run(() => seiten.Fertig());
            if (da)
                Buchseiten.Offen = seiten.Ordner;
            Seitenordner(da ? seiten.Ordner : Paket);
            c.NavigationStarting += (o, e) =>
            {
                if (!e.Uri.StartsWith(Haus, StringComparison.OrdinalIgnoreCase))
                    e.Cancel = true;
            };
            c.NewWindowRequested += (o, e) => e.Handled = true;
            c.PermissionRequested += (o, e) => e.State = CoreWebView2PermissionState.Deny;
            c.DownloadStarting += (o, e) => e.Cancel = true;
            c.ProcessFailed += (o, e) =>
            {
                if (
                    e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited
                    || e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive
                )
                    c.Reload();
            };
            c.WebMessageReceived += async (o, e) =>
            {
                if (!e.Source.StartsWith(Haus, StringComparison.OrdinalIgnoreCase))
                    return;
                var j = Js.Lesen(e.WebMessageAsJson);
                if (j.ContainsKey("fenster"))
                {
                    Fensterwunsch(j);
                    return;
                }
                if (j.ContainsKey("fallen"))
                {
                    var f = e.AdditionalObjects?.OfType<CoreWebView2File>().FirstOrDefault()?.Path;
                    if (f != null)
                        Senden(new Dictionary<string, object> { ["ereignis"] = "fallen", ["pfad"] = f });
                    return;
                }
                var r = await Task.Run(() =>
                    dienst.Machen(j["tu"] as string, j.TryGetValue("d", out var d) ? d as Dictionary<string, object> : null)
                );
                r["id"] = j["id"];
                Senden(r);
            };
            var start =
                !da ? "einrichten.html"
                : File.Exists(Path.Combine(seiten.Ordner, Buchdienst.Startseite)) ? Buchdienst.Startseite
                : "index.html";
            var wie = string.Join("&", new[] { rahmen.Frei ? "frei=1" : null, da || T.Deutsch ? null : "en=1" }.Where(x => x != null));
            c.Navigate(Haus + start + (wie == "" ? "" : "?" + wie));
        }

        void Seitenordner(string o) =>
            web.CoreWebView2?.SetVirtualHostNameToFolderMapping("buch.ancaria", o, CoreWebView2HostResourceAccessKind.DenyCors);

        void Senden(Dictionary<string, object> d)
        {
            if (web.CoreWebView2 != null)
                web.CoreWebView2.PostWebMessageAsJson(Js.Schreiben(d));
        }

        public void Hinweis(string text) => Senden(new Dictionary<string, object> { ["ereignis"] = "hinweis", ["text"] = text });

        public void NachVorn()
        {
            if (!ShowActivated)
                return;
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
        }

        string OrdnerWaehlen()
        {
            using (
                var d = new System.Windows.Forms.FolderBrowserDialog
                {
                    Description = T.X(
                        "Wo liegt Sacred? Wähle den Ordner mit der sacred.exe.",
                        "Where is Sacred? Choose the folder with sacred.exe."
                    ),
                    SelectedPath = dienst.Spielordner ?? "",
                    ShowNewFolderButton = false,
                }
            )
                return d.ShowDialog(new Griff(new WindowInteropHelper(this).Handle)) == System.Windows.Forms.DialogResult.OK
                    ? d.SelectedPath
                    : null;
        }

        sealed class Griff : System.Windows.Forms.IWin32Window
        {
            public Griff(IntPtr h)
            {
                Handle = h;
            }

            public IntPtr Handle { get; }
        }

        void WerkzeugAuf(string seite)
        {
            if (werkzeug == null)
            {
                var l = new List<string> { "--werkzeug", "--seite", seite, "--sprache", T.Deutsch ? "de" : "en" };
                if (dienst.Spielordner != null)
                    l.AddRange(new[] { "--spiel", dienst.Spielordner });
                werkzeug = new Hauptfenster(l.ToArray()) { ImBuch = ImBuch };
                if (!ShowInTaskbar)
                    werkzeug.Unsichtbar(1240, 800);
                else if (IsLoaded)
                    werkzeug.Owner = this;
                werkzeug.Closed += (o, e) =>
                {
                    werkzeug = null;
                    Senden(new Dictionary<string, object> { ["ereignis"] = "neu" });
                    NachVorn();
                };
                werkzeug.Show();
            }
            else
                werkzeug.Zeige(seite);
            if (werkzeug.WindowState == WindowState.Minimized)
                werkzeug.WindowState = WindowState.Normal;
            werkzeug.Activate();
        }

        bool ImBuch(string seite)
        {
            var k =
                seite == "start" ? "spielen"
                : seite == "grafik" ? "grafik"
                : null;
            if (k == null)
                return false;
            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    werkzeug?.Close();
                    Senden(new Dictionary<string, object> { ["ereignis"] = "kapitel", ["k"] = k });
                })
            );
            return true;
        }

        void Schlicht()
        {
            var w = new Hauptfenster(args);
            Application.Current.MainWindow = w;
            w.Show();
            Spielwuensche.Anschliessen(w);
            Close();
        }

        async Task Bild(string datei)
        {
            for (int i = 0; i < (seiten.AllesDabei ? 120 : 1800) && await web.ExecuteScriptAsync("window.fertig===1") != "true"; i++)
                await Task.Delay(100);
            await Task.Delay(700);
            var js = App.Wert(args, "--skript");
            if (js != null)
                File.WriteAllText(datei + ".txt", await web.ExecuteScriptAsync(js));
            File.WriteAllText(datei + ".griff", new WindowInteropHelper(this).Handle.ToString());
            if (args.Contains("--rahmenprobe"))
            {
                Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                File.WriteAllLines(datei + ".probe.txt", await new Rahmenprobe(this, web, rahmen).Los());
                Application.Current.Shutdown(0);
                return;
            }
            await Task.Delay(int.TryParse(App.Wert(args, "--warten"), out var ms) ? ms : 600);
            using (var s = File.Create(datei))
                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, s);
            if (js != null)
                File.AppendAllText(
                    datei + ".txt",
                    "\n"
                        + await web.ExecuteScriptAsync(
                            "JSON.stringify({d:location.href,m:document.querySelector('#meld').textContent,n:document.querySelectorAll('.modz,.stand').length})"
                        )
                );
            if (werkzeug != null)
                werkzeug.Malen(datei + ".werkzeug.png");
            Application.Current.Shutdown(0);
        }
    }
}
