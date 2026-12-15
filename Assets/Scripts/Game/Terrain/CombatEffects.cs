using System;
using PvpRts.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PvpRts.Game.Terrain
{
    /// Пул боевых эффектов: вспышки выстрелов, трассеры, искры ближнего боя и взрывы.
    /// Объекты создаются один раз и переиспользуются, без аллокаций в кадре боя.
    public sealed class CombatEffects : IDisposable
    {
        private const int TracerCount = 36;
        private const int FlashCount = 48;
        private const int SparkCount = 24;
        private const int SparkRays = 4;

        private sealed class TracerPulse
        {
            public LineRenderer Line;
            public float TimeLeft;
            public float Duration;
            public float StartWidth;
            public bool Active;
        }

        private sealed class FlashPulse
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public float TimeLeft;
            public float Duration;
            public float StartRadius;
            public float EndRadius;
            public Vector3 Shape;
            public bool Active;
        }

        private sealed class SparkPulse
        {
            public LineRenderer[] Lines = new LineRenderer[SparkRays];
            public Vector3[] Directions = new Vector3[SparkRays];
            public Vector3 Origin;
            public float TimeLeft;
            public float Duration;
            public float Length;
            public float Width;
            public bool Active;
        }

        private readonly Transform _root;
        private readonly TracerPulse[] _tracers = new TracerPulse[TracerCount];
        private readonly FlashPulse[] _flashes = new FlashPulse[FlashCount];
        private readonly SparkPulse[] _sparks = new SparkPulse[SparkCount];
        private readonly Material _flashMaterial;
        private readonly Material _tracerMaterial;
        private readonly Material _heavyTracerMaterial;
        private readonly Material _steamMaterial;
        private readonly Material _sparkMaterial;
        private readonly Material _explosionMaterial;
        private int _tracerCursor;
        private int _flashCursor;
        private int _sparkCursor;
        private int _sparkSeed;

        public CombatEffects(Transform parent)
        {
            var rootObject = new GameObject("Combat Effects");
            rootObject.transform.SetParent(parent, false);
            _root = rootObject.transform;

            _flashMaterial = CreateEffectMaterial(new Color(1f, 0.92f, 0.66f, 1f));
            _tracerMaterial = CreateEffectMaterial(new Color(1f, 0.72f, 0.28f, 1f));
            _heavyTracerMaterial = CreateEffectMaterial(new Color(1f, 0.5f, 0.16f, 1f));
            _steamMaterial = CreateEffectMaterial(new Color(0.7f, 0.94f, 1f, 1f));
            _sparkMaterial = CreateEffectMaterial(new Color(1f, 0.86f, 0.46f, 1f));
            _explosionMaterial = CreateEffectMaterial(new Color(1f, 0.4f, 0.1f, 1f));

            for (int i = 0; i < TracerCount; i++)
            {
                _tracers[i] = new TracerPulse
                {
                    Line = CreateLine(_tracerMaterial)
                };
            }

            for (int i = 0; i < FlashCount; i++)
            {
                _flashes[i] = CreateFlashPulse();
            }

            for (int i = 0; i < SparkCount; i++)
            {
                _sparks[i] = CreateSparkPulse();
            }
        }

        public void PlayAttack(
            UnitType attackerType,
            Vector3 attackerWorldPosition,
            Vector3 targetWorldPosition,
            int ownerPlayer)
        {
            switch (attackerType)
            {
                case UnitType.Infantry:
                    PlayMelee(attackerWorldPosition, targetWorldPosition, 1f);
                    break;
                case UnitType.Shieldbearer:
                    PlayMelee(attackerWorldPosition, targetWorldPosition, 1.25f);
                    break;
                case UnitType.SteamRepeater:
                case UnitType.TunnelScout:
                    PlayRangedLight(attackerWorldPosition, targetWorldPosition, attackerType);
                    break;
                case UnitType.SteamWalker:
                case UnitType.SteamTank:
                case UnitType.RivetCannon:
                    PlayRangedHeavy(
                        attackerWorldPosition,
                        targetWorldPosition,
                        attackerType,
                        ownerPlayer);
                    break;
                case UnitType.SteamLance:
                    PlaySteamBeam(attackerWorldPosition, targetWorldPosition);
                    break;
            }
        }

        public void PlayUnitDeath(Vector3 position)
        {
            SpawnFlash(
                position,
                2.4f,
                0.25f,
                0.42f,
                _explosionMaterial,
                Vector3.one,
                Quaternion.identity);
            SpawnFlash(
                position + Vector3.up * 0.35f,
                1.6f,
                0.15f,
                0.34f,
                _flashMaterial,
                Vector3.one,
                Quaternion.identity);
            SpawnSparks(
                position,
                2.7f,
                0.38f,
                0.26f,
                _sparkMaterial,
                _sparkSeed++);
        }

        public void PlayBuildingDestroyed(Vector3 position, BuildingType type)
        {
            bool mainBase = type == BuildingType.MainBase;
            float scale = mainBase ? 1.7f : 1f;

            SpawnFlash(
                position,
                3.4f * scale,
                0.4f,
                0.65f,
                _explosionMaterial,
                new Vector3(1f, 0.85f, 1f),
                Quaternion.identity);
            SpawnFlash(
                position + new Vector3(0.75f, 0.35f, -0.45f) * scale,
                2.2f * scale,
                0.3f,
                0.55f,
                _flashMaterial,
                new Vector3(1f, 0.85f, 1f),
                Quaternion.identity);
            SpawnFlash(
                position + new Vector3(-0.6f, 0.2f, 0.55f) * scale,
                2.0f * scale,
                0.3f,
                0.6f,
                _explosionMaterial,
                Vector3.one,
                Quaternion.identity);
            SpawnSparks(
                position + Vector3.up * 0.25f,
                4.0f * scale,
                0.48f,
                0.32f,
                _sparkMaterial,
                _sparkSeed++);
            if (mainBase)
            {
                SpawnSparks(
                    position + new Vector3(0.55f, 0.75f, -0.35f),
                    2.8f,
                    0.55f,
                    0.24f,
                    _sparkMaterial,
                    _sparkSeed++);
            }
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float dt = Mathf.Min(deltaTime, 0.1f);
            UpdateTracers(dt);
            UpdateFlashes(dt);
            UpdateSparks(dt);
        }

        public void Dispose()
        {
            if (_root != null)
            {
                DestroyObject(_root.gameObject);
            }

            DestroyMaterial(_flashMaterial);
            DestroyMaterial(_tracerMaterial);
            DestroyMaterial(_heavyTracerMaterial);
            DestroyMaterial(_steamMaterial);
            DestroyMaterial(_sparkMaterial);
            DestroyMaterial(_explosionMaterial);
        }

        private void PlayMelee(
            Vector3 attackerWorldPosition,
            Vector3 targetWorldPosition,
            float weight)
        {
            Vector3 origin = new Vector3(
                attackerWorldPosition.x,
                targetWorldPosition.y,
                attackerWorldPosition.z);
            Vector3 impactDelta =
                new Vector3(
                    targetWorldPosition.x - origin.x,
                    0f,
                    targetWorldPosition.z - origin.z);
            Vector3 direction = impactDelta.sqrMagnitude > 0.0001f
                ? impactDelta.normalized
                : Vector3.forward;
            Vector3 strikePoint = new Vector3(
                targetWorldPosition.x,
                targetWorldPosition.y,
                targetWorldPosition.z)
                - direction * 0.25f;

            // Melee reads as a hammer/spark impact at the target; no tracer,
            // muzzle flash or projectile line that would look like gunfire.
            Quaternion impactRotation =
                Quaternion.LookRotation(direction, Vector3.up);
            SpawnFlash(
                strikePoint,
                1.05f * weight,
                0.16f,
                0.16f,
                _flashMaterial,
                new Vector3(0.7f, 1.1f, 0.8f),
                impactRotation);
            SpawnFlash(
                strikePoint,
                0.6f * weight,
                0.1f,
                0.12f,
                _explosionMaterial,
                new Vector3(1.15f, 0.55f, 0.8f),
                impactRotation);
            SpawnSparks(
                strikePoint,
                1.9f * weight,
                0.32f,
                0.26f * weight,
                _sparkMaterial,
                _sparkSeed++);
        }

        private void PlayRangedLight(
            Vector3 attackerWorldPosition,
            Vector3 targetWorldPosition,
            UnitType attackerType)
        {
            Vector3 muzzle = GetMuzzlePosition(
                attackerWorldPosition,
                targetWorldPosition,
                attackerType,
                out Vector3 direction);
            Quaternion aim = GetAimRotation(muzzle, targetWorldPosition, direction);
            SpawnFlash(
                muzzle,
                1.0f,
                0.15f,
                0.18f,
                _flashMaterial,
                new Vector3(0.72f, 0.72f, 1.35f),
                aim);
            SpawnTracer(
                muzzle + direction * 0.15f,
                targetWorldPosition,
                0.34f,
                0.16f,
                _tracerMaterial);
            SpawnFlash(
                targetWorldPosition,
                0.85f,
                0.12f,
                0.22f,
                _flashMaterial,
                Vector3.one,
                Quaternion.identity);
            SpawnSparks(
                targetWorldPosition,
                1.6f,
                0.28f,
                0.22f,
                _sparkMaterial,
                _sparkSeed++);
        }

        private void PlayRangedHeavy(
            Vector3 attackerWorldPosition,
            Vector3 targetWorldPosition,
            UnitType attackerType,
            int ownerPlayer)
        {
            Vector3 muzzle = GetMuzzlePosition(
                attackerWorldPosition,
                targetWorldPosition,
                attackerType,
                out Vector3 direction);
            Quaternion aim = GetAimRotation(muzzle, targetWorldPosition, direction);
            float flashScale = attackerType == UnitType.SteamWalker ? 1.05f : 0.86f;

            SpawnFlash(
                muzzle,
                1.7f * flashScale,
                0.2f,
                0.2f,
                _flashMaterial,
                new Vector3(0.78f, 0.78f, 1.5f),
                aim);
            SpawnFlash(
                muzzle + direction * 0.5f,
                0.95f * flashScale,
                0.12f,
                0.26f,
                _heavyTracerMaterial,
                new Vector3(0.8f, 0.8f, 1.2f),
                aim);
            SpawnTracer(
                muzzle + direction * 0.25f,
                targetWorldPosition,
                0.65f,
                0.2f,
                _heavyTracerMaterial);
            SpawnFlash(
                targetWorldPosition,
                1.3f,
                0.15f,
                0.28f,
                _flashMaterial,
                Vector3.one,
                Quaternion.identity);
            SpawnSparks(
                targetWorldPosition,
                2.6f,
                0.34f,
                0.28f,
                _sparkMaterial,
                _sparkSeed++);
        }

        private void PlaySteamBeam(
            Vector3 attackerWorldPosition,
            Vector3 targetWorldPosition)
        {
            Vector3 muzzle = GetMuzzlePosition(
                attackerWorldPosition,
                targetWorldPosition,
                UnitType.SteamLance,
                out Vector3 direction);
            Quaternion aim = GetAimRotation(muzzle, targetWorldPosition, direction);
            SpawnFlash(
                muzzle,
                1.2f,
                0.15f,
                0.2f,
                _steamMaterial,
                new Vector3(0.75f, 0.75f, 1.4f),
                aim);
            SpawnTracer(
                muzzle + direction * 0.15f,
                targetWorldPosition,
                0.85f,
                0.24f,
                _steamMaterial);
            SpawnTracer(
                muzzle + direction * 0.15f,
                targetWorldPosition,
                0.45f,
                0.28f,
                _flashMaterial);
            SpawnFlash(
                targetWorldPosition,
                1.35f,
                0.15f,
                0.3f,
                _steamMaterial,
                Vector3.one,
                Quaternion.identity);
            SpawnSparks(
                targetWorldPosition,
                1.7f,
                0.24f,
                0.2f,
                _sparkMaterial,
                _sparkSeed++);
        }

        private static Vector3 GetMuzzlePosition(
            Vector3 attackerWorldPosition,
            Vector3 targetWorldPosition,
            UnitType attackerType,
            out Vector3 direction)
        {
            Vector3 flatDelta = new Vector3(
                targetWorldPosition.x - attackerWorldPosition.x,
                0f,
                targetWorldPosition.z - attackerWorldPosition.z);
            direction = flatDelta.sqrMagnitude > 0.0001f
                ? flatDelta.normalized
                : Vector3.forward;
            float height;
            switch (attackerType)
            {
                case UnitType.SteamWalker:
                    height = 2.1f;
                    break;
                case UnitType.SteamTank:
                    height = 1.25f;
                    break;
                case UnitType.RivetCannon:
                    height = 1.35f;
                    break;
                case UnitType.SteamRepeater:
                    height = 0.95f;
                    break;
                case UnitType.TunnelScout:
                    height = 0.9f;
                    break;
                case UnitType.SteamLance:
                    height = 1.0f;
                    break;
                default:
                    height = 1.0f;
                    break;
            }

            return new Vector3(
                attackerWorldPosition.x + direction.x * 0.6f,
                height,
                attackerWorldPosition.z + direction.z * 0.6f);
        }

        private static Quaternion GetAimRotation(
            Vector3 muzzle,
            Vector3 targetWorldPosition,
            Vector3 fallbackDirection)
        {
            Vector3 aim = targetWorldPosition - muzzle;
            if (aim.sqrMagnitude < 0.0001f)
            {
                aim = fallbackDirection;
            }

            return Quaternion.LookRotation(aim.normalized, Vector3.up);
        }

        private void SpawnTracer(
            Vector3 start,
            Vector3 end,
            float width,
            float duration,
            Material material)
        {
            TracerPulse pulse = null;
            for (int i = 0; i < _tracers.Length; i++)
            {
                if (!_tracers[i].Active)
                {
                    pulse = _tracers[i];
                    break;
                }
            }

            if (pulse == null)
            {
                pulse = _tracers[_tracerCursor];
                _tracerCursor = (_tracerCursor + 1) % _tracers.Length;
            }

            pulse.Active = true;
            pulse.TimeLeft = duration;
            pulse.Duration = duration;
            pulse.StartWidth = width;
            LineRenderer line = pulse.Line;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.enabled = true;
        }

        private void SpawnFlash(
            Vector3 position,
            float startRadius,
            float endRadius,
            float duration,
            Material material,
            Vector3 shape,
            Quaternion rotation)
        {
            FlashPulse pulse = null;
            for (int i = 0; i < _flashes.Length; i++)
            {
                if (!_flashes[i].Active)
                {
                    pulse = _flashes[i];
                    break;
                }
            }

            if (pulse == null)
            {
                pulse = _flashes[_flashCursor];
                _flashCursor = (_flashCursor + 1) % _flashes.Length;
            }

            pulse.Active = true;
            pulse.TimeLeft = duration;
            pulse.Duration = duration;
            pulse.StartRadius = startRadius;
            pulse.EndRadius = endRadius;
            pulse.Shape = shape;
            pulse.Renderer.sharedMaterial = material;
            pulse.Transform.position = position;
            pulse.Transform.rotation = rotation;
            pulse.Transform.localScale = shape * startRadius;
            if (!pulse.Transform.gameObject.activeSelf)
            {
                pulse.Transform.gameObject.SetActive(true);
            }
        }

        private void SpawnSparks(
            Vector3 position,
            float length,
            float duration,
            float width,
            Material material,
            int seed)
        {
            SparkPulse pulse = null;
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (!_sparks[i].Active)
                {
                    pulse = _sparks[i];
                    break;
                }
            }

            if (pulse == null)
            {
                pulse = _sparks[_sparkCursor];
                _sparkCursor = (_sparkCursor + 1) % _sparks.Length;
            }

            pulse.Active = true;
            pulse.Origin = position;
            pulse.TimeLeft = duration;
            pulse.Duration = duration;
            pulse.Length = length;
            pulse.Width = width;
            float baseAngle = seed * 2.399f;
            for (int i = 0; i < SparkRays; i++)
            {
                float angle = baseAngle + i * (Mathf.PI * 2f / SparkRays);
                float vertical = Mathf.Sin(seed * 1.37f + i * 1.91f) * 0.4f;
                Vector3 direction = new Vector3(
                    Mathf.Cos(angle),
                    vertical,
                    Mathf.Sin(angle));
                pulse.Directions[i] = direction.sqrMagnitude > 0.0001f
                    ? direction.normalized
                    : Vector3.up;
                LineRenderer line = pulse.Lines[i];
                line.sharedMaterial = material;
                line.widthMultiplier = width;
                line.enabled = true;
            }

            UpdateSparkPulse(pulse, 0f);
        }

        private void UpdateTracers(float dt)
        {
            for (int i = 0; i < _tracers.Length; i++)
            {
                TracerPulse pulse = _tracers[i];
                if (!pulse.Active)
                {
                    continue;
                }

                pulse.TimeLeft -= dt;
                if (pulse.TimeLeft <= 0f)
                {
                    pulse.Active = false;
                    pulse.Line.enabled = false;
                    continue;
                }

                float k = pulse.TimeLeft / pulse.Duration;
                pulse.Line.widthMultiplier =
                    pulse.StartWidth * Mathf.Lerp(0.25f, 1f, k);
            }
        }

        private void UpdateFlashes(float dt)
        {
            for (int i = 0; i < _flashes.Length; i++)
            {
                FlashPulse pulse = _flashes[i];
                if (!pulse.Active)
                {
                    continue;
                }

                pulse.TimeLeft -= dt;
                if (pulse.TimeLeft <= 0f)
                {
                    pulse.Active = false;
                    pulse.Transform.gameObject.SetActive(false);
                    continue;
                }

                float k = pulse.TimeLeft / pulse.Duration;
                float radius = Mathf.Lerp(
                    pulse.EndRadius,
                    pulse.StartRadius,
                    k);
                pulse.Transform.localScale = pulse.Shape * radius;
            }
        }

        private void UpdateSparks(float dt)
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                SparkPulse pulse = _sparks[i];
                if (!pulse.Active)
                {
                    continue;
                }

                pulse.TimeLeft -= dt;
                if (pulse.TimeLeft <= 0f)
                {
                    pulse.Active = false;
                    for (int ray = 0; ray < SparkRays; ray++)
                    {
                        pulse.Lines[ray].enabled = false;
                    }

                    continue;
                }

                UpdateSparkPulse(pulse, 1f - pulse.TimeLeft / pulse.Duration);
            }
        }

        private static void UpdateSparkPulse(SparkPulse pulse, float progress)
        {
            float outward = pulse.Length * 0.85f * progress;
            float tail = pulse.Length * 0.35f * (1f - progress);
            float width = pulse.Width * (1f - progress);
            for (int i = 0; i < SparkRays; i++)
            {
                Vector3 direction = pulse.Directions[i];
                Vector3 start = pulse.Origin + direction * outward;
                Vector3 end = start + direction * tail;
                LineRenderer line = pulse.Lines[i];
                line.widthMultiplier = Mathf.Max(width, 0.001f);
                line.SetPosition(0, start);
                line.SetPosition(1, end);
            }
        }

        private LineRenderer CreateLine(Material material)
        {
            var lineObject = new GameObject("Effect Line");
            lineObject.transform.SetParent(_root, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.numCapVertices = 2;
            line.numCornerVertices = 0;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
            line.enabled = false;
            return line;
        }

        private FlashPulse CreateFlashPulse()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Effect Flash";
            sphere.transform.SetParent(_root, false);
            Collider collider = sphere.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }

            MeshRenderer renderer = sphere.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _flashMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            sphere.SetActive(false);
            return new FlashPulse
            {
                Transform = sphere.transform,
                Renderer = renderer
            };
        }

        private SparkPulse CreateSparkPulse()
        {
            var pulse = new SparkPulse();
            for (int i = 0; i < SparkRays; i++)
            {
                pulse.Lines[i] = CreateLine(_sparkMaterial);
            }

            return pulse;
        }

        private static Material CreateEffectMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            return material;
        }

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        private static void DestroyMaterial(Material material)
        {
            DestroyObject(material);
        }
    }
}
