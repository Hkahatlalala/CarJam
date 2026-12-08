#if UNITY_EDITOR
using System;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class CarJamCheatSetup
    {
        static readonly Color Navy = new Color32(26, 56, 81, 255);
        static readonly Color Cream = new Color32(255, 249, 235, 255);
        static readonly Color Blue = new Color32(61, 122, 216, 255);
        static readonly Color Pink = new Color32(244, 94, 131, 255);
        static Material surface;
        static TMP_FontAsset font;
        [MenuItem("CarJam/Cheats/Install Hidden Menu And Hearts")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play first.");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            surface = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/SmoothHud.mat");
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/LevelCatalog.asset");
            foreach (string name in new[] { "HomeScreen", "MainGame" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/" + name + ".unity");
                var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
                Transform old = canvas.transform.Find("CheatAndLives");
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                RectTransform root = Rect("CheatAndLives", canvas.transform); Fill(root);
                Canvas overlay = root.gameObject.AddComponent<Canvas>(); overlay.renderMode = RenderMode.ScreenSpaceOverlay; overlay.overrideSorting = true; overlay.sortingOrder = 1000;
                overlay.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                root.gameObject.AddComponent<GraphicRaycaster>();
                RectTransform safe = Rect("SafeArea", root); Fill(safe); safe.gameObject.AddComponent<UiSafeArea>();
                var controller = root.gameObject.AddComponent<CheatMenuController>();
                Button tab = Button("CheatTab", safe, "CHEAT", Navy, new Vector2(116, 72), Vector2.zero, 23);
                tab.GetComponent<RectTransform>().anchorMin = tab.GetComponent<RectTransform>().anchorMax = new Vector2(0, .5f);
                tab.GetComponent<RectTransform>().pivot = new Vector2(0, .5f); tab.GetComponent<RectTransform>().anchoredPosition = new Vector2(10, 0);
                tab.gameObject.AddComponent<CanvasGroup>().alpha = .32f;
                RectTransform passwordOverlay = Overlay("PasswordOverlay", root);
                RectTransform passwordSafe = Rect("SafeArea", passwordOverlay); Fill(passwordSafe); passwordSafe.gameObject.AddComponent<UiSafeArea>();
                RectTransform passwordCard = Box("PasswordCard", passwordSafe, Cream, new Vector2(790, 430), Vector2.zero);
                Text("Title", passwordCard, "PASSWORD", 48, Navy, new Vector2(680, 70), new Vector2(0, 139));
                TMP_InputField password = Input("PasswordInput", passwordCard, false, new Vector2(660, 100), new Vector2(0, 25));
                password.contentType = TMP_InputField.ContentType.Password; password.characterLimit = 64;
                TMP_Text error = Text("Error", passwordCard, "", 27, Pink, new Vector2(660, 52), new Vector2(0, -53));
                Button cancel = Button("Cancel", passwordCard, "CANCEL", Navy, new Vector2(310, 85), new Vector2(-175, -139), 31);
                Button submit = Button("Submit", passwordCard, "OPEN", Blue, new Vector2(310, 85), new Vector2(175, -139), 31);
                RectTransform menuOverlay = Overlay("CheatMenuOverlay", root);
                RectTransform menuSafe = Rect("SafeArea", menuOverlay); Fill(menuSafe); menuSafe.gameObject.AddComponent<UiSafeArea>();
                RectTransform card = Box("CheatMenuCard", menuSafe, Cream, new Vector2(790, 760), Vector2.zero);
                Text("Title", card, "CHEAT MENU", 50, Navy, new Vector2(680, 76), new Vector2(0, 298));
                TMP_Text summary = Text("HeartsSummary", card, "HEARTS: 5 / 5", 30, Pink, new Vector2(700, 55), new Vector2(0, 228));
                TMP_Text range = Text("LevelRange", card, "LEVEL 1 - 20", 29, Navy, new Vector2(700, 45), new Vector2(0, 162));
                TMP_InputField level = Input("LevelInput", card, true, new Vector2(330, 92), new Vector2(-165, 83));
                Button jump = Button("Jump", card, "GO", Blue, new Vector2(285, 92), new Vector2(185, 83), 34);
                Button win = Button("WinLevel", card, "WIN LEVEL", new Color32(98, 194, 61, 255), new Vector2(660, 92), new Vector2(0, -38), 34);
                Button infinite = Button("InfiniteHearts", card, "INFINITE HEARTS: OFF", new Color32(165, 129, 223, 255), new Vector2(660, 92), new Vector2(0, -155), 31);
                TMP_Text message = Text("Message", card, "", 25, Navy, new Vector2(660, 66), new Vector2(0, -242));
                Button close = Button("Close", card, "CLOSE", Navy, new Vector2(330, 76), new Vector2(0, -319), 30);
                var data = new SerializedObject(controller);
                Set("catalog", catalog); Set("game", UnityEngine.Object.FindFirstObjectByType<GameManager>()); Set("loader", UnityEngine.Object.FindFirstObjectByType<LevelLoader>());
                Set("tab", tab); Set("submitPassword", submit); Set("cancelPassword", cancel); Set("jump", jump); Set("win", win); Set("infinite", infinite); Set("close", close);
                Set("passwordPanel", passwordOverlay.gameObject); Set("menuPanel", menuOverlay.gameObject); Set("passwordInput", password); Set("levelInput", level);
                Set("passwordError", error); Set("summary", summary); Set("message", message); Set("range", range); Set("infiniteLabel", infinite.GetComponentInChildren<TMP_Text>());
                data.ApplyModifiedPropertiesWithoutUndo();
                void Set(string key, UnityEngine.Object value) => data.FindProperty(key).objectReferenceValue = value;
                BuildHearts(safe, name == "MainGame");
                tab.gameObject.SetActive(false); passwordOverlay.gameObject.SetActive(false); menuOverlay.gameObject.SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets(); Debug.Log("[CarJam][Cheats] Hidden password menu and five-heart HUD installed in Home/Main; no G action.");
        }
        static void BuildHearts(RectTransform parent, bool gameplay)
        {
            RectTransform panel = Box("HeartsStatus", parent, Cream, new Vector2(gameplay ? 225 : 250, 88), Vector2.zero);
            panel.anchorMin = panel.anchorMax = gameplay ? Vector2.one : new Vector2(0, 1);
            panel.pivot = gameplay ? Vector2.one : new Vector2(0, 1);
            panel.anchoredPosition = gameplay ? new Vector2(-24, -280) : new Vector2(24, -24);
            var heart = Rect("Heart", panel); Place(heart, new Vector2(47, 47), new Vector2(-73, 0));
            var icon = heart.gameObject.AddComponent<HeartIconGraphic>(); icon.color = Pink; icon.raycastTarget = false;
            TMP_Text count = Text("Count", panel, "5 / 5", 33, Navy, new Vector2(135, 44), new Vector2(28, 16));
            TMP_Text recovery = Text("Recovery", panel, "FULL", 18, Navy, new Vector2(150, 32), new Vector2(28, -22));
            var view = panel.gameObject.AddComponent<LivesStatusView>(); var data = new SerializedObject(view);
            data.FindProperty("countLabel").objectReferenceValue = count; data.FindProperty("recoveryLabel").objectReferenceValue = recovery; data.ApplyModifiedPropertiesWithoutUndo();
        }
        static RectTransform Overlay(string name, Transform parent)
        {
            var value = Rect(name, parent); Fill(value); var image = value.gameObject.AddComponent<Image>(); image.color = new Color(0, .04f, .08f, .57f); return value;
        }
        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5; go.transform.SetParent(parent, false); return go.GetComponent<RectTransform>();
        }
        static void Fill(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        static void Place(RectTransform rect, Vector2 size, Vector2 position) { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position; }
        static RectTransform Box(string name, Transform parent, Color color, Vector2 size, Vector2 position)
        {
            var rect = Rect(name, parent); Place(rect, size, position); var image = rect.gameObject.AddComponent<RoundedHudImage>(); image.color = color; image.material = surface; image.SetRadius(28); return rect;
        }
        static TMP_Text Text(string name, Transform parent, string text, float size, Color color, Vector2 dimensions, Vector2 position)
        {
            var rect = Rect(name, parent); Place(rect, dimensions, position); var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.fontSize = size; label.text = text; label.color = color; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis; return label;
        }
        static Button Button(string name, Transform parent, string title, Color color, Vector2 size, Vector2 position, float fontSize)
        {
            var rect = Box(name, parent, color, size, position); var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<RoundedHudImage>();
            var colors = button.colors; colors.highlightedColor = new Color(.94f, .97f, 1); colors.pressedColor = new Color(.78f, .84f, .91f); colors.disabledColor = new Color(.55f, .58f, .62f); button.colors = colors;
            Text("Label", rect, title, fontSize, Cream, size - new Vector2(16, 4), Vector2.zero); return button;
        }
        static TMP_InputField Input(string name, Transform parent, bool number, Vector2 size, Vector2 position)
        {
            var rect = Box(name, parent, Color.white, size, position); var input = rect.gameObject.AddComponent<TMP_InputField>();
            RectTransform viewport = Rect("Viewport", rect); Fill(viewport); viewport.offsetMin = new Vector2(22, 10); viewport.offsetMax = new Vector2(-22, -10); viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text text = Text("Text", viewport, "", 38, Navy, size, Vector2.zero); Fill(text.rectTransform);
            TMP_Text placeholder = Text("Placeholder", viewport, number ? "LEVEL" : "PASSWORD", 32, new Color(.3f, .4f, .5f, .5f), size, Vector2.zero); Fill(placeholder.rectTransform);
            input.textViewport = viewport; input.textComponent = text; input.placeholder = placeholder; input.targetGraphic = rect.GetComponent<RoundedHudImage>();
            input.lineType = TMP_InputField.LineType.SingleLine; input.characterLimit = number ? 6 : 64;
            if (number) { input.contentType = TMP_InputField.ContentType.IntegerNumber; input.keyboardType = TouchScreenKeyboardType.NumberPad; }
            return input;
        }
    }
}
#endif
