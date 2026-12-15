using PvpRts.Core.Sim;
using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// Визуальный юнит: общая капсула, командный цвет и кольцо выделения.
    /// Конкретный класс выбирается фабрикой по типу юнита.
    public abstract class UnitView : EntityView
    {
        private const float WorkerBodyHeight = 2.6f;
        private const float InfantryBodyHeight = 2.0f;

        private static Material _detailMaterial;
        private static Material _accentMaterial;

        private Vector3 _baseScale;
        private Vector3 _formationOffset;
        private GameObject _selectionRing;
        private float _bodyHeight;
        private float _rootHeight;
        private int _ownerPlayer;
        private Vector3 _lastWorldPosition;
        private float _facingTargetYaw;
        private float _facingYaw;
        private bool _hasLastWorldPosition;

        public EntityId UnitId { get; private set; }
        public UnitType Kind { get; private set; }

        public override EntityId Id
        {
            get { return UnitId; }
        }

        public override int OwnerPlayer
        {
            get { return _ownerPlayer; }
        }

        public override bool IsBuilding
        {
            get { return false; }
        }

        public static UnitView Create(
            Transform parent,
            EntityId unitId,
            UnitType type,
            int ownerPlayer,
            Material material,
            Material selectionMaterial)
        {
            bool isInfantry = type == UnitType.Infantry;
            bool isMachine = type == UnitType.DrillingMachine;
            bool isWalker = type == UnitType.SteamWalker;
            bool isLance = type == UnitType.SteamLance;
            bool isTank = type == UnitType.SteamTank;
            bool isShieldbearer = type == UnitType.Shieldbearer;
            bool isBorer = type == UnitType.SteamBorer;
            bool isRepeater = type == UnitType.SteamRepeater;
            bool isCannon = type == UnitType.RivetCannon;
            bool isScout = type == UnitType.TunnelScout;
            bool isCube = isTank || isBorer || isCannon;

            PrimitiveType rootType = isCube
                ? PrimitiveType.Cube
                : PrimitiveType.Capsule;
            GameObject unitObject = GameObject.CreatePrimitive(rootType);
            unitObject.name = $"Unit {unitId.Index} P{ownerPlayer + 1}";
            unitObject.transform.SetParent(parent, false);

            float bodyHeight = isTank
                ? 1.2f
                : isCannon
                    ? 1.8f
                    : isBorer
                        ? 2.6f
                        : isShieldbearer
                            ? 2.1f
                            : isLance
                                ? 1.7f
                                : isRepeater
                                    ? 1.8f
                                    : isScout
                                        ? 1.7f
                                        : isInfantry
                                        ? InfantryBodyHeight
                                        : isMachine
                                            ? 2.2f
                                            : isWalker
                                                ? 4.4f
                                                : WorkerBodyHeight;
            float bodyWidth = isTank
                ? 4.0f
                : isCannon
                    ? 3.6f
                    : isBorer
                        ? 4.4f
                        : isShieldbearer
                            ? 2.0f
                            : isLance
                                ? 1.6f
                                : isRepeater
                                    ? 1.4f
                                    : isScout
                                        ? 1.2f
                                        : isInfantry
                                        ? 1.4f
                                        : isMachine
                                            ? 3.2f
                                            : isWalker
                                                ? 4.4f
                                                : 1.8f;
            float bodyDepth = isTank
                ? 2.8f
                : isCannon
                    ? 2.8f
                    : isBorer
                        ? 3.4f
                        : bodyWidth;
            unitObject.transform.localScale = new Vector3(bodyWidth, bodyHeight, bodyDepth);

            MeshRenderer renderer = unitObject.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            UnitView view;
            if (isInfantry)
            {
                view = unitObject.AddComponent<DwarfInfantryView>();
            }
            else if (isMachine)
            {
                view = unitObject.AddComponent<DrillingMachineView>();
            }
            else if (isWalker)
            {
                view = unitObject.AddComponent<SteamWalkerView>();
            }
            else if (isLance)
            {
                view = unitObject.AddComponent<DwarfSteamLanceView>();
            }
            else if (isTank)
            {
                view = unitObject.AddComponent<DwarfSteamTankView>();
            }
            else if (isShieldbearer)
            {
                view = unitObject.AddComponent<DwarfShieldbearerView>();
            }
            else if (isBorer)
            {
                view = unitObject.AddComponent<DwarfSteamBorerView>();
            }
            else if (isRepeater)
            {
                view = unitObject.AddComponent<DwarfSteamRepeaterView>();
            }
            else if (isCannon)
            {
                view = unitObject.AddComponent<DwarfRivetCannonView>();
            }
            else if (isScout)
            {
                view = unitObject.AddComponent<DwarfTunnelScoutView>();
            }
            else
            {
                view = unitObject.AddComponent<DwarfMinerView>();
            }

            view.UnitId = unitId;
            view.Kind = type;
            view._ownerPlayer = ownerPlayer;
            view._baseScale = unitObject.transform.localScale;
            view._bodyHeight = bodyHeight;
            view._rootHeight = isCube ? bodyHeight * 0.5f : bodyHeight;
            view._formationOffset = isMachine || isWalker || isCube || isShieldbearer
                ? Vector3.zero
                : GetFormationOffset(unitId.Index);

            if (isLance)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Pressure Tank",
                    new Vector3(-0.28f, 0.3f, 0f),
                    new Vector3(
                        0.34f / bodyWidth,
                        0.7f / bodyHeight,
                        0.34f / bodyWidth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Steam Lance",
                    new Vector3(0.42f, 0.16f, 0.08f),
                    new Vector3(
                        0.9f / bodyWidth,
                        0.12f / bodyHeight,
                        0.12f / bodyWidth),
                    GetAccentMaterial());
            }
            else if (isTank)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Turret",
                    new Vector3(0f, 0.45f, 0f),
                    new Vector3(
                        1.4f / bodyWidth,
                        0.5f / bodyHeight,
                        1.4f / bodyDepth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Gun Barrel",
                    new Vector3(0.45f, 0.45f, 0f),
                    new Vector3(
                        1.9f / bodyWidth,
                        0.22f / bodyHeight,
                        0.22f / bodyDepth),
                    GetAccentMaterial());
            }
            else if (isInfantry)
            {
                // Default soldiers are melee frontline: give the primitive
                // capsule a clear warhammer silhouette instead of a firearm.
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Warhammer Haft",
                    new Vector3(0.62f, 0.18f, 0f),
                    new Vector3(
                        1.5f / bodyWidth,
                        0.16f / bodyHeight,
                        0.16f / bodyWidth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Warhammer Head",
                    new Vector3(1.12f, 0.2f, 0f),
                    new Vector3(
                        0.32f / bodyWidth,
                        0.76f / bodyHeight,
                        0.9f / bodyWidth),
                    GetAccentMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Helmet",
                    new Vector3(0f, 0.55f, 0f),
                    new Vector3(
                        0.7f / bodyWidth,
                        0.25f / bodyHeight,
                        0.7f / bodyWidth),
                    GetAccentMaterial());
            }
            else if (isShieldbearer)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Shield",
                    new Vector3(0.5f, 0.05f, 0f),
                    new Vector3(
                        0.28f / bodyWidth,
                        1.6f / bodyHeight,
                        1.5f / bodyWidth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Helmet",
                    new Vector3(0f, 0.55f, 0f),
                    new Vector3(
                        0.7f / bodyWidth,
                        0.25f / bodyHeight,
                        0.7f / bodyWidth),
                    GetAccentMaterial());
            }
            else if (isRepeater)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Repeater Barrel",
                    new Vector3(0.36f, 0.2f, 0f),
                    new Vector3(
                        0.95f / bodyWidth,
                        0.13f / bodyHeight,
                        0.13f / bodyWidth),
                    GetAccentMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Ammo Drum",
                    new Vector3(-0.25f, 0.22f, 0.1f),
                    new Vector3(
                        0.34f / bodyWidth,
                        0.5f / bodyHeight,
                        0.34f / bodyWidth),
                    GetDetailMaterial());
            }
            else if (isScout)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Scout Lamp",
                    new Vector3(0.3f, 0.28f, 0f),
                    new Vector3(
                        0.3f / bodyWidth,
                        0.45f / bodyHeight,
                        0.3f / bodyWidth),
                    GetAccentMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Antenna",
                    new Vector3(-0.15f, 0.55f, 0f),
                    new Vector3(
                        0.06f / bodyWidth,
                        0.7f / bodyHeight,
                        0.06f / bodyWidth),
                    GetDetailMaterial());
            }
            else if (isCannon)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Gun Shield",
                    new Vector3(0.18f, 0.28f, 0f),
                    new Vector3(
                        0.3f / bodyWidth,
                        1.05f / bodyHeight,
                        2.0f / bodyDepth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Cannon Barrel",
                    new Vector3(0.58f, 0.32f, 0f),
                    new Vector3(
                        1.9f / bodyWidth,
                        0.26f / bodyHeight,
                        0.26f / bodyDepth),
                    GetAccentMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Track Left",
                    new Vector3(0f, -0.32f, 0.42f),
                    new Vector3(
                        0.9f / bodyWidth,
                        0.5f / bodyHeight,
                        0.14f / bodyDepth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Track Right",
                    new Vector3(0f, -0.32f, -0.42f),
                    new Vector3(
                        0.9f / bodyWidth,
                        0.5f / bodyHeight,
                        0.14f / bodyDepth),
                    GetDetailMaterial());
            }
            else if (isBorer)
            {
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cube,
                    "Drill Frame",
                    new Vector3(0.55f, 0.15f, 0f),
                    new Vector3(
                        1.4f / bodyWidth,
                        0.8f / bodyHeight,
                        0.8f / bodyDepth),
                    GetDetailMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Drill Cone",
                    new Vector3(0.95f, 0.15f, 0f),
                    new Vector3(
                        0.5f / bodyWidth,
                        1.4f / bodyHeight,
                        0.5f / bodyDepth),
                    GetAccentMaterial());
                AddPart(
                    unitObject.transform,
                    PrimitiveType.Cylinder,
                    "Boiler Stack",
                    new Vector3(-0.15f, 0.75f, 0f),
                    new Vector3(
                        0.35f / bodyWidth,
                        0.6f / bodyHeight,
                        0.35f / bodyDepth),
                    GetDetailMaterial());
            }

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Selection Ring";
            ring.transform.SetParent(unitObject.transform, false);
            float ringBottom = isCube ? -0.5f : -1f;
            ring.transform.localPosition = new Vector3(
                0f,
                ringBottom + 0.06f / bodyHeight,
                0f);
            ring.transform.localScale = new Vector3(
                1.1f,
                0.03f / bodyHeight,
                1.1f);

            Collider ringCollider = ring.GetComponent<Collider>();
            if (ringCollider != null)
            {
                Object.Destroy(ringCollider);
            }

            MeshRenderer ringRenderer = ring.GetComponent<MeshRenderer>();
            if (ringRenderer != null && selectionMaterial != null)
            {
                ringRenderer.sharedMaterial = selectionMaterial;
            }

            ring.SetActive(false);
            view._selectionRing = ring;
            return view;
        }

        public void UpdateView(in UnitState unit, Vector3? facingWorldPoint = null)
        {
            Vector3 worldPosition = new Vector3(
                unit.WorldX + _formationOffset.x,
                _rootHeight,
                unit.WorldZ + _formationOffset.z);
            transform.position = worldPosition;
            UpdateFacing(
                worldPosition,
                facingWorldPoint,
                Mathf.Clamp(Time.deltaTime, 0.001f, 0.1f));
            // Primitive weapon parts point along local +X; -90 degrees
            // maps that forward axis onto the shared +Z facing convention.
            transform.localRotation = Quaternion.Euler(0f, _facingYaw - 90f, 0f);
        }

        public Vector3 GetEffectCenter()
        {
            return transform.position;
        }

        private void UpdateFacing(
            Vector3 worldPosition,
            Vector3? facingWorldPoint,
            float dt)
        {
            var flatPosition = new Vector3(worldPosition.x, 0f, worldPosition.z);
            bool hasFacingTarget = false;
            if (facingWorldPoint.HasValue)
            {
                Vector3 targetDelta = new Vector3(
                    facingWorldPoint.Value.x - flatPosition.x,
                    0f,
                    facingWorldPoint.Value.z - flatPosition.z);
                if (targetDelta.sqrMagnitude > 0.0025f)
                {
                    _facingTargetYaw =
                        Mathf.Atan2(targetDelta.x, targetDelta.z) * Mathf.Rad2Deg;
                    hasFacingTarget = true;
                }
            }

            if (!hasFacingTarget && _hasLastWorldPosition)
            {
                Vector3 moveDelta = flatPosition - _lastWorldPosition;
                if (moveDelta.sqrMagnitude > 0.0004f)
                {
                    _facingTargetYaw =
                        Mathf.Atan2(moveDelta.x, moveDelta.z) * Mathf.Rad2Deg;
                }
            }

            _lastWorldPosition = flatPosition;
            _hasLastWorldPosition = true;
            _facingYaw = Mathf.MoveTowardsAngle(
                _facingYaw,
                _facingTargetYaw,
                540f * dt);
        }

        private static Material GetDetailMaterial()
        {
            if (_detailMaterial == null)
            {
                _detailMaterial = CreateSolidMaterial(
                    new Color(0.14f, 0.13f, 0.12f, 1f));
            }

            return _detailMaterial;
        }

        private static Material GetAccentMaterial()
        {
            if (_accentMaterial == null)
            {
                _accentMaterial = CreateSolidMaterial(
                    new Color(0.34f, 0.22f, 0.08f, 1f));
            }

            return _accentMaterial;
        }

        private static Material CreateSolidMaterial(Color color)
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

        private static void AddPart(
            Transform parent,
            PrimitiveType type,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static Vector3 GetFormationOffset(int unitIndex)
        {
            int slot = unitIndex % 3;
            float angle = slot * (Mathf.PI * 2f / 3f);
            float radius = 0.9f;
            return new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius);
        }

        public override void SetSelected(bool selected)
        {
            transform.localScale = selected
                ? new Vector3(_baseScale.x * 1.25f, _baseScale.y, _baseScale.z * 1.25f)
                : _baseScale;

            if (_selectionRing != null)
            {
                _selectionRing.SetActive(selected);
            }
        }
    }
}
