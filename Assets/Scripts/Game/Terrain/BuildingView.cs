using PvpRts.Core.Sim;
using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Визуальное здание: примитив с командным цветом, коллайдером и кольцом выделения.
    /// Конкретный класс выбирается фабрикой по типу здания.
    /// </summary>
    public abstract class BuildingView : EntityView
    {
        private Vector3 _baseScale;
        private GameObject _selectionRing;
        private int _ownerPlayer;

        public EntityId BuildingId { get; private set; }
        public BuildingType Kind { get; private set; }

        public override EntityId Id
        {
            get { return BuildingId; }
        }

        public override int OwnerPlayer
        {
            get { return _ownerPlayer; }
        }

        public override bool IsBuilding
        {
            get { return true; }
        }

        public static BuildingView Create(
            Transform parent,
            EntityId buildingId,
            BuildingType type,
            int ownerPlayer,
            Material material,
            Material selectionMaterial)
        {
            PrimitiveType primitive = type == BuildingType.Refinery
                ? PrimitiveType.Cylinder
                : PrimitiveType.Cube;

            GameObject buildingObject = GameObject.CreatePrimitive(primitive);
            buildingObject.name = $"{type} {buildingId.Index}";
            buildingObject.transform.SetParent(parent, false);

            Vector3 scale = GetScale(type);
            buildingObject.transform.localScale = scale;

            MeshRenderer renderer = buildingObject.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            BuildingView view;
            switch (type)
            {
                case BuildingType.MainBase:
                    view = buildingObject.AddComponent<DwarfMainBaseView>();
                    break;
                case BuildingType.Refinery:
                    view = buildingObject.AddComponent<DwarfRefineryView>();
                    break;
                default:
                    view = buildingObject.AddComponent<DwarfBarracksView>();
                    break;
            }

            view.BuildingId = buildingId;
            view.Kind = type;
            view._ownerPlayer = ownerPlayer;
            view._baseScale = scale;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Selection Ring";
            ring.transform.SetParent(buildingObject.transform, false);
            ring.transform.localPosition = new Vector3(0f, -0.49f, 0f);
            ring.transform.localScale = new Vector3(
                1.04f,
                0.02f / scale.y,
                1.04f);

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

        public static Vector3 GetScale(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.MainBase:
                    return new Vector3(6f, 4f, 6f);
                case BuildingType.Refinery:
                    return new Vector3(4f, 1.5f, 4f);
                case BuildingType.Barracks:
                    return new Vector3(5f, 3f, 5f);
                default:
                    return new Vector3(4f, 3f, 4f);
            }
        }

        public void UpdateConstruction(in BuildingState building)
        {
            float progress = building.IsConstructed
                ? 1f
                : building.ConstructionProgress;
            transform.localScale = _baseScale * Mathf.Lerp(0.35f, 1f, progress);
        }

        public override void SetSelected(bool selected)
        {
            if (_selectionRing != null)
            {
                _selectionRing.SetActive(selected);
            }
        }
    }
}
