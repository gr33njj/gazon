using Gazon.Core;
using UnityEngine;

namespace Gazon.World
{
    /// <summary>
    /// Расширение ПВЗ: все пристройки собраны в сцене заранее (SceneBuilder), здесь открываются купленные.
    /// Ступени — таблица premises, покупка — GameManager.BuyPremises, открытие — утром следующей смены.
    /// </summary>
    public class PremisesController : MonoBehaviour
    {
        public static PremisesController Instance { get; private set; }

        [SerializeField] private PremisesPart[] parts;

        private void Awake()
        {
            Instance = this;
            Apply(SaveSystem.Load()?.premisesBuilt ?? 0); // в меню за спиной — своё помещение, а не чужое
        }

        /// <param name="thirdWindow">Открыть третье окно, даже если до него ещё не доросли.</param>
        public void Apply(int level, bool thirdWindow = false)
        {
            foreach (var part in parts) part.Apply(thirdWindow && part.IsWindow ? Mathf.Max(level, RoomLayout.WindowLevel) : level);
        }
    }
}
