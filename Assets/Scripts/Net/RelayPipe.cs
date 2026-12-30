using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Gazon.Net
{
    /// <summary>
    /// Соединение через сервер встреч (Tools/relay): обычный защищённый запрос на порт 443, который после ответа превращается в трубу.
    /// Наружу стучатся оба игрока, поэтому ни роутер, ни брандмауэр настраивать не надо. Сеть крутится в фоне, игра забирает
    /// готовое через Read и складывает своё в Write.
    /// </summary>
    public sealed class RelayPipe
    {
        public enum Status { Connecting, Open, Closed }
        public enum Trouble { None, Unreachable, NoRoom, HostSilent }

        private const string DefaultServer = "https://ai.gr33njj.dev";
        private const int ConnectSeconds = 14; // сам сервер ждёт хоста 10
        private const int FinishSeconds = 2;
        private const int LongestAnswer = 4096;

        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly SemaphoreSlim written = new SemaphoreSlim(0);
        private readonly object gate = new object();
        private readonly TcpClient tcp = new TcpClient();
        private MemoryStream incoming = new MemoryStream(), outgoing = new MemoryStream();
        private int taken; // сколько из incoming уже прочитали
        private volatile Status status = Status.Connecting;
        private volatile Trouble trouble;
        private volatile bool finishing;

        public Status State => status;
        public Trouble Why => trouble;

        /// <summary>Для проверки со своим сервером игру запускают с «-relay http://127.0.0.1:7780».</summary>
        private static Uri Server
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-relay");
                return new Uri(at >= 0 && at + 1 < args.Length ? args[at + 1] : DefaultServer);
            }
        }

        public RelayPipe(string path) => Task.Run(() => Run(Server, path));

        private async Task Run(Uri server, string path)
        {
            try
            {
                using var patience = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                patience.CancelAfter(TimeSpan.FromSeconds(ConnectSeconds));
                Stream stream;
                using (patience.Token.Register(tcp.Close)) // у TcpClient и SslStream отмены нет, только закрыть
                {
                    await tcp.ConnectAsync(server.Host, server.Port);
                    tcp.NoDelay = true;
                    stream = tcp.GetStream();
                    if (server.Scheme == Uri.UriSchemeHttps)
                    {
                        var secure = new SslStream(stream);
                        await secure.AuthenticateAsClientAsync(server.Host);
                        stream = secure;
                    }
                    var request = Encoding.ASCII.GetBytes($"GET {path} HTTP/1.1\r\nHost: {server.Host}\r\nConnection: Upgrade\r\nUpgrade: gazon\r\n\r\n");
                    await stream.WriteAsync(request, 0, request.Length);
                    trouble = await Answer(stream);
                }
                if (trouble != Trouble.None || stop.IsCancellationRequested) return;
                status = Status.Open;
                using (stop.Token.Register(tcp.Close)) await await Task.WhenAny(Receive(stream), Deliver(stream));
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is OperationCanceledException
                || e is InvalidOperationException || e is System.Security.Authentication.AuthenticationException)
            {
                // нет сети, обрыв, чужой сертификат — для игрока одно и то же
            }
            finally
            {
                if (status == Status.Connecting && trouble == Trouble.None) trouble = Trouble.Unreachable;
                Close();
            }
        }

        /// <summary>Читаем по байту: сразу за ответом могут идти уже чужие пакеты.</summary>
        private static async Task<Trouble> Answer(Stream stream)
        {
            var text = new StringBuilder();
            var one = new byte[1];
            while (text.Length < LongestAnswer && !(one[0] == '\n' && text.ToString().EndsWith("\r\n\r\n")))
            {
                if (await stream.ReadAsync(one, 0, 1) == 0) return Trouble.Unreachable;
                text.Append((char)one[0]);
            }
            var words = text.ToString().Split(' ');
            return words.Length < 2 ? Trouble.Unreachable
                : words[1] == "101" ? Trouble.None
                : words[1] == "404" ? Trouble.NoRoom
                : words[1] == "504" ? Trouble.HostSilent : Trouble.Unreachable;
        }

        private async Task Receive(Stream stream)
        {
            var chunk = new byte[8192];
            while (true)
            {
                int count = await stream.ReadAsync(chunk, 0, chunk.Length, stop.Token);
                if (count == 0) return;
                lock (gate)
                {
                    if (taken == incoming.Length)
                    {
                        incoming.SetLength(0);
                        taken = 0;
                    }
                    if (incoming.Length > NetLink.MaxQueued) return; // игра давно не забирает
                    incoming.Position = incoming.Length;
                    incoming.Write(chunk, 0, count);
                }
            }
        }

        private async Task Deliver(Stream stream)
        {
            var spare = new MemoryStream();
            while (true)
            {
                await written.WaitAsync(stop.Token);
                lock (gate) (outgoing, spare) = (spare, outgoing);
                if (spare.Length == 0)
                {
                    if (finishing) return;
                    continue;
                }
                await stream.WriteAsync(spare.GetBuffer(), 0, (int)spare.Length, stop.Token);
                spare.SetLength(0);
            }
        }

        /// <summary>Сколько байт отдали; 0 — пока ничего нового.</summary>
        public int Read(byte[] to, int at, int most)
        {
            lock (gate)
            {
                incoming.Position = taken;
                int count = incoming.Read(to, at, most);
                taken += count;
                return count;
            }
        }

        /// <summary>false — та сторона не успевает забирать.</summary>
        public bool Write(byte[] data, int length)
        {
            lock (gate)
            {
                if (outgoing.Length + length > NetLink.MaxQueued) return false;
                outgoing.Write(data, 0, length);
            }
            written.Release();
            return true;
        }

        /// <summary>Закрыть, но сначала досказать: отказ и прощание тоже должны дойти.</summary>
        public void Finish()
        {
            if (status != Status.Open)
            {
                Close();
                return;
            }
            finishing = true;
            stop.CancelAfter(TimeSpan.FromSeconds(FinishSeconds));
            written.Release();
        }

        public void Close()
        {
            status = Status.Closed;
            Task.Run(() => // не в главном потоке: если закрытие застрянет в системе, игра не должна ждать
            {
                stop.Cancel();
                tcp.Close();
            });
        }
    }
}
