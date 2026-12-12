using PvpRts.Core.Economy;
using UnityEngine;

namespace PvpRts.Game.Data
{
    /// <summary>
    /// Экономические числа, которые не относятся к конкретному юниту или зданию.
    /// </summary>
    [CreateAssetMenu(menuName = "PvpRts/Economy Settings", fileName = "SO_Economy")]
    public sealed class EconomySettingsAsset : ScriptableObject
    {
        [SerializeField] private int _goldPerVeinCell = 10;
        [SerializeField] private int _metalPerVeinCell = 10;

        public ResourceYield ToResourceYield()
        {
            return new ResourceYield(_goldPerVeinCell, _metalPerVeinCell);
        }
    }
}
