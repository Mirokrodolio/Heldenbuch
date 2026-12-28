using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace Ancaria.Kern.Netz
{
    public sealed class Ansage
    {
        internal const int Laenge = 0xAE;
        internal readonly byte[] Roh;

        internal Ansage(byte[] b, int ab)
        {
            Roh = new byte[Laenge];
            Array.Copy(b, ab, Roh, 0, Laenge);
            bool ende = false;
            for (int i = 14; i < Laenge; i += 2)
            {
                int c = Roh[i] | Roh[i + 1] << 8;
                ende |= c == 0 || i == Laenge - 2;
                if (ende)
                    Roh[i] = Roh[i + 1] = 0;
                else if (c < 32)
                {
                    Roh[i] = 32;
                    Roh[i + 1] = 0;
                }
            }
        }

        internal static Ansage Bauen(int fassung, int port, uint merkmale, int spieler, int hoechstens, string name)
        {
            var b = new byte[Laenge];
            b[0] = (byte)fassung;
            b[1] = (byte)(fassung >> 8);
            b[2] = (byte)port;
            b[3] = (byte)(port >> 8);
            ChaPoly.S32(b, 8, merkmale);
            b[12] = (byte)spieler;
            b[13] = (byte)hoechstens;
            var n = Encoding.Unicode.GetBytes(name.Length > 79 ? name.Substring(0, 79) : name);
            n.CopyTo(b, 14);
            return new Ansage(b, 0);
        }

        public int Port => Roh[2] | Roh[3] << 8;
        internal uint Ip => ChaPoly.L32(Roh, 4);
        public int Spieler => Roh[12];
        public int Hoechstens => Roh[13];

        public string Name
        {
            get
            {
                var t = Encoding.Unicode.GetString(Roh, 14, 160);
                int i = t.IndexOf('\0');
                if (i >= 0)
                    t = t.Substring(0, i);
                return Sauber(System.Text.RegularExpressions.Regex.Replace(t, "\\\\(g[0-9A-Fa-f]{8}|[a-z])", ""), 40);
            }
        }

        internal static string Sauber(string t, int laenge)
        {
            t = new string(
                (t ?? "").Where(c => !char.IsControl(c) && !char.IsSurrogate(c) && (c < '\u200B' || c > '\u206F')).ToArray()
            ).Trim();
            return t.Length > laenge ? t.Substring(0, laenge) : t;
        }

        internal byte[] FuerListe(uint ip, int port)
        {
            var k = (byte[])Roh.Clone();
            k[2] = (byte)port;
            k[3] = (byte)(port >> 8);
            ChaPoly.S32(k, 4, ip);
            var w = new byte[4 + Laenge];
            ChaPoly.S32(w, 0, Laenge | 0x08000000);
            uint v = Laenge;
            for (int i = 0; i + 4 <= Laenge; i += 4)
            {
                v = v + 0xB5D6C7A3 ^ ChaPoly.L32(k, i);
                ChaPoly.S32(w, 4 + i, v);
            }
            int rest = Laenge & ~3;
            Array.Copy(k, rest, w, 4 + rest, Laenge - rest);
            return w;
        }

        internal static byte[] Nachfrage()
        {
            var b = new byte[192];
            Encoding.ASCII.GetBytes("SBLS").CopyTo(b, 0);
            b[4] = 1;
            return b;
        }

        internal static bool IstNachfrage(byte[] b, int n) =>
            n >= 192 && b[0] == 'S' && b[1] == 'B' && b[2] == 'L' && b[3] == 'S' && ChaPoly.L32(b, 4) == 1;

        internal byte[] AlsAntwort(int port)
        {
            var b = new byte[8 + Laenge];
            Encoding.ASCII.GetBytes("SBLA").CopyTo(b, 0);
            b[4] = 1;
            Roh.CopyTo(b, 8);
            b[10] = (byte)port;
            b[11] = (byte)(port >> 8);
            return b;
        }

        internal static Ansage AusAntwort(byte[] b, int n) =>
            n >= 8 + Laenge && b[0] == 'S' && b[1] == 'B' && b[2] == 'L' && b[3] == 'A' && ChaPoly.L32(b, 4) == 1 ? new Ansage(b, 8) : null;
    }

    internal sealed class SpielSuche : IDisposable
    {
        internal readonly Socket S = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        readonly IPEndPoint ziel;
        long gefragt,
            gehoert,
            geschaut;
        readonly byte[] b = new byte[512];
        internal Ansage Jetzt { get; private set; }
        internal bool ServerOhneMeldung { get; private set; }

        internal SpielSuche(int port)
        {
            ziel = new IPEndPoint(IPAddress.Loopback, port);
            S.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            S.Blocking = false;
            S.IOControl(-1744830452, new byte[4], null);
        }

        internal void Takt(long jetzt)
        {
            if (jetzt - gefragt >= 2000000 || gefragt == 0)
            {
                gefragt = jetzt;
                try
                {
                    S.SendTo(Ansage.Nachfrage(), ziel);
                }
                catch (SocketException) { }
            }
            if (Jetzt != null && jetzt - gehoert > 9000000)
                Jetzt = null;
            if (jetzt - geschaut >= 3000000 || geschaut == 0)
            {
                geschaut = jetzt;
                bool laeuft = false;
                if (Jetzt == null)
                    foreach (var p in Process.GetProcessesByName("gameserver"))
                    {
                        laeuft = true;
                        p.Dispose();
                    }
                ServerOhneMeldung = laeuft && Jetzt == null;
            }
        }

        internal void Lesen(long jetzt)
        {
            while (true)
            {
                EndPoint von = new IPEndPoint(IPAddress.Any, 0);
                int n;
                try
                {
                    n = S.ReceiveFrom(b, ref von);
                }
                catch (SocketException)
                {
                    return;
                }
                if (!von.Equals(ziel))
                    continue;
                var a = Ansage.AusAntwort(b, n);
                if (a != null && a.Port != 0)
                {
                    Jetzt = a;
                    gehoert = jetzt;
                }
            }
        }

        internal static Socket Verbinden(int port, string programm)
        {
            var ip = TcpTabelle.Lauscher(port, programm);
            if (ip == null)
            {
                if (programm != null)
                    return null;
                ip = IPAddress.Loopback;
            }
            if (ip.Equals(IPAddress.Any))
                ip = IPAddress.Loopback;
            var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { Blocking = false, NoDelay = true };
            try
            {
                s.Connect(new IPEndPoint(ip, port));
            }
            catch (SocketException e)
            {
                if (e.SocketErrorCode != SocketError.WouldBlock)
                {
                    s.Dispose();
                    return null;
                }
            }
            return s;
        }

        public void Dispose() => S.Dispose();
    }

    internal static class TcpTabelle
    {
        [DllImport("iphlpapi.dll")]
        static extern int GetExtendedTcpTable(IntPtr tabelle, ref int groesse, bool sortiert, int familie, int art, int null0);

        static string Programm(int pid)
        {
            try
            {
                using (var p = Process.GetProcessById(pid))
                    return p.ProcessName;
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is Win32Exception)
            {
                return "";
            }
        }

        internal static IPAddress Lauscher(int port, string programm)
        {
            int g = 0;
            GetExtendedTcpTable(IntPtr.Zero, ref g, false, 2, 3, 0);
            if (g <= 0)
                return null;
            var p = Marshal.AllocHGlobal(g += 4096);
            try
            {
                if (GetExtendedTcpTable(p, ref g, false, 2, 3, 0) != 0)
                    return null;
                IPAddress gefunden = null;
                int n = Marshal.ReadInt32(p);
                for (int i = 0; i < n; i++)
                {
                    int z = 4 + 24 * i,
                        roh = Marshal.ReadInt32(p, z + 8);
                    if (((roh & 0xFF) << 8 | roh >> 8 & 0xFF) != port)
                        continue;
                    if (programm != null && !Programm(Marshal.ReadInt32(p, z + 20)).Equals(programm, StringComparison.OrdinalIgnoreCase))
                        continue;
                    var a = new IPAddress((uint)Marshal.ReadInt32(p, z + 4));
                    if (a.Equals(IPAddress.Any) || IPAddress.IsLoopback(a))
                        return a;
                    gefunden = a;
                }
                return gefunden;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }
    }

    internal sealed class Tuer : IDisposable
    {
        internal readonly Socket Lauscher,
            Melder;
        readonly Socket raus;
        internal readonly IPAddress Adresse;
        internal readonly int Port;
        readonly int liste;
        long gemeldet;
        readonly byte[] b = new byte[512];
        internal int Beantwortet;

        internal Tuer(NetzUmgebung u)
        {
            liste = u.ListenPort;
            SocketException fehler = null;

            for (int i = 1; i < 64 && Lauscher == null; i++)
            {
                var ip = new IPAddress(new byte[] { 127, 77, 1, (byte)(1 + (i - 1) % 32) });
                Socket m = null,
                    l = null;
                try
                {
                    m = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ExclusiveAddressUse = true };
                    m.Bind(new IPEndPoint(ip, 2105));
                    m.Blocking = false;
                    m.IOControl(-1744830452, new byte[4], null);
                    l = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { ExclusiveAddressUse = true };
                    l.Bind(new IPEndPoint(ip, i <= 32 ? 2006 : 0));
                    l.Listen(4);
                    l.Blocking = false;
                    Melder = m;
                    Lauscher = l;
                    Adresse = ip;
                    Port = ((IPEndPoint)l.LocalEndPoint).Port;
                }
                catch (SocketException e)
                {
                    fehler = e;
                    m?.Dispose();
                    l?.Dispose();
                }
            }
            if (Lauscher == null)
                throw fehler;
            raus = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            raus.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            raus.Blocking = false;
            raus.IOControl(-1744830452, new byte[4], null);
        }

        internal void Melden(Ansage a, long jetzt)
        {
            if (a == null || gemeldet != 0 && jetzt - gemeldet < 1500000)
                return;
            gemeldet = jetzt;
            try
            {
                raus.SendTo(a.FuerListe(Adr.Zahl(Adresse), Port), new IPEndPoint(IPAddress.Loopback, liste));
            }
            catch (SocketException) { }
        }

        internal void Nachfragen(Ansage a)
        {
            while (true)
            {
                EndPoint von = new IPEndPoint(IPAddress.Any, 0);
                int n;
                try
                {
                    n = Melder.ReceiveFrom(b, ref von);
                }
                catch (SocketException)
                {
                    return;
                }
                if (a != null && Ansage.IstNachfrage(b, n))
                    try
                    {
                        Melder.SendTo(a.AlsAntwort(Port), von);
                        Beantwortet++;
                    }
                    catch (SocketException) { }
            }
        }

        public void Dispose()
        {
            Lauscher.Dispose();
            Melder.Dispose();
            raus.Dispose();
        }
    }
}
