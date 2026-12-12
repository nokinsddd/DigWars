using PvpRts.Core.Terrain;
using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Визуальный рабочий: капсула на полу пещеры.
    /// </summary>
    public sealed class WorkerView : MonoBehaviour
    {
        private WorkerState _worker;
        private Vector3 _baseScale;
        private const float BodyHeight = 2.1f;

        public WorkerState Worker
        {
            get { return _worker; }
        }

        public static WorkerView Create(Transform parent, WorkerState worker, Material material)
        {
            GameObject workerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            workerObject.name = $"Worker {worker.Id} P{worker.Team + 1}";
            workerObject.transform.SetParent(parent, false);
            workerObject.transform.localScale = new Vector3(1.4f, BodyHeight, 1.4f);

            MeshRenderer renderer = workerObject.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var view = workerObject.AddComponent<WorkerView>();
            view._worker = worker;
            view._baseScale = workerObject.transform.localScale;
            view.UpdateView();
            return view;
        }

        public void UpdateView()
        {
            if (_worker == null)
            {
                return;
            }

            transform.position = new Vector3(_worker.WorldX, BodyHeight, _worker.WorldZ);
        }

        public void SetSelected(bool selected)
        {
            transform.localScale = selected
                ? new Vector3(_baseScale.x * 1.25f, _baseScale.y, _baseScale.z * 1.25f)
                : _baseScale;
        }
    }
}
