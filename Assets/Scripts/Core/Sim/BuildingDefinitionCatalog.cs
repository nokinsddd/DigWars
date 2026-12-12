using System;
using System.Collections.Generic;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Каталог определений зданий. Индекс стабилен в пределах запуска.
    /// </summary>
    public sealed class BuildingDefinitionCatalog
    {
        private readonly BuildingDefinition[] _definitions;
        private readonly Dictionary<string, int> _indexById;

        public int Count
        {
            get { return _definitions.Length; }
        }

        public BuildingDefinitionCatalog(IEnumerable<BuildingDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            var list = new List<BuildingDefinition>();
            foreach (BuildingDefinition definition in definitions)
            {
                if (definition == null)
                {
                    throw new ArgumentException("Building definition must not be null.", nameof(definitions));
                }

                list.Add(definition);
            }

            _definitions = list.ToArray();
            _indexById = new Dictionary<string, int>(
                _definitions.Length,
                StringComparer.Ordinal);

            for (int i = 0; i < _definitions.Length; i++)
            {
                string id = _definitions[i].Id;
                if (_indexById.ContainsKey(id))
                {
                    throw new ArgumentException(
                        $"Duplicate building definition id '{id}'.",
                        nameof(definitions));
                }

                _indexById.Add(id, i);
            }
        }

        public BuildingDefinition Get(int index)
        {
            if ((uint)index >= (uint)_definitions.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _definitions[index];
        }

        public BuildingDefinition Get(string id)
        {
            int index = IndexOf(id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Building definition '{id}' was not found.");
            }

            return _definitions[index];
        }

        public int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return -1;
            }

            return _indexById.TryGetValue(id, out int index) ? index : -1;
        }
    }
}
