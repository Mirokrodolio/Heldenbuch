using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Ancaria.Kern.Quellen;
using Ancaria.Kern.Startzentrale;
using Microsoft.Win32.SafeHandles;

namespace Ancaria.Kern.Installer
{
    public static class Schutz
    {
        const RegexOptions Klein = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        static readonly Regex Tabu = new Regex(
            @"\A(sacred(_laa)?\.exe|settings[^/]*\.cfg|gameserver\.cfg|ancaria[-.].*|sacra ancaria - backup(/.*)?|mods(/.*)?)\z|(\A|/)(save|heldenbuch)(/|\z)|\.(pax|ams|amh)\z|(\A|/)GAME\d+\.PAK\z",
            Klein
        );
        static readonly Regex Ueberall = new Regex(@"/(save|heldenbuch)(/|\z)", Klein);

        static readonly Regex Eigenes = new Regex(
            @"\A(buch|web|runtimes|daten|ancaria[-.].*|microsoft\.web\.webview2\..*|webview2loader\.dll)(/|\z)",
            Klein
        );
        static readonly string[] Programme = { "Ancaria-Zentrale.exe", "ancaria.exe" };

        static readonly Regex Seite = new Regex(@"\.(html?|xhtml|mht|mhtml|[mc]js|css|config|manifest|local)\z", Klein);

        static readonly Spielordner Original = new Spielordner(null);

        public static bool Gesperrt(string spiel, string rel)
        {
            rel = rel.Replace('\\', '/');
            if (Tabu.IsMatch(rel))
                return true;
            if (spiel == null)
                return false;
            var s = Wirklich(spiel);
            var z = Wirklich(Path.Combine(spiel, rel.Replace('/', '\\')));
            bool drin = Unter(z, s);
            if (drin ? z.Length > s.Length && Tabu.IsMatch(Rest(z, s)) : Ueberall.IsMatch(z.Replace('\\', '/')))
                return true;
            foreach (var e in new[] { AppDomain.CurrentDomain.BaseDirectory, Ablage.Einstellungen }.Select(Wirklich))
                if (Unter(z, e) && (!Unter(s, e) || Eigenes.IsMatch(Rest(z, e))))
                    return true;
            for (var o = Path.GetDirectoryName(z); !string.IsNullOrEmpty(o); o = Path.GetDirectoryName(o))
            {
                if (Programme.Any(p => File.Exists(Path.Combine(o, p))) && (!Unter(s, o) || Eigenes.IsMatch(Rest(z, o))))
                    return true;
                if (o.Equals(s, StringComparison.OrdinalIgnoreCase))
                    break;
            }
            return false;
        }

        static bool Unter(string p, string ordner) =>
            p.Equals(ordner, StringComparison.OrdinalIgnoreCase)
            || p.StartsWith(ordner.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);

        static string Rest(string p, string ordner) =>
            p.Length <= ordner.Length ? "" : p.Substring(ordner.TrimEnd('\\').Length + 1).Replace('\\', '/');

        public static string Wirklich(string pfad)
        {
            pfad = Dateien.Normal(pfad);
            var rest = "";
            for (var p = pfad; !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p))
            {
                if (Directory.Exists(p) || File.Exists(p))
                    using (var h = CreateFileW(p, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero))
                        if (!h.IsInvalid)
                        {
                            var b = new StringBuilder(1024);
                            int n = GetFinalPathNameByHandleW(h, b, b.Capacity, 0);
                            if (n > 0 && n < b.Capacity)
                            {
                                var w = b.ToString();
                                w =
                                    w.StartsWith(@"\\?\UNC\") ? @"\\" + w.Substring(8)
                                    : w.StartsWith(@"\\?\") ? w.Substring(4)
                                    : w;
                                return (w.TrimEnd('\\') + rest).TrimEnd('\\');
                            }
                        }
                rest = "\\" + Path.GetFileName(p) + rest;
            }
            return pfad;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string name, uint recht, uint teilen, IntPtr s, uint wie, uint art, IntPtr v);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern int GetFinalPathNameByHandleW(SafeFileHandle h, StringBuilder b, int n, int wie);

        public static string Grund(string spiel, string nach, bool fremd) =>
            Gesperrt(spiel, nach)
                ? T.X("Das Paket will eine Datei ändern, die tabu ist: ", "The package wants to change a file that is off limits: ") + nach
            : fremd && SeiteFremd(nach)
                ? T.X(
                    "Das Paket enthält ein Programm oder Skript. So etwas baue ich nicht ein: ",
                    "The package contains a program or script. I do not install those: "
                ) + nach
            : null;

        public static bool SeiteFremd(string nach) => Seite.IsMatch(nach) && !Original.Plausibel(nach);

        public static Tuple<string, string> Frage(Posten x)
        {
            if (x.Angebot.Art == PaketArt.GearMod || x.Eintrag.Quelle?.Fest == true)
                return null;
            var l = x.Angebot.Dateien?.Select(d => d.Nach).ToList();
            bool dll = l == null || l.Any(PaketPruefung.IstDll);
            var neu = l
                ?.Where(n => PaketPruefung.IstDll(n) || !Original.Plausibel(n))
                .OrderBy(n => PaketPruefung.IstDll(n) ? 0 : 1)
                .ToList();
            if (!dll && neu.Count == 0)
                return null;
            var dateien =
                l == null
                    ? ""
                    : T.X("\n\nDiese Dateien kommen in deinen Spielordner:\n", "\n\nThese files go into your game folder:\n")
                        + string.Join("\n", neu.Concat(l.Except(neu)).Take(12).Select(n => "•  " + n))
                        + (l.Count > 12 ? "\n" + T.X("•  und " + (l.Count - 12) + " weitere", "•  and " + (l.Count - 12) + " more") : "");
            var quelle = T.X("\n\nQuelle: ", "\n\nSource: ") + (x.Angebot.Seite ?? x.Eintrag.Quelle?.Eingabe);
            return dll
                ? Tuple.Create(
                    T.X("Fremdes Programm einbauen?", "Install a third-party program?"),
                    x.Name
                        + T.X(
                            " bringt eigenen Programmcode mit, der im Spiel läuft. So etwas kann alles, was du auch kannst. Bau es nur ein, wenn du dem Autor vertraust.",
                            " contains its own program code that runs inside the game. Such code can do anything you can do. Install it only if you trust the author."
                        )
                        + dateien
                        + quelle
                )
                : Tuple.Create(
                    T.X("Unbekannte Dateien einbauen?", "Install unknown files?"),
                    x.Name
                        + T.X(
                            " legt Dateien ins Spiel, die ich nicht kenne. Bau es nur ein, wenn du dem Autor vertraust.",
                            " puts files into the game that I do not know. Install it only if you trust the author."
                        )
                        + dateien
                        + quelle
                );
        }

        public static string Vertraue => T.X("Ich vertraue dem Autor", "I trust the author");
    }
}
