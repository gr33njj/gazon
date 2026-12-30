using Gazon.Net;
using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Гараж Санька: сбыт чехлов по курсу, одна сделка за вечер и палево. Открывается, когда Санёк предложил долю
    /// (событие sanyok_share). Правила и числа — Design/Economy/economy.md, сделки — таблица garage_deals.
    /// </summary>
    public class Garage
    {
        public const int StealHeat = 5;
        private const int BulkHeat = 5, HonestCooling = 5, InspectorHeat = 50, FavorHeat = 50;
        private const int FreeSales = 5, PriceStep = 20, MinPrice = 50;

        private readonly GameManager gm;
        private int basePrice = 150, sold;
        private int followedPrice; // курс, который прислал хост; сами не считаем
        private bool favor, alibi, alibiUsed, tookShare;

        public Garage(GameManager gm) => this.gm = gm;

        public bool Open => gm.Events.ChoiceIn("sanyok_share") != null;
        /// <summary>Палево, 0–100. На сотне утром приходят с обыском.</summary>
        public int Heat { get; private set; }
        public bool Inspected => Heat >= InspectorHeat;
        public bool RaidDue => Heat >= 100;
        public bool Favor => favor;
        public bool Alibi => alibi;
        public bool HotScanner { get; private set; }
        public bool DealDone { get; private set; }
        public string Quote { get; private set; } = "";
        /// <summary>Рынок не резиновый: после пятого чехла за вечер каждый следующий дешевле.</summary>
        public int Price => followedPrice > 0 ? followedPrice : Mathf.Max(MinPrice, basePrice - PriceStep * Mathf.Max(0, sold - FreeSales + 1));

        public void Load(SaveData data)
        {
            Heat = data.heat;
            favor = data.favor;
            alibi = data.alibi;
            HotScanner = data.hotScanner;
            alibiUsed = tookShare = false;
            followedPrice = 0;
        }

        /// <summary>Гость: вечер в гараже ведёт хост.</summary>
        public void Follow(ShiftSheet sheet)
        {
            followedPrice = sheet.garagePrice;
            DealDone = sheet.dealDone;
            Quote = sheet.garageQuote;
        }

        public void Store(SaveData data)
        {
            data.heat = Heat;
            data.favor = favor;
            data.alibi = alibi;
            data.hotScanner = HotScanner;
        }

        /// <summary>Пока Санёк не в деле, чехлы никого не интересуют.</summary>
        public void AddHeat(int percent)
        {
            if (Open) Heat = Mathf.Clamp(Heat + percent, 0, 100);
        }

        public void TakeShare() => tookShare = true;
        public void OweFavor() => favor = true;

        /// <summary>Справка отменяет все штрафы конца одной смены.</summary>
        public bool TryExcuse()
        {
            if (!alibi) return false;
            alibiUsed = true;
            gm.Toast("📄 Справка принята. По документам на смене был Саша. Штраф отменён.", "good");
            return true;
        }

        public void EndShift(bool honest)
        {
            if (honest && !tookShare) AddHeat(-HonestCooling);
            if (alibiUsed) alibi = false;
            alibiUsed = tookShare = false;
        }

        public void Raid()
        {
            if (favor)
            {
                favor = false;
                Heat = FavorHeat;
                return;
            }
            Heat = 0;
            gm.ChangeCases(-gm.CasesInventory);
            if (gm.Money > 0f) gm.Spend(Mathf.Floor(gm.Money * 0.1f));
        }

        // ---------- Вечер ----------

        public void StartEvening()
        {
            basePrice = 100 + 10 * Random.Range(0, 26);
            sold = 0;
            DealDone = false;
            Quote = ContentDatabase.RandomDialogueLine("garage");
        }

        public void SellCase()
        {
            if (gm.CasesInventory < 1) return;
            int price = Price;
            gm.ChangeCases(-1);
            gm.Receive(price);
            sold++;
            if (sold == FreeSales + 1)
            {
                AddHeat(BulkHeat);
                gm.Toast("📱 «Рынок не резиновый. Чехлы резиновые, а рынок нет». Дальше дешевле, палево +5%.", "warn");
            }
        }

        public bool CanBuy(GarageDealData deal) => !DealDone && gm.Money >= deal.price
            && !(deal.key == "scanner" && HotScanner) && !(deal.key == "alibi" && alibi);

        public void Buy(GarageDealData deal)
        {
            if (!CanBuy(deal)) return;
            DealDone = true;
            gm.Spend(deal.price);
            switch (deal.key)
            {
                case "mystery": OpenBox(); break;
                case "scanner":
                    HotScanner = true;
                    gm.Toast("🔧 Сканер узнал вас и пискнул. Возвраты вдвое быстрее.", "good");
                    break;
                case "alibi":
                    alibi = true;
                    gm.Toast("📄 Справка настоящая. Ненастоящий тут Саша.", "good");
                    break;
                default: Debug.LogError($"Нет эффекта для сделки '{deal.key}'"); break;
            }
        }

        private void OpenBox()
        {
            if (Random.value < 0.1f)
            {
                gm.Toast("🎁 Внутри был Санёк. Сказал «занято» и закрылся.", "warn");
                return;
            }
            int prize = Mathf.RoundToInt(Mathf.Pow(Random.value, 1.3f) * 80f) * 10; // в среднем чуть дороже самой коробки
            gm.Receive(prize);
            gm.Toast(Phrase.F("🎁 Внутри {0} ₽ и чужой чек.", prize), prize >= 300 ? "good" : "warn");
        }
    }
}
