using Gazon.Core;
using Gazon.Customers;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Потребность, с которой не поспоришь: шкала растёт всю смену, на 100% — позор при всех.
    /// Поход в туалет занимает 5 сек, ПВЗ «закрыт», терпение у окон тает вдвое быстрее. Исход: могут
    /// спалить и пожаловаться, а может повезти с энергетиком и ашкудэ. Сидя листают личный телефон (PersonalPhone).
    /// </summary>
    public class ToiletController : MonoBehaviour
    {
        public static ToiletController Instance { get; private set; }

        private const float SecondsToFull = 120f;
        private const float Duration = 5f;
        private const float MinNeed = 0.25f;
        private const float WarnAt = 0.75f;

        private float elapsed;
        private bool warned;

        /// <summary>0..1.</summary>
        public float Need { get; private set; }
        public bool IsActive { get; private set; }
        public float Progress01 => Mathf.Clamp01(elapsed / Duration);
        public bool CanStart => !IsActive && Need >= MinNeed;

        private void Awake() => Instance = this;

        public void ResetForShift()
        {
            Cancel();
            Need = 0f;
            warned = false;
        }

        public void StartVisit()
        {
            if (!CanStart) return;
            GameManager.Instance.Events.Signal(ShiftSignal.ToiletUsed);
            IsActive = true;
            elapsed = 0f;
            InputLock.ToiletActive = true;
            PlayerController.Instance.Sit(RoomLayout.ToiletSeat, 0f, RoomLayout.ToiletEyeHeight);
            GameManager.Instance.Toast("🚽 ПВЗ «закрыт по техническим причинам». Телефон сам оказался в руке.", "warn");
        }

        /// <summary>Смена кончилась или началась новая.</summary>
        public void Cancel()
        {
            IsActive = false;
            InputLock.ToiletActive = false;
            if (PlayerController.Instance != null) PlayerController.Instance.StandUp();
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Play) return;

            if (IsActive)
            {
                // Сели в один миг: остаётся тот, кто раньше в списке смены. Так же решит и его компьютер.
                var rival = Toilet.Sitter;
                if (rival != null && rival.Id < Coop.MyPlace)
                {
                    Cancel();
                    GameManager.Instance.Toast(Phrase.F("🚽 Сели вдвоём. Уступили по старшинству: {0}", rival.Name), "warn");
                    return;
                }
                elapsed += Time.deltaTime;
                if (elapsed >= Duration) Finish();
                return;
            }

            float rate = PlayerBuffs.Instance != null && PlayerBuffs.Instance.Vape > 0f ? 2f : 1f;
            Need += Time.deltaTime * rate / SecondsToFull;

            if (Need >= WarnAt && !warned)
            {
                warned = true;
                GameManager.Instance.Toast("🚽 Организм намекает. Туалет — рядом со служебным выходом.", "warn");
            }
            if (Need >= 1f) Accident();
        }

        private void Accident()
        {
            Relieve();
            GameManager.Instance.PayForMishap(Mishap.Accident);
        }

        private void Finish()
        {
            Cancel();
            Relieve();

            // Чем больше людей упёрлось в закрытое окно, тем вернее пожалуются.
            int waiting = 0;
            foreach (var c in Customer.Active)
                if (c.State == CustomerState.AtWindow) waiting++;

            if (Random.value < 0.1f + 0.15f * waiting)
            {
                GameManager.Instance.PayForMishap(Mishap.CaughtInToilet);
            }
            else if (Random.value < 0.35f)
            {
                PlayerBuffs.Instance.GrantSpeedBuff(40f);
                PlayerBuffs.Instance.GrantDopamine(30f);
                GameManager.Instance.Toast("⚡ За бачком нашёлся энергетик и ашкудэ. Скорость и дофамин!", "good");
            }
            else
            {
                GameManager.Instance.Toast("🧻 Полегчало. Никто не заметил. Вроде.", "good");
            }
        }

        private void Relieve()
        {
            Need = 0f;
            warned = false;
        }
    }
}
