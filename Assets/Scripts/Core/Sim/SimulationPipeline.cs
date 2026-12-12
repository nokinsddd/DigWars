using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Фиксированный конвейер систем: порядок регистрации = порядок выполнения.
    /// Системы добавляются только до первого тика.
    /// </summary>
    public sealed class SimulationPipeline
    {
        private readonly World _world;
        private ISimSystem[] _systems;
        private int _systemCount;

        public World World
        {
            get { return _world; }
        }

        public int SystemCount
        {
            get { return _systemCount; }
        }

        public SimulationPipeline(World world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _systems = new ISimSystem[8];
        }

        public void AddSystem(ISimSystem system)
        {
            if (system == null)
            {
                throw new ArgumentNullException(nameof(system));
            }

            if (_world.Tick > 0)
            {
                throw new InvalidOperationException(
                    "Systems must be registered before the first simulation tick.");
            }

            if (_systemCount == _systems.Length)
            {
                Array.Resize(ref _systems, _systems.Length * 2);
            }

            _systems[_systemCount] = system;
            _systemCount++;
        }

        public void Tick()
        {
            _world.AdvanceTick();

            for (int i = 0; i < _systemCount; i++)
            {
                _systems[i].Tick(_world);
            }
        }
    }
}
