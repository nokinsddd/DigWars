using PvpRts.Core.Economy;
using UnityEngine;

namespace PvpRts.Game.Data
{
    /// Экономические числа, которые не относятся к конкретному юниту или зданию.
    [CreateAssetMenu(menuName = "PvpRts/Economy Settings", fileName = "SO_Economy")]
    public sealed class EconomySettingsAsset : ScriptableObject
    {
        [SerializeField] private float _goldPerSecond = 4f;
        [SerializeField] private float _metalPerSecond = 7f;
        [SerializeField] private float _earthDamagePerSecond = 100f;
        [SerializeField] private int _startingGold = 150;
        [SerializeField] private int _startingMetal = 240;

        public int StartingGold
        {
            get { return _startingGold; }
        }

        public int StartingMetal
        {
            get { return _startingMetal; }
        }

        public MiningRates ToMiningRates()
        {
            return new MiningRates(
                _goldPerSecond,
                _metalPerSecond,
                _earthDamagePerSecond);
        }
    }
}
