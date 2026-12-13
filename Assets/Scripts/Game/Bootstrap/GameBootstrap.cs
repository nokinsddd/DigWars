using PvpRts.Core.Sim;
using UnityEngine;

namespace PvpRts.Game.Bootstrap
{
    /// Композиционный корень игровой сцены: создаёт World, собирает системы
    /// и прогоняет фиксированный тик 20 Гц.
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int MaxTicksPerFrame = 8;

        [SerializeField] private int _entityCapacity = 1024;
        [SerializeField] private int _eventCapacity = 512;
        [SerializeField] private int _commandCapacity = 256;
        [SerializeField] private float _tickSeconds = 0.05f;

        private World _world;
        private GameLoop _loop;
        private SimCommandQueue _commands;
        private bool _paused;

        public World World
        {
            get { return _world; }
        }

        public SimulationPipeline Pipeline
        {
            get { return _loop != null ? _loop.Pipeline : null; }
        }

        public SimEventQueue Events
        {
            get { return _world != null ? _world.Events : null; }
        }

        public SimCommandQueue Commands
        {
            get { return _commands; }
        }

        public bool IsPaused
        {
            get { return _paused; }
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
        }

        private void Awake()
        {
            if (_tickSeconds <= 0f)
            {
                Debug.LogError("GameBootstrap: tick interval must be positive.", this);
                enabled = false;
                return;
            }

            if (_entityCapacity <= 0 || _eventCapacity <= 0 || _commandCapacity <= 0)
            {
                Debug.LogError("GameBootstrap: capacities must be positive.", this);
                enabled = false;
                return;
            }

            Initialize();
        }

        private void Update()
        {
            if (_paused
                || _loop == null
                || _world == null
                || _world.IsMatchOver)
            {
                return;
            }

            _loop.Advance(Time.deltaTime);
        }

        public void Initialize()
        {
            if (_world != null)
            {
                return;
            }

            _world = new World(_entityCapacity, _eventCapacity);
            _commands = new SimCommandQueue(_commandCapacity);
            var pipeline = new SimulationPipeline(_world);
            RegisterSystems(pipeline);
            _loop = new GameLoop(pipeline, _tickSeconds, MaxTicksPerFrame);
        }

        private void RegisterSystems(SimulationPipeline pipeline)
        {
            pipeline.AddSystem(new UnitCommandSystem(_commands));

            // Следующие системы добавляются по мере появления геймплея:
            // движение, копание, экономика, производство, бой, AI.
        }
    }
}
