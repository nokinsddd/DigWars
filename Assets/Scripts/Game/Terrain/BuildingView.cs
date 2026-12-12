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
        public EntityId BuildingId { get; private set; }

        public static BuildingView Create(
            Transform parent,
            EntityId buildingId,
            BuildingType type,
            Material material)
        {
            PrimitiveType primitive = type == BuildingType.MainBase
                ? PrimitiveType.Cube
                : PrimitiveType.Cylinder;

            GameObject buildingObject = GameObject.CreatePrimitive(primitive);
            buildingObject.name = $"{type} {buildingId.Index}";
            buildingObject.transform.SetParent(parent, false);

            Vector3 scale = type == BuildingType.MainBase
                ? new Vector3(6f, 4f, 6f)
                : new Vector3(4f, 3f, 4f);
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
            return view;
        }
    }
}
