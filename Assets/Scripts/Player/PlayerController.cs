using Gazon.Core;
using Gazon.Net;
using Gazon.World;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>
    /// FPS-движение как в MVP: WASD, Shift — бег, пробел — прыжок, мышь — осмотр (требует CharacterController на объекте).
    /// Скорость модифицируется бустом с перекура (×1.25) и апгрейдом "микрофон" (×1.05) — см. GameManager/PlayerBuffs.
    /// Движение и осмотр отключаются, пока игра не в состоянии Play или открыта модальная панель (InputLock).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [SerializeField] private Camera playerCamera;
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float runMultiplier = 1.5f;
        // Градусов на единицу оси "Mouse X". Сама ось уже умножает пиксели на 0.05–0.1
        // (InputManager.asset), поэтому прежние 0.13 давали поворот раз в 20 медленнее MVP.
        [SerializeField] private float degreesPerAxisUnit = 2f;
        [SerializeField] private float carrySpeedMultiplier = 3.4f / 4.2f; // MVP: 3.4 при carry vs 4.2 без

        private const float StepLength = 1.7f;
        // Прыжок на полметра: перепрыгнуть коробку можно, забраться на стойку — нет.
        private const float Gravity = 18f, JumpSpeed = 4.3f;
        private const float StickSpeed = 2f; // лёгкий прижим, иначе isGrounded мигает

        // Захватывая мышь, браузер может прислать путь от кнопки до центра одним рывком — смена началась бы взглядом в потолок.
        // Приходит он не сразу, а с задержкой, поэтому пропускаем не время, а первое движение после захвата.
        private bool skipFirstLook;
        private float pitch;
        private float stepDistance;
        private float fallSpeed; // вверх — плюс
        private float stepOffset;
        private bool airborne;
        private bool couldAct; // пробел, которым дожали подъём тяжёлой, — не прыжок
        private float sensitivityScale = 1f;
        private bool cursorWasLocked;
        private bool seated;

        // Поскользнулся: поехал, полежал, встал.
        private const float FallSeconds = 1.9f, SplatAt = 0.35f, RiseAt = 1.2f, FloorEyes = 0.3f, SlipRest = 3f;
        private float fall = -1f; // секунд с начала падения, меньше нуля — на ногах
        private float slipRest;
        private Vector3 standPosition;
        private PlayerInteraction interaction;
        private PlayerBuffs buffs;
        private CharacterController controller;

        private void Awake()
        {
            Instance = this;
            interaction = GetComponent<PlayerInteraction>();
            buffs = GetComponent<PlayerBuffs>();
            controller = GetComponent<CharacterController>();
            stepOffset = controller.stepOffset;
            // Иначе при взгляде вниз луч взаимодействия упирается в капсулу самого игрока.
            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            ReloadSettings();
        }

        public void ReloadSettings() => sensitivityScale = GameSettings.Sensitivity / 10f;

        private bool CanAct => GameManager.Instance != null
            && GameManager.Instance.State == GameState.Play
            && !InputLock.AnyOpen;

        /// <summary>На унитазе ходить нельзя, а вот головой крутить — пожалуйста.</summary>
        private bool CanLook => CanAct || (InputLock.ToiletActive && !InputLock.NeedsCursor
            && GameManager.Instance != null && GameManager.Instance.State == GameState.Play);

        private void Update()
        {
            UpdateCursor();
            if (fall >= 0f) UpdateFall();
            else if (slipRest > 0f) slipRest -= Time.deltaTime;
            if (CanLook) HandleLook();
            bool canAct = CanAct;
            // Открыл телефон в прыжке — всё равно приземляйся.
            if (canAct || airborne) HandleMove(canAct);
            couldAct = canAct;
        }

        /// <summary>Курсор свободен в меню и на панелях с кнопками (телефон, мини-игры), в остальное время захвачен.</summary>
        private void UpdateCursor()
        {
            var gm = GameManager.Instance;
            bool wantLock = gm != null && gm.State == GameState.Play && !InputLock.NeedsCursor;

            // Esc в браузере сам отпускает курсор и до игры как клавиша не доходит — считаем это паузой.
            if (Application.platform == RuntimePlatform.WebGLPlayer && wantLock && cursorWasLocked
                && Cursor.lockState != CursorLockMode.Locked)
            {
                cursorWasLocked = false;
                gm.TogglePause();
                return;
            }

            var mode = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != mode)
            {
                Cursor.lockState = mode;
                skipFirstLook = true;
            }
            if (Cursor.visible == wantLock) Cursor.visible = !wantLock;
            cursorWasLocked = wantLock && Cursor.lockState == CursorLockMode.Locked;
        }

        // ---------- Падение на луже ----------

        /// <summary>Падают только на бегу: к луже надо как-то подойти, чтобы её вытереть.</summary>
        private void Slip()
        {
            fall = 0f;
            slipRest = SlipRest;
            stepDistance = 0f;
            InputLock.Fallen = true;
            Sfx.Play(Sound.Slip);
        }

        private void UpdateFall()
        {
            // Смену закончили, начали заново или бросили посреди падения: в меню лежать не положено.
            if (!InputLock.Fallen || GameManager.Instance.State == GameState.Menu)
            {
                InputLock.Fallen = false;
                GetUp();
                return;
            }
            if (GameManager.Instance.State != GameState.Play) return;
            float before = fall;
            fall += Time.deltaTime;
            if (before < SplatAt && fall >= SplatAt) HitFloor();
            if (fall >= FallSeconds)
            {
                InputLock.Fallen = false;
                GetUp();
                return;
            }
            float down = fall < SplatAt ? Mathf.Pow(fall / SplatAt, 2f)
                : fall < RiseAt ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (fall - RiseAt) / (FallSeconds - RiseAt));
            var eyes = playerCamera.transform;
            eyes.localPosition = new Vector3(0f, Mathf.Lerp(RoomLayout.EyeHeight, FloorEyes, down), 0f);
            eyes.localEulerAngles = new Vector3(Mathf.Lerp(pitch, -55f, down), 0f, 14f * down); // потолок, лампы, жизнь
        }

        private void HitFloor()
        {
            Sfx.Play(Sound.Splat);
            var box = interaction.CarriedBox;
            if (box != null && box.IsFragile && !box.IsDented)
            {
                box.Dent();
                GameManager.Instance.Toast("💫 Вы упали на хрупкое. Оно смягчило.", "bad");
            }
            else GameManager.Instance.Toast("💫 Бегать по мокрому нельзя. Инструкция тоже мокрая.", "warn");
        }

        private void GetUp()
        {
            fall = -1f;
            playerCamera.transform.localPosition = new Vector3(0f, seated ? RoomLayout.ToiletEyeHeight : RoomLayout.EyeHeight, 0f);
            playerCamera.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        /// <summary>Посадить игрока (туалет). Ходить нельзя, вертеть головой можно.</summary>
        public void Sit(Vector3 position, float yaw, float eyeHeight)
        {
            if (seated) return;
            seated = true;
            standPosition = transform.position;
            controller.enabled = false; // унитаз — препятствие, капсулу из него вытолкнуло бы
            transform.position = position;
            Land();
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pitch = 0f;
            playerCamera.transform.localPosition = new Vector3(0f, eyeHeight, 0f);
            playerCamera.transform.localEulerAngles = Vector3.zero;
        }

        /// <summary>Встать туда, откуда сел. Если не сидел — ничего не делает.</summary>
        public void StandUp()
        {
            if (!seated) return;
            seated = false;
            transform.position = standPosition;
            playerCamera.transform.localPosition = new Vector3(0f, RoomLayout.EyeHeight, 0f);
            controller.enabled = true;
        }

        /// <summary>Возврат на рабочее место в начале смены.</summary>
        public void ReturnToSpawn()
        {
            controller.enabled = false; // иначе CharacterController откатит телепорт
            transform.position = RoomLayout.CrewSpawns[Coop.MyPlace];
            transform.rotation = Quaternion.Euler(0f, RoomLayout.PlayerSpawnYaw, 0f);
            controller.enabled = true;
            Land();
            pitch = 0f;
            if (playerCamera != null) playerCamera.transform.localEulerAngles = Vector3.zero;
        }

        private void HandleLook()
        {
            float scale = degreesPerAxisUnit * sensitivityScale;
            float turn = Input.GetAxisRaw("Mouse X") * scale, nod = Input.GetAxisRaw("Mouse Y") * scale;
            if (skipFirstLook && (turn != 0f || nod != 0f))
            {
                skipFirstLook = false;
                turn = nod = 0f;
            }
            transform.Rotate(Vector3.up * turn);
            pitch = Mathf.Clamp(pitch - nod, -80f, 80f);
            if (playerCamera != null)
            {
                bool drunk = buffs != null && buffs.Chacha > 0f;
                playerCamera.transform.localEulerAngles = drunk
                    ? new Vector3(pitch + Mathf.Sin(Time.time * 1.3f) * 1.5f, Mathf.Sin(Time.time * 0.9f) * 2f, Mathf.Sin(Time.time * 0.7f) * 4f)
                    : new Vector3(pitch, 0f, 0f);
            }
        }

        private void Land()
        {
            airborne = false;
            fallSpeed = -StickSpeed;
            controller.stepOffset = stepOffset;
        }

        private void HandleMove(bool canAct)
        {
            if (!controller.enabled) return;
            float h = canAct ? Input.GetAxisRaw("Horizontal") : 0f;
            float v = canAct ? Input.GetAxisRaw("Vertical") : 0f;
            var move = (transform.right * h + transform.forward * v);
            if (move.sqrMagnitude > 1f) move.Normalize();

            float speed = walkSpeed;
            if (Input.GetKey(KeyCode.LeftShift)) speed *= runMultiplier;
            if (interaction != null && interaction.CarriedBox != null)
                speed *= carrySpeedMultiplier * (interaction.CarriedBox.IsHeavy ? GameManager.Instance.Character.heavySpeed : 1f);
            if (buffs != null && buffs.HasSpeedBuff) speed *= 1.25f;
            if (GameManager.Instance.MicUpgrade) speed *= 1.05f;
            speed *= GameManager.Instance.ShiftSpeed;

            if (canAct && couldAct && !airborne && Input.GetKeyDown(KeyCode.Space)) Jump();
            fallSpeed -= Gravity * Time.deltaTime;
            controller.Move((move * speed + Vector3.up * fallSpeed) * Time.deltaTime);
            if (controller.isGrounded && fallSpeed <= 0f)
            {
                if (airborne) Sfx.Play(Sound.Land);
                Land();
            }
            if (airborne) return;
            if (canAct && slipRest <= 0f && move.sqrMagnitude > 0.2f && Input.GetKey(KeyCode.LeftShift) && Puddle.Under(transform.position))
            {
                Slip();
                return;
            }

            stepDistance += move.magnitude * speed * Time.deltaTime;
            if (stepDistance < StepLength) return;
            stepDistance = 0f;
            Sfx.Play(Sound.Step);
        }

        private void Jump()
        {
            if (interaction != null && interaction.CarriedBox != null && interaction.CarriedBox.IsHeavy)
            {
                GameManager.Instance.Toast("Прыгать с 16 кг? Спина проголосовала против.", "warn");
                return;
            }
            airborne = true;
            controller.stepOffset = 0f; // иначе в прыжке ещё и «шагнёт» на стол, а с него за стойку
            fallSpeed = JumpSpeed;
            Sfx.Play(Sound.Jump);
        }
    }
}
