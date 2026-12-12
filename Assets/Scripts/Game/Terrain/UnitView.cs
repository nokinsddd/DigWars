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
        private const float BodyHeight = 2.6f;

        private Vector3 _baseScale;

        public EntityId UnitId { get; private set; }
        public int OwnerPlayer { get; private set; }

        public static UnitView Create(
            Transform parent,
            EntityId unitId,
            int ownerPlayer,
            Material material)
        {
            GameObject unitObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            unitObject.name = $"Unit {unitId.Index} P{ownerPlayer + 1}";
            unitObject.transform.SetParent(parent, false);
            unitObject.transform.localScale = new Vector3(1.8f, BodyHeight, 1.8f);

            MeshRenderer renderer = unitObject.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var view = unitObject.AddComponent<UnitView>();
            view.UnitId = unitId;
            view.OwnerPlayer = ownerPlayer;
            view._baseScale = unitObject.transform.localScale;
            return view;
        }

        public void UpdateView(in UnitState unit)
        {
            transform.position = new Vector3(unit.WorldX, BodyHeight, unit.WorldZ);
        }

        public void SetSelected(bool selected)
        {
            transform.localScale = selected
                ? new Vector3(_baseScale.x * 1.25f, _baseScale.y, _baseScale.z * 1.25f)
                : _baseScale;
        }
    }
}
