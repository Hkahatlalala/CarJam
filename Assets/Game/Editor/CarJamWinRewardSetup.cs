#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CarJamEditor
{
    public static class CarJamWinRewardSetup
    {
        private const string Art = "Assets/Game/Art/UI/WinReward/";
        [MenuItem("CarJam/UI/Apply Win Reward Popup")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play first.");
            FMODUnity.EventManager.RefreshBanks();
            Sprite sprite = Import();
            var skin = AssetDatabase.LoadAssetAtPath<HomeSkinAssets>("Assets/Game/Art/UI/HomeSkin/HomeSkin.asset");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            Material titleMaterial = FontMaterial(font, "LevelText", new Color32(255, 242, 210, 255), new Color32(5, 38, 102, 255), .15f);
            Material rewardMaterial = FontMaterial(font, "RewardText", Color.white, new Color32(18, 20, 20, 255), .12f);
            var shader = Shader.Find("CarJam/Win Popup Artwork");
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Win shader is invalid.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "WinArtwork.mat");
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, Art + "WinArtwork.mat"); }
            material.shader = shader; EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material);

            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            skin = AssetDatabase.LoadAllAssetsAtPath("Assets/Game/Art/UI/HomeSkin/HomeSkin.asset").OfType<HomeSkinAssets>().First();
            Canvas canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            Transform root = canvas.transform.Find("Win");
            foreach (Transform child in root.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            root.gameObject.SetActive(false);
            var presenter = root.GetComponent<WinRewardPresenter>() ?? root.gameObject.AddComponent<WinRewardPresenter>();
            var layout = root.GetComponent<WinPopupLayout>() ?? root.gameObject.AddComponent<WinPopupLayout>();
            LevelLoader loader = Object.FindFirstObjectByType<LevelLoader>();
            RectTransform card = Rect(root, "WinCard", Vector2.zero, new Vector2(1120, 1389));
            RectTransform artwork = Rect(card, "Artwork", Vector2.zero, card.sizeDelta);
            var artworkGroup = artwork.gameObject.AddComponent<CanvasGroup>();
            Image image = artwork.gameObject.AddComponent<Image>(); image.sprite = sprite; image.material = material; image.raycastTarget = true;
            TMP_Text level = Text(artwork, "Level", "LEVEL 1", new Vector2(0, 520), new Vector2(710, 145), 136, new Color32(255, 242, 210, 255), font);
            level.fontSharedMaterial = titleMaterial;
            TMP_Text reward = Text(artwork, "RewardCount", "20", new Vector2(0, -306), new Vector2(300, 180), 180, Color.white, font);
            reward.fontSharedMaterial = rewardMaterial;
            RectTransform pile = Rect(artwork, "CoinPileOrigin", new Vector2(0, -125), Vector2.one);
            RectTransform buttonRect = Rect(artwork, "ProgressionButton", new Vector2(0, -494), new Vector2(650, 205));
            var glow = buttonRect.gameObject.AddComponent<HomeSurfaceGraphic>(); glow.Configure(HomeSurfaceGraphic.Surface.Green, 100); glow.color = new Color(1, 1, 1, 0);
            var button = buttonRect.gameObject.AddComponent<Button>(); button.targetGraphic = glow;
            button.transition = Selectable.Transition.None; button.navigation = new Navigation { mode = Navigation.Mode.None };
            // The supplied NEXT artwork is retained; a subtle press flash is drawn over its face.
            var feedback = buttonRect.gameObject.AddComponent<WinNextFeedback>();
            Set(feedback, "face", glow);
            UnityEventTools.AddPersistentListener(button.onClick, loader.HandleProgressionButton);
            RectTransform gold = Badge(root, "Gold", skin.homeCoin != null ? skin.homeCoin : skin.coin, font, out var goldCount, out var goldTarget);
            goldCount.text = "800";
            var arrivalBurst = Rect(gold, "ArrivalBurst", new Vector2(-105, 0), new Vector2(200, 200)).gameObject.AddComponent<GoldCoinBurst>();
            arrivalBurst.raycastTarget = false;
            RectTransform hearts = Badge(root, "Hearts", skin.homePlainHeart != null ? skin.homePlainHeart : skin.heart, font, out var heartStatus, out var heartTarget);
            heartStatus.text = "Full";
            TMP_Text heartCount = Text(hearts, "Count", "5", new Vector2(-105, 0), new Vector2(64, 70), 52, new Color32(255, 248, 231, 255), font);
            heartCount.fontSharedMaterial = titleMaterial;
            var coins = new Image[GoldInventory.MaximumWinReward];
            for (int i = 0; i < coins.Length; i++)
            {
                RectTransform rect = Rect(root, "FlyingCoin" + i, Vector2.zero, Vector2.one * 64);
                coins[i] = rect.gameObject.AddComponent<Image>(); coins[i].sprite = skin.homeCoin != null ? skin.homeCoin : skin.coin;
                coins[i].preserveAspect = true; coins[i].raycastTarget = false; rect.gameObject.SetActive(false);
            }
            Set(presenter, "loader", loader); Set(presenter, "skin", skin); Set(presenter, "artwork", artwork); Set(presenter, "artworkGroup", artworkGroup);
            Set(presenter, "pile", pile); Set(presenter, "goldTarget", goldTarget); Set(presenter, "goldBadge", gold);
            Set(presenter, "arrivalBurst", arrivalBurst);
            Set(presenter, "level", level); Set(presenter, "goldCount", goldCount); Set(presenter, "rewardCount", reward);
            Set(presenter, "heartCount", heartCount); Set(presenter, "heartStatus", heartStatus); Set(presenter, "heart", heartTarget.GetComponent<Image>()); Set(presenter, "next", button);
            var fields = new SerializedObject(presenter); var array = fields.FindProperty("coins"); array.arraySize = coins.Length;
            for (int i = 0; i < coins.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = coins[i];
            fields.ApplyModifiedPropertiesWithoutUndo();
            Set(layout, "card", card); Set(layout, "gold", gold); Set(layout, "hearts", hearts);
            Set(loader, "winReward", presenter); Set(loader, "progressionButtonLabel", null);
            var polish = canvas.GetComponent<GameplayPolish>();
            if (polish != null)
            {
                Set(polish, "winDetail", null); var data = new SerializedObject(polish); data.FindProperty("winStars").arraySize = 0; data.ApplyModifiedPropertiesWithoutUndo();
            }
            CarJamMechanicFeedbackSetup.BindEvents(Object.FindFirstObjectByType<FeedbackAudio>());
            layout.Refresh(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);

            scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");
            CarJamMechanicFeedbackSetup.BindEvents(Object.FindFirstObjectByType<FeedbackAudio>());
            var view = Object.FindFirstObjectByType<HomeMenuView>();
            if (view != null) view.transform.Find("Header/Coins/Count").GetComponent<TMP_Text>().text = "800";
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);

            scene = EditorSceneManager.OpenScene(CarJamLoadingSetup.ScenePath);
            var loading = Object.FindFirstObjectByType<LoadingScreenController>();
            Set(loading, "levelCatalog", AssetDatabase.LoadAssetAtPath<LevelCatalog>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:LevelCatalog").First())));
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("[CarJam][WinReward] Win.png installed, 800G wallet, 20/40/60 rewards, coin flights and FMOD event bound. Early Next progression configured.");
        }
        private static RectTransform Badge(Transform root, string name, Sprite icon, TMP_FontAsset font, out TMP_Text text, out RectTransform target)
        {
            var rect = Rect(root, name, Vector2.zero, new Vector2(312, 92));
            var surface = rect.gameObject.AddComponent<HomeSurfaceGraphic>(); surface.Configure(HomeSurfaceGraphic.Surface.Cream, 46); surface.raycastTarget = false;
            target = Rect(rect, "Icon", new Vector2(-105, 0), new Vector2(98, 98));
            var image = target.gameObject.AddComponent<Image>(); image.sprite = icon; image.preserveAspect = true; image.raycastTarget = false;
            text = Text(rect, "Value", name == "Gold" ? "800" : "Full", new Vector2(39, 0), new Vector2(200, 72), 48, new Color32(20, 64, 107, 255), font);
            return rect;
        }
        private static Material FontMaterial(TMP_FontAsset font, string name, Color face, Color outline, float thickness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
            if (material == null) { material = new Material(font.material); AssetDatabase.CreateAsset(material, Art + name + ".mat"); }
            material.SetColor(ShaderUtilities.ID_FaceColor, face); material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, thickness); material.EnableKeyword("OUTLINE_ON");
            EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material); return material;
        }
        private static Sprite Import()
        {
            string path = Art + "Win.png"; AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048; importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static TMP_Text Text(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize, Color color, TMP_FontAsset font)
        {
            var label = Rect(parent, name, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = label.fontSizeMax = fontSize; label.fontSizeMin = 18; label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center; label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = color; label.raycastTarget = false; return label;
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.gameObject.layer = 5; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
        private static void Set(Object target, string field, Object value)
        {
            var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
