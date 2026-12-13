using PvpRts.Core.Sim;
using UnityEngine;

namespace PvpRts.Game.Data
{
    /// <summary>
    /// ScriptableObject-определение юнита. Числа баланса живут в ассете,
    /// Core получает неизменяемый UnitDefinition.
    /// </summary>
    [CreateAssetMenu(menuName = "PvpRts/Unit Definition", fileName = "SO_Unit")]
    public sealed class UnitDefinitionAsset : ScriptableObject
    {
        [SerializeField] private string _id = "unit.dwarf_miner";
        [SerializeField] private UnitType _type = UnitType.Worker;
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private float _moveSpeedCellsPerSecond = 2.5f;
        [SerializeField] private float _radiusCells = 0.5f;
        [SerializeField] private int _cargoCapacity = 30;
        [SerializeField] private float _digSeconds = 1.2f;
        [SerializeField] private int _goldCost = 50;
        [SerializeField] private int _metalCost;
        [SerializeField] private float _productionSeconds = 6f;
        [SerializeField] private float _buildPower = 1f;
        [SerializeField] private int _attackDamage;
        [SerializeField] private int _attackRangeCells;
        [SerializeField] private float _attackCooldownSeconds;
        [SerializeField] private float _sightRadiusCells = 4f;

        public string Id
        {
            get { return _id; }
        }

        public UnitDefinition ToDefinition()
        {
            return new UnitDefinition(
                _id,
                _type,
                _maxHealth,
                _moveSpeedCellsPerSecond,
                _radiusCells,
                _cargoCapacity,
                _digSeconds,
                _goldCost,
                _metalCost,
                _productionSeconds,
                _buildPower,
                _attackDamage,
                _attackRangeCells,
                _attackCooldownSeconds,
                _sightRadiusCells);
        }
    }
}
