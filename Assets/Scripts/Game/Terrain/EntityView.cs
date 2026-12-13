using UnityEngine;
using EntityId = PvpRts.Core.Sim.EntityId;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Общая основа выделяемых сущностей представления: юнит или здание.
    /// Иерархия живёт во view-слое; симуляция остаётся data-oriented.
    /// </summary>
    public abstract class EntityView : MonoBehaviour
    {
        public abstract EntityId Id { get; }
        public abstract int OwnerPlayer { get; }
        public abstract bool IsBuilding { get; }
        public abstract string DisplayName { get; }
        public abstract string RoleLabel { get; }
        public abstract void SetSelected(bool selected);

        public bool IsVisible
        {
            get { return gameObject.activeSelf; }
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }
    }
}
