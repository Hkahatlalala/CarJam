using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Applies the approved Figma HUD to the booster tray at runtime: the 3D booster
    /// icons (and the grey padlock tile while a booster is locked) replace the old
    /// flat buttons, the tray loses its backing plate and each slot gets a label.
    /// The existing booster logic (BigRoadBooster, ShowLineBooster) is untouched.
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
        }

        private Slot[] slots;
        private BigRoadBooster bigRoad;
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
            var plate = GetComponent<Graphic>();
            if (plate != null) plate.enabled = false;
            slots = new[]
            {
                Make("BigRoadButton", "BigRoadIcon", "booster_bigroad", "Big Road", false),
                Make("LockedBooster2", null, null, "Locked", true),
                Make("ShowLineButton", "ShowLineIcon", "booster_showline", "Show Line", false),
            };
        }

        private Slot Make(string buttonName, string iconName, string sprite, string label, bool alwaysLocked)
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
            shadow.effectColor = new Color(0, 0, 0, .3f); shadow.effectDistance = new Vector2(0, -4);

            var font = GetComponentInChildren<TMP_Text>(true);
            var caption = new GameObject("Caption", typeof(RectTransform)).GetComponent<RectTransform>();
            caption.gameObject.layer = 5; caption.SetParent(button, false);
            caption.anchorMin = new Vector2(.5f, 0); caption.anchorMax = new Vector2(.5f, 0); caption.pivot = new Vector2(.5f, 1);
            var size = ((RectTransform)button).rect.size;
            caption.sizeDelta = new Vector2(size.x * 1.6f, size.y * .3f); caption.anchoredPosition = new Vector2(0, -size.y * .06f);
            var text = caption.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font.font;
            text.text = label; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            text.enableAutoSizing = true; text.fontSizeMax = size.y * .24f; text.fontSizeMin = 8;
            text.color = new Color32(0x8A, 0x7A, 0x59, 255);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return slot;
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
                bool dim = !isLocked && slot.control != null && !slot.control.interactable;
                Color tint = dim ? new Color(.78f, .78f, .78f, 1) : Color.white;
                if (slot.art.color != tint) slot.art.color = tint;
                bool armed = bigRoad != null && bigRoad.IsArmed && slot.ready == "booster_bigroad";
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
