using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Ancaria.Kern.Karte
{
    public static class Heimnetz
    {
        public sealed class Adresse
        {
            public IPAddress Ip;
            public string Name;

            public override string ToString() => Ip + "  (" + Name + ")";
        }

        static readonly string[] Kuenstlich =
        {
            "vpn",
            "tap-",
            "wintun",
            "wireguard",
            "tunnel",
            "hyper-v",
            "virtual",
            "vmware",
            "vethernet",
            "docker",
            "hamachi",
            "radmin",
            "zerotier",
            "tailscale",
            "loopback",
            "bluetooth",
        };

        public static List<Adresse> Adressen()
        {
            var l = new List<(int rang, Adresse a)>();
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;
                IPInterfaceProperties p;
                try
                {
                    p = n.GetIPProperties();
                }
                catch (NetworkInformationException)
                {
                    continue;
                }
                string text = (n.Name + " " + n.Description).ToLowerInvariant();
                int rang =
                    Kuenstlich.Any(text.Contains)
                    || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel
                    || n.NetworkInterfaceType == NetworkInterfaceType.Ppp
                        ? 10
                        : 0;
                if (!p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
                    rang += 5;
                foreach (var u in p.UnicastAddresses)
                    if (
                        u.Address.AddressFamily == AddressFamily.InterNetwork
                        && IstPrivat(u.Address)
                        && !u.Address.ToString().StartsWith("169.254.")
                    )
                        l.Add((rang, new Adresse { Ip = u.Address, Name = n.Name }));
            }

            if (l.Any(x => x.rang < 10))
                l.RemoveAll(x => x.rang >= 10);
            return l.OrderBy(x => x.rang).Select(x => x.a).ToList();
        }

        static readonly string[] VpnWorte = { "vpn", "wintun", "wireguard", "tap-" };

        public static bool VpnAktiv() =>
            NetworkInterface
                .GetAllNetworkInterfaces()
                .Any(n =>
                    n.OperationalStatus == OperationalStatus.Up
                    && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                    && VpnWorte.Any((n.Name + " " + n.Description).ToLowerInvariant().Contains)
                    && n.GetIPProperties()
                        .UnicastAddresses.Any(u =>
                            u.Address.AddressFamily == AddressFamily.InterNetwork && !u.Address.ToString().StartsWith("169.254.")
                        )
                );

        public static bool IstPrivat(IPAddress a)
        {
            if (a.IsIPv4MappedToIPv6)
                a = a.MapToIPv4();
            if (IPAddress.IsLoopback(a))
                return true;
            if (a.AddressFamily != AddressFamily.InterNetwork)
                return false;
            var b = a.GetAddressBytes();
            return b[0] == 10 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 192 && b[1] == 168 || b[0] == 169 && b[1] == 254;
        }
    }
}
