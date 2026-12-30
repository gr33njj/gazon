using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Gazon.Net
{
    /// <summary>Смена на сервере встреч: код для друзей и новые гости, пока хост на связи. Сервер пропал — пробуем снова, код будет другой.</summary>
    public class RelayRoom
    {
        private const float RetryEvery = 10f, SilenceLimit = 50f; // сервер отзывается каждые 20 секунд

        private readonly byte[] chunk = new byte[256];
        private readonly StringBuilder line = new StringBuilder();
        private readonly List<NetLink> coming = new List<NetLink>();
        private RelayPipe pipe;
        private float retryAt, heardAt;

        /// <summary>Пусто — ещё не получен.</summary>
        public string Code { get; private set; } = "";
        /// <summary>Сервер не отвечает: играть можно только в одной сети.</summary>
        public bool Failed { get; private set; }

        public RelayRoom() => Open();

        private void Open()
        {
            line.Clear();
            heardAt = Time.unscaledTime;
            pipe = new RelayPipe("/play/host");
        }

        /// <summary>Раз в кадр. true — код или связь изменились.</summary>
        public bool Pump()
        {
            string code = Code;
            bool failed = Failed;
            if (pipe != null && pipe.State == RelayPipe.Status.Closed)
            {
                pipe = null;
                Code = "";
                Failed = true;
                retryAt = Time.unscaledTime + RetryEvery;
            }
            if (pipe == null)
            {
                if (Time.unscaledTime >= retryAt) Open();
            }
            else if (pipe.State == RelayPipe.Status.Open) Listen();
            return code != Code || failed != Failed;
        }

        private void Listen()
        {
            for (int count = pipe.Read(chunk, 0, chunk.Length); count > 0; count = pipe.Read(chunk, 0, chunk.Length))
            {
                heardAt = Time.unscaledTime;
                for (int i = 0; i < count; i++)
                    if (chunk[i] != '\n') line.Append((char)chunk[i]);
                    else
                    {
                        Hear(line.ToString().Split(' '));
                        line.Clear();
                    }
            }
            if (line.Length > 100 || Time.unscaledTime - heardAt > SilenceLimit) pipe.Close();
        }

        private void Hear(string[] words)
        {
            if (words.Length != 2) return;
            if (words[0] == "CODE")
            {
                Code = words[1];
                Failed = false;
            }
            else if (words[0] == "GUEST" && coming.Count < Coop.MaxPlayers * 2) coming.Add(NetLink.Relay("/play/accept/" + words[1]));
        }

        /// <summary>null — никого нового.</summary>
        public NetLink Accept()
        {
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                var link = coming[i];
                link.Pump();
                if (link.Connecting) continue;
                coming.RemoveAt(i);
                if (!link.Closed) return link;
            }
            return null;
        }

        public void Close()
        {
            pipe?.Close();
            foreach (var link in coming) link.Close();
        }
    }
}
