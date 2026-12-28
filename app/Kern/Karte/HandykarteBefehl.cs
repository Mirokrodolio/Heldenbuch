using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading;

namespace Ancaria.Kern.Karte
{
    public sealed class HandykarteBefehl : IBefehl
    {
        public string Name => "handykarte";
        public string Hilfe =>
            T.X(
                "Live-Karte fürs Handy ohne Fenster starten: --spiel ORDNER [--adresse IP] [--port N] [--sekunden N] [--qr DATEI.png]",
                "Start the live phone map without a window: --spiel FOLDER [--adresse IP] [--port N] [--sekunden N] [--qr FILE.png]"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string W(string n, string v)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : v;
            }
            string spiel = W("--spiel", null),
                dauer = W("--sekunden", null);
            if (spiel == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            int Falsch(string was)
            {
                aus.WriteLine(T.X("Das verstehe ich nicht: ", "I do not understand this: ") + was);
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (!IPAddress.TryParse(W("--adresse", "127.0.0.1"), out var ip))
                return Falsch("--adresse " + W("--adresse", ""));
            if (!int.TryParse(W("--port", KartenServer.Wunschport.ToString()), out int port) || port < 0 || port > 65535 - 9)
                return Falsch("--port " + W("--port", ""));
            double sekunden = 0;
            if (
                dauer != null
                && (
                    !double.TryParse(
                        dauer,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out sekunden
                    )
                    || sekunden < 0
                    || sekunden > 1e6
                )
            )
                return Falsch("--sekunden " + dauer);
            using (var s = new KartenServer(spiel, ip, port))
            {
                s.Starte();
                aus.WriteLine(s.Adresse);
                aus.Flush();
                s.Gewechselt += () =>
                {
                    lock (aus)
                    {
                        aus.WriteLine("Spiel " + (s.SpielVerbunden ? "ja" : "nein") + ", Held " + (s.Held ?? "-") + ", Handys " + s.Handys);
                        aus.Flush();
                    }
                };
                string qr = W("--qr", null);
                if (qr != null)
                    Male(QrCode.Erzeuge(s.Adresse), qr);
                if (dauer != null)
                    Thread.Sleep(TimeSpan.FromSeconds(sekunden));
                else
                {
                    aus.WriteLine(T.X("Eingabetaste beendet.", "Press Enter to stop."));
                    aus.Flush();
                    Console.In.ReadLine();
                }
            }
            aus.WriteLine(T.X("beendet", "stopped"));
            return 0;
        }

        static void Male(bool[,] q, string datei)
        {
            int n = q.GetLength(0),
                f = 8;
            using (var b = new Bitmap((n + 8) * f, (n + 8) * f))
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.White);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (q[x, y])
                        g.FillRectangle(Brushes.Black, (x + 4) * f, (y + 4) * f, f, f);
                b.Save(datei);
            }
        }
    }
}
