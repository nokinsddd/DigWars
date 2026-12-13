using PvpRts.Core.Sim;
using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Визуальная заглушка здания: примитив с командным цветом.
    /// </summary>
    public sealed class BuildingView : MonoBehaviour
    {
        private Vector3 _baseScale;

        public EntityId BuildingId { get; private set; }

        public static BuildingView Create(
            Transform parent,
            EntityId buildingId,
            BuildingType type,
            Material material)
        {
            PrimitiveType primitive = type == BuildingType.Refinery
                ? PrimitiveType.Cylinder
                : PrimitiveType.Cube;

            GameObject buildingObject = GameObject.CreatePrimitive(primitive);
            buildingObject.name = $"{type} {buildingId.Index}";
            buildingObject.transform.SetParent(parent, false);

            Vector3 scale = GetScale(type);
            buildingObject.transform.localScale = scale;

            Collider collider = buildingObject.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            MeshRenderer renderer = buildingObject.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            var view = buildingObject.AddComponent<BuildingView>();
            view.BuildingId = buildingId;
            view._baseScale = scale;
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
    }
}
