using System;
using System.Collections.Generic;

namespace PvpRts.Core.Tech
{
    /// <summary>
    /// Каталог технологий. Индексы стабильны в пределах запуска и используются
    /// в состоянии исследований и сети вместо строковых id.
    /// </summary>
    public sealed class TechCatalog
    {
        private readonly TechDefinition[] _definitions;
        private readonly Dictionary<string, int> _indexById;

        public int Count
        {
            get { return _definitions.Length; }
        }

        public TechCatalog(IEnumerable<TechDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            var list = new List<TechDefinition>();
            foreach (TechDefinition definition in definitions)
            {
                if (definition == null)
                {
                    throw new ArgumentException(
                        "Tech definition must not be null.",
                        nameof(definitions));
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
                        $"Duplicate tech id '{id}'.",
                        nameof(definitions));
                }

                _indexById.Add(id, i);
            }

            ValidatePrerequisites();
            ValidateNoCycles();
        }

        public TechDefinition Get(int index)
        {
            if ((uint)index >= (uint)_definitions.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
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

        public bool TryGet(string id, out TechDefinition definition)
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

        private void ValidatePrerequisites()
        {
            for (int i = 0; i < _definitions.Length; i++)
            {
                int[] prerequisites = _definitions[i].Prerequisites;
                for (int j = 0; j < prerequisites.Length; j++)
                {
                    int prerequisite = prerequisites[j];
                    if ((uint)prerequisite >= (uint)_definitions.Length)
                    {
                        throw new ArgumentException(
                            $"Tech '{_definitions[i].Id}' has an unknown prerequisite index {prerequisite}.");
                    }

                    if (prerequisite == i)
                    {
                        throw new ArgumentException(
                            $"Tech '{_definitions[i].Id}' cannot require itself.");
                    }
                }
            }
        }

        private void ValidateNoCycles()
        {
            var state = new byte[_definitions.Length];
            for (int i = 0; i < _definitions.Length; i++)
            {
                Visit(i, state);
            }
        }

        private void Visit(int index, byte[] state)
        {
            if (state[index] == 1)
            {
                throw new ArgumentException(
                    $"Tech prerequisite cycle at '{_definitions[index].Id}'.");
            }

            if (state[index] == 2)
            {
                return;
            }

            state[index] = 1;
            int[] prerequisites = _definitions[index].Prerequisites;
            for (int i = 0; i < prerequisites.Length; i++)
            {
                Visit(prerequisites[i], state);
            }

            state[index] = 2;
        }
    }
}
