using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    /// <summary>
    /// Turns off the URP Rendering Debugger runtime panel ("Display Stats"). It opens on a three-finger
    /// double tap or quick repeated taps in the Device Simulator, covering the HUD while playing.
    /// The editor window (Window > Analysis > Rendering Debugger) still works.
    /// </summary>
    public static class DisableRuntimeDebugUI
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Disable()
        {
            DebugManager.instance.enableRuntimeUI = false;
            if (DebugManager.instance.displayRuntimeUI) DebugManager.instance.displayRuntimeUI = false;
        }
    }
}
