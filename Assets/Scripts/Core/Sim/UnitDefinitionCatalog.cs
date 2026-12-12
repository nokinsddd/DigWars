using System;
using System.Collections.Generic;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Каталог определений юнитов. Индекс в каталоге стабилен в пределах запуска
    /// и используется в UnitState; сетевой слой позже маппит его на стабильный id.
    /// </summary>
    public sealed class UnitDefinitionCatalog
    {
        private readonly UnitDefinition[] _definitions;
        private readonly Dictionary<string, int> _indexById;

        public int Count
        {
            get { return _definitions.Length; }
        }

        public UnitDefinitionCatalog(IEnumerable<UnitDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            var list = new List<UnitDefinition>();
            foreach (UnitDefinition definition in definitions)
            {
                if (definition == null)
                {
                    throw new ArgumentException("Unit definition must not be null.", nameof(definitions));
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
                        $"Duplicate unit definition id '{id}'.",
                        nameof(definitions));
                }

                _indexById.Add(id, i);
            }
        }

        public UnitDefinition Get(int index)
        {
            if ((uint)index >= (uint)_definitions.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _definitions[index];
        }

        public UnitDefinition Get(string id)
        {
            int index = IndexOf(id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Unit definition '{id}' was not found.");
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

        public bool TryGet(string id, out UnitDefinition definition)
        {
            int index = IndexOf(id);
            if (index < 0)
            {
                definition = null;
                return false;
            }

            definition = _definitions[index];
            return true;
        }
    }
}
