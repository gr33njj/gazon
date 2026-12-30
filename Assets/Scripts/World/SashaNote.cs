using Gazon.Core;
using Gazon.Interaction;
using Gazon.Net;
using Gazon.Player;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>Записка Саши: торчит с нижней полки стеллажа в зале. Прочитать можно с пустыми руками.</summary>
    public class SashaNote : MonoBehaviour, IInteractable
    {
        private const int HallRacks = 3; // А, Б, В: стоят с первого дня
        private const float Y = 0.36f;   // нижний настил — 0,25
        private const float Tilt = 40f;  // лицом вверх: смотрят на неё с высоты роста

        private static SashaNote instance;

        public static bool Exists => instance != null;
        public static Vector3 Position => instance != null ? instance.transform.position : Vector3.zero;

        /// <summary>Гость: записка там же, где у хоста.</summary>
        public static void Follow(bool exists, Vector3 at)
        {
            if (!exists) Remove();
            else if (instance == null) PlaceAt(at);
        }

        public static void Place()
        {
            if (instance != null) return;
            var rack = RoomLayout.Racks[Random.Range(0, HallRacks)];
            int cell = Random.Range(0, RoomLayout.CellsPerRack);
            // С торца полки, лицом в проход.
            PlaceAt(new Vector3(rack.X0 + RoomLayout.CellWidth * (cell + 0.5f), Y, rack.Z - 0.05f));
        }

        private static void PlaceAt(Vector3 at)
        {
            var note = new GameObject("SashaNote");
            note.transform.position = at;
            note.transform.rotation = Quaternion.Euler(Tilt, 0f, 0f);
            var collider = note.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = new Vector3(0.45f, 0.4f, 0.2f);

            Part(note.transform, Vector3.zero, new Vector3(0.3f, 0.22f, 0.004f), new Color(1f, 0.93f, 0.55f));
            for (int i = 0; i < 4; i++)
                Part(note.transform, new Vector3(i == 3 ? -0.045f : 0f, 0.045f - i * 0.036f, -0.003f),
                    new Vector3(i == 3 ? 0.14f : 0.23f, 0.008f, 0.002f), new Color(0.2f, 0.25f, 0.5f));
            Part(note.transform, new Vector3(0f, 0.1f, -0.004f), new Vector3(0.09f, 0.035f, 0.004f), new Color(0.82f, 0.68f, 0.45f)); // скотч
            instance = note.AddComponent<SashaNote>();
        }

        public static void Remove()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        private static void Part(Transform note, Vector3 at, Vector3 size, Color color)
        {
            var part = RuntimeProps.Create(PrimitiveType.Cube, "Part", color);
            part.transform.SetParent(note, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
        }

        /// <summary>Луч стеллажу не помеха, поэтому из соседнего прохода записку было бы «видно» сквозь полки.</summary>
        public string GetPrompt(PlayerInteraction player) =>
            player.CarriedBox == null && player.transform.position.z < transform.position.z ? "Прочитать записку Саши" : string.Empty;

        public void Interact(PlayerInteraction player)
        {
            if (Coop.IsGuest) Errand.Ask(Errand.Verb.Note);
            else Read();
        }

        public static void Read()
        {
            if (instance == null) return;
            Remove();
            Sfx.Play(Sound.Click);
            GameManager.Instance.Events.ReadNote();
        }
    }
}
