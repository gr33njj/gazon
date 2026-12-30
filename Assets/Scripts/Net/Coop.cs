using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Gazon.Core;
using Gazon.Player;
using Gazon.World;
using System.Threading.Tasks;
using UnityEngine;

namespace Gazon.Net
{
    /// <summary>Что хост рассказывает гостям о смене.</summary>
    public struct ShiftNews
    {
        public int shift; // номер смены с начала сеанса: сменился — у гостя тоже начинается новая. 0 — ещё собираемся
        public GameState state;
        public int day, premises;
        public float money, rating, timeLeft;
        public bool purple, thirdWindow;
        public string eventKey;
    }

    /// <summary>
    /// Кооператив до 4 человек (Docs/Coop.md): один компьютер ведёт мир (хост), остальные (гости) к нему подключаются.
    /// Гости говорят только с хостом, он пересылает остальным. Пришедшему по сети не верим: кривой пакет — разрыв.
    /// </summary>
    public class Coop : MonoBehaviour
    {
        public const int MaxPlayers = 4, DefaultPort = 7777;
        private const int Protocol = 5; // менять при любой правке пакетов: разные версии друг друга не поймут
        private const float PoseEvery = 1f / 15f, NewsEvery = 0.25f;
        private const float SilenceLimit = 30f, ConnectLimit = 8f, RelayLimit = 16f, HelloLimit = 5f;
        private const float LoadPerMate = 0.6f; // настолько чаще клиенты и больше коробок за каждого напарника
        private const byte HostId = 0;
        private const int CodeLength = 6;

        private enum Message : byte { Hello, Pick, Pose, Welcome, Refuse, Roster, News, Sheet, Votes, Toast, Food, Choice, Answer, Errand, Thing, Van, Buff, Qte, Beam, Banter }
        private enum Refusal : byte { Full, Version }

        /// <summary>Кто в смене. character — номер в ContentDatabase.Characters.</summary>
        private class Mate
        {
            public byte id;
            public int character;
            public NetLink link;    // есть только у хоста, и то не для себя
            public float heardAt;
            public Colleague avatar;
        }

        private static Coop instance;

        private readonly List<Mate> mates = new List<Mate>();    // все, включая себя
        private readonly List<Mate> strangers = new List<Mate>(); // подключились, но ещё не представились
        private readonly MemoryStream buffer = new MemoryStream();
        private BinaryWriter writer;
        private Socket listener;
        private Task<List<string>> addresses;
        private bool addressesShown;
        private RelayRoom room; // у хоста: вход для тех, кто в другой сети
        private NetLink host; // у гостя
        private bool byCode;
        private byte myId;
        private float poseTimer, newsTimer, heardHostAt, startedAt;
        private GameState sentState;
        private int sentShift;
        private string sentSheet = "";
        private readonly List<(Phrase text, string kind)> toasts = new List<(Phrase, string)>();

        public static bool IsHost { get; private set; }
        public static bool IsGuest { get; private set; }
        public static bool Active => IsHost || IsGuest;
        /// <summary>Гость ещё не попал в список смены.</summary>
        public static bool Joining => IsGuest && instance.mates.Count == 0;
        /// <summary>0…3, у каждого своё; хост и одиночный игрок — 0.</summary>
        public static int MyPlace => IsGuest ? instance.myId : HostId;
        public static int PlayerCount => Active ? instance.mates.Count : 1;

        /// <summary>Во сколько раз больше работы, чем у одного.</summary>
        public static float Load => 1f + LoadPerMate * (PlayerCount - 1);

        /// <summary>В браузере сокетов нет.</summary>
        public static bool Supported => Application.platform != RuntimePlatform.WebGLPlayer;

        /// <summary>Изменился состав, персонажи или само подключение.</summary>
        public static event Action Changed;

        private void Awake()
        {
            instance = this;
            IsHost = IsGuest = false;
            writer = new BinaryWriter(buffer);
        }

        private void OnDestroy()
        {
            Changed = null; // игра закрывается, рисовать уже нечего
            Leave();
        }

        // ---------- Начало и конец ----------

        /// <summary>null — получилось, иначе что сказать игроку.</summary>
        public static string Host()
        {
            Leave();
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                socket.Bind(new IPEndPoint(IPAddress.Any, DefaultPort));
                socket.Listen(MaxPlayers);
            }
            catch (SocketException e)
            {
                socket.Close();
                Debug.LogWarning("Смена не создалась: " + e.Message);
                return Loc.F("🚪 Порт {0} занят. Закройте вторую копию игры, если она уже ждёт напарников", DefaultPort);
            }
            instance.listener = socket;
            instance.room = new RelayRoom();
            instance.addresses = Task.Run(FindAddresses);
            instance.addressesShown = false;
            instance.myId = HostId;
            IsHost = true;
            instance.mates.Add(new Mate { id = HostId });
            instance.Begin();
            return null;
        }

        /// <summary>Код смены для напарников из других сетей; пусто — сервер ещё не ответил.</summary>
        public static string Code => instance.room?.Code ?? "";
        public static bool CodeFailed => instance.room != null && instance.room.Failed;

        /// <param name="address">Код из шести цифр или адрес компьютера хоста, можно с портом: 192.168.0.10:7777.</param>
        public static string Join(string address)
        {
            Leave();
            instance.byCode = TryParseCode(address, out string code);
            if (instance.byCode) instance.host = NetLink.Relay("/play/join/" + code);
            else if (TryParse(address, out var ip, out int port)) instance.host = NetLink.Connect(ip, port);
            else return "📪 Нужен код из шести цифр или адрес вроде 192.168.0.10";
            IsGuest = true;
            instance.Send(instance.host, Message.Hello, w => w.Write(Protocol));
            instance.Begin();
            return null;
        }

        private void Begin()
        {
            startedAt = heardHostAt = Time.unscaledTime;
            poseTimer = newsTimer = 0f;
            sentSheet = "";
            sentShift = 0;
            WorldSync.Reset();
            toasts.Clear();
            Council.Reset();
            Banter.Reset();
            Application.runInBackground = true; // свернул окно — у остальных мир не должен встать
            Changed?.Invoke();
        }

        /// <summary>Выйти самому. Хост уходит — смена закрывается для всех.</summary>
        public static void Leave()
        {
            if (!Active) return;
            IsHost = IsGuest = false;
            foreach (var mate in instance.mates) instance.Drop(mate);
            foreach (var stranger in instance.strangers) stranger.link.Close();
            instance.mates.Clear();
            instance.strangers.Clear();
            instance.host?.Close();
            instance.host = null;
            instance.listener?.Close();
            instance.listener = null;
            instance.room?.Close();
            instance.room = null;
            Council.Reset(); // заявка на покупку и голоса остались там же, где напарники
            Application.runInBackground = false;
            Changed?.Invoke();
        }

        private static bool TryParseCode(string text, out string code)
        {
            code = text.Trim();
            return code.Length == CodeLength && int.TryParse(code, out int number) && number > 0;
        }

        private static bool TryParse(string text, out IPAddress ip, out int port)
        {
            var parts = text.Trim().Split(':');
            port = DefaultPort;
            ip = null;
            if (parts.Length > 2 || parts[0].Split('.').Length != 4 || !IPAddress.TryParse(parts[0], out ip)) return false;
            return parts.Length == 1 || (int.TryParse(parts[1], out port) && port > 0 && port <= IPEndPoint.MaxPort);
        }

        /// <summary>Адреса этого компьютера: их хост диктует напарникам. Пока система ищет — пусто.</summary>
        public static List<string> MyAddresses() =>
            instance.addresses != null && instance.addresses.Status == TaskStatus.RanToCompletion ? instance.addresses.Result : new List<string>();

        /// <summary>В фоне: при неполадках с сетью система может думать над этим секундами.</summary>
        private static List<string> FindAddresses()
        {
            var found = new List<string>();
            try
            {
                foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip)) found.Add(ip.ToString());
            }
            catch (SocketException)
            {
                // нет сети — играть можно на одном компьютере
            }
            if (found.Count == 0) found.Add("127.0.0.1");
            return found;
        }

        // ---------- Персонажи ----------

        public static bool IsMine(int character) => Find(character) == instance.Me;
        public static bool IsTaken(int character) => Find(character) != null;
        public static string MyCharacter => ContentDatabase.Characters[instance.Me?.character ?? 0].key;
        private Mate Me => mates.Find(m => m.id == myId);

        private static Mate Find(int character) => instance.mates.Find(m => m.character == character);

        /// <summary>Одинаковых на смене не бывает: занятого хост не отдаст.</summary>
        public static void Pick(int character)
        {
            if (IsHost) instance.Assign(instance.Me, character);
            else if (IsGuest) instance.Send(instance.host, Message.Pick, w => w.Write((byte)character));
        }

        private void Assign(Mate mate, int character)
        {
            // Посреди смены переодеваться некогда.
            if (GameManager.Instance.State != GameState.Menu || character >= ContentDatabase.Characters.Count || IsTaken(character)) return;
            mate.character = character;
            SendRoster();
        }

        // ---------- Каждый кадр ----------

        private void Update()
        {
            if (!Active) return;
            Council.Tick(Time.unscaledDeltaTime);
            if (IsHost) UpdateHost();
            else UpdateGuest();
        }

        /// <summary>Рассказываем в конце кадра, когда все уже шагнули: иначе прошлое место уйдёт с нынешним временем и у напарников все задёргаются.</summary>
        private void LateUpdate()
        {
            if (!Active) return;
            if (IsHost)
            {
                TellNews();
                Banter.Tick(Time.deltaTime);
                if (mates.Count > 1 && GameManager.Instance.State != GameState.Menu) WorldSync.Tick(Time.unscaledDeltaTime);
            }

            poseTimer -= Time.unscaledDeltaTime;
            if (poseTimer <= 0f)
            {
                poseTimer = Mathf.Max(0f, poseTimer + PoseEvery);
                SendMyPose();
            }
            host?.Flush();
            foreach (var mate in mates) mate.link?.Flush();
        }

        private void UpdateHost()
        {
            for (var link = NetLink.Accept(listener); link != null; link = NetLink.Accept(listener))
                strangers.Add(new Mate { link = link, heardAt = Time.unscaledTime });
            bool found = !addressesShown && addresses.IsCompleted;
            addressesShown |= found;
            if (room.Pump() | found) Changed?.Invoke(); // код и адреса — на экран
            for (var link = room.Accept(); link != null; link = room.Accept())
                strangers.Add(new Mate { link = link, heardAt = Time.unscaledTime });

            for (int i = strangers.Count - 1; i >= 0; i--)
            {
                var stranger = strangers[i];
                stranger.link.Pump();
                if (stranger.link.TryRead(out var frame)) Greet(stranger, frame);
                else if (!stranger.link.Closed && Time.unscaledTime - stranger.heardAt < HelloLimit) continue;
                else stranger.link.Close();
                strangers.RemoveAt(i);
            }

            for (int i = mates.Count - 1; i >= 0; i--)
            {
                var mate = mates[i];
                if (mate.link == null) continue;
                mate.link.Pump();
                Read(mate.link, reader => FromGuest(mate, reader), ref mate.heardAt);
                if (!mate.link.Closed && Time.unscaledTime - mate.heardAt < SilenceLimit) continue;
                mates.RemoveAt(i);
                Drop(mate);
                GameManager.Instance.Toast(Phrase.F("🚪 {0} больше не на смене. Заявления не оставлено", Called(mate.character)), "warn", shared: true);
                SendRoster();
                Council.Forget(mate.id);
            }
        }

        private void TellNews()
        {
            newsTimer -= Time.unscaledDeltaTime;
            var state = GameManager.Instance.State;
            int shift = GameManager.Instance.News.shift;
            if (newsTimer > 0f && state == sentState && shift == sentShift && toasts.Count == 0) return;
            newsTimer = NewsEvery;
            sentState = state;
            // Порядок важен: сначала что нарисовать, потом какой экран, потом сообщения — новый экран стирает старые.
            SendSheet(onlyIfChanged: true);
            SendNews();
            if (shift != sentShift) WorldSync.Reset(); // услышав о новой смене, гости прибрались в зале
            sentShift = shift;
            foreach (var (text, kind) in toasts) SendToGuests(Message.Toast, w => WriteToast(w, text, kind));
            toasts.Clear();
        }

        private void UpdateGuest()
        {
            host.Pump();
            Read(host, FromHost, ref heardHostAt);
            if (!Active) return; // отказали
            bool tooLong = Joining ? Time.unscaledTime - startedAt > (byCode ? RelayLimit : ConnectLimit) : Time.unscaledTime - heardHostAt > SilenceLimit;
            if (!host.Closed && !tooLong) return;
            Lose(!Joining ? "🚪 Связь со сменой пропала. Вы свободны, но без справки"
                : !byCode ? "📪 По этому адресу не открывают. Смена создана? Сеть общая? Брандмауэр разрешил?"
                : host.Trouble == RelayPipe.Trouble.NoRoom ? "📪 Смены с таким кодом нет. Код меняется каждый раз, спросите свежий"
                : host.Trouble == RelayPipe.Trouble.Unreachable ? "📪 Сервер встреч не отвечает. В одной сети можно по адресу"
                : "📪 Хост не открывает. Наверное, с клиентом. Попробуйте ещё раз");
        }

        /// <summary>Гостя выставили или связь оборвалась — назад в меню.</summary>
        private static void Lose(string why)
        {
            bool finished = GameManager.Instance.State == GameState.DreamEnding || GameManager.Instance.State == GameState.IrlEnding;
            Leave();
            if (finished) return; // хост уже проснулся, а мы дочитаем концовку
            GameManager.Instance.GoToMenu();
            GameManager.Instance.Toast(why, "warn");
        }

        private static void Read(NetLink link, Action<BinaryReader> handle, ref float heardAt)
        {
            while (link.TryRead(out var frame))
            {
                heardAt = Time.unscaledTime;
                try
                {
                    handle(new BinaryReader(new MemoryStream(frame)));
                }
                catch (Exception e) when (e is EndOfStreamException || e is FormatException || e is ArgumentException)
                {
                    Debug.LogWarning("Непонятный пакет: " + e.Message);
                    link.Close();
                }
                if (link.Closed) return;
            }
        }

        // ---------- Хост слушает ----------

        private void Greet(Mate mate, byte[] frame)
        {
            bool known = frame.Length == 5 && frame[0] == (byte)Message.Hello && BitConverter.ToInt32(frame, 1) == Protocol;
            if (!known || mates.Count >= MaxPlayers)
            {
                Send(mate.link, Message.Refuse, w => w.Write((byte)(known ? Refusal.Full : Refusal.Version)));
                mate.link.Flush();
                mate.link.Close();
                return;
            }
            while (mates.Exists(m => m.id == mate.id)) mate.id++;
            while (IsTaken(mate.character)) mate.character++;
            mate.heardAt = Time.unscaledTime;
            mates.Add(mate);
            Send(mate.link, Message.Welcome, w => w.Write(mate.id));
            SendRoster();
            SendSheet(onlyIfChanged: false);
            SendNews();
            SendVotes();
            WorldSync.Repeat();
            GameManager.Instance.Toast(Phrase.F("🪪 {0} выходит на смену. Стажировка — сразу", Called(mate.character)), "good", shared: true);
        }

        private void FromGuest(Mate mate, BinaryReader reader)
        {
            switch ((Message)reader.ReadByte())
            {
                case Message.Pick:
                    Assign(mate, reader.ReadByte());
                    break;
                case Message.Pose:
                    var pose = CrewPose.Read(reader);
                    Show(mate, pose);
                    foreach (var other in mates)
                        if (other != mate && other.link != null) SendPose(other.link, mate.id, pose);
                    break;
                case Message.Choice:
                    int round = reader.ReadInt32();
                    Council.Accept(mate.id, round, reader.ReadString());
                    break;
                case Message.Answer:
                    int number = reader.ReadInt32();
                    Council.Hear(mate.id, number, reader.ReadBoolean());
                    break;
                case Message.Errand:
                    var verb = (Errand.Verb)reader.ReadByte();
                    int id = reader.ReadInt32();
                    Errand.Do(mate.avatar, verb, id, reader.ReadInt32());
                    break;
                case Message.Beam:
                    var lit = CrewPose.Point(reader);
                    if (mate.avatar != null) mate.avatar.Shine(lit);
                    foreach (var other in mates)
                        if (other != mate && other.link != null) SendBeam(other.link, mate.id, lit);
                    break;
                default:
                    throw new FormatException("гость прислал то, что присылает только хост");
            }
        }

        // ---------- Гость слушает ----------

        private void FromHost(BinaryReader reader)
        {
            switch ((Message)reader.ReadByte())
            {
                case Message.Welcome:
                    myId = reader.ReadByte();
                    if (myId == HostId || myId >= MaxPlayers) throw new FormatException("нет такого места");
                    break;
                case Message.Refuse:
                    Lose((Refusal)reader.ReadByte() == Refusal.Full
                        ? "🚪 Смена укомплектована: четверо. Пятый — это уже очередь"
                        : "🚪 У напарника другая версия игры. Обновитесь оба");
                    break;
                case Message.Roster:
                    ReadRoster(reader);
                    break;
                case Message.Pose:
                    byte id = reader.ReadByte();
                    var pose = CrewPose.Read(reader);
                    var mate = mates.Find(m => m.id == id);
                    if (mate != null) Show(mate, pose);
                    break;
                case Message.News:
                    var news = new ShiftNews
                    {
                        shift = reader.ReadInt32(), state = (GameState)reader.ReadByte(), day = reader.ReadInt32(), premises = reader.ReadByte(),
                        money = reader.ReadSingle(), rating = reader.ReadSingle(), timeLeft = reader.ReadSingle(),
                        purple = reader.ReadBoolean(), thirdWindow = reader.ReadBoolean(), eventKey = reader.ReadString()
                    };
                    if (!Joining) GameManager.Instance.Follow(news);
                    break;
                case Message.Sheet:
                    GameManager.Instance.Follow(JsonUtility.FromJson<ShiftSheet>(reader.ReadString()) ?? throw new FormatException("пустая сводка"));
                    break;
                case Message.Votes:
                    Council.Read(reader);
                    break;
                case Message.Toast:
                    var text = Phrase.Read(reader);
                    GameManager.Instance.Toast(text, reader.ReadString());
                    break;
                case Message.Food:
                    if (Council.FindFood(reader.ReadString(), out var food)) PlayerBuffs.Instance.Consume(food);
                    break;
                case Message.Thing:
                    byte kind = reader.ReadByte();
                    int thing = reader.ReadInt32();
                    bool exists = reader.ReadBoolean();
                    if (GameManager.Instance.State != GameState.Menu) WorldSync.Hear(kind, thing, exists, reader);
                    break;
                case Message.Van:
                    DockSpawner.Instance.ShowVan(null);
                    break;
                case Message.Buff:
                    if (reader.ReadBoolean()) PlayerBuffs.Instance.GrantSpeedBuff(reader.ReadSingle());
                    else PlayerBuffs.Instance.GrantDopamine(reader.ReadSingle());
                    break;
                case Message.Qte:
                    var window = WindowStation.ByNumber(reader.ReadByte());
                    if (window != null && GameManager.Instance.State == GameState.Play) PlayerInteraction.Instance.StartQte(window);
                    break;
                case Message.Beam:
                    byte whose = reader.ReadByte();
                    var target = CrewPose.Point(reader);
                    var shining = mates.Find(m => m.id == whose)?.avatar;
                    if (shining != null) shining.Shine(target);
                    break;
                case Message.Banter:
                    Banter.Hear(reader.ReadUInt16());
                    break;
                default:
                    throw new FormatException("хост прислал то, что присылает только гость");
            }
        }

        private void ReadRoster(BinaryReader reader)
        {
            int count = reader.ReadByte();
            var gone = new List<Mate>(mates);
            for (int i = 0; i < count; i++)
            {
                byte id = reader.ReadByte();
                int character = reader.ReadByte();
                if (character >= ContentDatabase.Characters.Count) throw new FormatException("нет такого персонажа");
                var mate = mates.Find(m => m.id == id);
                if (mate == null) mates.Add(mate = new Mate { id = id });
                gone.Remove(mate);
                if (mate.character != character) Drop(mate); // переоделся — тело соберём заново
                mate.character = character;
            }
            foreach (var mate in gone)
            {
                mates.Remove(mate);
                Drop(mate);
            }
            Changed?.Invoke();
        }

        // ---------- Отправка ----------

        private void Send(NetLink link, Message kind, Action<BinaryWriter> write)
        {
            buffer.SetLength(0);
            writer.Write((byte)kind);
            write(writer);
            link.Send(buffer.GetBuffer(), (int)buffer.Length);
        }

        private void SendToGuests(Message kind, Action<BinaryWriter> write)
        {
            foreach (var mate in mates)
                if (mate.link != null) Send(mate.link, kind, write);
        }

        private void SendRoster()
        {
            SendToGuests(Message.Roster, w =>
            {
                w.Write((byte)mates.Count);
                foreach (var mate in mates)
                {
                    w.Write(mate.id);
                    w.Write((byte)mate.character);
                }
            });
            Changed?.Invoke();
        }

        private void SendSheet(bool onlyIfChanged)
        {
            if (mates.Count < 2 || GameManager.Instance.State == GameState.Menu) return;
            string sheet = JsonUtility.ToJson(GameManager.Instance.Sheet);
            if (onlyIfChanged && sheet == sentSheet) return;
            sentSheet = sheet;
            SendToGuests(Message.Sheet, w => w.Write(sheet));
        }

        /// <summary>Хост: счёт голосов изменился.</summary>
        public static void SendVotes()
        {
            if (IsHost) instance.SendToGuests(Message.Votes, Council.Write);
        }

        public static void SendChoice(int round, string choice) => instance.Send(instance.host, Message.Choice, w =>
        {
            w.Write(round);
            w.Write(choice);
        });

        public static void SendAnswer(int number, bool agree) => instance.Send(instance.host, Message.Answer, w =>
        {
            w.Write(number);
            w.Write(agree);
        });

        /// <summary>Сообщение, которое должны увидеть и напарники.</summary>
        public static void PassOn(Phrase text, string kind)
        {
            if (IsHost && PlayerCount > 1) instance.toasts.Add((text, kind));
        }

        /// <summary>Еду оплатили из общих, а съест тот, кто заказал.</summary>
        public static void Feed(int player, string food)
        {
            var mate = instance.mates.Find(m => m.id == player);
            if (mate?.link != null) instance.Send(mate.link, Message.Food, w => w.Write(food));
        }

        // ---------- Общий зал ----------

        private static void WriteToast(BinaryWriter writer, Phrase text, string kind)
        {
            text.Write(writer);
            writer.Write(kind);
        }

        private static void SendTo(byte player, Message kind, Action<BinaryWriter> write)
        {
            var mate = instance.mates.Find(m => m.id == player);
            if (mate?.link != null) instance.Send(mate.link, kind, write);
        }

        /// <summary>Хост говорит с одним человеком, хоть с собой.</summary>
        public static void Tell(byte player, Phrase text, string kind)
        {
            if (player == MyPlace) GameManager.Instance.Toast(text, kind);
            else SendTo(player, Message.Toast, w => WriteToast(w, text, kind));
        }

        public static void Grant(byte player, bool speed, float seconds) => SendTo(player, Message.Buff, w =>
        {
            w.Write(speed);
            w.Write(seconds);
        });

        public static void OfferQte(byte player, int window) => SendTo(player, Message.Qte, w => w.Write((byte)window));

        public static void SendErrand(Errand.Verb verb, int id, int detail)
        {
            if (IsGuest) instance.Send(instance.host, Message.Errand, w =>
            {
                w.Write((byte)verb);
                w.Write(id);
                w.Write(detail);
            });
        }

        /// <param name="content">null — предмета больше нет.</param>
        public static void SendThing(byte kind, int id, byte[] content) => instance.SendToGuests(Message.Thing, w =>
        {
            w.Write(kind);
            w.Write(id);
            w.Write(content != null);
            if (content != null) w.Write(content);
        });

        public static void SendVan()
        {
            if (IsHost) instance.SendToGuests(Message.Van, _ => { });
        }

        /// <summary>Мой луч: пусть напарники тоже увидят.</summary>
        public static void SendBeam(Vector3 at)
        {
            if (IsGuest) instance.Send(instance.host, Message.Beam, w => CrewPose.Write(w, at));
            else if (IsHost)
                foreach (var mate in instance.mates)
                    if (mate.link != null) instance.SendBeam(mate.link, HostId, at);
        }

        private void SendBeam(NetLink link, byte id, Vector3 at) => Send(link, Message.Beam, w =>
        {
            w.Write(id);
            CrewPose.Write(w, at);
        });

        public static void SendBanter(int line) => instance.SendToGuests(Message.Banter, w => w.Write((ushort)line));

        /// <summary>Место в смене того, чьими руками это делается.</summary>
        public static byte IdOf(IWorker worker) => worker is Colleague colleague ? colleague.Id : (byte)MyPlace;

        public static IWorker WorkerAt(byte place)
        {
            if (place == MyPlace) return PlayerInteraction.Instance;
            var avatar = instance.mates.Find(m => m.id == place)?.avatar;
            return avatar != null ? avatar : null;
        }

        private void SendNews()
        {
            var news = GameManager.Instance.News;
            SendToGuests(Message.News, w =>
            {
                w.Write(news.shift);
                w.Write((byte)news.state);
                w.Write(news.day);
                w.Write((byte)news.premises);
                w.Write(news.money);
                w.Write(news.rating);
                w.Write(news.timeLeft);
                w.Write(news.purple);
                w.Write(news.thirdWindow);
                w.Write(news.eventKey);
            });
        }

        private void SendPose(NetLink link, byte id, CrewPose pose) => Send(link, Message.Pose, w =>
        {
            w.Write(id);
            pose.Write(w);
        });

        /// <summary>Идёт и в меню: по нему же видно, что связь жива.</summary>
        private void SendMyPose()
        {
            if (PlayerController.Instance == null || PlayerBuffs.Instance == null) return;
            var pose = CrewPose.OfLocalPlayer();
            if (IsGuest)
            {
                if (!Joining) Send(host, Message.Pose, pose.Write);
                return;
            }
            foreach (var mate in mates)
                if (mate.link != null) SendPose(mate.link, HostId, pose);
        }

        // ---------- Напарники в зале ----------

        private void Show(Mate mate, CrewPose pose)
        {
            if (mate.id == myId) return;
            if (mate.avatar == null)
            {
                if (GameManager.Instance.State == GameState.Menu) return; // в меню ещё можно переодеться
                mate.avatar = ColleagueSpawner.Spawn(mate.character, pose);
                if (mate.avatar == null) return;
                mate.avatar.Id = mate.id;
            }
            mate.avatar.MoveTo(pose);
        }

        private void Drop(Mate mate)
        {
            if (mate.avatar != null)
            {
                // Коробка в руках — дочерний предмет: ушла бы вместе с ним.
                if (IsHost && mate.avatar.CarriedBox != null) mate.avatar.CarriedBox.LeaveBehind();
                else mate.avatar.DropCarriedBox();
                Destroy(mate.avatar.gameObject);
            }
            mate.avatar = null;
            mate.link?.Close();
        }

        public static string NameAt(int player) => Who(player).ToString();

        /// <summary>Имя для общего сообщения.</summary>
        public static Phrase Who(int player)
        {
            var mate = instance.mates.Find(m => m.id == player);
            return mate == null ? "" : Called(mate.character);
        }

        /// <summary>«Лёха» из «🏋 Лёха, 23».</summary>
        public static string NameOf(int character) => Called(character).ToString();

        private static Phrase Called(int character) => Phrase.Name(ContentDatabase.Characters[character].name);

        /// <summary>Где сейчас этот персонаж; null — его нет или он вышел покурить и подумать.</summary>
        public static Transform BodyOf(int character)
        {
            var mate = Active ? Find(character) : null;
            if (mate == null) return null;
            if (mate == instance.Me) return PlayerBuffs.Instance.IsAway ? null : PlayerController.Instance.transform;
            return mate.avatar == null || mate.avatar.IsAway ? null : mate.avatar.transform;
        }
    }
}
