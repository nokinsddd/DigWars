using System.Collections.Generic;
using PvpRts.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// Визуальное здание: модель или примитив с командным цветом, коллайдером и кольцом выделения.
    /// Конкретный класс выбирается фабрикой по типу здания.
    public abstract class BuildingView : EntityView
    {
        private Vector3 _baseScale;
        private LineRenderer _selectionOutline;
        private Material _material;
        private readonly List<Material> _modelMaterials = new List<Material>();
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
            Material selectionMaterial,
            GameObject modelPrefab = null,
            float targetWorldDiameter = 0f)
        {
            if (modelPrefab != null)
            {
                return CreateFromModel(
                    parent,
                    buildingId,
                    type,
                    ownerPlayer,
                    selectionMaterial,
                    modelPrefab,
                    targetWorldDiameter);
            }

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

            BuildingView view = AttachView(buildingObject, type);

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

        private static BuildingView CreateFromModel(
            Transform parent,
            EntityId buildingId,
            BuildingType type,
            int ownerPlayer,
            Material selectionMaterial,
            GameObject modelPrefab,
            float targetWorldDiameter)
        {
            var buildingObject = new GameObject($"{type} {buildingId.Index}");
            buildingObject.transform.SetParent(parent, false);
            buildingObject.transform.localScale = Vector3.one;

            GameObject modelInstance = Object.Instantiate(modelPrefab, buildingObject.transform);
            modelInstance.name = "Model";
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = Vector3.one;

            BuildingView view = AttachView(buildingObject, type);
            view.BuildingId = buildingId;
            view.Kind = type;
            view._ownerPlayer = ownerPlayer;
            view._baseScale = Vector3.one;
            view._baseColor = Color.gray;

            MeshRenderer[] renderers = buildingObject.GetComponentsInChildren<MeshRenderer>(true);
            bool hasBounds = false;
            Bounds localBounds = new Bounds(Vector3.zero, Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                {
                    Bounds meshBounds = filter.sharedMesh.bounds;
                    if (!hasBounds)
                    {
                        localBounds = meshBounds;
                        hasBounds = true;
                    }
                    else
                    {
                        localBounds.Encapsulate(meshBounds);
                    }
                }

                Material[] shared = renderer.sharedMaterials;
                if (shared == null || shared.Length == 0)
                {
                    continue;
                }

                var instances = new Material[shared.Length];
                for (int j = 0; j < shared.Length; j++)
                {
                    Material source = shared[j];
                    if (source == null)
                    {
                        continue;
                    }

                    var instance = new Material(source);
                    instance.name = source.name + " (Instance)";
                    if (instance.HasProperty("_EmissionMap")
                        && instance.GetTexture("_EmissionMap") != null)
                    {
                        instance.EnableKeyword("_EMISSION");
                    }

                    if (source.name == "M_TeamAccent")
                    {
                        Color teamColor = TerrainPreviewPalette.GetSpawnColor(ownerPlayer);
                        teamColor = Color.Lerp(teamColor, Color.white, 0.15f);
                        teamColor.a = 1f;
                        Color linear = teamColor.linear;
                        if (instance.HasProperty("_BaseColor"))
                        {
                            instance.SetColor("_BaseColor", linear);
                        }

                        if (instance.HasProperty("_Color"))
                        {
                            instance.SetColor("_Color", linear);
                        }
                    }

                    instances[j] = instance;
                    view._modelMaterials.Add(instance);
                }

                renderer.sharedMaterials = instances;
            }

            float modelScale = 1f;
            if (targetWorldDiameter > 0f && hasBounds)
            {
                float boundsDiameter = Mathf.Max(
                    localBounds.size.x,
                    localBounds.size.z);
                if (boundsDiameter > 0.001f)
                {
                    modelScale = targetWorldDiameter / boundsDiameter;
                }
            }

            if (Mathf.Abs(modelScale - 1f) > 0.001f)
            {
                buildingObject.transform.localScale =
                    Vector3.one * modelScale;
                view._baseScale = Vector3.one * modelScale;
            }

            float halfX = hasBounds ? Mathf.Abs(localBounds.extents.x) + 0.06f : 1.95f;
            float halfZ = hasBounds ? Mathf.Abs(localBounds.extents.z) + 0.06f : 1.95f;
            float outlineY = hasBounds ? localBounds.min.y + 0.08f : 0.08f;
            view._selectionOutline = CreateOutline(
                buildingObject.transform,
                selectionMaterial,
                halfX,
                halfZ,
                outlineY,
                0.16f);
            return view;
        }

        private static BuildingView AttachView(GameObject buildingObject, BuildingType type)
        {
            switch (type)
            {
                case BuildingType.MainBase:
                    return buildingObject.AddComponent<DwarfMainBaseView>();
                case BuildingType.Refinery:
                    return buildingObject.AddComponent<DwarfRefineryView>();
                case BuildingType.Generator:
                    return buildingObject.AddComponent<DwarfGeneratorView>();
                case BuildingType.ScienceCenter:
                    return buildingObject.AddComponent<DwarfScienceCenterView>();
                case BuildingType.Hangar:
                    return buildingObject.AddComponent<DwarfHangarView>();
                case BuildingType.Barricade:
                    return buildingObject.AddComponent<DwarfBarricadeView>();
                case BuildingType.ListeningPost:
                    return buildingObject.AddComponent<DwarfListeningPostView>();
                case BuildingType.SupplyDepot:
                    return buildingObject.AddComponent<DwarfSupplyDepotView>();
                case BuildingType.PumpStation:
                    return buildingObject.AddComponent<DwarfPumpStationView>();
                default:
                    return buildingObject.AddComponent<DwarfBarracksView>();
            }
        }

        private static LineRenderer CreateOutline(
            Transform parent,
            Material selectionMaterial,
            float halfX,
            float halfZ,
            float y,
            float width)
        {
            var outlineObject = new GameObject("Selection Outline");
            outlineObject.transform.SetParent(parent, false);
            var outline = outlineObject.AddComponent<LineRenderer>();
            outline.useWorldSpace = false;
            outline.loop = true;
            outline.positionCount = 4;
            outline.SetPosition(0, new Vector3(-halfX, y, -halfZ));
            outline.SetPosition(1, new Vector3(-halfX, y, halfZ));
            outline.SetPosition(2, new Vector3(halfX, y, halfZ));
            outline.SetPosition(3, new Vector3(halfX, y, -halfZ));
            outline.widthMultiplier = width;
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
            return outline;
        }

        public static Vector3 GetScale(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.MainBase:
                    return new Vector3(18f, 6f, 18f);
                case BuildingType.Refinery:
                    return new Vector3(4f, 1.5f, 4f);
                case BuildingType.Barracks:
                    return new Vector3(12f, 4f, 12f);
                case BuildingType.ScienceCenter:
                    return new Vector3(5f, 3.5f, 5f);
                case BuildingType.Hangar:
                    return new Vector3(15f, 5f, 15f);
                case BuildingType.Barricade:
                    return new Vector3(4.6f, 1.6f, 2.2f);
                case BuildingType.ListeningPost:
                    return new Vector3(2.6f, 4.2f, 2.6f);
                case BuildingType.SupplyDepot:
                    return new Vector3(3.8f, 2.4f, 3.8f);
                case BuildingType.PumpStation:
                    return new Vector3(3.4f, 2.8f, 3.4f);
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
            if (_modelMaterials.Count > 0)
            {
                float modelAlpha = transparent ? 0.45f : 1f;
                for (int i = 0; i < _modelMaterials.Count; i++)
                {
                    Material instance = _modelMaterials[i];
                    if (instance == null)
                    {
                        continue;
                    }

                    Color color = instance.HasProperty("_BaseColor")
                        ? instance.GetColor("_BaseColor")
                        : instance.color;
                    color.a = modelAlpha;
                    if (instance.HasProperty("_BaseColor"))
                    {
                        instance.SetColor("_BaseColor", color);
                    }

                    if (instance.HasProperty("_Color"))
                    {
                        instance.SetColor("_Color", color);
                    }

                    ApplySurfaceMode(instance, transparent);
                }

                return;
            }

            if (_material == null)
            {
                return;
            }

            Color baseColor = _baseColor;
            baseColor.a = transparent ? 0.45f : 1f;
            if (_material.HasProperty("_BaseColor"))
            {
                _material.SetColor("_BaseColor", baseColor);
            }

            if (_material.HasProperty("_Color"))
            {
                _material.SetColor("_Color", baseColor);
            }

            ApplySurfaceMode(_material, transparent);
        }

        private static void ApplySurfaceMode(Material material, bool transparent)
        {
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", transparent ? 1f : 0f);
            }

            if (material.HasProperty("_Blend"))
            {
                material.SetFloat("_Blend", 0f);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat(
                    "_SrcBlend",
                    (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat(
                    "_DstBlend",
                    (float)(transparent
                        ? BlendMode.OneMinusSrcAlpha
                        : BlendMode.Zero));
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", transparent ? 0f : 1f);
            }

            if (transparent)
            {
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Geometry;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _modelMaterials.Count; i++)
            {
                Material instance = _modelMaterials[i];
                if (instance != null)
                {
                    Destroy(instance);
                }
            }

            _modelMaterials.Clear();
        }
    }
}
