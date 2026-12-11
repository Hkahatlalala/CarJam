using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Applies the approved Figma HUD to the booster tray at runtime: the 3D booster
    /// icons (and the grey padlock tile while a booster is locked) replace the old
    /// flat buttons, the tray loses its backing plate and each unlocked booster shows
    /// its remaining uses in a red badge. Positions come from HudFigmaLayout.
    /// The booster logic lives in BigRoadBooster, FreezeTimeBooster (middle slot) and ShowLineBooster.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudBoosterSkin : MonoBehaviour
    {
        private sealed class Slot
        {
            public Transform button, lockNode, iconNode;
            public Image art;
            public Sprite readySprite;
            public Button control;
            public string ready;
            public bool alwaysLocked;
            public TMP_Text countLabel, badgeText;
            public GameObject badge;
            public int shownCount = -1;
        }

        private Slot[] slots;
        private BigRoadBooster bigRoad;
        private GameManager game;
        private Sprite locked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Attach();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        private static void Attach()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var tray = FindDeep(root.transform, "BoosterTray");
                if (tray != null && tray.GetComponent<HudBoosterSkin>() == null) tray.gameObject.AddComponent<HudBoosterSkin>();
            }
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeep(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private void Start()
        {
            locked = Resources.Load<Sprite>("CarJamUI/booster_locked");
            bigRoad = FindFirstObjectByType<BigRoadBooster>();
            game = FindFirstObjectByType<GameManager>();
            var plate = GetComponent<Graphic>();
            if (plate != null) plate.enabled = false;
            slots = new[]
            {
                Make("BigRoadButton", "BigRoadIcon", "booster_bigroad", false),
                Make("LockedBooster2", null, "booster_freezetime", false),
                Make("ShowLineButton", "ShowLineIcon", "booster_showline", false),
            };
        }

        private Slot Make(string buttonName, string iconName, string sprite, bool alwaysLocked)
        {
            var button = transform.Find(buttonName);
            if (button == null) return null;
            var slot = new Slot { button = button, lockNode = button.Find("Lock"), iconNode = iconName != null ? button.Find(iconName) : null, alwaysLocked = alwaysLocked, ready = sprite };

            // The flat plate is switched off; the new art below receives the taps instead
            // (clicks on a child bubble up to the Button on this object).
            var face = button.GetComponent<Graphic>();
            if (face != null) face.enabled = false;
            slot.control = button.GetComponent<Button>();
            slot.readySprite = sprite != null ? Resources.Load<Sprite>("CarJamUI/" + sprite) : null;

            var rect = new GameObject("BoosterArt", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5; rect.SetParent(button, false); rect.SetSiblingIndex(0);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(-6, -6); rect.offsetMax = new Vector2(6, 6);
            slot.art = rect.gameObject.AddComponent<Image>();
            slot.art.preserveAspect = true; slot.art.raycastTarget = true;
            slot.art.sprite = slot.readySprite != null && !alwaysLocked ? slot.readySprite : locked;
            // Short drop shadow, as approved in Figma (y 2, small blur).
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .3f); shadow.effectDistance = new Vector2(0, -5.5f);

            // No booster names under the buttons (Figma "06 In-game"); a red count badge sits
            // on the top-right corner of each unlockable booster instead.
            slot.countLabel = button.Find("BoosterCount")?.GetComponent<TMP_Text>();
            if (!alwaysLocked) slot.badge = MakeBadge(button, slot.countLabel != null ? slot.countLabel.font : null, out slot.badgeText);
            return slot;
        }

        private static GameObject MakeBadge(Transform button, TMP_FontAsset font, out TMP_Text label)
        {
            const float k = 1080f / 412f;
            var rect = new GameObject("CountBadge", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5; rect.SetParent(button, false); rect.SetAsLastSibling();
            rect.anchorMin = rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(-5.5f * k, 4.5f * k); rect.sizeDelta = new Vector2(27 * k, 27 * k);
            var face = rect.gameObject.AddComponent<UiRoundedBox>();
            face.Configure(UiRoundedBox.Shape.Ellipse, new Color32(0xFF, 0x5A, 0x4E, 255), new Color32(0xD3, 0x23, 0x1C, 255), 0, 2.11f * k, Color.white, 0, Color.clear);
            face.raycastTarget = false;
            var textRect = new GameObject("Count", typeof(RectTransform)).GetComponent<RectTransform>();
            textRect.gameObject.layer = 5; textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            label = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            label.enableAutoSizing = true; label.fontSizeMax = 14.8f * k; label.fontSizeMin = 8; label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return rect.gameObject;
        }

        private void LateUpdate()
        {
            if (slots == null) return;
            foreach (var slot in slots)
            {
                if (slot == null) continue;
                bool isLocked = slot.alwaysLocked || (slot.lockNode != null && slot.lockNode.gameObject.activeSelf);
                HideGraphics(slot.lockNode);
                HideGraphics(slot.iconNode);
                Sprite wanted = isLocked || slot.readySprite == null ? locked : slot.readySprite;
                if (slot.art.sprite != wanted) slot.art.sprite = wanted;
                bool armed = (bigRoad != null && bigRoad.IsArmed && slot.ready == "booster_bigroad") ||
                    (game != null && game.TimerFrozen && slot.ready == "booster_freezetime");
                bool dim = !isLocked && !armed && slot.control != null && !slot.control.interactable;
                Color tint = dim ? new Color(.78f, .78f, .78f, 1) : Color.white;
                if (slot.art.color != tint) slot.art.color = tint;
                if (slot.countLabel != null && slot.countLabel.enabled) slot.countLabel.enabled = false;
                if (slot.badge != null)
                {
                    if (slot.badge.activeSelf == isLocked) slot.badge.SetActive(!isLocked);
                    int count = slot.ready == "booster_bigroad" ? BoosterInventory.BigRoadCount :
                        slot.ready == "booster_freezetime" ? BoosterInventory.FreezeTimeCount : BoosterInventory.ShowLineCount;
                    if (!isLocked && count != slot.shownCount) { slot.shownCount = count; slot.badgeText.text = count.ToString(); }
                }
                slot.art.rectTransform.localScale = Vector3.one * (armed ? 1.1f : 1f);
            }
        }

        private static void HideGraphics(Transform node)
        {
            if (node == null) return;
            foreach (var graphic in node.GetComponentsInChildren<Graphic>(true)) if (graphic.enabled) graphic.enabled = false;
        }
    }
}
