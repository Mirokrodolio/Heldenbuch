using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace Ancaria.Kern.Spielbilder
{
    public sealed class BuchbilderBefehl : IBefehl
    {
        public string Name => "buchbilder";
        public string Hilfe =>
            T.X(
                "buchbilder --spiel ORDNER --paket ORDNER --ziel ORDNER  holt die Bilder des Buchs aus dem Spiel",
                "buchbilder --spiel FOLDER --paket FOLDER --ziel FOLDER  fetches the pictures of the book from the game"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            if (N("--spiel") == null || N("--paket") == null || N("--ziel") == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            var uhr = Stopwatch.StartNew();
            double letzt = 0;
            var h = new Bildholer(
                N("--spiel"),
                N("--paket"),
                N("--ziel"),
                x =>
                {
                    if (x >= .35 && letzt < .35 || x >= .8 && letzt < .8 || x >= 1)
                        aus.WriteLine(x.ToString("0%") + " nach " + uhr.Elapsed.TotalSeconds.ToString("0.0") + " s");
                    letzt = x;
                },
                CancellationToken.None
            );
            h.Los();
            aus.WriteLine("Es fehlen " + h.Fehlt.Count + ": " + string.Join(", ", h.Fehlt.Take(20)));
            return 0;
        }
    }
}
