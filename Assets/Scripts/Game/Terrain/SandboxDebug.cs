using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Логи песочницы. Компилируются только в Editor, в билд не попадают.
    /// </summary>
    internal static class SandboxDebug
    {
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Log(string message)
        {
            Debug.Log("<color=#E0B45B>[Sandbox]</color> " + message);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Warn(string message)
        {
            Debug.LogWarning("<color=#E0B45B>[Sandbox]</color> " + message);
        }
    }
}
