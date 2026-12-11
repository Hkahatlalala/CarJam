#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CarJam;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CarJamEditor
{
    /// <summary>Temporary: logs why board taps are ignored (CarJam > Debug > Board Input Probe). Safe to delete.</summary>
    public static class CarJamBoardProbe
    {
        [MenuItem("CarJam/Debug/Board Input Probe")]
        private static void Probe()
        {
            var sb = new StringBuilder("[CarJam][Probe] ");
            var game = Object.FindFirstObjectByType<GameManager>();
            if (game == null) { Debug.Log(sb + "no GameManager"); return; }
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            object Field(string n) => typeof(GameManager).GetField(n, F)?.GetValue(game);
            sb.Append($"State={game.State} Paused={game.IsPaused} ready={Field("isReady")} timer={game.RemainingTimeSeconds:0.0} frozen={game.TimerFrozen} ");
            sb.Append($"InputGate={(game.InputGate == null ? "null" : game.InputGate.GetType().Name)} CanPlay={LivesInventory.CanPlay} lives={LivesInventory.Count} ");
            sb.Append($"ignoreThrough={Field("ignoreInputThroughFrame")} frame={Time.frameCount} timeScale={Time.timeScale} ");
            var show = game.GetComponent<ShowLineBooster>(); var big = game.GetComponent<BigRoadBooster>();
            sb.Append($"showLine armed={show?.IsArmed} applying={show?.IsApplying} bigRoad armed={big?.IsArmed} ");
            var press = Field("boardPress") as UnityEngine.InputSystem.InputAction;
            sb.Append($"boardPress={(press == null ? "null" : press.enabled.ToString())} queue={(Field("pendingBoardPresses") as System.Collections.ICollection)?.Count}\n");
            sb.Append($"presses captured={game.BoardPressesCaptured} last: {game.LastPressTrace}\n");
            var ts = UnityEngine.InputSystem.Touchscreen.current; var ms = UnityEngine.InputSystem.Mouse.current;
            sb.Append($"touch={(ts == null ? "none" : ts.name + " pressed=" + ts.primaryTouch.press.isPressed + " enabled=" + ts.enabled)} mouse={(ms == null ? "none" : ms.name + " pressed=" + ms.leftButton.isPressed + " enabled=" + ms.enabled)}\n");
            int animating = 0, locked = 0, total = 0;
            if (game.GridManager != null)
                foreach (var t in game.GridManager.Tiles) { total++; if (t.IsAnimating) animating++; if (!t.IsRotatable) locked++; }
            sb.Append($"tiles={total} animating={animating} notRotatable={locked}\n");
            var cam = Field("inputCamera") as Camera;
            if (cam != null && game.GridManager != null && EventSystem.current != null)
            {
                var hits = new List<RaycastResult>();
                foreach (var t in game.GridManager.Tiles)
                {
                    Vector2 p = cam.WorldToScreenPoint(t.transform.position);
                    hits.Clear();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, hits);
                    if (hits.Count > 0) sb.Append($"UI over tile {t.name} @{p}: {Path(hits[0].gameObject.transform)}\n");
                }
            }
            if (cam != null && game.GridManager != null)
            {
                int mask = LayerMask.GetMask("Tiles"), miss = 0;
                foreach (var t in game.GridManager.Tiles)
                {
                    var ray = cam.ScreenPointToRay(cam.WorldToScreenPoint(t.transform.position));
                    if (!Physics.Raycast(ray, out RaycastHit hit, 500f, mask, QueryTriggerInteraction.Ignore) || hit.collider.GetComponent<RoadTile>() != t)
                    { miss++; if (miss <= 3) sb.Append($"tile {t.name} not hit by its own ray (hit {(hit.collider ? hit.collider.name : "nothing")})\n"); }
                }
                sb.Append($"camera={cam.name} pixelRect={cam.pixelRect} screen={Screen.width}x{Screen.height} tileRayMisses={miss}\n");
            }
            Debug.Log(sb.ToString());
        }
        private static string Path(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
    }
}
#endif
