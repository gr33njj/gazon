using UnityEngine;

namespace Gazon.World
{
    /// <summary>Кусок помещения, который виден только на части ступеней ремонта (новая комната или стена на её месте).</summary>
    public class PremisesPart : MonoBehaviour
    {
        [SerializeField] private int fromLevel;
        [SerializeField] private int untilLevel = 99; // с этой ступени уже убран

        public void Apply(int level) => gameObject.SetActive(level >= fromLevel && level < untilLevel);
    }
}
