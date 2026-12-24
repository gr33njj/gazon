using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gazon.Core;
using Gazon.Customers;
using Gazon.Player;
using Gazon.UI;
using Gazon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gazon.EditorTools
{
    /// <summary>
    /// Собирает всю сцену ПВЗ кодом через UnityEditor API (координаты — Core/RoomLayout.cs).
    /// Запускать на ПУСТОЙ новой сцене (File → New Scene) — CI это делает сама
    /// (см. Assets/Editor/BuildScript.cs, RegenerateScene). Меню: Gazon → Собрать сцену.
    ///
    /// Соглашения:
    /// - любая сторонняя модель инстанцируется внутрь пустой обёртки (Model), масштабируется и
    ///   двигается обёртка — собственный поворот корня FBX (−90° по X у Blender-экспортов) не теряется;
    /// - вывески, плакаты и ценники — картинки на квадах (Tools/art/make_signs.py), а не TextMeshPro:
    ///   кириллицы в стандартном атласе TMP нет;
    /// - всё, на что наводится игрок, — триггеры; ходить сквозь мебель не дают отдельные
    ///   блокеры на слое Ignore Raycast.
    /// </summary>
    public static class SceneBuilder
    {
        private const string PrefabFolder = "Assets/Prefabs";
        private const string MaterialFolder = "Assets/Materials";
        private const string SignFolder = "Assets/Art/Signs";
        private const string TextureFolder = "Assets/Art/Textures"; // Tools/art/make_textures.py
        private const string OutfitFolder = "Assets/Art/Characters";

        private const string ThirdParty = "Assets/ThirdPatry/";
        private const string BoxModel = ThirdParty + "Box by Kenney - HvjissDrdr/box.obj";
        private const string ShelfModel = ThirdParty + "Shelves by J-Toastie - OD78iJOQoN/WarehouseShelving.obj";
        private const string PalletTruckModel = ThirdParty + "Pallet Truck by KolosStudios - snDq7v3GRO/PalletTruck.fbx";
        private const string PalletModel = ThirdParty + "Wood Floor 3 by CircuitZ - fpWAat5elu/WoodFloor4.fbx";
        private const string ScannerModel = ThirdParty + "Biometric Scanner by Wesley Thompson - 9Ot6R8BQdXg/model.obj";
        private const string Furniture = ThirdParty + "kenney_furniture-kit/Models/OBJ format/";
        private const string City = ThirdParty + "KayKit_City_Builder_Bits_1.0_FREE/KayKit_City_Builder_Bits_1.0_FREE/Assets/gltf/";
        private const string People = ThirdParty + "Universal Base Characters[Standard]/Universal Base Characters[Standard]/";

        private const int IgnoreRaycastLayer = 2;

        // Порядок первых шести = CustomerColors.Names.
        private static readonly string[] OutfitKeys = { "red", "blue", "green", "yellow", "pink", "purple" };

        [MenuItem("Gazon/Собрать сцену")]
        public static void BuildScene()
        {
            if (GameObject.Find("Managers") != null)
            {
                Debug.LogError("Сцена уже собрана. Запустите это на новой пустой сцене " +
                               "(File → New Scene), иначе всё задвоится.");
                return;
            }

            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);
            premisesParts.Clear();

            var boxPrefab = CreateBoxPrefab();
            var malePrefab = CreateCustomerPrefab("CustomerMale", male: true);
            var femalePrefab = CreateCustomerPrefab("CustomerFemale", male: false);
            var courierPrefab = CreateCourierPrefab();

            var player = BuildPlayer();
            BuildManagers();
            BuildRoom();
            BuildDecor();
            BuildShelves();
            BuildDock(boxPrefab, BuildCourierSpawner(courierPrefab), BuildVan());
            BuildCounterAndWindows();
            BuildReturnsTable(boxPrefab);
            BuildFittingRoom();
            BuildToilet();
            BuildStorage();
            BuildSecondHall();
            BuildSmokeDoor(player.GetComponent<PlayerBuffs>());
            BuildCustomerSpawner(malePrefab, femalePrefab);
            BuildCellHighlight();
            BuildStreet();
            BuildLighting();
            BuildPremises();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Сцена собрана. Сохрани её (Ctrl+S) и нажми Play.");
        }

        // ---------- Расширение помещения ----------

        private static readonly List<Object> premisesParts = new List<Object>();

        /// <summary>Помечает кусок помещения: виден со ступени from и до until (см. World/PremisesController).</summary>
        private static GameObject Part(GameObject go, int from, int until = 99)
        {
            var part = go.AddComponent<PremisesPart>();
            SetPrivateField(part, "fromLevel", from);
            SetPrivateField(part, "untilLevel", until);
            premisesParts.Add(part);
            return go;
        }

        private static Transform PartGroup(string name, Transform parent, int from, int until = 99) =>
            Part(Group(name, parent).gameObject, from, until).transform;

        /// <summary>Последним: прячет ещё не купленное, в сцене остаётся помещение первого дня.</summary>
        private static void BuildPremises()
        {
            var controller = new GameObject("Premises").AddComponent<PremisesController>();
            SetPrivateField(controller, "parts", premisesParts.ToArray());
            controller.Apply(0);
        }

        // ---------- Игрок и менеджеры ----------

        private static GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = RoomLayout.PlayerSpawn;
            player.transform.rotation = Quaternion.Euler(0f, RoomLayout.PlayerSpawnYaw, 0f);

            // Низ капсулы ровно на полу: center = половина высоты.
            var body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.35f;
            body.center = new Vector3(0f, body.height / 2f, 0f);
            var interaction = player.AddComponent<PlayerInteraction>();
            var controller = player.AddComponent<PlayerController>();
            player.AddComponent<PlayerBuffs>();

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, RoomLayout.EyeHeight, 0f);
            cameraObject.AddComponent<AudioListener>();
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 72f; // как в MVP
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = HexColor(0xA9CBE8);

            // Без этого флага URP не применяет Volume из BuildPostProcessing().
            var cameraData = cameraObject.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null) cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;

            var hand = new GameObject("HandAnchor");
            hand.transform.SetParent(cameraObject.transform, false);
            hand.transform.localPosition = new Vector3(0.42f, -0.56f, 1.05f);

            SetPrivateField(controller, "playerCamera", camera);
            SetPrivateField(interaction, "playerCamera", camera);
            SetPrivateField(interaction, "handAnchor", hand.transform);
            return player;
        }

        private static void BuildManagers()
        {
            var go = new GameObject("Managers");
            go.AddComponent<GameManager>();
            go.AddComponent<MinigameController>();
            go.AddComponent<NightInventoryController>();
            go.AddComponent<ToiletController>();
            go.AddComponent<GameUI>();
        }

        // ---------- Освещение ----------

        private static void BuildLighting()
        {
            // Солнце светит сквозь потолок (он не отбрасывает тень, см. BuildRoom): в закрытой
            // коробке направленный свет иначе не попадал внутрь вообще — отсюда была мрачная картинка.
            var sunObject = new GameObject("Sun");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunObject.transform.rotation = Quaternion.Euler(62f, -28f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;

            // Восемь ламп, а не пятнадцать по числу светильников: в веб-сборке на один предмет (на весь пол)
            // приходится не больше восьми источников, с девятой на полу появились бы пятна. Теней у них нет, тени от солнца.
            var lights = Group("Lights");
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 2; z++)
                    CeilingLight(lights, new Vector3(2.75f + x * 5.5f, RoomLayout.RoomHeight - 0.1f, 3.25f + z * 5.4f), 8.5f, 7f);
            CeilingLight(lights, new Vector3((RoomLayout.ToiletX0 + RoomLayout.ToiletX1) / 2f, 2.5f, -1.3f), 3.5f, 1.5f);
            // Пристройки: DayLight гасит держатель в быстром режиме, PremisesPart — саму лампу, пока комната не куплена.
            // Дальность маленькая, чтобы свет не доставал сквозь стену до пола зала.
            void RoomLight(float x, float z, int level, int color)
            {
                var light = CeilingLight(Group("PremisesLight", lights), new Vector3(x, RoomLayout.AnnexHeight - 0.1f, z), 4.3f, 9f);
                light.color = HexColor(color);
                Part(light.gameObject, level);
            }
            RoomLight(8.2f, -3.4f, RoomLayout.StorageLevel, 0xDCEBFF);
            RoomLight(12.8f, -3.4f, RoomLayout.StorageLevel, 0xDCEBFF);
            RoomLight(RoomLayout.HallAisleX, -2.9f, RoomLayout.HallLevel, 0xFFE2B8);
            var streetLight = CeilingLight(lights, new Vector3(25.2f, 3.9f, 3.6f), 8f, 0f);

            // Отражения комнаты на плитке и стойке. Снимает их DayLight, пока вечереет.
            var probe = Group("RoomReflections").gameObject.AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(RoomLayout.RoomWidth / 2f, 1.6f, RoomLayout.RoomDepth / 2f);
            probe.size = new Vector3(RoomLayout.RoomWidth, RoomLayout.RoomHeight, RoomLayout.RoomDepth);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;

            var day = new GameObject("DayLight").AddComponent<DayLight>();
            SetPrivateField(day, "sun", sun);
            SetPrivateField(day, "streetLight", streetLight);
            SetPrivateField(day, "reflections", probe);
            day.Apply(0f); // в редакторе сцена стоит в утреннем свете

            BuildPostProcessing();
        }

        /// <summary>Свет вниз широким конусом: сам потолок он не задевает, иначе вокруг ламп были бы белые круги.</summary>
        private static Light CeilingLight(Transform parent, Vector3 position, float range, float intensity)
        {
            var light = Group("CeilingLight", parent).gameObject.AddComponent<Light>();
            light.transform.position = position;
            light.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            light.type = LightType.Spot;
            light.spotAngle = 165f;
            light.innerSpotAngle = 90f;
            light.range = range;
            light.intensity = intensity;
            light.color = HexColor(0xFFEFD8);
            light.shadows = LightShadows.None;
            return light;
        }

        /// <summary>Global Volume с Color Adjustments/Bloom/Tonemapping — направленный свет + flat
        /// ambient сами по себе дают физически корректную, но плоскую картинку без цветовой
        /// пост-обработки. Требует renderPostProcessing=true на камере (см. BuildPlayer) и
        /// postProcessData на активном UniversalRendererData (уже подключено в Assets/Settings/
        /// PC_Renderer.asset) — без любого из двух Volume молча не даёт эффекта.</summary>
        private static void BuildPostProcessing()
        {
            EnsureFolder(MaterialFolder);
            const string profilePath = MaterialFolder + "/PostProcessProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            var colorAdjustments = GetOrAddOverride<ColorAdjustments>(profile);
            colorAdjustments.postExposure.overrideState = true;
            colorAdjustments.postExposure.value = 0f;
            colorAdjustments.saturation.overrideState = true;
            colorAdjustments.saturation.value = 8f;
            colorAdjustments.contrast.overrideState = true;
            colorAdjustments.contrast.value = 10f;

            var bloom = GetOrAddOverride<Bloom>(profile);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.25f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.6f;

            var tonemapping = GetOrAddOverride<Tonemapping>(profile);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.Neutral;

            var vignette = GetOrAddOverride<Vignette>(profile);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.2f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.5f;

            EditorUtility.SetDirty(profile);

            var volumeGO = new GameObject("GlobalVolume");
            var volume = volumeGO.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            // sharedProfile, не profile: profile лениво инстанцирует РАНТАЙМ-копию в приватное
            // несериализуемое поле — при сборке сцены в Editor это значило бы, что после закрытия
            // Editor'а (или в headless-сборке CI) ссылка на ассет теряется и Volume остаётся без
            // профиля. sharedProfile — единственное сериализуемое поле, реально сохраняющееся в сцену.
            volume.sharedProfile = profile;
        }

        /// <summary>Компонент профиля — отдельный объект: без AddObjectToAsset он живёт только в памяти,
        /// в сохранённом ассете остаётся пустая ссылка и в сборке пост-обработки нет.</summary>
        private static T GetOrAddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component) && component != null) return component;
            profile.components.RemoveAll(c => c == null);
            component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        // ---------- Комната ----------

        private static void BuildRoom()
        {
            var root = Group("Room");
            var wall = HexColor(0xF0EEE7);
            var lamp = CreateMaterial("Lamp", Color.white, emission: HexColor(0xFFF3E0) * 2.2f);
            var stripe = CreateMaterial("WallStripe", HexColor(0x005BFF), smoothness: 0.45f);
            var paint = CreateMaterial("WallPaint", HexColor(0xAFC0CF), smoothness: 0.45f);
            var oldPaint = CreateMaterial("WallPaintOld", HexColor(0x93A58E), smoothness: 0.3f); // до ремонта
            var skirting = CreateMaterial("Skirting", HexColor(0x4A4F59), smoothness: 0.35f);
            float w = RoomLayout.RoomWidth, d = RoomLayout.RoomDepth, h = RoomLayout.RoomHeight;
            const float t = 0.2f; // толщина стен

            // Верх пола ровно на y=0. Плитка: одна текстура (8×8 клеток) на 6.4 м.
            var floor = Panel(root, "Floor", CreateMaterial("Floor", Color.white, TextureFolder + "/floor.png",
                new Vector2(w / 6.4f, d / 6.4f), smoothnessInAlpha: true), new Vector3(w / 2f, -0.05f, d / 2f), new Vector3(w, 0.1f, d));
            floor.isStatic = true;

            // Стены: сплошные куски вокруг проёмов + перемычки над ними.
            float smoke0 = RoomLayout.SmokeDoorX - 0.5f, smoke1 = RoomLayout.SmokeDoorX + 0.5f;
            WallBox(root, wall, -t, 0f, smoke0, h, -t, 0f);
            WallBox(root, wall, smoke1, 0f, RoomLayout.ToiletDoorX0, h, -t, 0f);
            float store0 = RoomLayout.StorageDoorX0, store1 = RoomLayout.StorageDoorX1;
            float hall0 = RoomLayout.HallDoorX0, hall1 = RoomLayout.HallDoorX1;
            const float annexDoor = 2.4f;
            WallBox(root, wall, RoomLayout.ToiletDoorX1, 0f, store0, h, -t, 0f);
            WallBox(root, wall, store1, 0f, hall0, h, -t, 0f);
            WallBox(root, wall, hall1, 0f, w + t, h, -t, 0f);
            WallBox(root, wall, store0, annexDoor, store1, h, -t, 0f);
            WallBox(root, wall, hall0, annexDoor, hall1, h, -t, 0f);
            // Пока пристройка не куплена, проём заложен.
            var storePlug = PartGroup("StoragePlug", root, 0, RoomLayout.StorageLevel);
            var hallPlug = PartGroup("HallPlug", root, 0, RoomLayout.HallLevel);
            WallBox(storePlug, wall, store0, 0f, store1, annexDoor, -t, 0f);
            WallBox(hallPlug, wall, hall0, 0f, hall1, annexDoor, -t, 0f);
            WallBox(root, wall, RoomLayout.ToiletDoorX0, 2.2f, RoomLayout.ToiletDoorX1, h, -t, 0f);
            WallBox(root, wall, smoke0, 2.3f, smoke1, h, -t, 0f);
            WallBox(root, wall, -t, 0f, w + t, h, d, d + t);
            WallBox(root, wall, -t, 0f, 0f, h, 0f, RoomLayout.DoorZ0);
            WallBox(root, wall, -t, 0f, 0f, h, RoomLayout.DoorZ1, d);
            WallBox(root, wall, -t, 2.4f, 0f, h, RoomLayout.DoorZ0, RoomLayout.DoorZ1);
            WallBox(root, wall, w, 0f, w + t, h, 0f, RoomLayout.EntranceZ0);
            WallBox(root, wall, w, 0f, w + t, h, RoomLayout.EntranceZ1, d);
            WallBox(root, wall, w, 2.4f, w + t, h, RoomLayout.EntranceZ0, RoomLayout.EntranceZ1);

            // Низ стен крашеный, как в любом честном подъезде: краска, синяя полоса, плинтус.
            void Trim(float x0, float x1, float z0, float z1, float nx, float nz, Transform parent = null)
            {
                parent = parent != null ? parent : root;
                void Band(Transform to, Material material, float y0, float y1, float depth) => WallBox(to, material,
                    x0 + Mathf.Min(nx * depth, 0f), y0, x1 + Mathf.Max(nx * depth, 0f), y1,
                    z0 + Mathf.Min(nz * depth, 0f), z1 + Mathf.Max(nz * depth, 0f), collider: false);
                Band(PartGroup("PaintOld", parent, 0, RoomLayout.RepairLevel), oldPaint, 0.1f, 1.02f, 0.01f);
                Band(PartGroup("PaintNew", parent, RoomLayout.RepairLevel), paint, 0.1f, 1.02f, 0.01f);
                Band(parent, stripe, 1.02f, 1.12f, 0.02f);
                Band(parent, skirting, 0f, 0.1f, 0.03f);
            }
            Trim(0f, smoke0, 0f, 0f, 0f, 1f);
            Trim(smoke1, RoomLayout.ToiletDoorX0, 0f, 0f, 0f, 1f);
            Trim(RoomLayout.ToiletDoorX1, store0, 0f, 0f, 0f, 1f);
            Trim(store1, hall0, 0f, 0f, 0f, 1f);
            Trim(hall1, w, 0f, 0f, 0f, 1f);
            Trim(store0, store1, 0f, 0f, 0f, 1f, storePlug);
            Trim(hall0, hall1, 0f, 0f, 0f, 1f, hallPlug);
            Trim(0f, w, d, d, 0f, -1f);
            Trim(0f, 0f, 0f, RoomLayout.DoorZ0, 1f, 0f);
            Trim(0f, 0f, RoomLayout.DoorZ1, d, 1f, 0f);
            Trim(w, w, 0f, RoomLayout.EntranceZ0, -1f, 0f);
            Trim(w, w, RoomLayout.EntranceZ1, d, -1f, 0f);

            // Из проёмов наружу не выйти: у игрока смена, а у клиентов нет коллайдеров.
            Blocker(root, new Vector3(-0.1f, 1.2f, (RoomLayout.DoorZ0 + RoomLayout.DoorZ1) / 2f),
                new Vector3(0.2f, 2.4f, RoomLayout.DoorZ1 - RoomLayout.DoorZ0));
            Blocker(root, new Vector3(w + 0.1f, 1.2f, (RoomLayout.EntranceZ0 + RoomLayout.EntranceZ1) / 2f),
                new Vector3(0.2f, 2.4f, RoomLayout.EntranceZ1 - RoomLayout.EntranceZ0));

            var ceiling = Panel(root, "Ceiling", CreateMaterial("Ceiling", HexColor(0xE6E8EC), TextureFolder + "/ceiling.png",
                new Vector2(w / 1.2f, d / 1.2f)),
                new Vector3(w / 2f, h + 0.05f, d / 2f), new Vector3(w, 0.1f, d));
            ceiling.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (float x = 3f; x < w; x += 4f)
                for (float z = 2.2f; z < d; z += 4.3f)
                    Panel(root, "Lamp", lamp, new Vector3(x, h - 0.02f, z), new Vector3(1.4f, 0.06f, 0.3f))
                        .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Коробка по границам min/max — стены так читаются проще, чем через центр и размер.</summary>
        private static void WallBox(Transform root, Material material, float x0, float y0, float x1, float y1, float z0, float z1,
            bool collider = true)
        {
            Panel(root, "Wall", material, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f),
                new Vector3(x1 - x0, y1 - y0, z1 - z0), collider);
        }

        /// <summary>Оштукатуренная стена. Развёртка куба тянется на всю грань, поэтому у каждого размера свой материал
        /// со своим повтором, иначе зерно на длинных стенах размазало бы.</summary>
        private static void WallBox(Transform root, Color color, float x0, float y0, float x1, float y1, float z0, float z1)
        {
            float length = Mathf.Max(x1 - x0, z1 - z0), height = y1 - y0;
            var material = CreateMaterial($"Wall_{Mathf.RoundToInt(length * 100f)}x{Mathf.RoundToInt(height * 100f)}", color,
                TextureFolder + "/wall.png", new Vector2(length / 2f, height / 2f));
            WallBox(root, material, x0, y0, x1, y1, z0, z1);
        }

        private static void BuildDecor()
        {
            var root = Group("Decor");
            float w = RoomLayout.RoomWidth, d = RoomLayout.RoomDepth;
            float doorZ = (RoomLayout.EntranceZ0 + RoomLayout.EntranceZ1) / 2f;

            // Плакаты: задняя стена смотрит в +Z, дальняя — в −Z.
            string[] back = { "poster_team", "poster_fine", "poster_tears" };
            for (int i = 0; i < back.Length; i++)
                Sign(root, back[i], new Vector3(6.2f + i * 4.2f, 2f, 0.03f), Vector3.forward, 1.1f, 1.1f);
            string[] far = { "poster_fragile", "poster_smile", "poster_wanted" };
            for (int i = 0; i < far.Length; i++) // «Улыбайся» закроет стеллаж Г
                Sign(i == 1 ? PartGroup("BehindRack", root, 0, RoomLayout.RackLevel) : root, far[i], new Vector3(5.6f + i * 4.2f, 2f, d - 0.03f), Vector3.back, 1.1f, 1.1f);

            Sign(root, "logo", new Vector3(w - 0.02f, 2.8f, doorZ), Vector3.left, 2.4f, 0.6f);
            Sign(root, "logo", new Vector3(w + 0.22f, 2.8f, doorZ), Vector3.right, 2.4f, 0.6f);

            // Зал для клиентов.
            Prop(root, Furniture + "loungeSofa.obj", new Vector3(21.4f, 0f, 2.6f), 1.9f, 90f);
            Prop(root, Furniture + "pottedPlant.obj", new Vector3(21.5f, 0f, 4.6f), 1.3f);
            Prop(root, Furniture + "pottedPlant.obj", new Vector3(21.5f, 0f, 8.5f), 1.3f);
            Prop(root, Furniture + "trashcan.obj", new Vector3(21.5f, 0f, 9.4f), 0.75f);
            Prop(root, Furniture + "coatRackStanding.obj", new Vector3(18.3f, 0f, 12.4f), 1.7f);
            Prop(PartGroup("OldDoormat", root, 0, RoomLayout.RepairLevel), Furniture + "rugDoormat.obj", new Vector3(21.1f, 0.002f, doorZ), 1.7f, 90f);
            Prop(PartGroup("NewDoormat", root, RoomLayout.RepairLevel), Furniture + "rugRectangle.obj", new Vector3(21.05f, 0.002f, doorZ), 2.5f, 90f);
            BuildFloorOutline(root);
            Blocker(root, new Vector3(21.4f, 0.5f, 2.6f), new Vector3(0.9f, 1f, 1.9f));

            // Угол сотрудника.
            Prop(root, Furniture + "desk.obj", new Vector3(14.6f, 0f, 0.55f), 1.6f, 180f);
            Prop(root, Furniture + "kitchenCoffeeMachine.obj", new Vector3(14.3f, 0.84f, 0.5f), 0.4f, 180f);
            Prop(root, Furniture + "radio.obj", new Vector3(14.95f, 0.84f, 0.5f), 0.42f, 180f);
            Prop(root, Furniture + "chairDesk.obj", new Vector3(14.6f, 0f, 1.5f), 1.05f, 20f);
            Blocker(root, new Vector3(14.6f, 0.5f, 0.55f), new Vector3(1.6f, 1f, 0.9f));
        }

        /// <summary>Контур из ленты на полу достался от прежних хозяев. После ремонта — свежая краска того же размера.</summary>
        private static void BuildFloorOutline(Transform root)
        {
            var outline = PartGroup("FloorOutline", root, 0, RoomLayout.RepairLevel);
            outline.localPosition = new Vector3(11.2f, 0f, 11.1f);
            outline.localRotation = Quaternion.Euler(0f, 12f, 0f);
            var tape = CreateMaterial("OutlineTape", HexColor(0xD8432F));
            // Голова слева, ноги справа, одна рука вверх: кто-то тянулся к верхней полке.
            Vector2[] points =
            {
                new Vector2(-0.62f, 0.09f), new Vector2(-0.7f, 0.13f), new Vector2(-0.84f, 0.11f), new Vector2(-0.9f, 0f),
                new Vector2(-0.84f, -0.11f), new Vector2(-0.7f, -0.13f), new Vector2(-0.62f, -0.09f), new Vector2(-0.52f, -0.22f),
                new Vector2(-0.2f, -0.46f), new Vector2(-0.1f, -0.38f), new Vector2(-0.3f, -0.2f), new Vector2(0f, -0.17f),
                new Vector2(0.75f, -0.3f), new Vector2(0.78f, -0.17f), new Vector2(0.18f, 0f), new Vector2(0.8f, 0.14f),
                new Vector2(0.78f, 0.27f), new Vector2(0f, 0.18f), new Vector2(-0.38f, 0.2f), new Vector2(-0.75f, 0.52f),
                new Vector2(-0.84f, 0.44f), new Vector2(-0.52f, 0.2f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                var from = points[i];
                var to = points[(i + 1) % points.Length];
                var along = new Vector3(to.x - from.x, 0f, to.y - from.y);
                var strip = Panel(outline, "Tape", tape, new Vector3((from.x + to.x) / 2f, 0.002f, (from.y + to.y) / 2f),
                    new Vector3(0.055f, 0.004f, along.magnitude + 0.03f), collider: false);
                strip.transform.localRotation = Quaternion.LookRotation(along);
                strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var painted = PartGroup("PaintedFloor", root, RoomLayout.RepairLevel);
            painted.localPosition = outline.localPosition;
            painted.localRotation = outline.localRotation;
            Panel(painted, "Patch", CreateMaterial("FloorPatch", HexColor(0x8D97A3), smoothness: 0.6f),
                new Vector3(0f, 0.002f, 0f), new Vector3(2f, 0.004f, 1.2f), collider: false);
            var plate = Group("Plate", painted); // лежит лицом вверх, читается с места старта
            plate.localPosition = new Vector3(0f, 0.006f, 0f);
            plate.localRotation = Quaternion.Euler(90f, -90f, 0f);
            Sign(plate, "wet_paint", Vector3.zero, Vector3.back, 0.6f, 0.3f);
        }

        // ---------- Стеллажи (24 ячейки: А1-8, Б1-8, В1-8, остальные докупаются) ----------

        private static void BuildShelves()
        {
            var root = Group("Shelves");
            for (int i = 0; i < RoomLayout.Racks.Length; i++)
            {
                var rack = RoomLayout.Racks[i];
                var center = new Vector3(rack.X0 + RoomLayout.RackLength / 2f, 0f, rack.Z + RoomLayout.RackDepth / 2f);
                BuildRack(rack.Level > 0 ? PartGroup("Rack_" + rack.Label, root, rack.Level) : root, i, rack.Label, center);
            }
        }

        private static void BuildRack(Transform parent, int index, string letter, Vector3 position)
        {
            var rack = Group($"Shelf_{letter}", parent);
            rack.position = position;

            // WarehouseShelving.obj: высота — по Y, длинная сторона — по Z, поэтому секции развёрнуты
            // на 90° вокруг вертикали. Раньше высоту приняли за длину, и стеллаж лежал на боку.
            const int sections = 3;
            float sectionLength = RoomLayout.RackLength / sections;
            for (int s = 0; s < sections; s++)
            {
                var section = Model(ShelfModel, rack, 90f);
                if (section == null) break;
                FitToSize(section, new Vector3(sectionLength, RoomLayout.RackHeight, RoomLayout.RackDepth));
                PlaceOnGround(section, position + new Vector3((s - 1) * sectionLength, 0f, 0f));
            }

            // Боковины модели тонкие, а лучу игрока нужны только ячейки — поэтому блокер, а не MeshCollider.
            Blocker(rack, new Vector3(0f, RoomLayout.RackHeight / 2f, 0f),
                new Vector3(RoomLayout.RackLength, RoomLayout.RackHeight, RoomLayout.RackDepth));

            float half = RoomLayout.RackDepth / 2f, end = RoomLayout.RackLength / 2f;
            float signY = RoomLayout.RackHeight + 0.3f;
            Sign(rack, $"rack_{index}", new Vector3(0f, signY, half), Vector3.forward, 0.5f, 0.5f);
            Sign(rack, $"rack_{index}", new Vector3(0f, signY, -half), Vector3.back, 0.5f, 0.5f);
            Sign(rack, $"rack_{index}", new Vector3(end + 0.03f, 1.75f, 0f), Vector3.right, 0.5f, 0.5f);
            Sign(rack, $"rack_{index}", new Vector3(-end - 0.03f, 1.75f, 0f), Vector3.left, 0.5f, 0.5f);

            // Ценники ячеек на торце полки. С изнанки порядок зеркальный, для него своя картинка.
            float labelY = RoomLayout.ShelfBoardY - 0.05f;
            Sign(rack, $"cells_{index}_front", new Vector3(0f, labelY, -half - 0.02f), Vector3.back, RoomLayout.RackLength, 0.14f);
            Sign(rack, $"cells_{index}_back", new Vector3(0f, labelY, half + 0.02f), Vector3.forward, RoomLayout.RackLength, 0.14f);

            for (int i = 0; i < RoomLayout.CellsPerRack; i++)
            {
                var cellObject = new GameObject($"ShelfCell_{letter}{i + 1}");
                cellObject.transform.SetParent(rack, false);
                cellObject.transform.localPosition = new Vector3(
                    -end + RoomLayout.CellWidth * (i + 0.5f), RoomLayout.ShelfBoardY + RoomLayout.ShelfCellHeight / 2f, 0f);

                var collider = cellObject.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(RoomLayout.CellWidth * 0.96f, RoomLayout.ShelfCellHeight, RoomLayout.RackDepth);

                SetPrivateField(cellObject.AddComponent<ShelfCell>(), "label", $"{letter}{i + 1}");
            }
        }

        // ---------- Приёмка, газель, курьер ----------

        private static CourierSpawner BuildCourierSpawner(GameObject courierPrefab)
        {
            var spawner = new GameObject("CourierSpawner").AddComponent<CourierSpawner>();
            var point = Group("CourierSpawnPoint", spawner.transform);
            point.position = new Vector3(0.7f, 0f, RoomLayout.DoorZ1 + 0.6f);
            point.rotation = Quaternion.Euler(0f, 90f, 0f); // лицом в зал

            SetPrivateField(spawner, "courierPrefab", courierPrefab.GetComponent<Courier>());
            SetPrivateField(spawner, "spawnPoint", point);
            return spawner;
        }

        private static void BuildDock(GameObject boxPrefab, CourierSpawner courierSpawner, DeliveryVan van)
        {
            var dock = Group("Dock");
            dock.position = new Vector3(RoomLayout.DockX, 0f, RoomLayout.DockZ);
            float w = RoomLayout.DockW, d = RoomLayout.DockD;

            Panel(dock, "DockFloor", CreateMaterial("DockFloor", HexColor(0xC8E2CF)),
                new Vector3(w / 2f, 0.005f, d / 2f), new Vector3(w, 0.01f, d), collider: false);
            var hazardX = CreateMaterial("HazardX", Color.white, SignFolder + "/hazard.png", new Vector2(w / 0.4f, 0.4f));
            var hazardZ = CreateMaterial("HazardZ", Color.white, SignFolder + "/hazard.png", new Vector2(0.4f, d / 0.4f));
            Panel(dock, "Hazard", hazardX, new Vector3(w / 2f, 0.008f, 0f), new Vector3(w, 0.016f, 0.16f), collider: false);
            Panel(dock, "Hazard", hazardX, new Vector3(w / 2f, 0.008f, d), new Vector3(w, 0.016f, 0.16f), collider: false);
            Panel(dock, "Hazard", hazardZ, new Vector3(w, 0.008f, d / 2f), new Vector3(0.16f, 0.016f, d), collider: false);

            Sign(dock, "dock", new Vector3(0.02f - RoomLayout.DockX, 2.78f,
                (RoomLayout.DoorZ0 + RoomLayout.DoorZ1) / 2f - RoomLayout.DockZ), Vector3.right, 2.4f, 0.6f);
            Prop(dock, PalletTruckModel, new Vector3(3.4f, 0f, 1f), 1.5f, 115f);
            Prop(dock, PalletModel, new Vector3(0.75f, 0f, 9.1f), 1.2f);

            var spawner = dock.gameObject.AddComponent<DockSpawner>();
            SetPrivateField(spawner, "boxPrefab", boxPrefab.GetComponent<Box>());
            SetPrivateField(spawner, "courierSpawner", courierSpawner);
            SetPrivateField(spawner, "van", van);
        }

        /// <summary>Газель из примитивов: в паках нет фургона, а силуэт «кабина + будка» узнаётся и так.</summary>
        private static DeliveryVan BuildVan()
        {
            var root = Group("DeliveryVan");
            root.position = new Vector3(-1.75f, 0f, (RoomLayout.DoorZ0 + RoomLayout.DoorZ1) / 2f);
            var white = CreateMaterial("VanBody", HexColor(0xF4F6FA));
            var glass = CreateMaterial("VanGlass", HexColor(0x1F2A3C), smoothness: 0.9f);
            var dark = CreateMaterial("VanDark", HexColor(0x22242A));

            Panel(root, "Cargo", white, new Vector3(0f, 1.5f, -0.7f), new Vector3(2f, 2.1f, 3.6f), collider: false);
            Panel(root, "Cab", white, new Vector3(0f, 1.05f, 1.9f), new Vector3(1.9f, 1.2f, 1.5f), collider: false);
            Panel(root, "Windshield", glass, new Vector3(0f, 1.85f, 1.6f), new Vector3(1.7f, 0.6f, 0.9f), collider: false);
            Panel(root, "Chassis", dark, new Vector3(0f, 0.38f, 0.1f), new Vector3(1.8f, 0.2f, 5f), collider: false);
            foreach (float z in new[] { 1.8f, -1.6f })
                foreach (float x in new[] { -0.9f, 0.9f })
                {
                    var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(wheel.GetComponent<Collider>());
                    wheel.name = "Wheel";
                    wheel.transform.SetParent(root, false);
                    wheel.transform.localPosition = new Vector3(x, 0.36f, z);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.transform.localScale = new Vector3(0.72f, 0.12f, 0.72f);
                    wheel.GetComponent<Renderer>().sharedMaterial = dark;
                }
            Sign(root, "van", new Vector3(1.01f, 1.6f, -0.7f), Vector3.right, 3.2f, 1.6f);
            Sign(root, "van", new Vector3(-1.01f, 1.6f, -0.7f), Vector3.left, 3.2f, 1.6f);

            var van = root.gameObject.AddComponent<DeliveryVan>();
            SetPrivateField(van, "parkedPosition", root.position);
            return van;
        }

        // ---------- Стойка + 2 окна выдачи ----------

        private static void BuildCounterAndWindows()
        {
            var root = Group("Counter");
            var ledge = CreateMaterial("WindowLedge", HexColor(0xFF3B8D));
            float x = RoomLayout.CounterX + RoomLayout.CounterW / 2f;
            float z = RoomLayout.CounterZ + RoomLayout.CounterD / 2f;

            Panel(root, "Counter", CreateMaterial("Counter", HexColor(0x005BFF), smoothness: 0.5f),
                new Vector3(x, 0.525f, z), new Vector3(RoomLayout.CounterW, 1.05f, RoomLayout.CounterD));
            Panel(root, "CounterTop", CreateMaterial("CounterTrim", HexColor(0xF4F6FA), smoothness: 0.75f),
                new Vector3(x, RoomLayout.CounterTopY - 0.03f, z),
                new Vector3(RoomLayout.CounterW + 0.2f, 0.06f, RoomLayout.CounterD + 0.2f));
            // Подсветка под столешницей со стороны клиентов и тёмный цоколь.
            Panel(root, "CounterLed", CreateMaterial("CounterLed", Color.white, emission: HexColor(0x7FB4FF) * 2f),
                new Vector3(x + RoomLayout.CounterW / 2f + 0.03f, RoomLayout.CounterTopY - 0.075f, z),
                new Vector3(0.03f, 0.02f, RoomLayout.CounterD), collider: false);
            Panel(root, "CounterBase", CreateMaterial("Skirting", HexColor(0x4A4F59), smoothness: 0.35f),
                new Vector3(x, 0.05f, z), new Vector3(RoomLayout.CounterW + 0.02f, 0.1f, RoomLayout.CounterD + 0.02f), collider: false);
            // Вывеска на стойке остаётся gazon и после ребрендинга — «ребрендинг не завезли», шутка из MVP.
            Sign(root, "logo", new Vector3(x + RoomLayout.CounterW / 2f + 0.01f, 0.55f, 6.5f), Vector3.right, 2.4f, 0.6f);
            BuildClosedWindow(root, x, RoomLayout.WindowZ[2]);

            for (int i = 0; i < RoomLayout.WindowZ.Length; i++)
            {
                var windowObject = new GameObject($"Window_{i + 1}");
                var window = windowObject.transform;
                bool bought = i >= 2; // третье окно откроют на ремонте, до того там занавеска
                window.SetParent(bought ? PartGroup("ThirdWindow", root, RoomLayout.WindowLevel) : root, false);
                window.position = new Vector3(x, 1.4f, RoomLayout.WindowZ[i]);
                var collider = windowObject.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(0.9f, 0.8f, 1.2f);

                Panel(window, "Ledge", ledge, new Vector3(0f, RoomLayout.CounterTopY + 0.01f - 1.4f, 0f),
                    new Vector3(RoomLayout.CounterW + 0.24f, 0.02f, 1.2f), collider: false);
                // Монитор и сканер — по краям окна, чтобы между ними было видно клиента.
                Prop(window, Furniture + "computerScreen.obj", new Vector3(-0.1f, RoomLayout.CounterTopY + 0.02f - 1.4f, -0.5f), 0.42f, 120f);
                Prop(window, ScannerModel, new Vector3(0.05f, RoomLayout.CounterTopY + 0.02f - 1.4f, 0.52f), 0.34f, -90f);
                Sign(window, $"window_{i}", new Vector3(-0.02f, 1.28f, 0f), Vector3.left, 0.9f, 0.45f);
                Sign(window, $"window_{i}", new Vector3(0.02f, 1.28f, 0f), Vector3.right, 0.9f, 0.45f);

                var stand = Group("StandPoint", window);
                stand.position = new Vector3(RoomLayout.CounterX + RoomLayout.CounterW + 0.55f, 0f, RoomLayout.WindowZ[i]);
                SetPrivateField(windowObject.AddComponent<WindowStation>(), "customerStandPoint", stand);
            }
        }

        /// <summary>Будка третьего окна до ремонта: занавеска, табличка и чья-то кружка.</summary>
        private static void BuildClosedWindow(Transform counter, float x, float z)
        {
            var booth = PartGroup("ClosedWindow", counter, 0, RoomLayout.WindowLevel);
            booth.localPosition = new Vector3(x, RoomLayout.CounterTopY, z);
            var frame = CreateMaterial("OldWood", HexColor(0x6B4A36));
            var curtain = CreateMaterial("OldCurtain", HexColor(0x7A2F3A), smoothness: 0.05f);
            foreach (float side in new[] { -0.62f, 0.62f })
                Panel(booth, "Post", frame, new Vector3(0f, 0.55f, side), new Vector3(0.12f, 1.1f, 0.06f), collider: false);
            Panel(booth, "Beam", frame, new Vector3(0f, 1.13f, 0f), new Vector3(0.14f, 0.08f, 1.32f), collider: false);
            for (int i = 0; i < 6; i++) // складки
                Panel(booth, "Curtain", curtain, new Vector3(i % 2 == 0 ? 0.02f : -0.02f, 0.56f, -0.5f + i * 0.2f),
                    new Vector3(0.04f, 1.04f, 0.21f), collider: false);
            Sign(booth, "window_closed", new Vector3(0.05f, 0.62f, 0f), Vector3.right, 0.8f, 0.4f);
            Sign(booth, "window_closed", new Vector3(-0.05f, 0.62f, 0f), Vector3.left, 0.8f, 0.4f);
        }

        // ---------- Стол возвратов ----------

        private static void BuildReturnsTable(GameObject boxPrefab)
        {
            var table = Panel(null, "ReturnsTable", CreateMaterial("Returns", HexColor(0xFFA014)),
                new Vector3(RoomLayout.ReturnsX + RoomLayout.ReturnsW / 2f, 0.45f, RoomLayout.ReturnsZ + RoomLayout.ReturnsD / 2f),
                new Vector3(RoomLayout.ReturnsW, 0.9f, RoomLayout.ReturnsD));
            table.AddComponent<ReturnsTable>();

            var decor = Group("ReturnsDecor");
            float x = RoomLayout.ReturnsX + RoomLayout.ReturnsW / 2f;
            Sign(decor, "returns", new Vector3(x, 1.9f, RoomLayout.RoomDepth - 0.03f), Vector3.back, 1.8f, 0.45f);
            Prop(decor, Furniture + "laptop.obj", new Vector3(x - 0.5f, 0.9f, RoomLayout.ReturnsZ + 0.6f), 0.45f);
            Prop(decor, Furniture + "cardboardBoxOpen.obj", new Vector3(x + 0.6f, 0.9f, RoomLayout.ReturnsZ + 0.6f), 0.55f, 25f);

            var spawner = new GameObject("ReturnSpawner").AddComponent<ReturnSpawner>();
            SetPrivateField(spawner, "boxPrefab", boxPrefab.GetComponent<Box>());
        }

        // ---------- Примерочная ----------

        private static void BuildFittingRoom()
        {
            var root = Group("FittingRoom");
            var mat = CreateMaterial("Fitting", HexColor(0x8E7FC9));
            float x0 = RoomLayout.FittingX, x1 = x0 + RoomLayout.FittingW, cx = (x0 + x1) / 2f;
            float z0 = RoomLayout.FittingZ, z1 = z0 + RoomLayout.FittingD, cz = (z0 + z1) / 2f;

            Panel(root, "Side", mat, new Vector3(x0, 1.1f, cz), new Vector3(0.06f, 2.2f, RoomLayout.FittingD));
            Panel(root, "Side", mat, new Vector3(x1, 1.1f, cz), new Vector3(0.06f, 2.2f, RoomLayout.FittingD));
            Panel(root, "Back", mat, new Vector3(cx, 1.1f, z1), new Vector3(RoomLayout.FittingW, 2.2f, 0.06f));
            Panel(root, "Beam", mat, new Vector3(cx, 2.2f, z0), new Vector3(RoomLayout.FittingW, 0.08f, 0.08f), collider: false);
            // Штора сдвинута: пока в кабинке клиент, виден силуэт и всё, что он там вытворяет.
            Panel(root, "Curtain", CreateMaterial("Curtain", HexColor(0xFF3B8D)),
                new Vector3(x0 + 0.4f, 1.15f, z0), new Vector3(0.7f, 2f, 0.05f), collider: false);
            Sign(root, "fitting", new Vector3(cx, 2.48f, z0 - 0.05f), Vector3.back, 1.9f, 0.475f);
            Prop(root, Furniture + "bathroomMirror.obj", new Vector3(cx, 0.6f, z1 - 0.3f), 1.3f);

            var stand = Group("StandPoint", root);
            stand.position = RoomLayout.FittingStandPosition;
            SetPrivateField(root.gameObject.AddComponent<FittingRoom>(), "standPoint", stand);
        }

        // ---------- Туалет ----------

        private static void BuildToilet()
        {
            var root = Group("ToiletRoom");
            var tiles = CreateMaterial("ToiletWall", HexColor(0xCFE6EA), smoothness: 0.5f);
            const float t = 0.2f, h = 2.6f;
            float x0 = RoomLayout.ToiletX0, x1 = RoomLayout.ToiletX1, d = RoomLayout.ToiletD, cx = (x0 + x1) / 2f;

            Panel(root, "Floor", CreateMaterial("ToiletFloor", Color.white, TextureFolder + "/floor.png",
                new Vector2((x1 - x0) / 6.4f, d / 6.4f), smoothnessInAlpha: true),
                new Vector3(cx, -0.05f, -d / 2f), new Vector3(x1 - x0, 0.1f, d));
            WallBox(root, tiles, x0 - t, 0f, x0, h, -d - t, -t);
            WallBox(root, tiles, x1, 0f, x1 + t, h, -d - t, -t);
            WallBox(root, tiles, x0 - t, 0f, x1 + t, h, -d - t, -d);
            Panel(root, "Lamp", CreateMaterial("Lamp", Color.white, emission: HexColor(0xFFF3E0) * 2.2f), new Vector3(cx, h - 0.02f, -1.3f),
                new Vector3(0.6f, 0.06f, 0.2f), collider: false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var ceiling = Panel(root, "Ceiling", CreateMaterial("ToiletCeiling", HexColor(0xD8DCE4)),
                new Vector3(cx, h + 0.05f, -d / 2f - t / 2f), new Vector3(x1 - x0, 0.1f, d - t));
            ceiling.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Sign(root, "toilet", new Vector3(cx, 2.55f, 0.03f), Vector3.forward, 1.2f, 0.3f);
            // Квадратный постер — заглушка: замените файл Assets/Art/Signs/toilet_poster.png своим (квадрат, например 1024×1024).
            // Висит на двери изнутри: сидя игрок смотрит прямо на него.
            float leaf = RoomLayout.ToiletDoorX1 - RoomLayout.ToiletDoorX0;
            var door = Group("ToiletDoor", root);
            door.localPosition = new Vector3(RoomLayout.ToiletDoorX0, 0f, -t + 0.03f);
            door.localRotation = Quaternion.Euler(0f, 90f, 0f); // открыта внутрь
            Panel(door, "Leaf", CreateMaterial("ToiletDoor", HexColor(0xF2F4F7)),
                new Vector3(leaf / 2f, 1.1f, 0f), new Vector3(leaf - 0.02f, 2.18f, 0.05f), collider: false);
            Sign(door, "toilet_poster", new Vector3(leaf / 2f, RoomLayout.ToiletEyeHeight, -0.03f), Vector3.back, 0.9f, 0.9f);
            door.gameObject.AddComponent<ToiletDoor>();

            Prop(root, Furniture + "toilet.obj", new Vector3(cx, 0f, -d + 0.45f), 0.85f, 180f);
            Prop(root, Furniture + "bathroomSink.obj", new Vector3(x1 - 0.35f, 0f, -1.1f), 0.95f, 90f);
            Blocker(root, new Vector3(cx, 0.4f, -d + 0.42f), new Vector3(0.6f, 0.8f, 0.8f));
            Blocker(root, new Vector3(x1 - 0.3f, 0.5f, -1.1f), new Vector3(0.55f, 1f, 0.6f));

            var seat = Group("Toilet", root);
            seat.position = new Vector3(cx, 0.6f, -d + 0.5f);
            var trigger = seat.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.9f, 1.2f, 0.95f);
            seat.gameObject.AddComponent<Toilet>();
        }

        // ---------- Склад и второй зал (пристройки за задней стеной) ----------

        /// <summary>Голая комната за задней стеной: пол, три стены, потолок и светильники.</summary>
        private static void BuildAnnex(Transform root, string name, float x0, float x1, float depth, Material walls, Material floor, float[] lampX)
        {
            const float t = 0.2f, h = RoomLayout.AnnexHeight;
            float cx = (x0 + x1) / 2f;
            Panel(root, "Floor", floor, new Vector3(cx, -0.05f, -depth / 2f), new Vector3(x1 - x0, 0.1f, depth));
            WallBox(root, walls, x0 - t, 0f, x0, h, -depth - t, -t);
            WallBox(root, walls, x1, 0f, x1 + t, h, -depth - t, -t);
            WallBox(root, walls, x0, 0f, x1, h, -depth - t, -depth);
            Panel(root, "Ceiling", CreateMaterial(name + "Ceiling", HexColor(0xE6E8EC), TextureFolder + "/ceiling.png",
                new Vector2((x1 - x0) / 1.2f, depth / 1.2f)), new Vector3(cx, h + 0.05f, -depth / 2f - t / 2f),
                new Vector3(x1 - x0, 0.1f, depth - t)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (float x in lampX)
                Panel(root, "Lamp", CreateMaterial("Lamp", Color.white, emission: HexColor(0xFFF3E0) * 2.2f), new Vector3(x, h - 0.02f, -depth / 2f),
                    new Vector3(1.4f, 0.06f, 0.3f), collider: false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildStorage()
        {
            var root = PartGroup("Storage", null, RoomLayout.StorageLevel);
            float x0 = RoomLayout.StorageX0, x1 = RoomLayout.StorageX1, d = RoomLayout.StorageD;
            BuildAnnex(root, "Storage", x0, x1, d, CreateMaterial("StorageWall", HexColor(0xC4D8E2), smoothness: 0.6f),
                CreateMaterial("StorageFloor", HexColor(0xC9D6DE), TextureFolder + "/floor.png", new Vector2((x1 - x0) / 6.4f, d / 6.4f), smoothnessInAlpha: true),
                new[] { 8.2f, 12.8f });

            float doorX = (RoomLayout.StorageDoorX0 + RoomLayout.StorageDoorX1) / 2f;
            Sign(root, "storage", new Vector3(doorX, 2.72f, 0.03f), Vector3.forward, 1.8f, 0.45f);

            // Крючки прежних хозяев и единственный оставшийся номерок — справа от входа, на стене зала изнутри.
            Panel(root, "HookRail", CreateMaterial("Metal", HexColor(0xC9CED8), smoothness: 0.8f),
                new Vector3(11.4f, 1.72f, -0.22f), new Vector3(2.4f, 0.05f, 0.04f), collider: false);
            for (int i = 0; i < 6; i++)
                Panel(root, "Hook", CreateMaterial("Metal", HexColor(0xC9CED8), smoothness: 0.8f),
                    new Vector3(10.4f + i * 0.4f, 1.67f, -0.26f), new Vector3(0.03f, 0.08f, 0.08f), collider: false);
            Sign(root, "tag", new Vector3(11.6f, 1.52f, -0.27f), Vector3.back, 0.17f, 0.17f);

            Prop(root, Furniture + "kitchenFridgeLarge.obj", new Vector3(x1 - 0.55f, 0f, -0.75f), 1.9f);
            Sign(root, "fridge_note", new Vector3(x1 - 0.55f, 1.45f, -1.18f), Vector3.back, 0.3f, 0.3f);
            Blocker(root, new Vector3(x1 - 0.55f, 0.95f, -0.75f), new Vector3(1.05f, 1.9f, 0.95f));
            Prop(root, PalletModel, new Vector3(x0 + 0.75f, 0f, -5.4f), 1.2f);
            Prop(root, Furniture + "cardboardBoxOpen.obj", new Vector3(x0 + 0.75f, 0.14f, -5.4f), 0.7f, 20f);
        }

        private static void BuildSecondHall()
        {
            var root = PartGroup("SecondHall", null, RoomLayout.HallLevel);
            float x0 = RoomLayout.HallX0, x1 = RoomLayout.HallX1, d = RoomLayout.HallD, cx = RoomLayout.HallAisleX;
            BuildAnnex(root, "Hall", x0, x1, d, CreateMaterial("HallWall", HexColor(0xE3D6C4), smoothness: 0.2f),
                CreateMaterial("HallFloor", HexColor(0xD9C7B4), TextureFolder + "/floor.png", new Vector2((x1 - x0) / 6.4f, d / 6.4f), smoothnessInAlpha: true),
                new[] { cx });
            Sign(root, "hall", new Vector3(cx, 2.72f, 0.03f), Vector3.forward, 2f, 0.5f);

            // Скамейки рядами, лицом к трибуне: зал прощаний переделывать не стали.
            foreach (float z in RoomLayout.BenchZ)
                foreach (float side in new[] { -1f, 1f })
                {
                    var at = new Vector3(cx + side * RoomLayout.BenchOffsetX, 0f, z);
                    Bench(root, at);
                    Blocker(root, at + new Vector3(0f, 0.4f, 0.05f), new Vector3(1.6f, 0.8f, 0.5f));
                }
            Panel(root, "AisleRug", CreateMaterial("AisleRug", HexColor(0x7A2F3A), smoothness: 0.05f),
                new Vector3(cx, 0.004f, -2.35f), new Vector3(1f, 0.008f, 4.3f), collider: false);

            // Трибуна прежняя, теперь на ней кофе.
            var wood = CreateMaterial("DarkWood", HexColor(0x4A2F24), smoothness: 0.5f);
            Panel(root, "Podium", wood, new Vector3(cx, 0.45f, -d + 0.55f), new Vector3(2f, 0.9f, 0.6f));
            Panel(root, "PodiumTop", wood, new Vector3(cx, 0.92f, -d + 0.55f), new Vector3(2.15f, 0.05f, 0.72f), collider: false);
            Prop(root, Furniture + "kitchenCoffeeMachine.obj", new Vector3(cx - 0.55f, 0.945f, -d + 0.5f), 0.45f, 180f);
            Sign(root, "coffee", new Vector3(cx, 0.52f, -d + 0.86f), Vector3.forward, 1.2f, 0.6f);
            foreach (float side in new[] { -1f, 1f })
            {
                Prop(root, Furniture + "pottedPlant.obj", new Vector3(cx + side * 1.6f, 0f, -d + 0.5f), 1.4f);
                Prop(root, Furniture + "lampSquareFloor.obj", new Vector3(cx + side * 2.2f, 0f, -d + 0.4f), 1.6f);
            }
        }

        /// <summary>Скамейка из примитивов: сиденье ровно на той высоте, на которой сидят клиенты.</summary>
        private static void Bench(Transform root, Vector3 at)
        {
            var wood = CreateMaterial("BenchWood", HexColor(0x8A5A3C), smoothness: 0.4f);
            var bench = Group("Bench", root);
            bench.localPosition = at;
            Panel(bench, "Seat", wood, new Vector3(0f, 0.42f, 0f), new Vector3(1.6f, 0.06f, 0.42f), collider: false);
            Panel(bench, "Back", wood, new Vector3(0f, 0.72f, 0.25f), new Vector3(1.6f, 0.42f, 0.05f), collider: false);
            foreach (float x in new[] { -0.72f, 0.72f })
                Panel(bench, "Leg", wood, new Vector3(x, 0.22f, 0.02f), new Vector3(0.06f, 0.44f, 0.42f), collider: false);
        }

        // ---------- Курилка ----------

        private static void BuildSmokeDoor(PlayerBuffs playerBuffs)
        {
            var door = Panel(null, "SmokeDoor", CreateMaterial("SmokeDoor", HexColor(0x3A4150)),
                new Vector3(RoomLayout.SmokeDoorX, 1.15f, -0.06f), new Vector3(0.98f, 2.3f, 0.12f));
            door.AddComponent<SmokeDoor>();

            var decor = Group("SmokeDoorDecor");
            Panel(decor, "Handle", CreateMaterial("Metal", HexColor(0xC9CED8), smoothness: 0.8f),
                new Vector3(RoomLayout.SmokeDoorX + 0.36f, 1.05f, 0.03f), new Vector3(0.14f, 0.04f, 0.05f), collider: false);
            Sign(decor, "exit", new Vector3(RoomLayout.SmokeDoorX, 2.62f, 0.03f), Vector3.forward, 1.5f, 0.375f);

            var controller = new GameObject("SmokeBreakController").AddComponent<SmokeBreakController>();
            SetPrivateField(controller, "playerBuffs", playerBuffs);
        }

        // ---------- Подсветка целевой ячейки для несомой коробки ----------

        /// <summary>Порт hlBox/hlArrow из MVP: зелёный маркер на полке + вращающийся индикатор
        /// над ней, показывается пока игрок несёт коробку с докстанции к назначенной ячейке.
        /// Без коллайдеров — иначе перекрыл бы raycast до самой ShelfCell под ним.</summary>
        private static void BuildCellHighlight()
        {
            var mat = CreateMaterial("CellHighlight", new Color(0.2f, 1f, 0.5f));
            var root = new GameObject("CellHighlight");
            var highlight = root.AddComponent<CellHighlight>();

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Marker";
            marker.transform.SetParent(root.transform);
            marker.transform.localScale = new Vector3(RoomLayout.CellWidth * 0.9f, 0.02f, RoomLayout.RackDepth * 0.9f);
            Object.DestroyImmediate(marker.GetComponent<BoxCollider>());
            marker.GetComponent<Renderer>().sharedMaterial = mat;
            marker.SetActive(false);

            var arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrow.name = "Arrow";
            arrow.transform.SetParent(root.transform);
            arrow.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            arrow.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            Object.DestroyImmediate(arrow.GetComponent<BoxCollider>());
            arrow.GetComponent<Renderer>().sharedMaterial = mat;
            arrow.SetActive(false);

            SetPrivateField(highlight, "marker", marker.transform);
            SetPrivateField(highlight, "arrow", arrow.transform);
        }

        // ---------- Клиенты ----------

        private static void BuildCustomerSpawner(GameObject malePrefab, GameObject femalePrefab)
        {
            var spawner = new GameObject("CustomerSpawner").AddComponent<CustomerSpawner>();
            var entry = Group("EntryPoint", spawner.transform);
            entry.position = new Vector3(RoomLayout.EnterX, 0f, (RoomLayout.EntranceZ0 + RoomLayout.EntranceZ1) / 2f);

            SetPrivateField(spawner, "malePrefab", malePrefab.GetComponent<Customer>());
            SetPrivateField(spawner, "femalePrefab", femalePrefab.GetComponent<Customer>());
            SetPrivateField(spawner, "entryPoint", entry);
        }

        // ---------- Улица ----------

        private static void BuildStreet()
        {
            var root = Group("Street");
            Panel(root, "Ground", CreateMaterial("Asphalt", HexColor(0x8E949E), TextureFolder + "/asphalt.png", new Vector2(30f, 30f)),
                new Vector3(12f, -0.1f, 6f), new Vector3(90f, 0.1f, 90f), collider: false);

            const float roadX = 28.5f, tile = 6f;
            for (float z = -21f; z <= 33f; z += tile)
                Prop(root, City + "road_straight.gltf", new Vector3(roadX, -0.05f, z), tile);

            string[] buildings = { "building_A", "building_C", "building_B", "building_D", "building_F" };
            for (int i = 0; i < buildings.Length; i++)
                Prop(root, City + buildings[i] + ".gltf", new Vector3(37f, -0.05f, -13f + i * 9.5f), 9f, -90f);

            // Конкурент через дорогу. Видно из-за стойки через дверь — как и задумано отделом кадров.
            Sign(root, "billboard", new Vector3(31.9f, 1.75f, 6.5f), Vector3.left, 4.4f, 2.2f);

            Prop(root, City + "car_taxi.gltf", new Vector3(27.2f, 0f, 1f), 3.8f);
            Prop(root, City + "car_hatchback.gltf", new Vector3(29.8f, 0f, 12.5f), 3.8f, 180f);
            Prop(root, City + "streetlight.gltf", new Vector3(24.6f, 0f, 3.6f), 4.2f);
            Prop(root, City + "bench.gltf", new Vector3(23.2f, 0f, 9.4f), 1.8f, 90f);
            Prop(root, City + "bush.gltf", new Vector3(23f, 0f, 4.2f), 1.1f);
            Prop(root, City + "firehydrant.gltf", new Vector3(24.8f, 0f, 9.6f), 0.8f);
            Prop(root, City + "dumpster.gltf", new Vector3(-4.6f, 0f, 9.5f), 2f, 90f);
            Prop(root, City + "building_E.gltf", new Vector3(-13f, -0.05f, 4.5f), 11f, 90f);
        }

        // ---------- Префабы ----------

        private static GameObject CreateBoxPrefab()
        {
            // Корень — коллайдер и логика; визуал — дочерний объект, чтобы смена модели их не задевала.
            var root = new GameObject("Box");
            var collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true; // иначе игрок карабкается по коробкам на приёмке
            collider.size = RoomLayout.BoxSize;
            var box = root.AddComponent<Box>();

            var visual = Model(BoxModel, root.transform);
            if (visual != null)
            {
                FitToSize(visual, RoomLayout.BoxSize);
                visual.position += root.transform.position - MeasureBounds(visual).center;
                SetPrivateField(box, "visual", visual);
            }

            foreach (var (field, image) in new[] { ("fragileSticker", "poster_fragile"), ("heavySticker", "heavy") })
            {
                float side = RoomLayout.BoxSize.x / 2f + 0.004f;
                var sticker = Group(field, root.transform);
                Sign(sticker, image, new Vector3(0f, 0f, -side), Vector3.back, 0.2f, 0.2f);
                Sign(sticker, image, new Vector3(0f, 0f, side), Vector3.forward, 0.2f, 0.2f);
                Sign(sticker, image, new Vector3(side, 0f, 0f), Vector3.right, 0.2f, 0.2f);
                sticker.gameObject.SetActive(false);
                SetPrivateField(box, field, sticker.gameObject);
            }

            return SavePrefab(root, "Box");
        }

        /// <summary>Причёска из папки "Origin at 0": где она должна оказаться на голове модели в T-позе.</summary>
        private struct Hair
        {
            public string file;
            public Vector3 center, size;
            public Hair(string file, Vector3 center, Vector3 size) { this.file = file; this.center = center; this.size = size; }
        }

        private static readonly Hair[] MaleHair =
        {
            new Hair("Hair_SimpleParted", new Vector3(0f, 1.7501f, -0.0147f), new Vector3(0.1754f, 0.1792f, 0.1869f)),
            new Hair("Hair_Buzzed", new Vector3(0f, 1.7288f, -0.0125f), new Vector3(0.1546f, 0.1694f, 0.1909f)),
        };

        private static readonly Hair[] FemaleHair =
        {
            new Hair("Hair_Long", new Vector3(0f, 1.6390f, -0.0264f), new Vector3(0.2447f, 0.2764f, 0.2704f)),
            new Hair("Hair_Buns", new Vector3(0f, 1.6546f, -0.0157f), new Vector3(0.3015f, 0.2491f, 0.2368f)),
        };

        private static GameObject CreateCustomerPrefab(string name, bool male)
        {
            var root = new GameObject(name);
            root.AddComponent<Customer>();
            BuildCharacter(root, male, OutfitKeys);
            return SavePrefab(root, name);
        }

        private static GameObject CreateCourierPrefab()
        {
            var root = new GameObject("Courier");
            BuildCharacter(root, true, new[] { "courier" });
            var collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 0.9f, 0f);
            collider.size = new Vector3(0.7f, 1.8f, 0.6f);
            root.AddComponent<Courier>();
            return SavePrefab(root, "Courier");
        }

        private static void BuildCharacter(GameObject root, bool male, string[] outfits)
        {
            string sex = male ? "M" : "F";
            var visual = Model(People + $"Base Characters/Unity/Superhero_{(male ? "Male" : "Female")}_FullBody.fbx", root.transform);
            if (visual == null) return;

            // Тела сохранены в осях Blender, и Unity импортирует их лицом в −Z, а причёски — в +Z.
            // Разворачиваем только тело и до причёсок. Куда смотрит, видно по стопе: носок впереди щиколотки.
            var bones = visual.GetComponentsInChildren<Transform>();
            var ankle = bones.FirstOrDefault(t => t.name == "foot_l");
            var toe = bones.FirstOrDefault(t => t.name == "ball_l");
            if (ankle != null && toe != null && root.transform.InverseTransformVector(toe.position - ankle.position).z < 0f)
                visual.localRotation = Quaternion.Euler(0f, 180f, 0f) * visual.localRotation;

            // Масштаб — по кости головы, а не по Renderer.bounds: у скиннед-мешей границы приблизительные.
            var head = visual.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
            float authoredHead = male ? 1.6f : 1.55f;
            float imported = head != null ? (head.position.y - root.transform.position.y) / authoredHead : 1f;

            var hairColors = new[] { 0x2B1B12, 0x5A3A22, 0xC9A05A, 0x8C3B1E }
                .Select((hex, i) => CreateMaterial($"Hair_{i}", HexColor(hex))).ToArray();
            var materials = outfits.Select(key =>
                CreateMaterial($"Outfit_{sex}_{key}", Color.white, $"{OutfitFolder}/{sex}_{key}.png")).ToArray();
            var eyes = CreateMaterial("Eyes", Color.white, People + "Base Characters/Textures/T_Eye_Brown.png");

            Renderer body = null;
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
            {
                bool isEyes = renderer.name == "Eyes", isBrows = renderer.name == "Eyebrows";
                if (!isEyes && !isBrows) body = renderer;
                var material = isEyes ? eyes : isBrows ? hairColors[0] : materials[0];
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
            }

            var hairs = new List<Object>();
            foreach (var hair in male ? MaleHair : FemaleHair)
            {
                var wig = Model(People + $"Hairstyles/Origin at 0/FBX (Unity)/{hair.file}.fbx", root.transform);
                if (wig == null || head == null) continue;
                FitToSize(wig, hair.size * imported);
                wig.position += root.transform.position + hair.center * imported - MeasureBounds(wig).center;
                wig.SetParent(head, true); // дальше ездит вместе с головой
                foreach (var renderer in wig.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = hairColors[0];
                wig.gameObject.SetActive(hairs.Count == 0);
                hairs.Add(wig.gameObject);
            }

            visual.localScale *= (male ? 1.78f / 1.82f : 1.7f / 1.775f) / Mathf.Max(imported, 0.0001f);

            root.AddComponent<CharacterAnimator>();
            var look = root.AddComponent<CharacterLook>();
            SetPrivateField(look, "body", body);
            SetPrivateField(look, "outfits", materials);
            SetPrivateField(look, "hairs", hairs.ToArray());
            SetPrivateField(look, "hairMaterials", hairColors);
            SetPrivateField(look, "greyHair", CreateMaterial("Hair_Grey", HexColor(0xD5D5DA)));
        }

        private static GameObject SavePrefab(GameObject instance, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(instance);
            return prefab;
        }

        // ---------- Модели ----------

        /// <summary>Модель внутри пустой обёртки в нуле родителя, повёрнутая на yaw. null — файла нет:
        /// ошибка в логе, сборка сцены продолжается без этого пропа.</summary>
        private static Transform Model(string path, Transform parent, float yaw = 0f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogError($"Не найдена модель '{path}' — проверь, что ассет лежит там же и импортировался.");
                return null;
            }
            var wrapper = Group(Path.GetFileNameWithoutExtension(path), parent);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * asset.transform.localRotation;
            return wrapper;
        }

        /// <summary>Проп на своём месте: ground — точка под центром модели (в координатах родителя),
        /// yaw: у мебели Kenney лицо при 0 смотрит в −Z. longest — длина самой большой стороны в метрах, пропорции сохраняются.</summary>
        private static void Prop(Transform parent, string path, Vector3 ground, float longest, float yaw = 0f)
        {
            var model = Model(path, parent, yaw);
            if (model == null) return;
            var size = MeasureBounds(model).size;
            model.localScale = Vector3.one * (longest / Mathf.Max(size.x, size.y, size.z, 0.0001f));
            PlaceOnGround(model, parent.TransformPoint(ground));
        }

        private static Bounds MeasureBounds(Transform model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(model.position, Vector3.zero);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>Растягивает по осям независимо — для вещей, у которых важен точный игровой размер.</summary>
        private static void FitToSize(Transform model, Vector3 target)
        {
            var size = MeasureBounds(model).size;
            model.localScale = new Vector3(
                target.x / Mathf.Max(size.x, 0.0001f),
                target.y / Mathf.Max(size.y, 0.0001f),
                target.z / Mathf.Max(size.z, 0.0001f));
        }

        private static void PlaceOnGround(Transform model, Vector3 ground)
        {
            var bounds = MeasureBounds(model);
            model.position += ground - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        // ---------- Утилиты ----------

        private static Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static GameObject Panel(Transform parent, string name, Material material, Vector3 localPosition,
            Vector3 size, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            return go;
        }

        /// <summary>Невидимая стена: не пускает игрока, но пропускает луч взаимодействия.</summary>
        private static void Blocker(Transform parent, Vector3 localPosition, Vector3 size)
        {
            var go = new GameObject("Blocker") { layer = IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Картинка из Assets/Art/Signs на квадре. facing — куда смотрит лицевая сторона.</summary>
        private static void Sign(Transform parent, string image, Vector3 localPosition, Vector3 facing, float width, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Sign_" + image;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.LookRotation(-facing); // лицо квада — его −Z
            go.transform.localScale = new Vector3(width, height, 1f);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateMaterial("Sign_" + image, Color.white, $"{SignFolder}/{image}.png");
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            // Есть английский вариант картинки — вывеска меняется вместе с языком игры.
            string englishPath = $"{SignFolder}/en/{image}.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(englishPath) == null) return;
            var sign = go.AddComponent<LocalizedSign>();
            SetPrivateField(sign, "russian", renderer.sharedMaterial);
            SetPrivateField(sign, "english", CreateMaterial("SignEn_" + image, Color.white, englishPath));
        }

        /// <summary>Материал-ассет; если уже есть — обновляет параметры, а не оставляет старые.</summary>
        private static Material CreateMaterial(string name, Color color, string texturePath = null,
            Vector2? tiling = null, float smoothness = 0.15f, Color? emission = null, bool smoothnessInAlpha = false)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            material.SetFloat("_Smoothness", smoothnessInAlpha ? 1f : smoothness); // с картой это множитель
            if (smoothnessInAlpha)
            {
                material.SetFloat("_SmoothnessTextureChannel", 1f);
                material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }
            if (texturePath != null)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null) Debug.LogError($"Не найдена текстура '{texturePath}'.");
                material.mainTexture = texture;
                material.mainTextureScale = tiling ?? Vector2.one;
            }
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Color HexColor(int hex)
        {
            float r = ((hex >> 16) & 0xFF) / 255f;
            float g = ((hex >> 8) & 0xFF) / 255f;
            float b = (hex & 0xFF) / 255f;
            return new Color(r, g, b);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var folderName = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        /// <summary>Ставит значение в приватное [SerializeField]-поле через SerializedObject —
        /// так же, как если бы вы сами перетащили ссылку в инспекторе.</summary>
        private static void SetPrivateField(Object target, string fieldName, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogError($"Поле '{fieldName}' не найдено на {target.GetType().Name}");
                return;
            }

            switch (value)
            {
                case Object unityObj:
                    prop.objectReferenceValue = unityObj;
                    break;
                case float f:
                    prop.floatValue = f;
                    break;
                case Vector3 v:
                    prop.vector3Value = v;
                    break;
                case Object[] items:
                    prop.arraySize = items.Length;
                    for (int n = 0; n < items.Length; n++)
                        prop.GetArrayElementAtIndex(n).objectReferenceValue = items[n];
                    break;
                case string s:
                    prop.stringValue = s;
                    break;
                case int i:
                    prop.intValue = i;
                    break;
                default:
                    Debug.LogError($"Неизвестный тип значения для поля '{fieldName}'");
                    return;
            }

            so.ApplyModifiedProperties();
        }
    }
}
