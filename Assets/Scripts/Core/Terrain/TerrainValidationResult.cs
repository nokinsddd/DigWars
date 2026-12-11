using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    public sealed class TerrainValidationResult
    {
        private readonly List<string> _errors = new List<string>();

        public IReadOnlyList<string> Errors
        {
            get { return _errors; }
        }

        public bool IsValid
        {
            get { return _errors.Count == 0; }
        }

        public void Add(string error)
        {
            if (!string.IsNullOrEmpty(error))
            {
                _errors.Add(error);
            }
        }

        public override string ToString()
        {
            return IsValid
                ? "Terrain validation passed."
                : string.Join(Environment.NewLine, _errors);
        }
    }
}
