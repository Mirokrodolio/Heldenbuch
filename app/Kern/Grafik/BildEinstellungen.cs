using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ancaria.Kern.Startzentrale;

namespace Ancaria.Kern.Grafikwahl
{
    public enum Fensterart
    {
        Automatisch,
        MitRahmen,
        OhneRahmen,
        Vollbild,
        Gestreckt,
    }

    public sealed class BildEinstellungen
    {
        public static string Pfad(string spiel) => Path.Combine(spiel, "SacredBild.ini");

        readonly string spiel;
        readonly byte[] anfang;
        readonly IniDatei ini;
        public bool GabEs { get; }
        public string Version { get; }

        BildEinstellungen(string s)
        {
            spiel = s;
            var p = Pfad(s);
            GabEs = File.Exists(p);
            anfang = GabEs ? Dateien.Lesen(p) : new byte[0];
            ini = IniDatei.Aus(anfang);
            Version = Ancaria.Kern.Grafik.Kennung(Path.Combine(s, "ddraw.dll")).Item2;
        }

        public static BildEinstellungen Lesen(string spiel) => new BildEinstellungen(spiel);

        public bool KannVollbild => Version.Length > 0 && ModListe.Vergleiche(Version, "0.3.0") >= 0;

        string W(string a, string n, string vorgabe)
        {
            var w = ini.Wert(a, n);
            return string.IsNullOrEmpty(w) ? vorgabe : w;
        }

        int Z(string a, string n, int vorgabe)
        {
            var w = W(a, n, "");
            return int.TryParse(w, out var z) ? z
                : w == "" ? vorgabe
                : 0;
        }

        void S(string a, string n, string wert, string vorgabe)
        {
            if (!string.Equals(W(a, n, vorgabe), wert, StringComparison.OrdinalIgnoreCase))
                ini.Setzen(a, n, wert);
        }

        public int Breite => Math.Max(0, Z("Display", "Width", 0));
        public int Hoehe => Math.Max(0, Z("Display", "Height", 0));

        public void Aufloesung(int b, int h)
        {
            S("Display", "Width", b.ToString(), "0");
            S("Display", "Height", h.ToString(), "0");
        }

        public Fensterart Fenster
        {
            get
            {
                var v = W("Display", "Fullscreen", "0").ToLowerInvariant();
                if (v == "1" || v == "fit")
                    return Fensterart.Vollbild;
                if (v == "2" || v == "stretch")
                    return Fensterart.Gestreckt;
                var r = W("Display", "Borderless", "auto").ToLowerInvariant();
                return r == "auto" ? Fensterart.Automatisch
                    : r == "0" || r == "false" || r == "no" || r == "off" ? Fensterart.MitRahmen
                    : Fensterart.OhneRahmen;
            }
            set
            {
                if (value == Fenster)
                    return;
                S(
                    "Display",
                    "Fullscreen",
                    value == Fensterart.Vollbild ? "1"
                        : value == Fensterart.Gestreckt ? "2"
                        : "0",
                    "0"
                );
                if (value < Fensterart.Vollbild)
                    S(
                        "Display",
                        "Borderless",
                        value == Fensterart.Automatisch ? "auto"
                            : value == Fensterart.MitRahmen ? "0"
                            : "1",
                        "auto"
                    );
            }
        }

        public int Bildrate
        {
            get => Math.Max(0, Z("Display", "FpsLimit", 60));
            set
            {
                if (value != Bildrate)
                    ini.Setzen("Display", "FpsLimit", value.ToString());
            }
        }
        public bool VSync
        {
            get => Z("Display", "VSync", 1) != 0;
            set
            {
                if (value != VSync)
                    ini.Setzen("Display", "VSync", value ? "1" : "0");
            }
        }

        public string Schaerfe
        {
            get => Eins(W("Render", "TextureFilter", "Point"), "Point", "Sharp", "Bilinear");
            set
            {
                if (value != Schaerfe)
                    ini.Setzen("Render", "TextureFilter", value);
            }
        }

        public string Kanten
        {
            get => Eins(W("Render", "SMAA", "Off"), "Off", "Low", "Medium", "High");
            set
            {
                if (value != Kanten)
                    ini.Setzen("Render", "SMAA", value);
            }
        }

        public string Naehe
        {
            get => W("Camera", "ZoomMin", "0.5");
            set
            {
                if (new[] { "0.5", "0.35", "0.25" }.Contains(value))
                    S("Camera", "ZoomMin", value, "0.5");
            }
        }

        public bool Nachfragen
        {
            get => !new[] { "1", "true", "yes", "on" }.Contains(W("Launcher", "HideSettingsWindow", "0").ToLowerInvariant());
            set
            {
                if (value != Nachfragen)
                    ini.Setzen("Launcher", "HideSettingsWindow", value ? "0" : "1");
            }
        }

        static string Eins(string w, params string[] erlaubt) =>
            erlaubt.FirstOrDefault(e => e.Equals(w, StringComparison.OrdinalIgnoreCase)) ?? erlaubt[0];

        public static BildEinstellungen Aendern(string spiel, Action<BildEinstellungen> tu)
        {
            Spiel.MussAusSein(spiel);
            var e = new BildEinstellungen(spiel);
            tu(e);
            var neu = e.ini.Inhalt();
            if (!neu.SequenceEqual(e.anfang))
                Dateien.Schreiben(Pfad(spiel), neu);
            return e;
        }

        public bool Gleich(BildEinstellungen b) => GabEs == b.GabEs && anfang.SequenceEqual(b.anfang);

        public void Zuruecksetzen()
        {
            Spiel.MussAusSein(spiel);
            if (GabEs)
                Dateien.Schreiben(Pfad(spiel), anfang);
            else
                File.Delete(Pfad(spiel));
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string a;
            public ushort b,
                c,
                groesse,
                d;
            public uint e;
            public int f,
                g;
            public uint h,
                i;
            public short j,
                k,
                l,
                m,
                n;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string o;
            public ushort p;
            public uint q,
                breite,
                hoehe,
                r,
                takt,
                s,
                t,
                u,
                v,
                w,
                x,
                y,
                z;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettingsW(string geraet, int nr, ref DEVMODE m);

        public static List<Tuple<int, int>> Moeglich(out int takt)
        {
            var l = new HashSet<Tuple<int, int>>();
            var m = new DEVMODE();
            m.groesse = (ushort)Marshal.SizeOf(typeof(DEVMODE));
            takt = 0;
            if (EnumDisplaySettingsW(null, -1, ref m))
            {
                takt = (int)m.takt;
                l.Add(Tuple.Create((int)m.breite, (int)m.hoehe));
                if (takt <= 1)
                    takt = 0;
            }
            for (int i = 0; i < 4000 && EnumDisplaySettingsW(null, i, ref m); i++)
                if (m.breite >= 1024 && m.hoehe >= 768)
                    l.Add(Tuple.Create((int)m.breite, (int)m.hoehe));
            return l.OrderByDescending(x => x.Item1).ThenByDescending(x => x.Item2).ToList();
        }
    }
}
