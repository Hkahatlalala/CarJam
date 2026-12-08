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
    public static class CarJamBigRoadSetup
    {
        [MenuItem("CarJam/Boosters/Apply Big Road")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            Configure(UnityEngine.Object.FindFirstObjectByType<Canvas>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Big Road] First booster connected; unlock level 4, player inventory, target selection.");
        }

        internal static void Configure(Canvas canvas)
        {
            if (canvas == null) throw new InvalidOperationException("MainGame Canvas missing.");
            Transform hud = canvas.transform.Find("SafeArea/GameplayHUD");
            Transform tray = hud.Find("Footer/BoosterTray");
            Transform slot = tray.Find("BigRoadButton") ?? tray.Find("LockedBooster1");
            if (slot == null) throw new InvalidOperationException("First booster slot missing.");
            slot.name = "BigRoadButton";
            var button = slot.GetComponent<Button>();
            button.interactable = false;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var face = slot.GetComponent<RoundedHudImage>();
            if (face == null) throw new InvalidOperationException("Apply Smooth HUD first.");
            face.color = new Color32(208, 218, 226, 255);
            button.targetGraphic = face;
            var colors = button.colors; colors.disabledColor = Color.white; button.colors = colors;
            if (slot.GetComponent<ButtonFeedback>() == null) slot.gameObject.AddComponent<ButtonFeedback>();
            Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/SmoothHud.mat");
            const string selectionPath = "Assets/Game/Art/Materials/BigRoadSelection.mat";
            Material selectionMaterial = AssetDatabase.LoadAssetAtPath<Material>(selectionPath);
            if (selectionMaterial == null)
            {
                selectionMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                selectionMaterial.SetColor("_BaseColor", new Color32(255, 204, 75, 255));
                selectionMaterial.SetFloat("_Cull", 0);
                AssetDatabase.CreateAsset(selectionMaterial, selectionPath);
            }
            var lockIcon = slot.Find("Lock").GetComponent<HudIconGraphic>();
            lockIcon.rectTransform.sizeDelta = new Vector2(66, 66);
            lockIcon.rectTransform.anchoredPosition = new Vector2(0, 20);
            HudIconGraphic icon = Child<HudIconGraphic>(slot, "BigRoadIcon", new Vector2(82, 82), new Vector2(0, 20));
            icon.material = material; icon.raycastTarget = false;
            var iconData = new SerializedObject(icon);
            iconData.FindProperty("kind").enumValueIndex = (int)HudIconKind.BigRoad;
            iconData.ApplyModifiedPropertiesWithoutUndo();
            icon.gameObject.SetActive(false);
            TMP_Text count = Label(slot, "BoosterCount", "LV 4", 30, new Vector2(-8, 40), new Vector2(0, -43));
            count.rectTransform.anchorMin = new Vector2(0, .5f);
            count.rectTransform.anchorMax = new Vector2(1, .5f);

            Transform previousHint = hud.Find("BigRoadHint");
            if (previousHint != null) UnityEngine.Object.DestroyImmediate(previousHint.gameObject);
            RoundedHudImage hint = Child<RoundedHudImage>(hud.Find("Footer"), "BigRoadHint", new Vector2(-64, 42), new Vector2(0, 172));
            hint.rectTransform.anchorMin = Vector2.zero; hint.rectTransform.anchorMax = new Vector2(1, 0);
            hint.rectTransform.pivot = new Vector2(.5f, 0);
            hint.material = material; hint.SetRadius(24); hint.color = new Color32(255, 244, 207, 255); hint.raycastTarget = false;
            TMP_Text hintLabel = Label(hint.transform, "Label", "Choose an empty road", 30, new Vector2(-24, -8), Vector2.zero);
            hintLabel.rectTransform.anchorMin = Vector2.zero; hintLabel.rectTransform.anchorMax = Vector2.one;
            hint.gameObject.SetActive(false);

            var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            var booster = game.GetComponent<BigRoadBooster>() ?? game.gameObject.AddComponent<BigRoadBooster>();
            var data = new SerializedObject(booster);
            Set("levelLoader", UnityEngine.Object.FindFirstObjectByType<LevelLoader>());
            Set("button", button); Set("countLabel", count); Set("lockIcon", lockIcon.gameObject);
            Set("roadIcon", icon.gameObject); Set("hintCard", hint.gameObject); Set("hintLabel", hintLabel);
            Set("selectionMaterial", selectionMaterial);
            data.ApplyModifiedPropertiesWithoutUndo();
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            void Set(string field, UnityEngine.Object value) => data.FindProperty(field).objectReferenceValue = value;
        }

        private static T Child<T>(Transform parent, string name, Vector2 size, Vector2 position) where T : Component
        {
            Transform old = parent.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size; rect.anchoredPosition = position;
            return rect.gameObject.AddComponent<T>();
        }
        private static TMP_Text Label(Transform parent, string name, string text, float size, Vector2 dimensions, Vector2 position)
        {
            var label = Child<TextMeshProUGUI>(parent, name, dimensions, position);
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            label.fontSize = label.fontSizeMax = size; label.fontSizeMin = size - 4; label.enableAutoSizing = true;
            label.color = new Color32(28, 58, 87, 255); label.text = text;
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            return label;
        }
    }
}
#endif
