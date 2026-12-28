using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Ancaria.Kern.Startzentrale
{
    public static class Zeigen
    {
        const uint IdListe = 0x4,
            Warten = 0x100,
            OhneFenster = 0x400;

        public static bool IstWebseite(string ziel) =>
            Uri.TryCreate(ziel, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https");

        public static void Los(string ziel)
        {
            if (IstWebseite(ziel))
            {
                Process.Start(new ProcessStartInfo(ziel) { UseShellExecute = true })?.Dispose();
                return;
            }
            ExceptionDispatchInfo f = null;
            var t = new Thread(() =>
            {
                try
                {
                    Kennung(ziel, id =>
                    {
                        var e = new Auftrag
                        {
                            Groesse = Marshal.SizeOf(typeof(Auftrag)),
                            Art = IdListe | Warten | OhneFenster,
                            Zeigen = 1,
                            Liste = id,
                        };
                        if (!ShellExecuteExW(ref e))
                            throw new HinweisFehler(
                                T.X("Das ließ sich nicht öffnen: ", "This could not be opened: ")
                                    + ziel
                                    + "\n"
                                    + new Win32Exception(Marshal.GetLastWin32Error()).Message
                            );
                        return 0;
                    });
                }
                catch (Exception e)
                {
                    f = ExceptionDispatchInfo.Capture(e);
                }
            })
            {
                IsBackground = true,
                Name = "Zeigen",
            };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            f?.Throw();
        }

        public static string Probe(string ziel) => IstWebseite(ziel) ? ziel : Kennung(ziel, Pfad);

        static string Pfad(IntPtr id)
        {
            var b = new StringBuilder(32768);
            return SHGetPathFromIDListEx(id, b, b.Capacity, 0) ? b.ToString() : null;
        }

        static E Kennung<E>(string ziel, Func<IntPtr, E> tu)
        {
            var p = Dateien.Normal(ziel);
            bool ordner = Directory.Exists(p);
            if (!ordner && !File.Exists(p))
                throw new HinweisFehler(T.X("Das gibt es hier nicht: ", "This does not exist here: ") + ziel);
            int r = SHParseDisplayName(p, IntPtr.Zero, out var id, 0, out _);
            if (r != 0)
                throw new HinweisFehler(T.X("Das ließ sich nicht öffnen: ", "This could not be opened: ") + ziel);
            try
            {
                var da = Pfad(id);
                if (da == null || (ordner ? !Directory.Exists(da) : !File.Exists(da)))
                    throw new HinweisFehler(T.X("Das ließ sich nicht öffnen: ", "This could not be opened: ") + ziel);
                return tu(id);
            }
            finally
            {
                Marshal.FreeCoTaskMem(id);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Auftrag
        {
            public int Groesse;
            public uint Art;
            public IntPtr Fenster;
            public string Verb,
                Datei,
                Werte,
                Ordner;
            public int Zeigen;
            public IntPtr Programm,
                Liste;
            public string Klasse;
            public IntPtr Schluessel;
            public uint Taste;
            public IntPtr Bild,
                Prozess;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool ShellExecuteExW(ref Auftrag a);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHParseDisplayName(string name, IntPtr b, out IntPtr id, uint frage, out uint art);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern bool SHGetPathFromIDListEx(IntPtr id, StringBuilder pfad, int laenge, uint wie);
    }
}
