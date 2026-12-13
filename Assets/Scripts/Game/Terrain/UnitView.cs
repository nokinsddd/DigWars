using PvpRts.Core.Sim;
using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Визуальный юнит новой симуляции: капсула и командный цвет.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        private const float WorkerBodyHeight = 2.6f;
        private const float InfantryBodyHeight = 2.0f;

        private Vector3 _baseScale;
        private GameObject _selectionRing;
        private float _bodyHeight;

        public EntityId UnitId { get; private set; }
        public int OwnerPlayer { get; private set; }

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
            float bodyHeight = isInfantry ? InfantryBodyHeight : WorkerBodyHeight;
            float bodyWidth = isInfantry ? 1.4f : 1.8f;
            unitObject.transform.localScale = new Vector3(bodyWidth, bodyHeight, bodyWidth);

            MeshRenderer renderer = unitObject.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var view = unitObject.AddComponent<UnitView>();
            view.UnitId = unitId;
            view.OwnerPlayer = ownerPlayer;
            view._baseScale = unitObject.transform.localScale;
            view._bodyHeight = bodyHeight;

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
            transform.position = new Vector3(unit.WorldX, _bodyHeight, unit.WorldZ);
        }

        public void SetSelected(bool selected)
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
