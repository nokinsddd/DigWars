using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Логи новой симуляции. Компилируются только в Editor, в билд не попадают.
    /// </summary>
    internal static class SimulationDebug
    {
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Log(string message)
        {
            Debug.Log("<color=#7FD8C8>[Sim]</color> " + message);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Warn(string message)
        {
            Debug.LogWarning("<color=#7FD8C8>[Sim]</color> " + message);
        }
    }
}
