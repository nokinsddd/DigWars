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
        [SerializeField] private float _goldPerSecond = 5f;
        [SerializeField] private float _metalPerSecond = 10f;
        [SerializeField] private float _earthDamagePerSecond = 100f;

        public MiningRates ToMiningRates()
        {
            return new MiningRates(
                _goldPerSecond,
                _metalPerSecond,
                _earthDamagePerSecond);
        }
    }
}
