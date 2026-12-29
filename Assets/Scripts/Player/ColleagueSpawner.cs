using Gazon.Net;
using UnityEngine;

namespace Gazon.Player
{
    /// <summary>Тела напарников, по порядку characters. Ссылки проставляет SceneBuilder.</summary>
    public class ColleagueSpawner : MonoBehaviour
    {
        [SerializeField] private Colleague[] prefabs;

        private static ColleagueSpawner instance;

        private void Awake() => instance = this;

        /// <summary>null — сцена собрана до мультиплеера, напарника не будет видно.</summary>
        public static Colleague Spawn(int character, CrewPose pose)
        {
            if (instance == null)
            {
                Debug.LogError("В сцене нет напарников: Gazon → Пересобрать и сохранить сцену игры.");
                return null;
            }
            var colleague = Instantiate(instance.prefabs[character], pose.position, Quaternion.Euler(0f, pose.yaw, 0f));
            colleague.Name = Coop.NameOf(character);
            return colleague;
        }
    }
}
