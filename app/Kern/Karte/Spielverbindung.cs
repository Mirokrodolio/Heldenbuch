using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Ancaria.Kern.Karte
{
    public sealed class Spielverbindung : IDisposable
    {
        public const string Pipename = "ancaria-handykarte";
        readonly CancellationTokenSource ende = new CancellationTokenSource();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 1 << 20, RecursionLimit = 12 };
        NamedPipeServerStream pipe;
        Task lauf;

        public bool Verbunden { get; private set; }

        public event Action<Dictionary<string, object>> Nachricht;
        public event Action Gewechselt;

        public void Starte()
        {
            try
            {
                pipe = Neu();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new IOException(
                    T.X(
                        "Die Verbindung zum Spiel ist schon belegt. Läuft die Zentrale ein zweites Mal?",
                        "The connection to the game is already taken. Is the program running twice?"
                    ),
                    e
                );
            }
            lauf = Task.Run(Schleife);
        }

        static NamedPipeServerStream Neu()
        {
            var s = new PipeSecurity();
            s.AddAccessRule(
                new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                    PipeAccessRights.FullControl,
                    AccessControlType.Deny
                )
            );
            s.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            return new NamedPipeServerStream(
                Pipename,
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,
                65536,
                4096,
                s
            );
        }

        async Task Schleife()
        {
            while (!ende.IsCancellationRequested)
            {
                try
                {
                    await pipe.WaitForConnectionAsync(ende.Token).ConfigureAwait(false);
                    Melde(true);
                    var kopf = new byte[2];
                    while (await Lies(kopf, 2).ConfigureAwait(false))
                    {
                        int n = kopf[0] | kopf[1] << 8;
                        var b = new byte[n];
                        if (n == 0)
                            continue;
                        if (!await Lies(b, n).ConfigureAwait(false))
                            break;
                        Dictionary<string, object> m = null;
                        try
                        {
                            m = json.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(b));
                        }
                        catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { }
                        if (m != null)
                            try
                            {
                                Nachricht?.Invoke(m);
                            }
                            catch (Exception e) when (e is InvalidCastException || e is FormatException || e is OverflowException) { }
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (IOException) { }
                Melde(false);
                if (ende.IsCancellationRequested)
                    return;
                try
                {
                    pipe.Dispose();
                    pipe = Neu();
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    try
                    {
                        await Task.Delay(1000, ende.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }
                }
            }
        }

        async Task<bool> Lies(byte[] b, int n)
        {
            for (int da = 0; da < n; )
            {
                int k = await pipe.ReadAsync(b, da, n - da, ende.Token).ConfigureAwait(false);
                if (k <= 0)
                    return false;
                da += k;
            }
            return true;
        }

        void Melde(bool an)
        {
            if (Verbunden == an)
                return;
            Verbunden = an;
            Gewechselt?.Invoke();
        }

        public void Dispose()
        {
            ende.Cancel();
            try
            {
                pipe?.Dispose();
            }
            catch (IOException) { }
            try
            {
                lauf?.Wait(1000);
            }
            catch (AggregateException) { }
            Verbunden = false;
        }
    }
}
