using PvpRts.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;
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
        private LineRenderer _selectionOutline;
        private Material _material;
        private Color _baseColor;
        private bool _isTransparent;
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
                case BuildingType.Generator:
                    view = buildingObject.AddComponent<DwarfGeneratorView>();
                    break;
                case BuildingType.ScienceCenter:
                    view = buildingObject.AddComponent<DwarfScienceCenterView>();
                    break;
                case BuildingType.Hangar:
                    view = buildingObject.AddComponent<DwarfHangarView>();
                    break;
                default:
                    view = buildingObject.AddComponent<DwarfBarracksView>();
                    break;
            }

            view.BuildingId = buildingId;
            view.Kind = type;
            view._ownerPlayer = ownerPlayer;
            view._baseScale = scale;
            view._material = material;

            if (material != null)
            {
                view._baseColor = material.HasProperty("_BaseColor")
                    ? material.GetColor("_BaseColor")
                    : material.color;
            }
            else
            {
                view._baseColor = Color.gray;
            }

            var outlineObject = new GameObject("Selection Outline");
            outlineObject.transform.SetParent(buildingObject.transform, false);
            var outline = outlineObject.AddComponent<LineRenderer>();
            outline.useWorldSpace = false;
            outline.loop = true;
            outline.positionCount = 4;
            outline.SetPosition(0, new Vector3(-0.54f, -0.48f, -0.54f));
            outline.SetPosition(1, new Vector3(-0.54f, -0.48f, 0.54f));
            outline.SetPosition(2, new Vector3(0.54f, -0.48f, 0.54f));
            outline.SetPosition(3, new Vector3(0.54f, -0.48f, -0.54f));
            outline.widthMultiplier = 0.14f;
            outline.numCapVertices = 0;
            outline.numCornerVertices = 0;
            outline.shadowCastingMode = ShadowCastingMode.Off;
            outline.receiveShadows = false;
            outline.startColor = new Color(0.7f, 0.95f, 1f, 1f);
            outline.endColor = new Color(0.7f, 0.95f, 1f, 1f);
            if (selectionMaterial != null)
            {
                outline.sharedMaterial = selectionMaterial;
            }

            outline.enabled = false;
            view._selectionOutline = outline;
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
                case BuildingType.ScienceCenter:
                    return new Vector3(5f, 3.5f, 5f);
                case BuildingType.Hangar:
                    return new Vector3(6f, 4f, 6f);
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
            SetTransparent(!building.IsConstructed);
        }

        public override void SetSelected(bool selected)
        {
            if (_selectionOutline != null)
            {
                _selectionOutline.enabled = selected;
            }
        }

        private void SetTransparent(bool transparent)
        {
            if (_isTransparent == transparent)
            {
                return;
            }

            _isTransparent = transparent;
            if (_material == null)
            {
                return;
            }

            Color color = _baseColor;
            color.a = transparent ? 0.45f : 1f;
            if (_material.HasProperty("_BaseColor"))
            {
                _material.SetColor("_BaseColor", color);
            }

            if (_material.HasProperty("_Color"))
            {
                _material.SetColor("_Color", color);
            }

            if (_material.HasProperty("_Surface"))
            {
                _material.SetFloat("_Surface", transparent ? 1f : 0f);
            }

            if (_material.HasProperty("_Blend"))
            {
                _material.SetFloat("_Blend", 0f);
            }

            if (_material.HasProperty("_SrcBlend"))
            {
                _material.SetFloat(
                    "_SrcBlend",
                    (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            }

            if (_material.HasProperty("_DstBlend"))
            {
                _material.SetFloat(
                    "_DstBlend",
                    (float)(transparent
                        ? BlendMode.OneMinusSrcAlpha
                        : BlendMode.Zero));
            }

            if (_material.HasProperty("_ZWrite"))
            {
                _material.SetFloat("_ZWrite", transparent ? 0f : 1f);
            }

            if (transparent)
            {
                _material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _material.DisableKeyword("_ALPHATEST_ON");
                _material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                _material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _material.renderQueue = (int)RenderQueue.Geometry;
            }
        }
    }
}
