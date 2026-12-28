using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Startzentrale
{
    public class HinweisFehler : Exception
    {
        public HinweisFehler(string text)
            : base(text) { }

        public HinweisFehler(string text, Exception grund)
            : base(text, grund) { }
    }

    public sealed class GesperrtFehler : HinweisFehler
    {
        public GesperrtFehler(string text, Exception grund)
            : base(text, grund) { }
    }

    public static class Dateien
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool MoveFileExW(string von, string nach, int wie);

        public const string Neu = ".ancaria-neu";

        public static Action<string> Schritt;

        public static void Einsetzen(string fertig, string ziel)
        {
            Schritt?.Invoke("einsetzen");
            if (File.Exists(ziel))
            {
                var a = File.GetAttributes(ziel);
                if ((a & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(ziel, a & ~FileAttributes.ReadOnly);
            }
            for (int i = 0; !MoveFileExW(fertig, ziel, 1 | 8); i++)
            {
                int c = Marshal.GetLastWin32Error();
                if (
                    i
                    < (
                        c == 32 || c == 33 ? 30
                        : c == 5 ? 6
                        : 0
                    )
                )
                {
                    System.Threading.Thread.Sleep(100);
                    continue;
                }
                throw new IOException(T.X("Datei konnte nicht ersetzt werden: ", "Could not replace file: ") + ziel, new Win32Exception(c));
            }
        }

        public static FileStream Oeffnen(string pfad, FileAccess wie, FileShare teilen)
        {
            for (int i = 0; ; i++)
                try
                {
                    return new FileStream(pfad, FileMode.Open, wie, teilen);
                }
                catch (IOException e) when (i < 30 && ((e.HResult & 0xFFFF) == 32 || (e.HResult & 0xFFFF) == 33))
                {
                    System.Threading.Thread.Sleep(100);
                }
        }

        public static void Schieben(string von, string nach)
        {
            for (int i = 0; ; i++)
                try
                {
                    File.Move(von, nach);
                    return;
                }
                catch (IOException e) when (i < 30 && ((e.HResult & 0xFFFF) == 32 || (e.HResult & 0xFFFF) == 33))
                {
                    System.Threading.Thread.Sleep(100);
                }
        }

        public static void Schreiben(string ziel, byte[] daten)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ziel));
            var t = ziel + Neu;
            try
            {
                Daneben(t, daten);
                Einsetzen(t, ziel);
            }
            catch
            {
                try
                {
                    File.Delete(t);
                }
                catch { }
                throw;
            }
        }

        public static void Daneben(string t, byte[] daten)
        {
            Schritt?.Invoke("schreiben");
            using (var f = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(daten, 0, daten.Length);
                f.Flush(true);
            }
        }

        public static void Schreiben(string ziel, string text) => Schreiben(ziel, new UTF8Encoding(false).GetBytes(text));

        public static byte[] Lesen(string pfad)
        {
            for (int versuch = 0; ; versuch++)
            {
                var vor = new FileInfo(pfad);
                byte[] d;
                using (var f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    d = new byte[f.Length];
                    int n = 0,
                        k;
                    while (n < d.Length && (k = f.Read(d, n, d.Length - n)) > 0)
                        n += k;
                    if (n != d.Length)
                        Array.Resize(ref d, n);
                }
                var nach = new FileInfo(pfad);
                if (vor.Length == nach.Length && vor.LastWriteTimeUtc == nach.LastWriteTimeUtc && d.LongLength == nach.Length)
                    return d;
                if (versuch >= 5)
                    throw new IOException(T.X("Die Datei wird gerade beschrieben: ", "The file is being written right now: ") + pfad);
                System.Threading.Thread.Sleep(300);
            }
        }

        public static string TextLesen(string pfad) => Klartext(Lesen(pfad));

        public static string Klartext(byte[] d)
        {
            int a = d.Length > 2 && d[0] == 0xEF && d[1] == 0xBB && d[2] == 0xBF ? 3 : 0;
            return Encoding.UTF8.GetString(d, a, d.Length - a);
        }

        public static string Sha(byte[] d)
        {
            using (var s = SHA256.Create())
                return string.Concat(s.ComputeHash(d).Select(b => b.ToString("x2")));
        }

        public static IEnumerable<KeyValuePair<string, string>> Alle(string ordner, string vor = "")
        {
            if (!Directory.Exists(ordner))
                yield break;
            foreach (var f in Directory.GetFiles(ordner))
                yield return new KeyValuePair<string, string>(vor + Path.GetFileName(f), f);
            foreach (var o in Directory.GetDirectories(ordner))
            {
                if ((File.GetAttributes(o) & FileAttributes.ReparsePoint) != 0)
                    continue;
                foreach (var x in Alle(o, vor + Path.GetFileName(o) + "/"))
                    yield return x;
            }
        }

        public static void OrdnerKopieren(string von, string nach)
        {
            Directory.CreateDirectory(nach);
            foreach (var d in Alle(von))
            {
                var z = Path.Combine(nach, d.Key.Replace('/', '\\'));
                Directory.CreateDirectory(Path.GetDirectoryName(z));
                File.Copy(d.Value, z, false);
                var a = File.GetAttributes(z);
                if ((a & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(z, a & ~FileAttributes.ReadOnly);
            }
        }

        public static bool Gleich(string a, string b) => string.Equals(Normal(a), Normal(b), StringComparison.OrdinalIgnoreCase);

        public static string Normal(string p) => string.IsNullOrEmpty(p) ? "" : Path.GetFullPath(p.Trim().Trim('"')).TrimEnd('\\', '/');

        public static string Groesse(long b) =>
            b < 1024 * 1024
                ? Math.Max(1, b / 1024) + " KB"
                : (b / 1048576.0).ToString(
                    b < 100 << 20 ? "0.0" : "0",
                    T.Deutsch ? System.Globalization.CultureInfo.GetCultureInfo("de-DE") : System.Globalization.CultureInfo.InvariantCulture
                ) + " MB";

        public static string Wann(DateTime t)
        {
            if (t.Kind == DateTimeKind.Utc)
                t = t.ToLocalTime();
            var tage = (DateTime.Now.Date - t.Date).Days;
            var uhr = t.ToString("HH:mm");
            if (tage == 0)
                return T.X("heute, ", "today, ") + uhr;
            if (tage == 1)
                return T.X("gestern, ", "yesterday, ") + uhr;
            return t.ToString(T.Deutsch ? "dd.MM.yyyy" : "d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) + ", " + uhr;
        }
    }

    public static class Allein
    {
        static Mutex riegel;
        static string Name => @"Local\Ancaria-Zentrale-" + Ablage.Kennung(Ablage.Einstellungen);

        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int pid);

        public static bool Nehmen()
        {
            var m = new Mutex(false, Name);
            try
            {
                if (m.WaitOne(0))
                {
                    riegel = m;
                    return true;
                }
            }
            catch (AbandonedMutexException)
            {
                riegel = m;
                return true;
            }
            m.Dispose();
            return false;
        }

        public static void Rufen()
        {
            AllowSetForegroundWindow(-1);
            using (var r = new EventWaitHandle(false, EventResetMode.AutoReset, Name + "-ruf"))
                r.Set();
        }

        public static void Hoeren(Action tu)
        {
            var r = new EventWaitHandle(false, EventResetMode.AutoReset, Name + "-ruf");
            new Thread(() =>
            {
                while (r.WaitOne())
                    tu();
            })
            {
                IsBackground = true,
                Name = "Ruf",
            }.Start();
        }
    }

    public static class Js
    {
        static JavaScriptSerializer S() => new JavaScriptSerializer { MaxJsonLength = 64 << 20, RecursionLimit = 64 };

        public static Dictionary<string, object> Lesen(string text) =>
            S().DeserializeObject(text) as Dictionary<string, object> ?? throw new FormatException("JSON");

        public static string Schreiben(object o) => S().Serialize(o);

        public static T1 Als<T1>(string text) => S().Deserialize<T1>(text);

        public static Dictionary<string, object> Tafel(this IDictionary<string, object> d, string name) =>
            d != null && d.TryGetValue(name, out var v) ? v as Dictionary<string, object> : null;

        public static IEnumerable<object> Liste(this IDictionary<string, object> d, string name) =>
            d != null
            && d.TryGetValue(name, out var v)
            && v is System.Collections.IEnumerable e
            && !(v is string)
            && !(v is Dictionary<string, object>)
                ? e.Cast<object>()
                : Enumerable.Empty<object>();
    }

    public static class Ablage
    {
        static string eigene;

        public static void Setzen(string ordner)
        {
            eigene = Dateien.Normal(ordner);
        }

        public static string Einstellungen =>
            eigene ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ancaria-Zentrale");
        public static string Sicherungen =>
            Path.Combine(
                eigene ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ancaria-Zentrale"),
                "Sicherungen"
            );

        public static string Kennung(string ordner) =>
            Dateien.Sha(Encoding.UTF8.GetBytes(Dateien.Normal(ordner).ToLowerInvariant())).Substring(0, 8);

        public static string Desktop =>
            eigene != null ? Path.Combine(eigene, "Desktop") : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    }
}
