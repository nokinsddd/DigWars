using PvpRts.Core.Sim;
using UnityEngine;

namespace PvpRts.Game.Data
{
    /// ScriptableObject-определение здания.
    [CreateAssetMenu(menuName = "PvpRts/Building Definition", fileName = "SO_Building")]
    public sealed class BuildingDefinitionAsset : ScriptableObject
    {
        [SerializeField] private string _id = "building.dwarf_main_base";
        [SerializeField] private BuildingType _type = BuildingType.MainBase;
        [SerializeField] private float _maxHealth = 2000f;
        [SerializeField] private bool _isResourceDropOff;
        [SerializeField] private int _bufferCapacity;
        [SerializeField] private float _conversionPerSecond;
        [SerializeField] private int _goldCost;
        [SerializeField] private int _metalCost;
        [SerializeField] private float _buildSeconds;
        [SerializeField] private int _energyProduction;
        [SerializeField] private int _energyConsumption;
        [SerializeField] private float _sightRadiusCells = 5f;
        [SerializeField] private float _auraRadiusCells;
        [SerializeField] private float _auraRefinerySpeedBonus;
        [SerializeField] private int[] _footprintDirections = new int[0];

        public string Id
        {
            get { return _id; }
        }

        public BuildingDefinition ToDefinition()
        {
            return new BuildingDefinition(
                _id,
                _type,
                _maxHealth,
                _isResourceDropOff,
                _bufferCapacity,
                _conversionPerSecond,
                _goldCost,
                _metalCost,
                _buildSeconds,
                _energyProduction,
                _energyConsumption,
                _sightRadiusCells,
                _auraRadiusCells,
                _auraRefinerySpeedBonus,
                _footprintDirections);
        }
    }
}
