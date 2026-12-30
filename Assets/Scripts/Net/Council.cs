using System;
using System.Collections.Generic;
using System.IO;
using Gazon.Core;
using UnityEngine;

namespace Gazon.Net
{
    /// <summary>
    /// Решения смены: карточка события, ночные камеры, вечер, гараж, покупки. Интерфейс всегда зовёт Choose. Один игрок решает сразу,
    /// несколько — голосованием, и считает голоса хост. Решение — строка «вид:ключ», поэтому языки у игроков могут быть разные.
    /// </summary>
    public static class Council
    {
        private const float BallotSeconds = 20f, PurchaseSeconds = 15f;

        /// <summary>Покупка, которую сейчас обсуждают. За и против — по биту на игрока.</summary>
        public struct Purchase
        {
            public int number; // 0 — ничего не обсуждаем
            public int author;
            public string choice;
            public byte yes, no;
            public float left;

            public bool Open => number != 0;
            public bool AnsweredByMe => ((yes | no) & 1 << Coop.MyPlace) != 0;
        }

        private static readonly Dictionary<int, string> Votes = new Dictionary<int, string>();
        private static int round, purchases;
        private static GameState ballotState;
        private static float left;
        private static Purchase purchase;

        public static Purchase Pending => purchase;
        public static int VoteCount => Votes.Count;
        public static float SecondsLeft => Mathf.Max(0f, left);
        /// <summary>Решение исполняется: сообщения о нём должны увидеть все.</summary>
        public static bool Applying { get; private set; }

        /// <summary>Открытый экран устарел: кто-то проголосовал или купил.</summary>
        public static event Action Changed;

        private static GameManager Gm => GameManager.Instance;
        private static bool Alone => !Coop.Active || (Coop.IsHost && Coop.PlayerCount == 1);

        // ---------- Игрок ----------

        public static void Choose(string choice)
        {
            if (Coop.IsGuest) Coop.SendChoice(round, choice);
            else if (!Alone)
            {
                Tick(0f);
                Accept(Coop.MyPlace, round, choice);
            }
            else if (Fits(choice)) Apply(choice, Coop.MyPlace);
        }

        /// <summary>Ответ на чужую покупку.</summary>
        public static void Answer(bool agree)
        {
            if (!purchase.Open || purchase.AnsweredByMe) return;
            if (Coop.IsGuest) Coop.SendAnswer(purchase.number, agree);
            else Hear(Coop.MyPlace, purchase.number, agree);
        }

        /// <summary>Кто выбрал этот вариант; null — никто.</summary>
        public static string VotersFor(string choice)
        {
            string names = null;
            foreach (var vote in Votes)
                if (vote.Value == choice) names = (names == null ? "" : names + ", ") + Coop.NameAt(vote.Key);
            return names;
        }

        // ---------- Хост считает ----------

        /// <summary>Каждый кадр, до разбора пакетов: на новом экране голосуют заново.</summary>
        public static void Tick(float dt)
        {
            left -= dt;
            purchase.left -= dt;
            if (!Coop.IsHost) return;
            if (Gm.State != ballotState)
            {
                ballotState = Gm.State;
                Clear();
            }
            if (Votes.Count > 0 && (left <= 0f || Votes.Count >= Coop.PlayerCount)) Resolve();
            if (purchase.Open) CheckPurchase();
        }

        public static void Accept(int player, int inRound, string choice)
        {
            if (inRound != round || !Fits(choice)) return;
            if (choice == "sell" || choice == "case") Apply(choice, player); // продать краденое все и так за
            else if (Gm.State == GameState.Play) Propose(player, choice);
            else
            {
                if (Votes.Count == 0) left = BallotSeconds;
                Votes[player] = choice;
                Announce();
            }
        }

        private static void Resolve()
        {
            var count = new Dictionary<string, int>();
            foreach (string choice in Votes.Values)
                if (Fits(choice)) count[choice] = count.TryGetValue(choice, out int n) ? n + 1 : 1;
            int most = 0;
            var best = new List<string>();
            foreach (var pair in count)
            {
                if (pair.Value < most) continue;
                if (pair.Value > most) best.Clear();
                most = pair.Value;
                best.Add(pair.Key);
            }
            Clear();
            if (best.Count == 0) return;
            Apply(best[UnityEngine.Random.Range(0, best.Count)], Coop.MyPlace);
            if (best.Count > 1) Gm.Toast("🪙 Голоса поровну. Монетка решила за вас, как и всегда", "warn", shared: true);
        }

        private static void Propose(int player, string choice)
        {
            if (purchase.Open) // по одной: на экране у всех уже висит вопрос
            {
                Coop.Tell((byte)player, "🙅 Сначала решим с прошлой покупкой. Касса одна, совесть общая", "warn");
                return;
            }
            purchase = new Purchase { number = ++purchases, author = player, choice = choice, yes = (byte)(1 << player), left = PurchaseSeconds };
            Announce();
        }

        public static void Hear(int player, int number, bool agree)
        {
            if (!purchase.Open || number != purchase.number || ((purchase.yes | purchase.no) & 1 << player) != 0) return;
            if (agree) purchase.yes |= (byte)(1 << player);
            else purchase.no |= (byte)(1 << player);
            Announce();
        }

        /// <summary>Нужно больше половины. Кто промолчал до конца — не против.</summary>
        private static void CheckPurchase()
        {
            int yes = Bits(purchase.yes), no = Bits(purchase.no), all = Coop.PlayerCount;
            bool agreed = yes * 2 > all, refused = no * 2 >= all;
            if (!agreed && !refused && purchase.left > 0f) return;
            var done = purchase;
            purchase = default;
            if (refused || (!agreed && yes <= no)) Gm.Toast(Phrase.F("🙅 Коллектив против: {0}", Name(done.choice)), "warn", shared: true);
            else if (Fits(done.choice)) Apply(done.choice, done.author);
            else Gm.Toast("💸 Пока голосовали, денег не осталось. Демократия", "warn", shared: true);
            Announce();
        }

        /// <summary>Игрок вышел: его голос не считается.</summary>
        public static void Forget(int player)
        {
            Votes.Remove(player);
            purchase.yes &= (byte)~(1 << player);
            purchase.no &= (byte)~(1 << player);
            if (purchase.author == player) purchase = default;
            Announce();
        }

        private static void Clear()
        {
            round++;
            Votes.Clear();
            purchase = default;
            Announce();
        }

        public static void Reset()
        {
            round = 0;
            ballotState = GameState.Menu;
            Votes.Clear();
            purchase = default;
        }

        private static void Announce()
        {
            Coop.SendVotes();
            Changed?.Invoke();
        }

        private static int Bits(int mask)
        {
            int count = 0;
            for (; mask != 0; mask &= mask - 1) count++;
            return count;
        }

        // ---------- По сети ----------

        public static void Write(BinaryWriter writer)
        {
            writer.Write(round);
            writer.Write(SecondsLeft);
            writer.Write((byte)Votes.Count);
            foreach (var vote in Votes)
            {
                writer.Write((byte)vote.Key);
                writer.Write(vote.Value);
            }
            writer.Write(purchase.number);
            if (!purchase.Open) return;
            writer.Write((byte)purchase.author);
            writer.Write(purchase.choice);
            writer.Write(purchase.yes);
            writer.Write(purchase.no);
            writer.Write(purchase.left);
        }

        public static void Read(BinaryReader reader)
        {
            round = reader.ReadInt32();
            left = reader.ReadSingle();
            Votes.Clear();
            for (int count = reader.ReadByte(); count > 0; count--)
            {
                int player = reader.ReadByte();
                Votes[player] = reader.ReadString();
            }
            purchase = new Purchase { number = reader.ReadInt32() };
            if (purchase.Open)
            {
                purchase.author = reader.ReadByte();
                purchase.choice = reader.ReadString();
                purchase.yes = reader.ReadByte();
                purchase.no = reader.ReadByte();
                purchase.left = reader.ReadSingle();
            }
            Changed?.Invoke();
        }

        /// <summary>У хоста изменились числа, которые видны на открытом экране.</summary>
        public static void Refresh() => Changed?.Invoke();

        // ---------- Какие решения бывают ----------

        private static (string kind, string key) Split(string choice)
        {
            int colon = choice.IndexOf(':');
            return colon < 0 ? (choice, "") : (choice.Substring(0, colon), choice.Substring(colon + 1));
        }

        /// <summary>Можно ли так решить прямо сейчас. Гостю верим не больше, чем кнопке на своём экране.</summary>
        private static bool Fits(string choice)
        {
            var (kind, key) = Split(choice);
            switch (Gm.State)
            {
                case GameState.Event:
                    return kind == "option" && FindOption(key, out var option) && ShiftEvents.CanChoose(option);
                case GameState.NightInventory:
                    return kind == "frame" && int.TryParse(key, out int frame) && NightInventoryController.Instance.CanAnswer(frame);
                case GameState.DaySummary:
                    return kind == "home";
                case GameState.Home:
                    return kind == "evening" ? key.Length > 0 && ContentDatabase.GetHomeActivity(key).key == key
                        : kind == "garage" ? Gm.Garage.Open : kind == "dream" && Gm.Money >= GameManager.DreamPrice;
                case GameState.Garage:
                    return kind == "leave" || (kind == "sell" && Gm.CasesInventory > 0) || (kind == "deal" && FindDeal(key, out var deal) && Gm.Garage.CanBuy(deal));
                case GameState.Fired:
                    return kind == "rehire";
                case GameState.Play:
                    return kind == "case" ? Gm.CasesInventory > 0 : IsForSale(kind, key) && Gm.Money >= PriceOf(choice);
                default:
                    return false;
            }
        }

        private static bool IsForSale(string kind, string key) => kind switch
        {
            "upgrade" => !string.IsNullOrEmpty(ContentDatabase.GetUpgrade(key).key) && !Gm.IsUpgradeBought(key),
            "food" => FindFood(key, out _),
            "scanner" => Gm.HasNextScanner,
            "premises" => Gm.HasNextPremises && !Gm.RepairPending,
            "irl" => true,
            _ => false
        };

        public static float PriceOf(string choice)
        {
            var (kind, key) = Split(choice);
            return kind switch
            {
                "upgrade" => ContentDatabase.GetUpgrade(key).price,
                "food" => FindFood(key, out var food) ? food.price : 0f,
                "scanner" => Gm.HasNextScanner ? Gm.NextScanner.price : 0f,
                "premises" => Gm.HasNextPremises ? Gm.NextPremises.price : 0f,
                _ => GameManager.IrlEndingPrice
            };
        }

        /// <summary>Название покупки на языке этого игрока, без картинки.</summary>
        public static string NameOf(string choice) => Name(choice).ToString();

        private static Phrase Name(string choice)
        {
            var (kind, key) = Split(choice);
            string name = kind switch
            {
                "upgrade" => ContentDatabase.GetUpgrade(key).name,
                "food" => FindFood(key, out var food) ? food.name : "",
                "scanner" => Gm.HasNextScanner ? Gm.NextScanner.name : "",
                "premises" => Gm.HasNextPremises ? Gm.NextPremises.name : "",
                _ => "Точка ПВЗ ирл"
            };
            return Phrase.NoIcon(name);
        }

        private static void Apply(string choice, int author)
        {
            var before = Gm.State;
            Applying = true;
            try
            {
                Execute(choice, author);
            }
            finally
            {
                Applying = false;
            }
            if (Gm.State == before) Changed?.Invoke(); // новый экран нарисуется сам
        }

        private static void Execute(string choice, int author)
        {
            var (kind, key) = Split(choice);
            switch (kind)
            {
                case "option":
                    FindOption(key, out var option);
                    Gm.Events.Choose(option);
                    break;
                case "frame": NightInventoryController.Instance.Answer(int.Parse(key)); break;
                case "home": Gm.GoHome(); break;
                case "evening": Gm.SpendEvening(key); break;
                case "leave": Gm.SpendEvening(""); break;
                case "garage": Gm.GoToGarage(); break;
                case "dream": Gm.BuyDream(); break;
                case "rehire": Gm.RehireAtVilberis(); break;
                case "sell": Gm.Garage.SellCase(); break;
                case "deal":
                    FindDeal(key, out var deal);
                    Gm.Garage.Buy(deal);
                    break;
                case "case": Gm.SellCase(); break;
                case "upgrade": Gm.BuyUpgrade(key); break;
                case "scanner": Gm.BuyScanner(); break;
                case "premises": Gm.BuyPremises(); break;
                case "irl": Gm.BuyIrlEnding(); break;
                case "food":
                    FindFood(key, out var food);
                    Gm.BuyConsumable(food, eatHere: author == Coop.MyPlace);
                    if (author != Coop.MyPlace) Coop.Feed(author, key);
                    break;
            }
        }

        private static bool FindOption(string key, out EventOptionData found)
        {
            foreach (var option in ContentDatabase.GetEventOptions(Gm.Events.Card.key))
                if (option.key == key)
                {
                    found = option;
                    return true;
                }
            found = default;
            return false;
        }

        private static bool FindDeal(string key, out GarageDealData found)
        {
            foreach (var deal in ContentDatabase.GarageDeals)
                if (deal.key == key)
                {
                    found = deal;
                    return true;
                }
            found = default;
            return false;
        }

        public static bool FindFood(string key, out ConsumableData found)
        {
            foreach (var food in ContentDatabase.Consumables)
                if (food.key == key)
                {
                    found = food;
                    return true;
                }
            found = default;
            return false;
        }
    }
}
