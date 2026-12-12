using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Фиксированный шаг симуляции. Не знает о Unity: дельта приходит снаружи.
    /// Ограничивает догоняющие тики, чтобы кадровый провал не вызывал спираль смерти.
    /// </summary>
    public sealed class GameLoop
    {
        private readonly SimulationPipeline _pipeline;
        private readonly float _tickSeconds;
        private readonly int _maxTicksPerFrame;
        private float _accumulator;

        public SimulationPipeline Pipeline
        {
            get { return _pipeline; }
        }

        public float TickSeconds
        {
            get { return _tickSeconds; }
        }

        public GameLoop(
            SimulationPipeline pipeline,
            float tickSeconds = SimulationTime.TickSeconds,
            int maxTicksPerFrame = 8)
        {
            if (tickSeconds <= 0f
                || float.IsNaN(tickSeconds)
                || float.IsInfinity(tickSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(tickSeconds));
            }

            if (maxTicksPerFrame <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTicksPerFrame));
            }

            _pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
            _tickSeconds = tickSeconds;
            _maxTicksPerFrame = maxTicksPerFrame;
        }

        public int Advance(float deltaSeconds)
        {
            if (deltaSeconds < 0f
                || float.IsNaN(deltaSeconds)
                || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            }

            _accumulator += deltaSeconds;
            int ticks = 0;

            while (_accumulator >= _tickSeconds && ticks < _maxTicksPerFrame)
            {
                _pipeline.Tick();
                _accumulator -= _tickSeconds;
                ticks++;
            }

            if (ticks == _maxTicksPerFrame && _accumulator >= _tickSeconds)
            {
                _accumulator = 0f;
            }

            return ticks;
        }
    }
}
