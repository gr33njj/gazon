using UnityEngine;

namespace Gazon.Core
{
    /// <summary>
    /// Геометрия комнаты 1:1 из gamedev/pvz_simulator_mvp.html (константы ROOM/RACK_DEFS/DOCK/...).
    /// Общий источник координат и для SceneBuilder (строит геометрию), и для рантайм-скриптов
    /// (очередь клиентов, точки входа/выхода и т.п.) — чтобы числа не расходились между собой.
    /// </summary>
    public static class RoomLayout
    {
        public const float RoomWidth = 22f;   // X
        public const float RoomDepth = 13f;   // Z
        public const float RoomHeight = 3.2f;
        public const float EyeHeight = 1.7f;
        /// <summary>Светильники главного зала: над окнами выдачи и проходами между стеллажами.
        /// Те же числа — в lamps() (make_props.py) и shade_*() (make_textures.py).</summary>
        public static readonly float[] LampX = { 2.75f, 8.25f, 13.75f, 19.25f }, LampZ = { 4.6f, 8.6f };

        public struct RackDef
        {
            public float X0;
            public float Z;
            public string Label;
            public int Level; // с какой ступени помещения стоит (premises), 0 — всегда
            public RackDef(float x0, float z, string label, int level = 0) { X0 = x0; Z = z; Label = label; Level = level; }
        }

        // Ступени помещения — порядок строк таблицы premises (0 — как есть).
        public const int RepairLevel = 1, RackLevel = 2, WindowLevel = 3, StorageLevel = 4, HallLevel = 5;

        public static readonly RackDef[] Racks =
        {
            new RackDef(6.5f, 3.0f, "А"),
            new RackDef(6.5f, 6.0f, "Б"),
            new RackDef(6.5f, 9.0f, "В"),
            new RackDef(6.5f, 12.15f, "Г", RackLevel),
            new RackDef(7.8f, -2.7f, "Д", StorageLevel),
            new RackDef(7.8f, -5.2f, "Е", StorageLevel),
        };

        public const float RackLength = 6f;
        public const float RackDepth = 0.7f;
        public const int CellsPerRack = 8;
        /// <summary>Делитель CellsPerRack: стойки между секциями должны стоять между ячейками, а не внутри. То же число — в rack() (make_props.py).</summary>
        public const int RackSections = 2;
        public const float CellWidth = RackLength / CellsPerRack;
        /// <summary>Верх второй полки стеллажа (rack() в Tools/art/make_props.py) — на ней стоят коробки.</summary>
        public const float ShelfBoardY = 0.97f;
        public const float ShelfCellHeight = 0.64f; // до низа следующей полки
        public const float RackHeight = 2.44f;
        /// <summary>Верх третьей полки: там лежит упаковка, коробок с заказами не бывает.</summary>
        public const float SupplyBoardY = 1.7f;
        public static readonly Vector3 BoxSize = new Vector3(0.4f, 0.3f, 0.4f);

        public const float DockX = 0.5f, DockZ = 2.0f, DockW = 3.8f, DockD = 6.0f;
        public const float DoorZ0 = 3.0f, DoorZ1 = 6.0f;
        public const float SmokeDoorX = 1.4f, SmokeDoorZ = 0f;
        /// <summary>Туалет — отдельная комнатка за задней стеной (Z от −ToiletD до 0).</summary>
        public const float ToiletX0 = 2.6f, ToiletX1 = 5.2f, ToiletD = 2.4f, ToiletDoorX0 = 3.4f, ToiletDoorX1 = 4.4f;
        /// <summary>Где сидит игрок: спиной к задней стене, лицом к двери с постером.</summary>
        public static Vector3 ToiletSeat => new Vector3((ToiletX0 + ToiletX1) / 2f, 0f, -ToiletD + 0.55f);
        public const float ToiletEyeHeight = 1.2f;
        /// <summary>Склад за задней стеной (Z от −StorageD до 0) и проём в него.</summary>
        public const float StorageX0 = 5.6f, StorageX1 = 15.6f, StorageD = 6.3f, StorageDoorX0 = 7.3f, StorageDoorX1 = 9.3f;
        public const float AnnexHeight = 2.8f;
        /// <summary>Второй зал для клиентов: за той же стеной, но по их сторону стойки.</summary>
        public const float HallX0 = 16.8f, HallX1 = 22f, HallD = 5.6f, HallDoorX0 = 18.1f, HallDoorX1 = 20.7f;
        public const float HallAisleX = (HallDoorX0 + HallDoorX1) / 2f;
        public static readonly float[] BenchZ = { -1.9f, -3.2f };
        public const float BenchOffsetX = 1.55f; // от прохода до середины скамейки
        public const float ReturnsX = 0.8f, ReturnsZ = 11.0f, ReturnsW = 2.2f, ReturnsD = 1.1f;
        public const float CounterX = 16.0f, CounterZ = 2.0f, CounterW = 0.6f, CounterD = 9.0f;
        /// <summary>Третье окно открывается со ступени WindowLevel.</summary>
        public static readonly float[] WindowZ = { 4.5f, 8.5f, 2.75f };
        public const float EntranceZ0 = 5.2f, EntranceZ1 = 7.8f;
        public const float FittingX = 18.8f, FittingZ = 10.6f, FittingW = 2.4f, FittingD = 1.9f;
        /// <summary>Окно на улицу рядом с диваном: по Z и по высоте.</summary>
        public const float ShopWindowZ0 = 1.0f, ShopWindowZ1 = 3.9f, ShopWindowY0 = 1.15f, ShopWindowY1 = 2.4f;
        /// <summary>Ещё два окна той же высоты: на улицу за примерочной и во двор у стола возвратов.</summary>
        public const float SideWindowZ0 = 10.5f, SideWindowZ1 = 12.5f, YardWindowZ0 = 8.5f, YardWindowZ1 = 10.1f;
        /// <summary>По этой линии клиенты идут вдоль дома. Концы — внутри подземных переходов (underpass в make_props.py):
        /// вход, метр темноты, а за ней их создают и убирают, поэтому из зала этого не видно ни под каким углом.</summary>
        public const float SidewalkX = 24f, UnderpassZ0 = -5f, UnderpassZ1 = 17.5f, UnderpassDepth = 1.8f;
        public const float CounterTopY = 1.11f;

        public static readonly Vector3 PlayerSpawn = new Vector3(13f, 0f, 11.5f);
        /// <summary>Откуда начинает каждый из четверых: остальные за спиной у первого, вид никому не загораживают.</summary>
        public static readonly Vector3[] CrewSpawns = { PlayerSpawn, new Vector3(14.2f, 0f, 11.7f), new Vector3(13.9f, 0f, 10.4f), new Vector3(15.4f, 0f, 11.8f) };

        public const float PlayerSpawnYaw = 245f; // видно стеллажи и приёмку — первое, куда надо идти

        /// <summary>Точка сразу за дверью клиентов: через неё идут все маршруты в зал и из зала,
        /// чтобы не срезать путь сквозь стену.</summary>
        /// <summary>Коврик у входа: первая лужа грязнульки. Сюда же смотрит SceneBuilder.</summary>
        public static Vector3 DoormatCenter => new Vector3(RoomWidth - 1f, 0f, (EntranceZ0 + EntranceZ1) / 2f);
        /// <summary>Ведро со шваброй: в зале, справа от входа.</summary>
        public static readonly Vector3 MopBucket = new Vector3(21.45f, 0f, 10.3f);
        public static Vector3 DoorWaypoint => new Vector3(RoomWidth - 0.7f, 0f, (EntranceZ0 + EntranceZ1) / 2f);

        /// <summary>Тротуар напротив входа: здесь клиенты сворачивают к двери и от неё.</summary>
        public static Vector3 DoorFront => new Vector3(SidewalkX, 0f, (EntranceZ0 + EntranceZ1) / 2f);

        public static Vector3 StreetEnd => new Vector3(SidewalkX, 0f, Random.value < 0.5f ? UnderpassZ0 - UnderpassDepth : UnderpassZ1 + UnderpassDepth);

        /// <summary>MVP: queuePos(i) — сетка мест в очереди перед стойкой (3 в ряд).</summary>
        public static Vector3 QueueSlot(int index)
        {
            float x = 18.2f + (index % 3) * 1.15f;
            float z = 2.4f + Mathf.Floor(index / 3f) * 1.1f;
            return new Vector3(x, 0f, z);
        }

        public const int HallSeats = 8;

        /// <summary>Место на скамейке второго зала: по двое на скамейку, ближний ряд первым.</summary>
        public static Vector3 HallSeat(int index)
        {
            float side = index % 2 == 0 ? -1f : 1f;
            float x = HallAisleX + side * (BenchOffsetX + (index / 2 % 2 == 0 ? -0.35f : 0.35f));
            return new Vector3(x, 0f, BenchZ[index / 4 % BenchZ.Length]);
        }

        /// <summary>Куда идти сейчас, чтобы попасть в target: во второй зал и обратно — только через проём, проход
        /// и вдоль ряда перед скамейкой, а не сквозь неё.</summary>
        public static Vector3 HallRoute(Vector3 from, Vector3 target)
        {
            const float near = 0.1f, mouth = 0.4f;
            bool inside = from.z < 0f, goingIn = target.z < 0f;
            if (!inside && !goingIn) return target;
            if (AtHallSeat(from, target)) return target; // у своего места — осталось сесть

            float lane = target.z - LegRoom;
            if (inside && goingIn && Mathf.Abs(from.z - lane) < near) return new Vector3(target.x, 0f, lane);
            if (Mathf.Abs(from.x - HallAisleX) <= near) return new Vector3(HallAisleX, 0f, goingIn ? lane : mouth);
            if (!inside) return new Vector3(HallAisleX, 0f, mouth);
            // Встал со скамейки: шаг вперёд, потом вдоль ряда к проходу.
            foreach (float row in BenchZ)
                if (from.z > row - LegRoom + near && from.z < row + near) return new Vector3(from.x, 0f, row - LegRoom);
            return new Vector3(HallAisleX, 0f, from.z);
        }

        private const float LegRoom = 0.55f;

        /// <summary>Стоит перед своим местом во втором зале (или уже сидит на нём).</summary>
        public static bool AtHallSeat(Vector3 from, Vector3 seat) => from.z < 0f && seat.z < 0f
            && Mathf.Abs(from.x - seat.x) < 0.1f && Mathf.Abs(from.z - seat.z) < LegRoom + 0.1f;

        public static Vector3 FittingStandPosition => new Vector3(FittingX + FittingW / 2f, 0f, FittingZ + 0.8f);
    }
}
