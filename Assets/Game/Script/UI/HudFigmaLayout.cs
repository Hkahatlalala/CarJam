using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Lays the gameplay HUD out like the approved Figma frame "06 In-game" (412x917):
    /// white "finished" card, blue LEVEL badge with an orange goal pill, white settings
    /// button, cream timer bar with clock, track and blue time pill, then the booster
    /// tray and the green RUN button lifted off the bottom edge. Sizes are the Figma
    /// numbers scaled to the 1080-wide canvas. Game logic and references are untouched:
    /// the old plates are only hidden and the existing labels are moved and restyled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudFigmaLayout : MonoBehaviour
    {
        private const float K = 1080f / 412f;   // Figma px -> canvas units (canvas matches width)
        private const float TopInset = 30f;     // Figma px kept for the status bar above the top row

        private static readonly Color32 Beige = new Color32(0xE9, 0xD7, 0xAE, 255);
        private static readonly Color32 CardShadow = new Color32(0x2B, 0x6F, 0xA8, 89);
        private static readonly Color32 Cream = new Color32(0xFF, 0xF7, 0xE6, 255);

        private Button run;
        private UiRoundedBox runFace;
        private bool built;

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
                var hud = root.transform.Find("SafeArea/GameplayHUD");
                if (hud != null && hud.GetComponent<HudFigmaLayout>() == null) hud.gameObject.AddComponent<HudFigmaLayout>();
            }
        }

        private void Awake() => Build();

        private void Start()
        {
            // Header and footer heights changed: let the board camera and the sky refit.
            FindFirstObjectByType<BoardCameraAutoFit>()?.RefreshFraming();
            FindFirstObjectByType<SkyBackdrop>()?.RefreshPresentation();
        }

        private void LateUpdate()
        {
            if (run == null || runFace == null) return;
            Color tint = run.interactable ? Color.white : new Color(.78f, .78f, .78f, 1f);
            if (runFace.color != tint) runFace.color = tint;
        }

        private static float F(float figma) => figma * K;

        private void Build()
        {
            if (built) return;
            built = true;
            var hud = (RectTransform)transform;
            var header = hud.Find("Header") as RectTransform;
            var footer = hud.Find("Footer") as RectTransform;
            if (header == null || footer == null) return;
            BuildHeader(header);
            BuildFooter(footer);
        }

        // ---------------------------------------------------------------- top bar + timer
        private void BuildHeader(RectTransform header)
        {
            HideGraphic(header);
            var divider = header.Find("HeaderDivider");
            if (divider != null) divider.gameObject.SetActive(false);
            // Down to the bottom of the timer bar and its shadow: the board fits below this.
            header.sizeDelta = new Vector2(header.sizeDelta.x, F(159 - TopInset) + F(4.2f) + 6f);

            var finished = header.Find("FinishedTarget") as RectTransform;
            if (finished != null)
            {
                Place(finished, new Vector2(0, 1), new Vector2(0, 1), new Vector2(F(13), -F(46 - TopInset)), new Vector2(F(106), F(57)));
                HideGraphic(finished);
                Face(finished, Color.white, Color.white, F(16.9f), F(2.11f), Beige, F(4.2f), CardShadow, false);
                var car = finished.Find("CarCheck") as RectTransform;
                if (car != null) Place(car, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(F(5), F(3)), new Vector2(F(48), F(48)));
                var count = finished.Find("ArrivalCount") as RectTransform;
                if (count != null)
                {
                    Place(count, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(F(76), F(7)), new Vector2(F(50), F(28)));
                    Style(count, F(23.2f), new Color32(0x1E, 0x4F, 0xC2, 255), null, 0);
                }
                var caption = finished.Find("FinishedCaption") as RectTransform;
                if (caption != null)
                {
                    Place(caption, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(F(76), -F(11.5f)), new Vector2(F(50), F(11)));
                    Style(caption, F(8.45f), new Color32(0x8A, 0x7A, 0x5A, 255), null, 0);
                }
            }

            var badge = header.Find("LevelBadge") as RectTransform;
            if (badge != null)
            {
                Place(badge, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -F(39 - TopInset)), new Vector2(F(150), F(53)));
                HideGraphic(badge);
                Face(badge, new Color32(0x3B, 0x7C, 0xF0, 255), new Color32(0x0E, 0x3B, 0xC4, 255), F(19), F(3.17f),
                    new Color32(0x0A, 0x2A, 0x8A, 255), F(4.2f), new Color32(0x06, 0x1C, 0x63, 255), false);
                var level = badge.Find("LevelLabel") as RectTransform;
                if (level != null)
                {
                    Place(level, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, F(3)), new Vector2(F(140), F(31)));
                    Style(level, F(25.3f), Cream, new Color32(0x0A, 0x2A, 0x8A, 255), .22f);
                }

                // Orange goal pill overlapping the bottom of the badge; the goal text moves into it.
                var pill = NewRect("GoalRule", header);
                pill.SetSiblingIndex(badge.GetSiblingIndex() + 1);
                Place(pill, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -F(88 - TopInset)), new Vector2(F(116), F(23)));
                var pillFace = pill.gameObject.AddComponent<UiRoundedBox>();
                pillFace.Configure(UiRoundedBox.Shape.RoundRect, new Color32(0xFF, 0xC2, 0x4A, 255), new Color32(0xF0, 0x7A, 0x12, 255),
                    F(11.6f), F(2.11f), new Color32(0xFF, 0xE7, 0xA8, 255), 0, Color.clear);
                pillFace.raycastTarget = false;
                var goal = badge.Find("Brand") as RectTransform;
                if (goal != null)
                {
                    goal.SetParent(pill, false);
                    Stretch(goal, F(5), 0, F(5), 0);
                    Style(goal, F(11.6f), Color.white, new Color32(0x9A, 0x3F, 0x05, 255), .22f);
                }
            }

            var settings = header.Find("SettingsButton") as RectTransform;
            if (settings != null)
            {
                Place(settings, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-F(13), -F(44 - TopInset)), new Vector2(F(55), F(55)));
                HideGraphic(settings);
                Face(settings, Color.white, Color.white, F(16.9f), F(2.11f), Beige, F(4.2f), CardShadow, true);
                var gear = settings.Find("Gear") as RectTransform;
                if (gear != null) Place(gear, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(F(38), F(38)));
            }

            var timer = header.Find("TimerDisplay") as RectTransform;
            if (timer != null) BuildTimer(timer);
        }

        private static void BuildTimer(RectTransform timer)
        {
            timer.anchorMin = new Vector2(0, 1); timer.anchorMax = new Vector2(1, 1); timer.pivot = new Vector2(.5f, 1);
            timer.anchoredPosition = new Vector2(0, -F(117 - TopInset)); timer.sizeDelta = new Vector2(-F(26), F(42));
            HideGraphic(timer);
            Face(timer, new Color32(0xFF, 0xF7, 0xE0, 255), new Color32(0xFF, 0xF7, 0xE0, 255), F(21.1f), F(3.17f), Beige, F(4.2f), CardShadow, false);

            var clockSprite = Resources.Load<Sprite>("CarJamUI/clock");
            if (clockSprite != null)
            {
                var clock = NewRect("Clock", timer);
                clock.SetSiblingIndex(1);
                Place(clock, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(F(6), 0), new Vector2(F(32), F(32)));
                var image = clock.gameObject.AddComponent<Image>();
                image.sprite = clockSprite; image.preserveAspect = true; image.raycastTarget = false;
            }

            var track = timer.Find("TimeTrack") as RectTransform;
            if (track != null)
            {
                Place(track, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(F(44), 0), new Vector2(F(249), F(19)));
                var trackImage = track.GetComponent<RoundedHudImage>();
                if (trackImage != null) { trackImage.color = new Color32(0xD9, 0xCB, 0xA8, 255); trackImage.SetRadius(F(9.5f)); }
                var fill = track.Find("TimeFill") as RectTransform;
                if (fill != null)
                {
                    Stretch(fill, 0, 0, 0, 0);
                    fill.GetComponent<RoundedHudImage>()?.SetRadius(F(9.5f));
                }
                for (int i = 0; i < 3; i++)
                {
                    var mark = track.Find("Threshold" + i);
                    if (mark != null) mark.gameObject.SetActive(false);
                    // Star rating marks sit on the track itself, as in the Figma timer.
                    var star = track.Find("TimeStar" + i) as RectTransform;
                    if (star == null) continue;
                    star.anchorMin = new Vector2(star.anchorMin.x, .5f); star.anchorMax = new Vector2(star.anchorMax.x, .5f);
                    star.pivot = new Vector2(.5f, .5f); star.anchoredPosition = Vector2.zero; star.sizeDelta = new Vector2(F(27), F(27));
                }
            }

            var label = timer.Find("TimerLabel") as RectTransform;
            if (label != null)
            {
                var pill = NewRect("TimeValue", timer);
                Place(pill, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-F(7), 0), new Vector2(F(78), F(32)));
                var face = pill.gameObject.AddComponent<UiRoundedBox>();
                face.Configure(UiRoundedBox.Shape.RoundRect, new Color32(0x3F, 0x86, 0xF5, 255), new Color32(0x14, 0x48, 0xD0, 255), F(15.9f), 0, Color.clear, 0, Color.clear);
                face.raycastTarget = false;
                label.SetParent(pill, false);
                Stretch(label, F(3), 0, F(3), 0);
                Style(label, F(19), Color.white, new Color32(0x0B, 0x2F, 0x96, 255), .18f);
                // White on the blue pill; the last seconds turn yellow instead of red.
                timer.GetComponent<GameplayTimerView>()?.SetColors(Color.white, new Color32(0xFF, 0xE1, 0x4D, 255));
            }
        }

        // ---------------------------------------------------------------- booster tray + RUN
        private void BuildFooter(RectTransform footer)
        {
            HideGraphic(footer);
            const float bottom = 38f, row = 65f;
            // Up to the top of the booster count badges: the board fits above this.
            footer.sizeDelta = new Vector2(footer.sizeDelta.x, F(bottom + row + 9));

            var tray = footer.Find("BoosterTray") as RectTransform;
            if (tray != null)
            {
                foreach (var group in tray.GetComponents<LayoutGroup>()) group.enabled = false;
                foreach (var fitter in tray.GetComponents<ContentSizeFitter>()) fitter.enabled = false;
                Place(tray, Vector2.zero, Vector2.zero, new Vector2(F(13), F(bottom)), new Vector2(F(65 + 76 * 2), F(row)));
                string[] names = { "BigRoadButton", "LockedBooster2", "ShowLineButton" };
                for (int i = 0; i < names.Length; i++)
                {
                    var slot = tray.Find(names[i]) as RectTransform;
                    if (slot == null) continue;
                    Place(slot, Vector2.zero, Vector2.zero, new Vector2(F(76 * i), 0), new Vector2(F(65), F(65)));
                }
            }

            var runRect = footer.Find("RunButton") as RectTransform;
            if (runRect != null)
            {
                Place(runRect, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-F(13), F(bottom)), new Vector2(F(156), F(61)));
                HideGraphic(runRect);
                runFace = Face(runRect, new Color32(0x7E, 0xDB, 0x3C, 255), new Color32(0x3C, 0xA2, 0x1A, 255), F(30.5f), F(4.23f),
                    new Color32(0xFF, 0xF4, 0xDC, 255), F(5.3f), new Color32(0x2B, 0x7A, 0x10, 255), true);
                run = runRect.GetComponent<Button>();

                var oldIcon = runRect.Find("PlayIcon");
                if (oldIcon != null) oldIcon.gameObject.SetActive(false);
                var play = NewRect("PlayTriangle", runRect);
                Place(play, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(F(42), 0), new Vector2(F(27), F(25)));
                play.localRotation = Quaternion.Euler(0, 0, -90); // the triangle shape points up
                var playFace = play.gameObject.AddComponent<UiRoundedBox>();
                playFace.Configure(UiRoundedBox.Shape.Triangle, Cream, Cream, 0, F(2.6f), new Color32(0x1E, 0x5E, 0x0C, 255), 0, Color.clear);
                playFace.raycastTarget = false;

                var label = runRect.Find("Label") as RectTransform;
                if (label != null)
                {
                    Stretch(label, F(60), 0, F(22), 0);
                    Style(label, F(31.7f), Cream, new Color32(0x2B, 0x7A, 0x10, 255), .22f);
                }
            }

            // Booster hints float just above the tray.
            foreach (var hintName in new[] { "BigRoadHint", "ShowLineHint" })
            {
                var hint = footer.Find(hintName) as RectTransform;
                if (hint != null) hint.anchoredPosition = new Vector2(hint.anchoredPosition.x, F(bottom + row + 14));
            }
        }

        // ---------------------------------------------------------------- helpers
        private static UiRoundedBox Face(RectTransform owner, Color top, Color bottom, float radius, float border, Color borderColor,
            float shadow, Color shadowColor, bool receivesTaps)
        {
            var rect = NewRect("FigmaFace", owner);
            rect.SetSiblingIndex(0);
            Stretch(rect, 0, 0, 0, 0);
            var face = rect.gameObject.AddComponent<UiRoundedBox>();
            face.Configure(UiRoundedBox.Shape.RoundRect, top, bottom, radius, border, borderColor, shadow, shadowColor);
            // Taps on a child bubble up to the Button on the owner.
            face.raycastTarget = receivesTaps;
            return face;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void HideGraphic(Component owner)
        {
            var graphic = owner.GetComponent<Graphic>();
            if (graphic != null) graphic.enabled = false;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor; rect.anchorMax = anchor; rect.pivot = pivot;
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Style(Component owner, float size, Color color, Color32? outline, float outlineWidth)
        {
            var text = owner.GetComponent<TMP_Text>();
            if (text == null) return;
            text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = size * .45f; text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.color = color;
            text.outlineWidth = outline.HasValue ? outlineWidth : 0f;
            if (outline.HasValue) text.outlineColor = outline.Value;
        }
    }
}
