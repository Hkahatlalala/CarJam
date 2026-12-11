using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// "NEW BOOSTER!" intro shown once, on the level where a booster unlocks (Big Road L4, Freeze Time L7,
    /// Show Line L9). Matches Figma "13/14/15 Intro ...": no frame, just an 80% black layer over the game with
    /// the booster icon, its name and one line on how it works. Tap anywhere to close. The game is paused while
    /// it is open. Seen state is kept in PlayerPrefs ("CarJam.Intro.Booster.&lt;Id&gt;").
    /// Added at runtime to the GameManager object, so no scene wiring is needed.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(GameManager))]
    public sealed class BoosterIntroPopup : MonoBehaviour
    {
        private sealed class Intro
        {
            public string id, name, line1, line2, sprite;
            public int level;
            public Color glow;
        }

        private static readonly Intro[] Intros =
        {
            new Intro { id = "BigRoad", level = BoosterInventory.BigRoadUnlockLevel, name = "BIG ROAD", sprite = "booster_bigroad",
                line1 = "Tap a straight, corner or T road", line2 = "to turn it into a 4-way crossroad.", glow = new Color32(255, 205, 87, 255) },
            new Intro { id = "FreezeTime", level = BoosterInventory.FreezeTimeUnlockLevel, name = "FREEZE TIME", sprite = "booster_freezetime",
                line1 = "Tap to stop the clock", line2 = "for " + Mathf.RoundToInt(BoosterInventory.FreezeTimeSeconds) + " seconds.", glow = new Color32(110, 190, 255, 255) },
            new Intro { id = "ShowLine", level = BoosterInventory.ShowLineUnlockLevel, name = "SHOW LINE", sprite = "booster_showline",
                line1 = "Tap a car to turn the roads", line2 = "into its path home.", glow = new Color32(190, 140, 255, 255) },
        };

        public const string SeenKeyPrefix = "CarJam.Intro.Booster.";
        private const float FigmaWidth = 412f, FigmaHeight = 917f;

        private GameManager game;
        private LevelLoader levelLoader;
        private LevelData observedLevel;
        private GameObject view;
        private Intro showing;
        private float openedAt;
        private bool pausedByPopup;
        private static Sprite glowSprite;

        public bool IsOpen => view != null;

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
            var manager = FindFirstObjectByType<GameManager>();
            if (manager != null && manager.GetComponent<BoosterIntroPopup>() == null)
                manager.gameObject.AddComponent<BoosterIntroPopup>();
        }

        public static bool HasSeen(string id) => PlayerPrefs.GetInt(SeenKeyPrefix + id, 0) == 1;

        public static void ResetSeen()
        {
            foreach (var intro in Intros) PlayerPrefs.DeleteKey(SeenKeyPrefix + intro.id);
            PlayerPrefs.Save();
        }

        private void Awake() => game = GetComponent<GameManager>();

        private void OnDestroy()
        {
            if (pausedByPopup && game != null) game.SetPaused(false);
        }

        private void Update()
        {
            if (view != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) HandleTap(); // Android back
            if (levelLoader == null) levelLoader = FindFirstObjectByType<LevelLoader>();
            LevelData loaded = levelLoader != null ? levelLoader.LoadedLevel : null;
            if (!ReferenceEquals(observedLevel, loaded))
            {
                observedLevel = loaded;
                if (view != null) Close(markSeen: false);
                if (loaded != null)
                {
                    int levelNumber = levelLoader.CurrentLevelIndex + 1;
                    foreach (var intro in Intros)
                    {
                        if (intro.level != levelNumber || HasSeen(intro.id)) continue;
                        StartCoroutine(OpenNextFrame(intro, loaded));
                        break;
                    }
                }
            }
        }

        private IEnumerator OpenNextFrame(Intro intro, LevelData level)
        {
            // Let the HUD and board finish their own first-frame setup, then wait for any other popup (settings) to close.
            yield return null;
            while (game != null && game.IsPaused) yield return null;
            if (!ReferenceEquals(observedLevel, level) || HasSeen(intro.id) || view != null) yield break;
            Open(intro);
        }

        private void Open(Intro intro)
        {
            showing = intro;
            openedAt = Time.unscaledTime;
            view = BuildView(intro);
            if (game != null && !game.IsPaused) { game.SetPaused(true); pausedByPopup = true; }
            StartCoroutine(Animate(view));
        }

        private void Close(bool markSeen)
        {
            if (markSeen && showing != null)
            {
                PlayerPrefs.SetInt(SeenKeyPrefix + showing.id, 1);
                PlayerPrefs.Save();
            }
            if (view != null) Destroy(view);
            view = null;
            showing = null;
            if (pausedByPopup && game != null) game.SetPaused(false);
            pausedByPopup = false;
        }

        private void HandleTap()
        {
            if (Time.unscaledTime - openedAt < .45f) return; // ignore the tap that may still be in flight from the level start
            Close(markSeen: true);
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Arrive, .5f);
        }

        // ---------- view (Figma px, 412 x 917, scaled by width like the rest of the game) ----------

        private GameObject BuildView(Intro intro)
        {
            var root = new GameObject("BoosterIntroPopup", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = 5;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(FigmaWidth, FigmaHeight);
            scaler.matchWidthOrHeight = 0f;
            EnsureEventSystem();

            // Full-screen 80% black layer; it also takes every tap.
            var dim = MakeRect("Dim", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, .8f);
            var button = dim.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(HandleTap);

            // Content column, centred a little above the middle of the screen (icon centre at 40% height in Figma).
            var content = MakeRect("Content", root.transform, new Vector2(.5f, .6f), new Vector2(.5f, .6f), Vector2.zero, new Vector2(FigmaWidth, 420f));
            TMP_FontAsset font = FindGameFont();

            var glow = MakeRect("Glow", content, Half, Half, new Vector2(0f, 0f), new Vector2(240f, 240f));
            var glowImage = glow.gameObject.AddComponent<Image>();
            glowImage.sprite = GetGlowSprite();
            glowImage.color = new Color(intro.glow.r, intro.glow.g, intro.glow.b, .55f);
            glowImage.raycastTarget = false;

            var icon = MakeRect("Icon", content, Half, Half, Vector2.zero, new Vector2(155f, 161f));
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = Resources.Load<Sprite>("CarJamUI/" + intro.sprite);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            Label("Kicker", content, "NEW BOOSTER!", 22f, new Color32(255, 205, 87, 255), new Vector2(0f, 150f), font);
            var nameLabel = Label("Name", content, intro.name, 45f, Color.white, new Vector2(0f, -118f), font);
            nameLabel.outlineWidth = .22f;
            nameLabel.outlineColor = new Color32(24, 60, 160, 255);
            Label("Description", content, intro.line1 + "\n" + intro.line2, 19f, new Color32(235, 240, 248, 255), new Vector2(0f, -180f), font, 60f);
            Label("Hint", content, "Tap anywhere to continue", 15.5f, new Color32(170, 180, 195, 255), new Vector2(0f, -245f), font);
            return root;
        }

        private static readonly Vector2 Half = new Vector2(.5f, .5f);

        private static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = Half;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return rect;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, Vector2 position, TMP_FontAsset font, float height = 40f)
        {
            var rect = MakeRect(name, parent, Half, Half, position, new Vector2(FigmaWidth - 16f, height));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static TMP_FontAsset FindGameFont()
        {
            foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (text.font != null && text.font.name.StartsWith("Fredoka")) return text.font;
            return TMP_Settings.defaultFontAsset;
        }

        private static Sprite GetGlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Intro glow", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + .5f) / size * 2f - 1f, dy = (y + .5f) / size * 2f - 1f;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.SmoothStep(1f, 0f, d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
            return glowSprite;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        private static IEnumerator Animate(GameObject root)
        {
            var group = root.AddComponent<CanvasGroup>();
            var icon = root.transform.Find("Content/Icon");
            float t = 0f;
            while (root != null && t < .35f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / .2f);
                if (icon != null)
                {
                    float k = Mathf.Clamp01(t / .35f);
                    float s = 1f + 2.70158f * Mathf.Pow(k - 1f, 3) + 1.70158f * Mathf.Pow(k - 1f, 2); // ease-out-back from 0 to 1
                    icon.localScale = Vector3.one * Mathf.Lerp(.6f, 1f, s);
                }
                yield return null;
            }
            if (root != null)
            {
                group.alpha = 1f;
                if (icon != null) icon.localScale = Vector3.one;
            }
        }
    }
}
