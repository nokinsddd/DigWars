using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Вертикальный маркер точки сбора: столб с флагом и диском на земле.
    /// Показывается только для выделенных зданий, у которых задана точка выхода.
    /// </summary>
    public sealed class RallyPointMarkers
    {
        private static readonly Color MarkerColor = new Color32(230, 125, 20, 255);

        private readonly List<GameObject> _markers = new List<GameObject>();
        private Transform _root;
        private Material _material;

        public void Initialize(Transform parent)
        {
            var rootObject = new GameObject("Rally Markers");
            if (parent != null)
            {
                rootObject.transform.SetParent(parent, false);
            }

            _root = rootObject.transform;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            _material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            if (_material.HasProperty("_BaseColor"))
            {
                _material.SetColor("_BaseColor", MarkerColor);
            }

            if (_material.HasProperty("_Color"))
            {
                _material.SetColor("_Color", MarkerColor);
            }
        }

        public void Refresh(TerrainGrid grid, IReadOnlyList<int> cells)
        {
            int count = cells != null ? cells.Count : 0;
            if (grid == null)
            {
                count = 0;
            }

            for (int i = 0; i < count; i++)
            {
                GameObject marker = EnsureMarker(i);
                int cell = cells[i];
                int cellX = cell % grid.Width;
                int cellY = cell / grid.Width;
                marker.transform.position = new Vector3(
                    grid.CellToWorldX(cellX, cellY),
                    0f,
                    grid.CellToWorldZ(cellX, cellY));
                if (!marker.activeSelf)
                {
                    marker.SetActive(true);
                }
            }

            for (int i = count; i < _markers.Count; i++)
            {
                if (_markers[i].activeSelf)
                {
                    _markers[i].SetActive(false);
                }
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _markers.Count; i++)
            {
                if (_markers[i].activeSelf)
                {
                    _markers[i].SetActive(false);
                }
            }
        }

        public void Dispose()
        {
            if (_root != null)
            {
                DestroyObject(_root.gameObject);
            }

            DestroyObject(_material);
            _markers.Clear();
            _root = null;
            _material = null;
        }

        private GameObject EnsureMarker(int index)
        {
            while (_markers.Count <= index)
            {
                var marker = new GameObject($"Rally Marker {_markers.Count}");
                marker.transform.SetParent(_root, false);

                CreatePart(
                    PrimitiveType.Cylinder,
                    "Base",
                    marker.transform,
                    new Vector3(0f, 0.1f, 0f),
                    new Vector3(1.9f, 0.04f, 1.9f));
                CreatePart(
                    PrimitiveType.Cylinder,
                    "Pole",
                    marker.transform,
                    new Vector3(0f, 3.6f, 0f),
                    new Vector3(0.22f, 3.6f, 0.22f));
                CreatePart(
                    PrimitiveType.Cube,
                    "Flag",
                    marker.transform,
                    new Vector3(0.9f, 6.4f, 0f),
                    new Vector3(1.8f, 0.9f, 0.1f));

                marker.SetActive(false);
                _markers.Add(marker);
            }

            return _markers[index];
        }

        private void CreatePart(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                DestroyObject(collider);
            }

            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
