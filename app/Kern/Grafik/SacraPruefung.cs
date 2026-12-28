using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Ancaria.Kern.Startzentrale;
using Microsoft.Win32;

namespace Ancaria.Kern.Grafikwahl
{
    public enum Stufe
    {
        Gut,
        Achtung,
        Stopp,
    }

    public sealed class Punkt
    {
        public string Id,
            Titel,
            Text;
        public Stufe Stufe;
    }

    public static class SacraPruefung
    {
        public const long DateienUngefaehr = 11583000000;
        const long Luft = (300L + 64) << 20;

        const string FremdeAb = "0.9.5";

        public static List<Punkt> Alles(string spiel, SacraListe liste = null, string ausgabe = null)
        {
            var l = new List<Punkt>();
            void P(string id, Stufe s, string titel, string text) =>
                l.Add(
                    new Punkt
                    {
                        Id = id,
                        Stufe = s,
                        Titel = titel,
                        Text = text,
                    }
                );
            var stand = SacraStand.Lesen(spiel);

            var z = Stempel(Path.Combine(spiel, "sacred.exe"));
            var en = T.X("Englische Fassung 2.28. Damit hat der Autor getestet.", "English version 2.28. The author tested with this one.");
            var de = T.X(
                "Deutsche Fassung 2.28. Sie wird angenommen, der Autor hat sie aber noch nicht ausprobiert. Eine neue Startseite fehlt dort voraussichtlich.",
                "German version 2.28. It is accepted, but the author has not tried it yet. The new start page will probably be missing there."
            );
            bool? probiert =
                liste != null
                    ? liste.Fassungen.TryGetValue(z, out var f)
                        ? f.Item2
                        : (bool?)null
                    : z == 0x452F85C7
                        ? true
                        : z == 0x451BBE74
                            ? false
                            : (bool?)null;
            bool cd = Spielexe.Art(spiel) == Exeart.Cdschutz,
                selbst = probiert == null && z != 0 && !cd && ausgabe != null && ModListe.Vergleiche(ausgabe, FremdeAb) >= 0;
            if (selbst)
                P(
                    "fassung",
                    Stufe.Achtung,
                    T.X("Spielfassung", "Game version"),
                    T.X(
                        "Diese Fassung kenne ich nicht, sie ist hier nicht erprobt. Sacra Ancaria prüft sie beim Einbau selbst und sagt Bescheid, wenn es nicht geht.",
                        "I do not know this version, it is not tested here. Sacra Ancaria checks it itself during the installation and tells you if it does not work."
                    )
                );
            else
                P(
                    "fassung",
                    probiert == null ? Stufe.Stopp
                        : probiert == true ? Stufe.Gut
                        : Stufe.Achtung,
                    T.X("Spielfassung", "Game version"),
                    probiert == null
                        ? cd
                            ? T.X(
                                "Das ist wohl die alte CD-Fassung. Mit ihrem Kopierschutz geht Sacra Ancaria nicht. Es braucht Sacred Gold 2.28 von GOG oder Steam.",
                                "This is probably the old CD version. Sacra Ancaria does not work with its copy protection. It needs Sacred Gold 2.28 from GOG or Steam."
                            )
                            : ausgabe == null
                                ? T.X(
                                    "Diese sacred.exe kenne ich nicht. Ob Sacra Ancaria sie nimmt, weiß ich erst, wenn ich im Internet nach seiner neuesten Ausgabe sehen konnte.",
                                    "I do not know this sacred.exe. Whether Sacra Ancaria accepts it I only know after I could check the internet for its newest release."
                                )
                                : T.X(
                                    "Diese sacred.exe kennt Sacra Ancaria "
                                        + ausgabe
                                        + " nicht. Ab "
                                        + FremdeAb
                                        + " nimmt es auch andere Fassungen.",
                                    "Sacra Ancaria "
                                        + ausgabe
                                        + " does not know this sacred.exe. From "
                                        + FremdeAb
                                        + " on it also accepts other versions."
                                )
                        : z == 0x451BBE74
                            ? probiert == true
                                ? T.X("Deutsche Fassung 2.28.", "German version 2.28.")
                                : de
                            : probiert == true
                                ? en
                                : T.X("Diese Fassung wird angenommen, ist aber nicht erprobt.", "This version is accepted but not tested.")
                );

            long braucht = Bedarf(spiel, stand, liste),
                frei = Frei(spiel);
            var lw = Path.GetPathRoot(spiel);
            bool passt = frei >= braucht;
            P(
                "platz",
                passt ? Stufe.Gut : Stufe.Stopp,
                T.X("Platz auf Laufwerk ", "Space on drive ") + lw.TrimEnd('\\', ':'),
                passt
                    ? T.X("Nötig sind noch ", "Still needed: ") + Gb(braucht) + T.X(", frei sind ", ", free: ") + Gb(frei) + "."
                    : T.X("Es reicht nicht: Nötig sind noch ", "Not enough: still needed: ")
                        + Gb(braucht)
                        + T.X(", frei sind nur ", ", free: only ")
                        + Gb(frei)
                        + "."
            );
            try
            {
                if (new DriveInfo(lw).DriveFormat.StartsWith("FAT", StringComparison.OrdinalIgnoreCase))
                    P(
                        "fat",
                        Stufe.Stopp,
                        T.X("Laufwerk", "Drive"),
                        T.X(
                            "Dieses Laufwerk (FAT32) kann keine Dateien über 4 GB speichern. Eine davon ist größer.",
                            "This drive (FAT32) cannot store files over 4 GB. One of them is larger."
                        )
                    );
            }
            catch (Exception e) when (e is ArgumentException || e is IOException) { }

            var karte = Karte();
            bool dx = DirectX12();
            bool laptop =
                karte.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0
                && karte.IndexOf("Laptop", StringComparison.OrdinalIgnoreCase) >= 0;
            P(
                "karte",
                dx && !laptop ? Stufe.Gut : Stufe.Achtung,
                T.X("Grafikkarte", "Graphics card"),
                (karte.Length > 0 ? karte + ". " : "")
                    + (
                        !dx
                            ? T.X(
                                "Sie kann kein DirectX 12. Das Spiel läuft dann ohne das neue Licht.",
                                "It has no DirectX 12. The game will run without the new light."
                            )
                        : laptop
                            ? T.X(
                                "Sie kann DirectX 12. Bei einem Spieler ist aber eine Laptop-Karte (RTX 4050) stehen geblieben. Seit 0.9.2 soll das seltener passieren.",
                                "It has DirectX 12. But one player's laptop card (RTX 4050) stopped. Since 0.9.2 this should happen less often."
                            )
                        : T.X("Sie kann DirectX 12.", "It has DirectX 12.")
                    )
            );

            if (Spiel.Laeuft(spiel))
                P(
                    "laeuft",
                    Stufe.Stopp,
                    T.X("Spiel", "Game"),
                    T.X("Sacred läuft gerade. Bitte erst beenden.", "Sacred is running. Please quit it first.")
                );
            if (!Schreibbar(spiel))
                P(
                    "recht",
                    Stufe.Stopp,
                    T.X("Spielordner", "Game folder"),
                    T.X(
                        "Windows lässt hier nur Administratoren schreiben. Das Fenster von Sacra Ancaria kann Windows einmal um Erlaubnis fragen: Bau es bitte dort ein.",
                        "Windows only lets administrators write here. The window of Sacra Ancaria can ask Windows for permission once: please install it there."
                    )
                );
            if (stand.VonHand)
                P(
                    "hand",
                    Stufe.Stopp,
                    "Sacra Ancaria",
                    T.X(
                        "Es wurde hier schon von Hand eingebaut. Das fasst die Zentrale nicht an.",
                        "It was already put in by hand here. This program does not touch that."
                    )
                );
            if (stand.Unlesbar)
                P(
                    "notiz",
                    Stufe.Stopp,
                    "Sacra Ancaria",
                    T.X(
                        "Seine Notizen im Spielordner sind nicht lesbar. Öffne sein eigenes Fenster und wähl dort Hilfe.",
                        "Its notes in the game folder cannot be read. Open its own window and choose Help there."
                    )
                );
            if (AppSperre())
                P(
                    "sac",
                    Stufe.Achtung,
                    "Windows",
                    T.X(
                        "Die „Intelligente App-Steuerung“ ist an. Sie lässt unbekannte Programme ohne bezahlte Signatur meist nicht zu, dann klappt der Einbau nicht. Ausschalten solltest du sie dafür nicht: Das nimmt deinem ganzen PC einen Schutz.",
                        "“Smart App Control” is on. It usually blocks unknown programs without a paid signature, and then installing will not work. Do not turn it off for this: that takes a protection away from your whole PC."
                    )
                );

            var an = ModsAn(spiel);
            if (an.Count > 0 && !Spielartwerk.Umgelenkt(spiel))
                P(
                    "nuova",
                    Stufe.Achtung,
                    T.X("Mit neuen Tieren", "With the new animals"),
                    T.X("Dazu sind diese Mods an: ", "These mods are on with it: ")
                        + string.Join(", ", an)
                        + T.X(
                            ". Sie sehen hier noch die Spielstände aus dem gewohnten Sacred und können sie überschreiben oder löschen. Starte Sacred immer von hier, dann richte ich das vorher.",
                            ". They still see the saves of the usual Sacred here and can overwrite or delete them. Always start Sacred from here, then I fix that first."
                        )
                );
            return l;
        }

        public static List<string> ModsAn(string spiel)
        {
            try
            {
                var da = ModListe.VomSpiel(spiel);
                var an = GearZustand.Lesen(spiel).Angeschaltet(da);
                return da.Where(m => an.Contains(m.Id) && (m.Id == "better-saveload" || m.Id == "autosave"))
                    .Select(m => m.Anzeigename)
                    .ToList();
            }
            catch (HinweisFehler)
            {
                return new List<string>();
            }
        }

        public static long Bedarf(string spiel, SacraStand s, SacraListe liste)
        {
            long L(string p)
            {
                var i = new FileInfo(Path.Combine(spiel, p));
                return i.Exists ? i.Length : 0;
            }
            long n = Luft;
            if (!File.Exists(Path.Combine(spiel, "remaster", "nuova_ancaria", "Pak", "models.pak")))
                n += L(Path.Combine("PAK", "models.pak"));
            if (liste == null)
            {
                long da = s.Dateien.Where(e => e.Art == "data" && Sicher(e.Pfad)).Sum(e => L(e.Pfad));
                return n + Math.Max(0, DateienUngefaehr - da);
            }
            foreach (var t in liste.Fuer(SacraStand.Spielsprache(spiel)))
                n +=
                    t.Art == "data" && Sicher(t.Pfad) && s.Dateien.Any(e => e.Pfad.Equals(t.Pfad, StringComparison.OrdinalIgnoreCase))
                        ? Math.Max(0, t.Groesse - L(t.Pfad))
                        : t.Groesse;
            return n;
        }

        internal static bool Sicher(string p) =>
            p.Length > 0 && !Path.IsPathRooted(p) && !p.Contains("..") && p.IndexOfAny(Path.GetInvalidPathChars()) < 0 && !p.Contains(":");

        public static long Zuladen(string spiel, SacraListe liste, string sprache)
        {
            if (ZuladenFuerTest != null)
                return ZuladenFuerTest.Value;
            if (liste == null)
                return 0;
            var s = SacraStand.Lesen(spiel);
            long g = 0;
            List<SacraListe> alte = null;
            foreach (var t in liste.Fuer(sprache))
            {
                var e = s.Dateien.FirstOrDefault(x => x.Pfad.Equals(t.Pfad, StringComparison.OrdinalIgnoreCase));
                if (e != null && e.Sha == t.Sha)
                    continue;
                if (alte == null)
                    alte = SacraQuelle.Bereit().Select(SacraQuelle.Inhalt).Where(l => l != null && l.Block == liste.Block).ToList();
                var alt =
                    e?.Sha == null
                        ? null
                        : alte.SelectMany(l => l.Teile)
                            .FirstOrDefault(x =>
                                x.Sha == e.Sha && x.Bloecke != null && x.Pfad.Equals(t.Pfad, StringComparison.OrdinalIgnoreCase)
                            );
                g +=
                    alt != null && t.Bloecke != null
                        ? Anders(t, liste.Block, b => Gleich(t.Bloecke, alt.Bloecke, b))
                        : Geschaetzt(Path.Combine(spiel, t.Pfad), t, liste.Block);
            }
            return g;
        }

        static long Anders(SacraListe.Teil t, long block, Func<int, bool> gleich)
        {
            long g = 0;
            for (int b = 0; b * block < t.Groesse; b++)
                if (!gleich(b))
                    g += Math.Min(block, t.Groesse - b * block);
            return g;
        }

        static bool Gleich(byte[] a, byte[] b, int nr)
        {
            if (a.Length < (nr + 1) * 32 || b.Length < (nr + 1) * 32)
                return false;
            for (int i = nr * 32; i < (nr + 1) * 32; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }

        const int Proben = 5;

        static long Geschaetzt(string pfad, SacraListe.Teil t, long block)
        {
            try
            {
                var i = new FileInfo(pfad);
                if (!i.Exists || t.Groesse <= 0)
                    return Math.Max(0, t.Groesse);
                if (t.Bloecke == null)
                    return Math.Max(t.Groesse - i.Length, Math.Min(t.Groesse, block));
                int alle = (int)((t.Groesse + block - 1) / block),
                    da = (int)Math.Min(alle, i.Length / block + (i.Length == t.Groesse ? 1 : 0));
                if (da == 0)
                    return t.Groesse;
                int n = Math.Min(Proben, da),
                    neu = 0;
                var soll = new byte[32];
                using (var h = System.Security.Cryptography.SHA256.Create())
                using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    for (int k = 0; k < n; k++)
                    {
                        int b = n == 1 ? 0 : (int)((long)k * (da - 1) / (n - 1));
                        var d = new byte[(int)Math.Min(block, t.Groesse - b * block)];
                        f.Position = b * block;
                        int l = 0,
                            m;
                        while (l < d.Length && (m = f.Read(d, l, d.Length - l)) > 0)
                            l += m;
                        Array.Copy(t.Bloecke, b * 32, soll, 0, 32);
                        if (l < d.Length || !h.ComputeHash(d).SequenceEqual(soll))
                            neu++;
                    }
                long vorn = Math.Min(t.Groesse, da * block);
                return Math.Max(t.Groesse - vorn + vorn * neu / n, Math.Min(t.Groesse, block));
            }
            catch (Exception e)
                when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return t.Groesse;
            }
        }

        internal static long Offen(SacraStand s, SacraListe liste, string sprache)
        {
            long g = 0;
            foreach (var t in liste.Fuer(sprache))
            {
                if (t.Art != "data" || s.Dateien.Any(e => e.Pfad.Equals(t.Pfad, StringComparison.OrdinalIgnoreCase) && e.Sha == t.Sha))
                    continue;
                g += Math.Max(0, t.Groesse - (s.Bloecke.TryGetValue(t.Pfad, out var b) ? b * liste.Block : 0));
            }
            return g;
        }

        public static string Gb(long b) =>
            b >= 100000000
                ? (b / 1e9).ToString(
                    "0.0",
                    T.Deutsch ? System.Globalization.CultureInfo.GetCultureInfo("de-DE") : System.Globalization.CultureInfo.InvariantCulture
                ) + " GB"
                : Math.Max(1, b / 1000000) + " MB";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetDiskFreeSpaceExW(string ordner, out ulong frei, out ulong alles, out ulong rest);

        public static long? ZuladenFuerTest;

        public static long? FreiFuerTest;

        public static long Frei(string ordner) =>
            FreiFuerTest ?? (GetDiskFreeSpaceExW(ordner, out var f, out _, out _) ? (long)Math.Min(f, long.MaxValue) : 0);

        public static bool Schreibbar(string ordner)
        {
            try
            {
                using (
                    new FileStream(
                        Path.Combine(ordner, "ancaria-" + Guid.NewGuid().ToString("N") + ".tmp"),
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None,
                        1,
                        FileOptions.DeleteOnClose
                    )
                )
                    return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (IOException)
            {
                return true;
            }
        }

        [DllImport("d3d12.dll")]
        static extern int D3D12CreateDevice(IntPtr karte, uint stufe, [In] ref Guid art, IntPtr geraet);

        static bool? dx12;

        public static bool DirectX12()
        {
            if (dx12 == null)
                try
                {
                    var g = new Guid("189819f1-1db6-4b57-be54-1821339b85f7");
                    dx12 = D3D12CreateDevice(IntPtr.Zero, 0xB000, ref g, IntPtr.Zero) >= 0;
                }
                catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is SEHException)
                {
                    dx12 = false;
                }
            return dx12.Value;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ANZEIGE
        {
            public int cb;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string geraet;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string name;
            public int lage;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string id;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string schluessel;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplayDevicesW(string g, uint nr, ref ANZEIGE a, uint f);

        public static string Karte()
        {
            string erste = "";
            for (uint i = 0; i < 32; i++)
            {
                var a = new ANZEIGE();
                a.cb = Marshal.SizeOf(typeof(ANZEIGE));
                if (!EnumDisplayDevicesW(null, i, ref a, 0))
                    break;
                if ((a.lage & 4) != 0)
                    return a.name.Trim();
                if ((a.lage & 1) != 0 && erste == "")
                    erste = a.name.Trim();
            }
            return erste;
        }

        static bool AppSperre()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CI\Policy", false))
                    return k?.GetValue("VerifiedAndReputablePolicyState") is int i && i == 1;
            }
            catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException)
            {
                return false;
            }
        }

        public static uint Stempel(string exe)
        {
            try
            {
                using (var f = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var b = new BinaryReader(f))
                {
                    f.Position = 0x3C;
                    var o = b.ReadInt32();
                    if (o < 0 || o > f.Length - 12)
                        return 0;
                    f.Position = o + 8;
                    return b.ReadUInt32();
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return 0;
            }
        }
    }
}
