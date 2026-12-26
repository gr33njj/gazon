using Gazon.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gazon.World
{
    /// <summary>
    /// Время суток: смена начинается днём и к концу темнеет. Солнце гаснет и рыжеет, лампы под потолком
    /// горят всегда, поэтому вечером в зале уютно, а на улице уже нет. Цвет ламп не меняется:
    /// по кофте клиента надо узнавать и в «Глазе Бога» под самый вечер.
    /// </summary>
    public class DayLight : MonoBehaviour
    {
        private struct Look
        {
            public Color sun, sky, ambientSky, ambientEquator, ambientGround;
            public float sunIntensity, sunHeight, streetLight;
        }

        private static readonly Look Noon = new Look
        {
            sun = Hex(0xFFF4E2), sunIntensity = 0.6f, sunHeight = 62f, sky = Hex(0xA9CBE8), streetLight = 0f,
            ambientSky = Hex(0x8E96A5), ambientEquator = Hex(0x989AA0), ambientGround = Hex(0xBBB7AF)
        };

        private static readonly Look Sunset = new Look
        {
            sun = Hex(0xFFD2A4), sunIntensity = 0.34f, sunHeight = 48f, sky = Hex(0xF0B48C), streetLight = 1f,
            ambientSky = Hex(0x82808F), ambientEquator = Hex(0x8F898B), ambientGround = Hex(0xB3ABA1)
        };

        private static readonly Look Dusk = new Look
        {
            sun = Hex(0x9FB0E8), sunIntensity = 0.1f, sunHeight = 55f, sky = Hex(0x2F3A5E), streetLight = 7f,
            ambientSky = Hex(0x626A80), ambientEquator = Hex(0x747682), ambientGround = Hex(0xA19B91)
        };

        private const float SunsetAt = 0.65f;     // доля смены
        private const float ReflectionStep = 0.1f; // отражения переснимаем десять раз за смену, а не каждый кадр

        [SerializeField] private Light sun;
        [SerializeField] private Light streetLight;
        [SerializeField] private ReflectionProbe reflections;

        // Быстрый режим: ламп нет, вместо них ярче фон и солнце, а к вечеру фон теплее, как от ламп.
        private const float FastSun = 1.35f;
        private static readonly Color FastNoon = new Color(1.22f, 1.22f, 1.22f), FastDusk = new Color(1.28f, 1.22f, 1.13f);

        // Порядок в списке PC_RPAsset: PC_Renderer с затенением углов (SSAO) и PC_Fast_Renderer без него —
        // на Intel UHD 630 оно одно стоило 12–16 мс кадра.
        private const int PrettyRenderer = 0, FastRenderer = 1;

        private float reflectedAt = -1f;
        private float progress;
        private int graphics; // 0 — ещё не применяли

        // «Отключили свет»: лампы не горят, фон втрое темнее, светит только телефон в руке сотрудника.
        private const float BlackoutAmbient = 0.3f, BlackoutSun = 0.6f;
        private bool blackout;
        private Light torch;

        private bool Fast => graphics == 1;

        private void Start() => ApplyGraphics();

        private void Update()
        {
            var gm = GameManager.Instance;
            bool dark = gm != null && gm.Events.Blackout && gm.State != GameState.Menu;
            if (dark != blackout) SwitchPower(!dark);
            if (graphics != GameSettings.Graphics) ApplyGraphics(); // меняется и на паузе
            if (gm == null || gm.State != GameState.Play) return;
            Refresh(1f - Mathf.Clamp01(gm.ShiftTimeRemaining / GameManager.ShiftDurationForDay(gm.Day)));
        }

        private void SwitchPower(bool on)
        {
            blackout = !on;
            // Плафоны светятся сами, без ламп: гасим и их, но не трогаем общий материал.
            var unlit = new MaterialPropertyBlock();
            unlit.SetColor("_EmissionColor", Color.black);
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var shade in root.GetComponentsInChildren<Renderer>(true))
                    if (shade.sharedMaterial != null && shade.sharedMaterial.name == "Lamp") shade.SetPropertyBlock(on ? null : unlit);
            if (torch == null && Camera.main != null) torch = CreateTorch(Camera.main.transform);
            if (torch != null) torch.enabled = !on;
            ApplyGraphics();
        }

        private static Light CreateTorch(Transform eyes)
        {
            var light = new GameObject("PhoneTorch").AddComponent<Light>();
            light.transform.SetParent(eyes, false);
            light.transform.localPosition = new Vector3(0.18f, -0.15f, 0.1f);
            light.type = LightType.Spot;
            light.range = 14f;
            light.spotAngle = 62f;
            light.innerSpotAngle = 26f;
            light.intensity = 9f;
            light.color = Hex(0xEAF2FF);
            light.shadows = LightShadows.None;
            return light;
        }

        private void ApplyGraphics()
        {
            graphics = GameSettings.Graphics;
            foreach (Transform lamp in streetLight.transform.parent) // «Lights»: лампы зала и фонарь
                if (lamp != streetLight.transform) lamp.gameObject.SetActive(!Fast && !blackout);
            sun.shadows = Fast ? LightShadows.Hard : LightShadows.Soft;
            if (Camera.main != null)
            {
                Camera.main.allowMSAA = !Fast;
                // В веб-сборке свой набор настроек, там затенения углов и так нет.
                if (Application.platform != RuntimePlatform.WebGLPlayer)
                    Camera.main.GetComponent<UniversalAdditionalCameraData>().SetRenderer(Fast ? FastRenderer : PrettyRenderer);
            }
            reflectedAt = -1f;
            Refresh(progress);
        }

        private void Refresh(float shiftProgress)
        {
            progress = shiftProgress;
            Apply(progress);
            if (Mathf.Abs(progress - reflectedAt) < ReflectionStep) return;
            reflectedAt = progress;
            reflections.RenderProbe();
        }

        /// <param name="progress">0 — начало смены, 1 — конец.</param>
        public void Apply(float progress)
        {
            bool evening = progress > SunsetAt;
            Look from = evening ? Sunset : Noon, to = evening ? Dusk : Sunset;
            // До середины смены просто день, дальше плавно к закату.
            float t = evening ? (progress - SunsetAt) / (1f - SunsetAt) : Mathf.Clamp01((progress - 0.3f) / (SunsetAt - 0.3f));
            t = t * t * (3f - 2f * t);

            sun.color = Color.Lerp(from.sun, to.sun, t);
            sun.intensity = Mathf.Lerp(from.sunIntensity, to.sunIntensity, t) * (Fast ? FastSun : 1f) * (blackout ? BlackoutSun : 1f);
            var ambient = Fast ? Color.Lerp(FastNoon, FastDusk, progress) : Color.white;
            if (blackout) ambient *= BlackoutAmbient;
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(from.sunHeight, to.sunHeight, t), -28f, 0f);
            streetLight.intensity = Mathf.Lerp(from.streetLight, to.streetLight, t);
            RenderSettings.ambientSkyColor = Color.Lerp(from.ambientSky, to.ambientSky, t) * ambient;
            RenderSettings.ambientEquatorColor = Color.Lerp(from.ambientEquator, to.ambientEquator, t) * ambient;
            RenderSettings.ambientGroundColor = Color.Lerp(from.ambientGround, to.ambientGround, t) * ambient;
            if (Camera.main != null) Camera.main.backgroundColor = Color.Lerp(from.sky, to.sky, t);
        }

        private static Color Hex(int hex) => new Color(((hex >> 16) & 0xFF) / 255f, ((hex >> 8) & 0xFF) / 255f, (hex & 0xFF) / 255f);
    }
}
