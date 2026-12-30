using Gazon.Core;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>
    /// Временные баффы игрока — 1:1 из MVP (P.dopamine/P.speed/P.smiling, smokeCd):
    /// дофамин от рилсов открывает улыбку [R] на 10 сек; спидбуст — награда за удачный перекур;
    /// кулдаун перекура — 45 сек после выхода.
    /// </summary>
    public class PlayerBuffs : MonoBehaviour, ICrewMember
    {
        public static PlayerBuffs Instance { get; private set; }

        [SerializeField] private float dopamine;
        [SerializeField] private float speedBuff;
        [SerializeField] private float smiling;
        [SerializeField] private float smokeCooldown;
        [SerializeField] private float chacha;
        [SerializeField] private float vape;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable() => Crew.Join(this);
        private void OnDisable() => Crew.Leave(this);

        public bool IsAway => InputLock.SmokeActive || InputLock.ToiletActive;
        public bool IsOnPhone => InputLock.PhoneOpen;
        public CharacterData Character => GameManager.Instance.Character;

        public float Dopamine => dopamine;
        public float SpeedBuff => speedBuff;
        public float Smiling => smiling;
        public float SmokeCooldown => smokeCooldown;
        public float Chacha => chacha;
        public float Vape => vape;

        /// <summary>Множитель, с которым тает терпение клиентов: под чачу с сырком все люди братья.</summary>
        public float PatienceMultiplier => Mathf.Min(chacha > 0f ? 0.6f : 1f, AtCounter ? GameManager.Instance.Character.counterPatience : 1f);

        /// <summary>За стойкой, со стороны сотрудника.</summary>
        private bool AtCounter => transform.position.x > RoomLayout.CounterX - 3f && transform.position.z > 0f;
        public bool IsSmiling => smiling > 0f;
        public bool HasSpeedBuff => speedBuff > 0f;

        private void Update()
        {
            if (dopamine > 0f) dopamine -= Time.deltaTime;
            if (speedBuff > 0f) speedBuff -= Time.deltaTime;
            if (smiling > 0f) smiling -= Time.deltaTime;
            if (smokeCooldown > 0f) smokeCooldown -= Time.deltaTime;
            if (chacha > 0f) chacha -= Time.deltaTime;
            if (vape > 0f) vape -= Time.deltaTime;
        }

        public void GrantDopamine(float seconds) => dopamine = Mathf.Max(dopamine, seconds);

        public void GrantSpeedBuff(float seconds) => speedBuff = seconds;

        /// <summary>MVP: клавиша R — улыбка держится 10 сек (зависит от персонажа), доступна только пока есть дофамин.</summary>
        public bool TrySmile()
        {
            if (dopamine <= 0f) return false;
            if (!IsSmiling && GameManager.AnyCustomerAtWindow()) GameManager.Instance.Events.Signal(ShiftSignal.Smiled);
            smiling = GameManager.Instance.Character.smileSeconds;
            return true;
        }

        public void ResetSmokeCooldown(float seconds) => smokeCooldown = seconds;

        /// <summary>Расходники из телефона, ключи — таблица consumables.</summary>
        public void Consume(Gazon.Core.ConsumableData item)
        {
            switch (item.key)
            {
                case "chacha": chacha = item.seconds; break;
                case "vape":
                    vape = item.seconds;
                    speedBuff = Mathf.Max(speedBuff, item.seconds);
                    break;
                default: Debug.LogError($"Нет эффекта для расходника '{item.key}'"); break;
            }
        }

        public void ResetForNewGame()
        {
            chacha = 0f;
            vape = 0f;
            dopamine = 0f;
            speedBuff = 0f;
            smiling = 0f;
            smokeCooldown = 0f;
        }
    }
}
