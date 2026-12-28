using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Ancaria.Kern.Startzentrale
{
    public static class Direktstart
    {
        const uint Lesen = 0x10,
            Schreiben = 0x20,
            Aendern = 0x8,
            Fragen = 0x400;

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint r, bool erben, int pid);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll")]
        static extern bool ReadProcessMemory(IntPtr h, IntPtr a, byte[] b, IntPtr n, out IntPtr m);

        [DllImport("kernel32.dll")]
        static extern bool WriteProcessMemory(IntPtr h, IntPtr a, byte[] b, IntPtr n, out IntPtr m);

        [DllImport("user32.dll")]
        static extern bool PostMessageW(IntPtr w, uint m, IntPtr a, IntPtr b);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr w);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);

        [DllImport("kernel32.dll")]
        static extern bool VirtualProtectEx(IntPtr h, IntPtr a, IntPtr n, uint neu, out uint alt);

        [DllImport("kernel32.dll")]
        static extern bool FlushInstructionCache(IntPtr h, IntPtr a, IntPtr n);

        static readonly string[] Muster =
        {
            "6A 01 C7 05 ?? ?? ?? ?? 00 00 00 00 FF 50 04 C3|4",
            "A1 ?? ?? ?? ?? 55 3B C3 56 75 47 68 D0 3A 00 00|1",
            "8B 0D ?? ?? ?? ?? 8D 44 24 64 83 CE 03 50 6A 20|2",
        };

        const string Bote = "ancaria-start";

        static string Botenordner(string spiel) => Path.Combine(spiel, "mods", Bote);

        public static bool BoteDa(string spiel) => File.Exists(Path.Combine(Botenordner(spiel), "mod.lua"));

        public static void Zettel(string spiel, int stand, IEnumerable<int> quests = null)
        {
            if (!BoteDa(spiel))
                return;
            if (quests != null && quests.Any())
                Nachladen(spiel, "GAME" + stand.ToString("00") + ".PAK", quests.ToList(), new int[0]);
            Dateien.Schreiben(
                Path.Combine(Botenordner(spiel), "start.json"),
                Js.Schreiben(new Dictionary<string, object> { ["stand"] = stand, ["zeit"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() })
            );
        }

        public static string Kennung(string spiel, string datei) => Spielart.Kennung(spiel, datei);

        public static void MerkblattKopieren(string spiel, string datei, string ziel)
        {
            var z = Merkblatt(spiel);
            var k = Kennung(spiel, datei);
            if (!z.TryGetValue(k, out var e))
                return;
            if (ziel == null)
                z.Remove(k);
            else
                z[Kennung(spiel, ziel)] = e;
            Dateien.Schreiben(Path.Combine(Botenordner(spiel), "nachladen.json"), Js.Schreiben(z));
        }

        public static Dictionary<string, object> Merkblatt(string spiel)
        {
            var p = Path.Combine(Botenordner(spiel), "nachladen.json");
            try
            {
                if (File.Exists(p))
                    return Js.Lesen(Dateien.TextLesen(p));
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException) { }
            return new Dictionary<string, object>();
        }

        public static void Nachladen(string spiel, string datei, List<int> quests, int[] ort)
        {
            bool leer = quests.Count == 0 && ort.Length != 2;
            if (!BoteDa(spiel))
            {
                if (leer)
                    return;
                throw new HinweisFehler(
                    T.X(
                        "Die Verbindung zum Spiel fehlt noch. Starte Sacred einmal über „Spielen“, dann ist sie da.",
                        "The link to the game is missing. Start Sacred once with “Play” and it will be there."
                    )
                );
            }
            var z = Merkblatt(spiel);
            var k = Kennung(spiel, datei);
            if (leer)
            {
                if (!z.Remove(k))
                    return;
            }
            else
            {
                var e = new Dictionary<string, object>();
                if (quests.Count > 0)
                    e["quests"] = quests.ToArray();
                if (ort.Length == 2)
                    e["ort"] = ort;
                z[k] = e;
            }
            Dateien.Schreiben(Path.Combine(Botenordner(spiel), "nachladen.json"), Js.Schreiben(z));
        }

        public static string Laden(Process p, int stand, int sekunden = 180, CancellationToken ab = default)
        {
            if (stand < 0 || stand > 99)
                return T.X("Nur Spielstände bis Nummer 99 lassen sich direkt laden.", "Only saves up to number 99 can be loaded directly.");
            int wo = Spiel.Spielt(p.Id);
            var h = OpenProcess(Lesen | Schreiben | Aendern | Fragen, false, wo);
            if (h == IntPtr.Zero && wo != p.Id)
                h = OpenProcess(Lesen | Schreiben | Aendern | Fragen, false, wo = p.Id);
            if (h == IntPtr.Zero)
                return T.X(
                    "Windows erlaubt den Zugriff auf das Spiel nicht. Bitte im Hauptmenü selbst laden.",
                    "Windows does not allow access to the game. Please load from the main menu."
                );
            try
            {
                var ende = DateTime.UtcNow.AddSeconds(sekunden);
                uint[] adr = null;
                DateTime? ruhig = null;
                while (DateTime.UtcNow < ende && !ab.IsCancellationRequested)
                {
                    if (p.HasExited)
                        return T.X("Das Spiel wurde beendet.", "The game was closed.");
                    Thread.Sleep(150);
                    int jetzt = Spiel.Spielt(p.Id);
                    if (jetzt != wo)
                    {
                        var n = OpenProcess(Lesen | Schreiben | Aendern | Fragen, false, jetzt);
                        if (n == IntPtr.Zero)
                            continue;
                        CloseHandle(h);
                        h = n;
                        wo = jetzt;
                        adr = null;
                        ruhig = null;
                    }
                    if (adr == null && (adr = Suchen(h)) == null)
                        continue;
                    uint ui = U(h, adr[0]),
                        spieler = U(h, adr[1]),
                        app = U(h, adr[2]);
                    if (ui == 0 || spieler == 0 || app == 0)
                    {
                        ruhig = null;
                        continue;
                    }
                    uint f = U(h, ui + 8),
                        dialog = U(h, ui + 0x144);
                    var fenster = new IntPtr((int)U(h, app + 0xB0));
                    if ((f & 4) != 0)
                        return null;
                    bool bereit =
                        (f & 1) != 0
                        && (f & 0x10) == 0
                        && (dialog == 0 || (U(h, dialog + 0x10) & 1) == 0)
                        && IsWindow(fenster)
                        && GetWindowThreadProcessId(fenster, out int pid) != 0
                        && pid == wo;
                    if (!bereit)
                    {
                        ruhig = null;
                        continue;
                    }
                    if (ruhig == null)
                        ruhig = DateTime.UtcNow;
                    if ((DateTime.UtcNow - ruhig.Value).TotalMilliseconds < 900)
                        continue;
                    if (
                        !WriteProcessMemory(h, new IntPtr(spieler + 0x14), new byte[] { 1, 0, 0, 0 }, new IntPtr(4), out _)
                        || !PostMessageW(fenster, 0x8002, new IntPtr(1), new IntPtr(stand))
                    )
                        return T.X(
                            "Das Spiel hat den Spielstand nicht angenommen. Bitte im Hauptmenü selbst laden.",
                            "The game did not accept the save. Please load from the main menu."
                        );
                    return null;
                }
                return T.X(
                    "Das Hauptmenü kam nicht rechtzeitig. Bitte den Spielstand dort selbst laden.",
                    "The main menu did not appear in time. Please load the save there."
                );
            }
            finally
            {
                CloseHandle(h);
            }
        }

        const string Schleife = "3B 3D ?? ?? ?? ?? 74 04 32 DB EB 02 B3 01 FF 15";

        public static event Action<int> Geloest;

        public static void Aufpassen(int pid) =>
            new Thread(() =>
            {
                Thread.Sleep(3000);
                for (int i = 0; i < 3600 && Fragt(Spiel.Spielt(pid)); i++)
                {
                    Thread.Sleep(500);
                    if (!Fragt(Spiel.Spielt(pid)))
                        Thread.Sleep(3000);
                }
                try
                {
                    int wo = Spiel.Spielt(pid);
                    if (Loesen(wo))
                    {
                        Thread.Sleep(1500);
                        GetWindowThreadProcessId(GetForegroundWindow(), out var vorn);
                        if (vorn != wo)
                            Geloest?.Invoke(wo);
                    }
                }
                catch (Exception e) when (e is IOException || e is InvalidOperationException) { }
            })
            {
                IsBackground = true,
                Name = "Vordergrund",
            }.Start();

        delegate bool FensterFn(IntPtr w, IntPtr x);

        [DllImport("user32.dll")]
        static extern bool EnumWindows(FensterFn f, IntPtr x);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr w);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr w, System.Text.StringBuilder s, int n);

        static bool Fragt(int pid)
        {
            bool da = false;
            EnumWindows(
                (w, x) =>
                {
                    GetWindowThreadProcessId(w, out var p);
                    if (p != pid || !IsWindowVisible(w))
                        return true;
                    var s = new System.Text.StringBuilder(80);
                    GetWindowText(w, s, 80);
                    da = s.ToString().StartsWith("SacredBild", StringComparison.OrdinalIgnoreCase);
                    return !da;
                },
                IntPtr.Zero
            );
            return da;
        }

        [DllImport("user32.dll")]
        static extern bool IsHungAppWindow(IntPtr w);

        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr w);

        struct RECHTECK
        {
            public int l,
                o,
                r,
                u;
        }

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr w, out RECHTECK r);

        public static bool Zeigt(int pid)
        {
            pid = Spiel.Spielt(pid);
            bool da = false;
            EnumWindows(
                (w, x) =>
                {
                    GetWindowThreadProcessId(w, out var p);
                    if (p == pid && IsIconic(w))
                    {
                        da = true;
                        return false;
                    }
                    if (p != pid || !IsWindowVisible(w) || !GetWindowRect(w, out var r) || r.r - r.l < 60 || r.u - r.o < 60)
                        return true;
                    da = !IsHungAppWindow(w);
                    return !da;
                },
                IntPtr.Zero
            );
            return da;
        }

        public static bool Loesen(int pid)
        {
            var h = OpenProcess(Lesen | Schreiben | Aendern | Fragen, false, pid);
            if (h == IntPtr.Zero)
                return false;
            try
            {
                var adr = Suchen(h);
                if (adr == null || U(h, adr[0]) != 0 || !Text(h, out var start, out var t))
                    return false;
                int n = 0;
                var fund = new List<int>();
                for (int ab = 0; (ab = Finden(t, Schleife, ab)) >= 0; ab++)
                    fund.Add(ab);
                if (fund.Count != 2 || fund[1] - fund[0] > 0x80)
                    return false;
                foreach (var f in fund)
                {
                    var a = new IntPtr(start + f + 12);
                    if (!VirtualProtectEx(h, a, new IntPtr(2), 0x40, out var alt))
                        continue;
                    if (WriteProcessMemory(h, a, new byte[] { 0x32, 0xDB }, new IntPtr(2), out _))
                        n++;
                    VirtualProtectEx(h, a, new IntPtr(2), alt, out _);
                    FlushInstructionCache(h, a, new IntPtr(2));
                }
                return n == 2;
            }
            finally
            {
                CloseHandle(h);
            }
        }

        static bool Text(IntPtr h, out uint start, out byte[] t)
        {
            const uint Basis = 0x400000;
            start = 0;
            t = null;
            var k = new byte[0x1000];
            if (!ReadProcessMemory(h, new IntPtr(Basis), k, new IntPtr(k.Length), out _) || k[0] != 'M')
                return false;
            int pe = BitConverter.ToInt32(k, 0x3C);
            if (pe <= 0 || pe > 0xE00)
                return false;
            start = Basis + BitConverter.ToUInt32(k, pe + 0x2C);
            uint gr = BitConverter.ToUInt32(k, pe + 0x1C);
            if (gr == 0 || gr > 64 << 20)
                return false;
            t = new byte[gr];
            return ReadProcessMemory(h, new IntPtr(start), t, new IntPtr(gr), out var n) && n.ToInt64() == gr;
        }

        static int Finden(byte[] t, string muster, int ab = 0)
        {
            var z = muster.Split(' ').Select(x => x == "??" ? -1 : Convert.ToInt32(x, 16)).ToArray();
            int erste = Array.FindIndex(z, x => x >= 0);
            for (int i = ab; i + z.Length <= t.Length; i++)
            {
                if (t[i + erste] != z[erste])
                    continue;
                int j = 0;
                while (j < z.Length && (z[j] < 0 || t[i + j] == z[j]))
                    j++;
                if (j == z.Length)
                    return i;
            }
            return -1;
        }

        static uint U(IntPtr h, uint a)
        {
            var b = new byte[4];
            return a > 0xFFFF && ReadProcessMemory(h, new IntPtr(a), b, new IntPtr(4), out var n) && n.ToInt64() == 4
                ? BitConverter.ToUInt32(b, 0)
                : 0;
        }

        static uint[] Suchen(IntPtr h)
        {
            if (!Text(h, out _, out var t))
                return null;
            var r = new uint[Muster.Length];
            for (int m = 0; m < Muster.Length; m++)
            {
                var w = Muster[m].Split('|');
                int ort = Finden(t, w[0]);
                if (ort < 0)
                    return null;
                r[m] = BitConverter.ToUInt32(t, ort + int.Parse(w[1]));
            }
            return r;
        }
    }

    public sealed class LadenBefehl : IBefehl
    {
        public string Name => "laden";
        public string Hilfe =>
            T.X(
                "laden --stand N (--spiel ORDNER | --pid NUMMER)  Spiel starten und direkt einen Spielstand laden",
                "laden --stand N (--spiel FOLDER | --pid NUMBER)  start the game and load a save right away"
            );

        public int Ausfuehren(string[] a, TextWriter aus)
        {
            string N(string n)
            {
                int i = Array.IndexOf(a, n);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
            if (!int.TryParse(N("--stand"), out int s) || N("--spiel") == null && N("--pid") == null)
            {
                aus.WriteLine(Hilfe);
                return 2;
            }
            if (N("--spiel") != null)
                Direktstart.Zettel(
                    N("--spiel"),
                    s,
                    (N("--quests") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)
                );
            var p = N("--pid") != null ? Process.GetProcessById(int.Parse(N("--pid"))) : Spiel.Starten(N("--spiel"));
            var f = Direktstart.Laden(p, s, 60);
            aus.WriteLine(f ?? T.X("Der Spielstand wird geladen.", "The save is loading."));
            return f == null ? 0 : 1;
        }
    }
}
