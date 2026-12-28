using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Ancaria.Kern.Startzentrale
{
    public static class Verknuepfung
    {
        const uint Setzen = 0x000900A4,
            Fragen = 0x000900A8,
            Junction = 0xA0000003;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string name, uint recht, uint teilen, IntPtr s, uint wie, uint art, IntPtr v);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint code, byte[] ein, int n, byte[] aus, int m, out int zahl, IntPtr o);

        public static bool GehtNichtFuerTest;

        public static bool Ist(string ordner)
        {
            try
            {
                return Directory.Exists(ordner) && (File.GetAttributes(ordner) & FileAttributes.ReparsePoint) != 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static string Ziel(string ordner)
        {
            if (!Ist(ordner))
                return null;
            using (var h = CreateFileW(ordner, 0, 7, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero))
            {
                if (h.IsInvalid)
                    return null;
                var b = new byte[16384];
                if (!DeviceIoControl(h, Fragen, null, 0, b, b.Length, out _, IntPtr.Zero) || BitConverter.ToUInt32(b, 0) != Junction)
                    return null;
                int ort = BitConverter.ToUInt16(b, 8),
                    lang = BitConverter.ToUInt16(b, 10);
                var z = Encoding.Unicode.GetString(b, 16 + ort, lang);
                return z.StartsWith(@"\??\") ? z.Substring(4) : z;
            }
        }

        public static void Anlegen(string ordner, string ziel)
        {
            ziel = Dateien.Normal(ziel);
            if (GehtNichtFuerTest)
                throw new IOException("Junction");
            if (Directory.Exists(ordner) || File.Exists(ordner))
                throw new IOException(ordner);
            if (!Directory.Exists(ziel))
                throw new DirectoryNotFoundException(ziel);
            Dateien.Schritt?.Invoke("verknuepfen");
            Directory.CreateDirectory(ordner);
            try
            {
                var lang = Encoding.Unicode.GetBytes(@"\??\" + ziel);
                var kurz = Encoding.Unicode.GetBytes(ziel);
                var b = new byte[16 + lang.Length + 2 + kurz.Length + 2];
                void Kurz(int o, int v) => BitConverter.GetBytes((ushort)v).CopyTo(b, o);
                BitConverter.GetBytes(Junction).CopyTo(b, 0);
                Kurz(4, b.Length - 8);
                Kurz(8, 0);
                Kurz(10, lang.Length);
                Kurz(12, lang.Length + 2);
                Kurz(14, kurz.Length);
                lang.CopyTo(b, 16);
                kurz.CopyTo(b, 16 + lang.Length + 2);
                using (var h = CreateFileW(ordner, 0x40000000, 7, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero))
                    if (h.IsInvalid || !DeviceIoControl(h, Setzen, b, b.Length, null, 0, out _, IntPtr.Zero))
                        throw new IOException("Junction", new Win32Exception(Marshal.GetLastWin32Error()));
                if (!Dateien.Gleich(Ziel(ordner), ziel))
                    throw new IOException("Junction");
            }
            catch
            {
                try
                {
                    Directory.Delete(ordner, false);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                throw;
            }
        }

        public static void Weg(string ordner)
        {
            if (Ist(ordner))
                Directory.Delete(ordner, false);
        }
    }
}
