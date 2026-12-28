using System;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Interaction;
using Gazon.World;
using UnityEngine;
using UnityEngine.Events;

namespace Gazon.Player
{
    // UnityEvent<T> сам по себе не показывается в инспекторе — нужен конкретный сериализуемый подкласс.
    [Serializable] public class StringEvent : UnityEvent<string> { }

    /// <summary>
    /// Raycast вперёд из камеры, поиск IInteractable, E — интеракция (мгновенная либо удержание
    /// для IHoldInteractable — см. стол возвратов), перенос коробки в руках, кража (X).
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        public static PlayerInteraction Instance { get; private set; }

        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform handAnchor;
        [SerializeField] private float interactRange = 3.1f;
        [SerializeField] private LayerMask interactableMask = Physics.DefaultRaycastLayers;

        public StringEvent OnPromptChanged;

        public Box CarriedBox { get; private set; }
        public float HoldProgress01 { get; private set; }
        public bool IsHolding { get; private set; }

        public IInteractable Target => currentTarget;
        public Transform HandAnchor => handAnchor;

        private IInteractable currentTarget;
        private float holdTimer;

        // Целиться в коробку точно в край не нужно: если луч промахнулся, берём ближайшую к прицелу в этом радиусе.
        private const float AimHelp = 0.22f;
        // Насколько дальше обычного можно отойти, не бросив начатое.
        private const float HoldSlack = 1f;
        private static readonly RaycastHit[] Near = new RaycastHit[24];

        private void Awake()
        {
            Instance = this;
            gameObject.AddComponent<MondeoScanner>().Init(playerCamera);
        }

        private bool CanAct => GameManager.Instance != null
            && GameManager.Instance.State == GameState.Play
            && !InputLock.AnyOpen;

        private void Update()
        {
            if (!CanAct)
            {
                currentTarget = null;
                OnPromptChanged?.Invoke(string.Empty);
                ResetHold();
                return;
            }

            if (!KeepsHolding()) currentTarget = FindTarget();
            string prompt = currentTarget?.GetPrompt(this) ?? string.Empty;
            OnPromptChanged?.Invoke(prompt);

            if (string.IsNullOrEmpty(prompt))
            {
                ResetHold();
                return;
            }

            if (currentTarget is IHoldInteractable holdable && holdable.HoldDuration > 0f)
                HandleHold(holdable);
            else if (Input.GetKeyDown(KeyCode.E))
                currentTarget.Interact(this);
        }

        private void HandleHold(IHoldInteractable holdable)
        {
            if (Input.GetKey(KeyCode.E))
            {
                IsHolding = true;
                holdTimer += Time.deltaTime;
                HoldProgress01 = Mathf.Clamp01(holdTimer / holdable.HoldDuration);
                if (holdTimer >= holdable.HoldDuration)
                {
                    ResetHold();
                    // Цель могла исчезнуть (лужа вытерта), а швабра смотрит на Target ещё в этом же кадре.
                    currentTarget = null;
                    holdable.Interact(this);
                }
            }
            else
            {
                ResetHold();
            }
        }

        /// <summary>Начал держать E — дальше целиться не нужно, лишь бы не отпустил и не ушёл.</summary>
        private bool KeepsHolding() =>
            IsHolding && Input.GetKey(KeyCode.E) && currentTarget is MonoBehaviour target && target != null
            && Vector3.Distance(playerCamera.transform.position, target.transform.position) < interactRange + HoldSlack;

        private void ResetHold()
        {
            IsHolding = false;
            holdTimer = 0f;
            HoldProgress01 = 0f;
        }

        private IInteractable FindTarget()
        {
            var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            IInteractable exact = null;
            if (Physics.Raycast(ray, out var hit, interactRange, interactableMask, QueryTriggerInteraction.Collide))
                exact = hit.collider.GetComponentInParent<IInteractable>();
            if (exact != null && !string.IsNullOrEmpty(exact.GetPrompt(this))) return exact;
            // Пустая ячейка взгляд не загораживает (она триггер), а вот стена и стойка — да.
            float reach = Physics.Raycast(ray, out var wall, interactRange, interactableMask, QueryTriggerInteraction.Ignore)
                ? wall.distance : interactRange;
            return FindNearAim(ray, reach) ?? exact;
        }

        private IInteractable FindNearAim(Ray ray, float reach)
        {
            IInteractable best = null;
            float bestAngle = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(ray, AimHelp, Near, reach, interactableMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var candidate = Near[i].collider.GetComponentInParent<IInteractable>();
                if (candidate is not Box && candidate is not ShelfCell) continue;
                float angle = Vector3.Angle(ray.direction, Near[i].collider.bounds.center - ray.origin);
                if (angle >= bestAngle || string.IsNullOrEmpty(candidate.GetPrompt(this))) continue;
                best = candidate;
                bestAngle = angle;
            }
            return best;
        }

        public void PickUpBox(Box box)
        {
            if (MopBucket.InHands) MopBucket.Instance.PutBack(byItself: true);
            CarriedBox = box;
            box.SetCollider(false); // в руках коробка не должна ловить луч и толкать самого игрока
            box.transform.SetParent(handAnchor);
            box.transform.localPosition = Vector3.zero;
            box.transform.localRotation = Quaternion.identity;
            Sfx.Play(Sound.PickUp);
        }

        public void DropCarriedBox(bool destroyBox = false)
        {
            if (CarriedBox == null) return;
            var box = CarriedBox;
            CarriedBox = null;
            box.transform.SetParent(null);
            box.SetCollider(true);
            Sfx.Play(Sound.Place);
            if (destroyBox) Destroy(box.gameObject);
        }

        /// <summary>
        /// MVP: клавиша X — целится в незаказанную коробку на полке. Шанс поймать:
        /// 0.18 + 0.06 * (клиентов в зале). Поимка = мгновенное увольнение, успех = +1 чехол в инвентарь.
        /// </summary>
        public void TrySteal()
        {
            if (!CanAct || CarriedBox != null) return;

            var target = FindTarget();
            if (target is ShelfCell cell && cell.CurrentBox != null)
                target = cell.CurrentBox;

            if (target is not Box box || box.State != BoxState.OnShelf || box.OrderedBy != null || box.IsReturn)
            {
                GameManager.Instance.Toast("Это спиздить не получится. Пока.", "warn");
                return;
            }

            var character = GameManager.Instance.Character;
            if (box.IsPerson)
            {
                GameManager.Instance.Toast("Он сопротивляется. И матом.", "warn");
                return;
            }
            if (box.IsEmptied)
            {
                GameManager.Instance.Toast("Тут уже вскрывали. Вы же и вскрывали.", "warn");
                return;
            }

            if (Cat.IsOn(box))
            {
                GameManager.Instance.Toast("🐈 Кот смотрит. Свидетелей двое: он и его совесть, а у него её нет.", "warn");
                return;
            }

            int inHall = Customer.ActiveCount;
            float catchChance = (0.18f + 0.06f * inHall) * character.stealRisk * (GameManager.Instance.Garage.Inspected ? 2f : 1f);
            if (UnityEngine.Random.value < catchChance)
            {
                GameManager.Instance.Fire("Служба безопасности видела, как вы «переставляли» коробку себе в рюкзак.");
                return;
            }

            GameManager.Instance.RecordStolenItem();
            if (character.unpacks)
            {
                box.IsEmptied = true; // коробка остаётся на полке, её ещё можно выдать
                GameManager.Instance.Toast("📱 Вскрыто и заклеено. Скотч ровнее заводского.", "good");
                return;
            }

            box.AssignedCell?.Release();
            Destroy(box.gameObject);
            GameManager.Instance.Toast("🤫 Внутри был чехол на Poco X7 Pro Max 48px. Классика.", "good");
        }
    }
}
