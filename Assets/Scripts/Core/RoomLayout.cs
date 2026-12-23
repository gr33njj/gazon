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

        public struct RackDef
        {
            public float X0;
            public float Z;
            public string Label;
            public RackDef(float x0, float z, string label) { X0 = x0; Z = z; Label = label; }
        }

        public static readonly RackDef[] Racks =
        {
            new RackDef(6.5f, 3.0f, "А"),
            new RackDef(6.5f, 6.0f, "Б"),
            new RackDef(6.5f, 9.0f, "В"),
        };

        public const float RackLength = 6f;
        public const float RackDepth = 0.7f;
        public const int CellsPerRack = 8;
        public const float CellWidth = RackLength / CellsPerRack;
        /// <summary>Верх второй полки WarehouseShelving.obj при родной высоте 2.44 м — на ней стоят коробки.</summary>
        public const float ShelfBoardY = 0.97f;
        public const float ShelfCellHeight = 0.64f; // до низа следующей полки
        public const float RackHeight = 2.44f;
        public static readonly Vector3 BoxSize = new Vector3(0.4f, 0.3f, 0.4f);

        public const float DockX = 0.5f, DockZ = 2.0f, DockW = 3.8f, DockD = 6.0f;
        public const float DoorZ0 = 3.0f, DoorZ1 = 6.0f;
        public const float SmokeDoorX = 1.4f, SmokeDoorZ = 0f;
        /// <summary>Туалет — отдельная комнатка за задней стеной (Z от −ToiletD до 0).</summary>
        public const float ToiletX0 = 2.6f, ToiletX1 = 5.2f, ToiletD = 2.4f, ToiletDoorX0 = 3.4f, ToiletDoorX1 = 4.4f;
        /// <summary>Где сидит игрок: спиной к задней стене, лицом к двери с постером.</summary>
        public static Vector3 ToiletSeat => new Vector3((ToiletX0 + ToiletX1) / 2f, 0f, -ToiletD + 0.55f);
        public const float ToiletEyeHeight = 1.2f;
        public const float ReturnsX = 0.8f, ReturnsZ = 11.0f, ReturnsW = 2.2f, ReturnsD = 1.1f;
        public const float CounterX = 16.0f, CounterZ = 2.0f, CounterW = 0.6f, CounterD = 9.0f;
        public static readonly float[] WindowZ = { 4.5f, 8.5f };
        public const float EntranceZ0 = 5.2f, EntranceZ1 = 7.8f;
        public const float FittingX = 18.8f, FittingZ = 10.6f, FittingW = 2.4f, FittingD = 1.9f;
        public const float EnterX = 23.5f, ExitX = 24.5f;
        public const float CounterTopY = 1.11f;

        public static readonly Vector3 PlayerSpawn = new Vector3(13f, 0f, 11.5f);

        public const float PlayerSpawnYaw = 245f; // видно стеллажи и приёмку — первое, куда надо идти

        /// <summary>Точка сразу за дверью клиентов: через неё идут все маршруты в зал и из зала,
        /// чтобы не срезать путь сквозь стену.</summary>
        public static Vector3 DoorWaypoint => new Vector3(RoomWidth - 0.7f, 0f, (EntranceZ0 + EntranceZ1) / 2f);

        /// <summary>MVP: queuePos(i) — сетка мест в очереди перед стойкой (3 в ряд).</summary>
        public static Vector3 QueueSlot(int index)
        {
            float x = 18.2f + (index % 3) * 1.15f;
            float z = 2.4f + Mathf.Floor(index / 3f) * 1.1f;
            return new Vector3(x, 0f, z);
        }

        public static Vector3 FittingStandPosition => new Vector3(FittingX + FittingW / 2f, 0f, FittingZ + 0.8f);
    }
}
