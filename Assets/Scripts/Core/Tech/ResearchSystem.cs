using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;

namespace PvpRts.Core.Tech
{
    /// <summary>
    /// Исследования игрока: одна технология за раз, проверка Science Center,
    /// prerequisites и стоимости. По завершении эффекты применяются к модификаторам игрока.
    /// </summary>
    public sealed class ResearchSystem : ISimSystem
    {
        public const int PlayerCapacity = 4;

        private readonly TechCatalog _techs;
        private readonly BuildingDefinitionCatalog _buildings;
        private readonly bool[] _researched;
        private readonly int[] _currentTech;
        private readonly float[] _progress;

        public TechCatalog Catalog
        {
            get { return _techs; }
        }

        public ResearchSystem(
            TechCatalog techs,
            BuildingDefinitionCatalog buildings)
        {
            _techs = techs ?? throw new ArgumentNullException(nameof(techs));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));

            _researched = new bool[PlayerCapacity * _techs.Count];
            _currentTech = new int[PlayerCapacity];
            _progress = new float[PlayerCapacity];
            for (int i = 0; i < _currentTech.Length; i++)
            {
                _currentTech[i] = -1;
            }
        }

        public bool TryStartResearch(World world, int player, int techIndex)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!CanStartResearch(world, player, techIndex))
            {
                return false;
            }

            TechDefinition definition = _techs.Get(techIndex);
            if (world.GetResource(player, ResourceType.Gold) < definition.GoldCost
                || world.GetResource(player, ResourceType.Metal) < definition.MetalCost)
            {
                return false;
            }

            if (definition.GoldCost > 0)
            {
                world.TrySpendResource(player, ResourceType.Gold, definition.GoldCost);
            }

            if (definition.MetalCost > 0)
            {
                world.TrySpendResource(player, ResourceType.Metal, definition.MetalCost);
            }

            _currentTech[player] = techIndex;
            _progress[player] = 0f;
            return true;
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            for (int player = 0; player < PlayerCapacity; player++)
            {
                int techIndex = _currentTech[player];
                if (techIndex < 0)
                {
                    continue;
                }

                TechDefinition definition = _techs.Get(techIndex);
                _progress[player] += SimulationTime.TickSeconds
                    / definition.ResearchSeconds;
                if (_progress[player] < 1f)
                {
                    continue;
                }

                _researched[player * _techs.Count + techIndex] = true;
                _currentTech[player] = -1;
                _progress[player] = 0f;
                ApplyEffects(world, player, definition);
            }
        }

        public bool CanStartResearch(World world, int player, int techIndex)
        {
            ValidatePlayer(player);
            if ((uint)techIndex >= (uint)_techs.Count)
            {
                return false;
            }

            if (IsResearched(player, techIndex)
                || _currentTech[player] >= 0
                || !HasScienceCenter(world, player)
                || !ArePrerequisitesResearched(player, techIndex))
            {
                return false;
            }

            return true;
        }

        public bool IsResearched(int player, int techIndex)
        {
            ValidatePlayer(player);
            if ((uint)techIndex >= (uint)_techs.Count)
            {
                return false;
            }

            return _researched[player * _techs.Count + techIndex];
        }

        public bool ArePrerequisitesResearched(int player, int techIndex)
        {
            ValidatePlayer(player);
            if ((uint)techIndex >= (uint)_techs.Count)
            {
                return false;
            }

            TechDefinition definition = _techs.Get(techIndex);
            for (int i = 0; i < definition.Prerequisites.Length; i++)
            {
                if (!IsResearched(player, definition.Prerequisites[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public int GetCurrentTechIndex(int player)
        {
            ValidatePlayer(player);
            return _currentTech[player];
        }

        public float GetProgress(int player)
        {
            ValidatePlayer(player);
            return _currentTech[player] >= 0 ? _progress[player] : 0f;
        }

        public bool HasScienceCenter(World world, int player)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (!building.IsAlive
                    || !building.IsConstructed
                    || building.OwnerPlayer != player)
                {
                    continue;
                }

                if (_buildings.Get(building.DefinitionIndex).Type
                    == BuildingType.ScienceCenter)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ApplyEffects(
            World world,
            int player,
            TechDefinition definition)
        {
            for (int i = 0; i < definition.Effects.Length; i++)
            {
                TechEffect effect = definition.Effects[i];
                world.Modifiers.Apply(player, effect.Type, effect.Value);
            }
        }

        private static void ValidatePlayer(int player)
        {
            if (player < 0 || player >= PlayerCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }
        }
    }
}
