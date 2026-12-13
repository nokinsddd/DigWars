using PvpRts.Core.Sim;
using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Визуальный юнит: общая капсула, командный цвет и кольцо выделения.
    /// Конкретный класс выбирается фабрикой по типу юнита.
    /// </summary>
    public abstract class UnitView : EntityView
    {
        private const float WorkerBodyHeight = 2.6f;
        private const float InfantryBodyHeight = 2.0f;

        private Vector3 _baseScale;
        private Vector3 _formationOffset;
        private GameObject _selectionRing;
        private float _bodyHeight;
        private int _ownerPlayer;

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
            GameObject unitObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            unitObject.name = $"Unit {unitId.Index} P{ownerPlayer + 1}";
            unitObject.transform.SetParent(parent, false);

            bool isInfantry = type == UnitType.Infantry;
            bool isMachine = type == UnitType.DrillingMachine;
            bool isWalker = type == UnitType.SteamWalker;
            float bodyHeight = isInfantry
                ? InfantryBodyHeight
                : isMachine
                    ? 2.2f
                    : isWalker
                        ? 4.4f
                        : WorkerBodyHeight;
            float bodyWidth = isInfantry
                ? 1.4f
                : isMachine
                    ? 3.2f
                    : isWalker
                        ? 4.4f
                        : 1.8f;
            unitObject.transform.localScale = new Vector3(bodyWidth, bodyHeight, bodyWidth);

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
            else
            {
                view = unitObject.AddComponent<DwarfMinerView>();
            }

            view.UnitId = unitId;
            view.Kind = type;
            view._ownerPlayer = ownerPlayer;
            view._baseScale = unitObject.transform.localScale;
            view._bodyHeight = bodyHeight;
            view._formationOffset = isMachine || isWalker
                ? Vector3.zero
                : GetFormationOffset(unitId.Index);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Selection Ring";
            ring.transform.SetParent(unitObject.transform, false);
            ring.transform.localPosition = new Vector3(
                0f,
                -1f + 0.06f / bodyHeight,
                0f);
            ring.transform.localScale = new Vector3(
                bodyWidth,
                0.03f / bodyHeight,
                bodyWidth);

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

        public void UpdateView(in UnitState unit)
        {
            transform.position = new Vector3(
                unit.WorldX + _formationOffset.x,
                _bodyHeight,
                unit.WorldZ + _formationOffset.z);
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
