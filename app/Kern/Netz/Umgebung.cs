using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Ancaria.Kern.Netz
{
    public sealed class NetzUmgebung
    {
        public IPAddress Binden = IPAddress.Any;
        public int Port = 48130,
            Ports = 4;
        public bool Heimnetz = true,
            Upnp = true;
        public IPEndPoint SsdpZiel = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
        public string[] Stun =
        {
            "stun.l.google.com:19302",
            "stun.cloudflare.com:3478",
            "stun.nextcloud.com:3478",
            "stun.sipgate.net:3478",
            "stun1.l.google.com:19302",
        };
        public IPEndPoint Testrouter;
        public string Testkarte;
        public int UpnpErneuern = 20 * 60000;
        public int Lebensdauer = 45000;
        public int AntwortNach = 4000;

        public int ListenPort = 2005;

        public int MeldePort = 2105;

        public string Spielserver = "gameserver";

        public NetzUmgebung Kopie() => (NetzUmgebung)MemberwiseClone();

        public static NetzUmgebung AusArgumenten(string[] a)
        {
            int i = Array.IndexOf(a, "--netztest");
            var u = new NetzUmgebung();
            if (i < 0)
                return u;
            u.Binden = IPAddress.Loopback;
            u.Heimnetz = false;
            u.Upnp = false;
            u.Stun = new string[0];
            u.Spielserver = null;
            string w = i + 1 < a.Length ? a[i + 1] : "direkt";
            if (w != "direkt")
            {
                var t = w.Split(',');
                var z = t[0].Split(':');
                if (z[0] != "127.0.0.1")
                    throw new ArgumentException("--netztest: nur 127.0.0.1");
                u.Testrouter = new IPEndPoint(IPAddress.Loopback, int.Parse(z[1]));
                u.Heimnetz = true;
                u.Stun = new[] { "9.0.0.1:3478", "9.0.0.2:3478", "9.0.0.3:3478" };
                u.Testkarte = t.Length > 1 ? t[1] : "192.168.1.2";
            }
            Func<string, int, int> zahl = (n, sonst) =>
            {
                int k = Array.IndexOf(a, n);
                return k >= 0 && k + 1 < a.Length ? int.Parse(a[k + 1]) : sonst;
            };
            u.ListenPort = zahl("--listenport", u.ListenPort);
            u.MeldePort = zahl("--meldeport", u.MeldePort);
            return u;
        }

        internal struct Karte
        {
            internal uint Ip,
                Maske;
            internal uint Rundruf => Ip | ~Maske;
        }

        internal List<Karte> Karten()
        {
            if (Testkarte != null)
                return new List<Karte>
                {
                    new Karte { Ip = Adr.Zahl(IPAddress.Parse(Testkarte)), Maske = 0xFFFFFF00 },
                };
            if (IPAddress.IsLoopback(Binden))
                return new List<Karte>();
            var l = new List<Karte>();
            try
            {
                foreach (
                    var n in NetworkInterface
                        .GetAllNetworkInterfaces()
                        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                )
                foreach (var u in n.GetIPProperties().UnicastAddresses.Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork))
                {
                    uint ip = Adr.Zahl(u.Address),
                        m = u.IPv4Mask == null ? 0 : Adr.Zahl(u.IPv4Mask);
                    if (ip != 0 && ip >> 16 != 0xA9FE)
                        l.Add(new Karte { Ip = ip, Maske = m });
                }
            }
            catch (NetworkInformationException) { }
            return l.OrderBy(k =>
                    k.Ip >> 16 == 0xC0A8 ? 0
                    : Adr.IstZuhause(k.Ip) ? 1
                    : 2
                )
                .Take(6)
                .ToList();
        }
    }

    internal sealed class UdpTor : IDisposable
    {
        internal readonly Socket S;
        readonly NetzUmgebung u;
        readonly byte[] puffer = new byte[2100];
        EndPoint von = new IPEndPoint(IPAddress.Any, 0);
        internal readonly int EigenerPort;

        internal UdpTor(NetzUmgebung u)
        {
            this.u = u;
            bool test = u.Testrouter != null;
            for (int i = 0; i <= u.Ports && S == null; i++)
            {
                var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ExclusiveAddressUse = true };
                try
                {
                    s.Bind(new IPEndPoint(u.Binden, test || i == u.Ports ? 0 : u.Port + i));
                    S = s;
                }
                catch (SocketException)
                {
                    s.Dispose();
                    if (i == u.Ports)
                        throw;
                }
            }
            S.Blocking = false;
            S.ReceiveBufferSize = S.SendBufferSize = 0x80000;
            if (!IPAddress.IsLoopback(u.Binden))
                S.EnableBroadcast = true;
            S.IOControl(-1744830452, new byte[4], null);
            EigenerPort = test ? u.Port : ((IPEndPoint)S.LocalEndPoint).Port;
        }

        internal void Senden(byte[] b, int n, Adr an)
        {
            if (!an.Da)
                return;
            try
            {
                if (u.Testrouter == null)
                {
                    S.SendTo(b, 0, n, SocketFlags.None, an.Punkt);
                    return;
                }
                var t = new byte[n + 6];
                t[0] = (byte)(an.Ip >> 24);
                t[1] = (byte)(an.Ip >> 16);
                t[2] = (byte)(an.Ip >> 8);
                t[3] = (byte)an.Ip;
                t[4] = (byte)(an.Port >> 8);
                t[5] = (byte)an.Port;
                Array.Copy(b, 0, t, 6, n);
                S.SendTo(t, 0, t.Length, SocketFlags.None, u.Testrouter);
            }
            catch (SocketException) { }
        }

        internal int Lesen(byte[] b, out Adr wer)
        {
            wer = default(Adr);
            while (true)
            {
                int n;
                try
                {
                    n = S.ReceiveFrom(puffer, ref von);
                }
                catch (SocketException e)
                {
                    if (e.SocketErrorCode == SocketError.WouldBlock)
                        return 0;
                    if (e.SocketErrorCode == SocketError.MessageSize || e.SocketErrorCode == SocketError.ConnectionReset)
                        continue;
                    return 0;
                }
                if (u.Testrouter == null)
                {
                    if (n <= 0 || n > b.Length)
                        continue;
                    Array.Copy(puffer, b, n);
                    wer = new Adr((IPEndPoint)von);
                    return n;
                }
                if (n <= 6 || !von.Equals(u.Testrouter))
                    continue;
                wer = new Adr((uint)(puffer[0] << 24 | puffer[1] << 16 | puffer[2] << 8 | puffer[3]), puffer[4] << 8 | puffer[5]);
                Array.Copy(puffer, 6, b, 0, n - 6);
                return n - 6;
            }
        }

        public void Dispose() => S.Dispose();
    }
}
