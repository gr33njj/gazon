using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Gazon.Net
{
    /// <summary>
    /// Соединение двух компьютеров: пакеты до MaxFrame байт, доходят все и по порядку (TCP): напрямую в одной сети
    /// или через сервер встреч (RelayPipe). Всё движется в Pump(). Что внутри пакетов — забота Coop.
    /// </summary>
    public sealed class NetLink
    {
        public const int MaxFrame = 8192;
        public const int MaxQueued = 1 << 20; // столько не отправилось — на той стороне уже никого нет

        private readonly Socket socket;   // одно из двух
        private readonly RelayPipe relay;
        private readonly byte[] inbox = new byte[MaxFrame + 2];
        private readonly Queue<byte[]> frames = new Queue<byte[]>();
        private int received;
        private byte[] outbox = new byte[4096];
        private int queued;
        private Task connecting;

        public bool Closed { get; private set; }
        public bool Connecting => !Closed && (relay != null ? relay.State == RelayPipe.Status.Connecting : connecting != null);
        /// <summary>Почему не вышло через сервер встреч.</summary>
        public RelayPipe.Trouble Trouble => relay?.Why ?? RelayPipe.Trouble.None;

        private NetLink(Socket socket)
        {
            this.socket = socket;
            socket.NoDelay = true; // позиции важнее экономии на заголовках
        }

        private NetLink(RelayPipe relay) => this.relay = relay;

        /// <param name="path">/play/join/код или /play/accept/пропуск, см. Tools/relay/relay.js.</param>
        public static NetLink Relay(string path) => new NetLink(new RelayPipe(path));

        public static NetLink Connect(IPAddress address, int port)
        {
            var link = new NetLink(new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp));
            link.connecting = link.socket.ConnectAsync(new IPEndPoint(address, port));
            return link;
        }

        /// <summary>null — никто не стучится.</summary>
        public static NetLink Accept(Socket listener)
        {
            try
            {
                if (!listener.Poll(0, SelectMode.SelectRead)) return null;
                var socket = listener.Accept();
                socket.Blocking = false;
                return new NetLink(socket);
            }
            catch (SocketException)
            {
                return null; // постучал и передумал
            }
        }

        public void Send(byte[] data, int length)
        {
            if (Closed) return;
            if (length > MaxFrame) throw new ArgumentException($"Пакет {length} байт больше предела {MaxFrame}");
            int need = queued + length + 2;
            if (need > MaxQueued)
            {
                Close();
                return;
            }
            if (need > outbox.Length) Array.Resize(ref outbox, Math.Max(need, outbox.Length * 2));
            outbox[queued] = (byte)length;
            outbox[queued + 1] = (byte)(length >> 8);
            Buffer.BlockCopy(data, 0, outbox, queued + 2, length);
            queued = need;
        }

        public bool TryRead(out byte[] frame)
        {
            frame = frames.Count > 0 ? frames.Dequeue() : null;
            return frame != null;
        }

        /// <summary>Раз в кадр: отправить накопленное, забрать пришедшее.</summary>
        public void Pump()
        {
            if (Closed) return;
            if (relay != null)
            {
                if (relay.State == RelayPipe.Status.Connecting) return;
                Flush();
                ReceiveRelayed();
                return;
            }
            if (connecting != null)
            {
                if (!connecting.IsCompleted) return;
                bool failed = connecting.IsFaulted || connecting.IsCanceled;
                _ = connecting.Exception; // прочитана — иначе Unity напишет о ней в лог сама
                connecting = null;
                if (failed)
                {
                    Close();
                    return;
                }
                socket.Blocking = false;
            }
            Flush();
            Receive();
        }

        public void Flush()
        {
            if (Closed || Connecting || queued == 0) return;
            if (relay != null)
            {
                if (relay.Write(outbox, queued)) queued = 0;
                else Close();
                return;
            }
            try
            {
                int sent = socket.Send(outbox, 0, queued, SocketFlags.None, out var error);
                if (error != SocketError.Success && error != SocketError.WouldBlock)
                {
                    Close();
                    return;
                }
                if (sent <= 0) return;
                Buffer.BlockCopy(outbox, sent, outbox, 0, queued - sent);
                queued -= sent;
            }
            catch (SocketException)
            {
                Close();
            }
        }

        private void Receive()
        {
            try
            {
                while (!Closed)
                {
                    int count = socket.Receive(inbox, received, inbox.Length - received, SocketFlags.None, out var error);
                    if (error == SocketError.WouldBlock) return;
                    if (error != SocketError.Success || count == 0) // 0 — та сторона закрыла соединение
                    {
                        Close();
                        return;
                    }
                    received += count;
                    Unpack();
                }
            }
            catch (SocketException)
            {
                Close();
            }
        }

        private void ReceiveRelayed()
        {
            bool over = relay.State == RelayPipe.Status.Closed; // спрашиваем до чтения: последнее, что успело прийти, тоже нужно
            for (int count = relay.Read(inbox, received, inbox.Length - received); count > 0 && !Closed;
                 count = relay.Read(inbox, received, inbox.Length - received))
            {
                received += count;
                Unpack();
            }
            if (over) Close();
        }

        private void Unpack()
        {
            int at = 0;
            while (received - at >= 2)
            {
                int length = inbox[at] | inbox[at + 1] << 8;
                if (length == 0 || length > MaxFrame)
                {
                    Close(); // на том конце не наша игра
                    return;
                }
                if (received - at - 2 < length) break;
                var frame = new byte[length];
                Buffer.BlockCopy(inbox, at + 2, frame, 0, length);
                frames.Enqueue(frame);
                at += length + 2;
            }
            if (at == 0) return;
            Buffer.BlockCopy(inbox, at, inbox, 0, received - at);
            received -= at;
        }

        public void Close()
        {
            if (Closed) return;
            Closed = true;
            socket?.Close();
            relay?.Finish();
        }
    }
}
