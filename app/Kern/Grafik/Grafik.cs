using System;
using System.Diagnostics;
using System.IO;
using Ancaria.Kern.Grafikwahl;

namespace Ancaria.Kern
{
    public enum DdrawArt
    {
        Keine,
        SacredBild,
        SacraAncaria,
        Fremd,
    }

    public sealed class DdrawBesitz
    {
        public DdrawArt Wer;
        public string Name = "",
            Version = "";

        public bool DarfErsetzen;

        public bool Weggelegt;
        public string Grund = "";
    }

    public static class Grafik
    {
        public static DdrawBesitz WerBesitztDdraw(string spielordner)
        {
            var b = new DdrawBesitz();
            if (string.IsNullOrEmpty(spielordner))
                return b;
            var s = SacraStand.Lesen(spielordner);
            var p = Path.Combine(spielordner, "ddraw.dll");
            if (s.Da)
            {
                b.Wer = DdrawArt.SacraAncaria;
                b.Name = "Sacra Ancaria";
                b.Version = s.Version ?? "";
                b.Grund =
                    s.Eingebaut || s.VonHand
                        ? T.X(
                            "Sacra Ancaria ist eingebaut und bringt seine eigene ddraw.dll mit. SacredBild lässt sich erst wieder erneuern, wenn du Sacra Ancaria auf der Seite Grafik entfernst.",
                            "Sacra Ancaria is installed and brings its own ddraw.dll. SacredBild can only be updated again after you remove Sacra Ancaria on the Graphics page."
                        )
                        : T.X(
                            "Sacra Ancaria ist halb eingebaut. Bring das auf der Seite Grafik erst zu Ende oder entfern es.",
                            "Sacra Ancaria is only half installed. Finish or remove it on the Graphics page first."
                        );
                return b;
            }
            bool frei = Modlader.Frei(spielordner);
            b.Weggelegt = Umschalter.Beiseite(spielordner) != null && frei;
            b.DarfErsetzen = true;
            if (frei)
            {
                if (b.Weggelegt)
                    b.Grund = T.X(
                        "Du hast das Original gewählt. Danach ist wieder SacredBild an.",
                        "You chose the original. After this SacredBild is on again."
                    );
                return b;
            }
            var v = Kennung(p);
            b.Name = v.Item1;
            b.Version = v.Item2;
            if (v.Item3)
            {
                b.Wer = DdrawArt.SacredBild;
                return b;
            }
            b.Wer = DdrawArt.Fremd;
            b.DarfErsetzen = false;
            b.Grund =
                T.X(
                    "Im Spielordner liegt eine ddraw.dll von einem anderen Programm: ",
                    "The game folder has a ddraw.dll from another program: "
                )
                + b.Name
                + T.X(". Die Zentrale fasst sie nicht an.", ". This program does not touch it.");
            return b;
        }

        internal static Tuple<string, string, bool> Kennung(string dll)
        {
            try
            {
                var v = FileVersionInfo.GetVersionInfo(dll);
                var n = (v.ProductName ?? "").Trim();
                if (n.Length == 0)
                    n = (v.FileDescription ?? "").Trim();
                return Tuple.Create(
                    n.Length == 0 ? T.X("unbekannt", "unknown") : n,
                    (v.FileVersion ?? "").Trim(),
                    n.IndexOf("SacredBild", StringComparison.OrdinalIgnoreCase) >= 0
                );
            }
            catch (FileNotFoundException)
            {
                return Tuple.Create("", "", false);
            }
        }
    }
}
