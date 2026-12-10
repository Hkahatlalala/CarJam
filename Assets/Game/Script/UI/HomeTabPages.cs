using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Builds the Shop, Rank, Garage and Cards tab pages at runtime from the
    /// approved Figma layouts (Android Compact frame, 412 px wide). Every page is
    /// laid out in Figma pixels inside a "Design" node that is scaled to the
    /// screen width, so coordinates below can be compared 1:1 with Figma.
    /// The Home navigation bar stays on top; the pages sit just below it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HomeTabPages : MonoBehaviour
    {
        private const float Width = 412;
        private const string Cream = "#FFF4DC";
        private static readonly string[] Tabs = { "Shop", "Rank", "Garage", "Cards" };

        private HomeSkinLayout layout;
        private HomeMenuView menu;
        private LevelCatalog catalog;
        private TMP_FontAsset font;
        private RectTransform root, toast, confirm;
        private TMP_Text toastText;
        private Coroutine toastRoutine;
        private readonly Dictionary<string, RectTransform> pages = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Material> outlineMaterials = new Dictionary<string, Material>();
        private Rect builtBounds, builtSafe;
        private float height, topInset, bottomInset;
        private string current;
        private int garageFilter, rankTab, rankFilter;
        private string lastState;

        // Shown on the Buy buttons. Exam build: nothing is charged, confirming a purchase just grants the pack.
        private const string StarterPrice = "$0.99", MegaPrice = "$9.99";
        private static readonly string[] CoinPrices = { "$0.99", "$1.99", "$2.99", "$4.99", "$8.99", "$14.99" };

        public bool IsOpen => current != null;
        public bool IsConfirmOpen => confirm != null && confirm.gameObject.activeSelf;

        /// <summary>Android back: closes the purchase confirmation first. Returns true when it handled the press.</summary>
        public bool HandleBack()
        {
            if (!IsConfirmOpen) return false;
            CloseConfirm();
            return true;
        }
        public string Current => current;

        public void Initialize(HomeMenuView owner, LevelCatalog levels)
        {
            menu = owner; catalog = levels;
            layout = GetComponent<HomeSkinLayout>();
            var reference = transform.Find("Header/Coins/Count");
            var label = reference != null ? reference.GetComponent<TMP_Text>() : GetComponentInChildren<TMP_Text>(true);
            font = label != null ? label.font : TMP_Settings.defaultFontAsset;
        }

        public void Show(string tab)
        {
            if (System.Array.IndexOf(Tabs, tab) < 0) { Hide(); return; }
            current = tab;
            CloseConfirm();
            EnsureBuilt();
            foreach (var pair in pages) pair.Value.gameObject.SetActive(pair.Key == tab);
            root.gameObject.SetActive(true);
            RefreshPage(tab);
        }

        public void Hide()
        {
            current = null;
            CloseConfirm();
            if (root != null) root.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (current == null || layout == null) return;
            if (layout.ScreenBounds != builtBounds || layout.SafeBounds != builtSafe) { Rebuild(); return; }
            string state = GoldInventory.Count + "|" + LocalPlayerProfile.Avatar + "|" + HighestLevel + "|" + GarageInventory.Version;
            if (state != lastState) RefreshPage(current);
        }

        private int HighestLevel => catalog != null ? LevelProgress.GetHighestUnlockedLevelNumber(catalog.Count) : 1;

        // ------------------------------------------------------------------ build

        private void EnsureBuilt()
        {
            if (root == null || layout == null || layout.ScreenBounds != builtBounds || layout.SafeBounds != builtSafe) Rebuild();
        }

        private void Rebuild()
        {
            if (root != null) Destroy(root.gameObject);
            pages.Clear(); confirm = null;
            if (layout == null) layout = GetComponent<HomeSkinLayout>();
            Rect screen = layout != null && layout.ScreenBounds.width > 0 ? layout.ScreenBounds : ((RectTransform)transform).rect;
            Rect safe = layout != null && layout.SafeBounds.width > 0 ? layout.SafeBounds : screen;
            builtBounds = layout != null ? layout.ScreenBounds : screen; builtSafe = layout != null ? layout.SafeBounds : safe;

            root = new GameObject("TabPages", typeof(RectTransform)).GetComponent<RectTransform>();
            root.gameObject.layer = 5; root.SetParent(transform, false);
            var navigation = transform.Find("Navigation");
            root.SetSiblingIndex(navigation != null ? navigation.GetSiblingIndex() : transform.childCount - 1);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = screen.center; root.sizeDelta = screen.size;

            float scale = screen.width / Width;
            height = screen.height / scale;
            topInset = Mathf.Max(0, screen.yMax - safe.yMax) / scale;
            // The navigation bar is 126 units of the 853-unit Home layout, plus the bottom safe-area lift.
            float navScale = safe.width / 853f, lift = Mathf.Max(0, safe.yMin - screen.yMin);
            bottomInset = (HomeSkinLayout.NavigationBarHeight * navScale + lift) / scale;

            var design = new GameObject("Design", typeof(RectTransform)).GetComponent<RectTransform>();
            design.gameObject.layer = 5; design.SetParent(root, false);
            design.anchorMin = design.anchorMax = design.pivot = new Vector2(0, 1);
            design.anchoredPosition = Vector2.zero; design.sizeDelta = new Vector2(Width, height); design.localScale = Vector3.one * scale;

            pages["Shop"] = BuildShop(design);
            pages["Rank"] = BuildRank(design);
            pages["Garage"] = BuildGarage(design);
            pages["Cards"] = BuildCards(design);

            toast = Node(design, "Toast", 56, height - bottomInset - 96, 300, 52);
            Box(toast, "Back", 0, 0, 300, 52, "#16306A", "#0B1A44", 26, 3, Cream, 4, "#00000059");
            toastText = Text(toast, "Label", "", 0, 0, 300, 52, 20, "#FFF7E6", "#0B1A44");
            toast.gameObject.SetActive(false);

            foreach (var pair in pages) pair.Value.gameObject.SetActive(pair.Key == current);
            root.gameObject.SetActive(current != null);
            if (current != null) RefreshPage(current);
        }

        private RectTransform Page(RectTransform design, string name)
        {
            var page = Node(design, name, 0, 0, Width, height);
            // Blocks taps from reaching the Home screen underneath.
            var blocker = page.gameObject.AddComponent<Image>(); blocker.color = Color.clear;
            return page;
        }

        private void TitleBand(RectTransform page, string title)
        {
            float band = 104 + topInset;
            Box(page, "TitleBand", 0, 0, Width, band, "#1A3478", "#0E1C4A");
            Box(page, "TitleLine", 0, band - 4, Width, 4, Cream);
            var plate = Box(page, "Title", 81, 22 + topInset, 250, 60, "#FFD54A", "#F5A51A", 20, 4, Cream, 5, "#B4520A");
            Text(plate.rectTransform, "Label", title, 0, 0, 250, 60, 38, "#FFF7E6", "#B4520A");
        }

        private RectTransform Scroll(RectTransform page, string name, float y, float contentHeight)
        {
            float viewHeight = Mathf.Max(80, height - bottomInset - y);
            var viewport = Node(page, name, 0, y, Width, viewHeight);
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Node(viewport, "Content", 0, 0, Width, contentHeight + 24);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.viewport = viewport; scroll.content = content;
            scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 30;
            return content;
        }

        // ------------------------------------------------------------------ Shop

        private RectTransform BuildShop(RectTransform design)
        {
            var page = Page(design, "ShopPage");
            Box(page, "Background", 0, 0, Width, height, "#3A3F47", "#23262C");
            float top = 108 + topInset;
            var c = Scroll(page, "ShopScroll", top, 960);
            float y = 14;
            Section(c, y, "Special Offer", "#FF5A4E", "#D3231C", "#931410"); y += 54;

            var starter = Box(c, "StarterPack", 23, y, 366, 210, "#A85BEB", "#6E25B8", 24, 4, Cream, 6, "#00000059").rectTransform;
            var tag = Box(starter, "Tag", -4, 14, 150, 38, "#FF5A4E", "#D3231C", 12, 3, Cream);
            Text(tag.rectTransform, "Label", "Starter Pack", 0, 0, 150, 38, 22, "#FFF7E6", "#931410");
            // Discount badge pinned on the card's top-right corner.
            var badge = Box(starter, "Discount", 366 - 44, -14, 58, 58, "#FF7A3A", "#E0281C", 29, 3, Cream, 3, "#00000059", 1, UiRoundedBox.Shape.Ellipse);
            Text(badge.rectTransform, "Label", "-90%", 0, 0, 58, 58, 17, "#FFFFFF", "#000000");
            Rotate(badge.rectTransform, 15);
            Box(starter, "InsetHearts", 12, 64, 70, 128, "#0A1E5A", null, 16, 0, null, 0, null, .35f);
            Icon(starter, "ic_infinite_heart", 18, 80, 58, 52); Text(starter, "Time", "1h", 12, 138, 70, 30, 22, "#FFFFFF", "#000000");
            Box(starter, "InsetItems", 90, 64, 112, 128, "#0A1E5A", null, 16, 0, null, 0, null, .35f);
            Item(starter, "booster_bigroad", 100, 76, 44, 44, "x1"); Item(starter, "booster_showline", 150, 76, 44, 44, "x1"); Item(starter, "ic_heart", 126, 132, 40, 34, "x1");
            Icon(starter, "ic_coins", 221, 40, 120, 92); Text(starter, "Coins", "1,000", 217, 124, 128, 32, 26, "#FFFFFF", "#000000");
            BuyButton(starter, 208, 160, 146, 40, 22, "Starter Pack", "ic_coins", StarterPrice, () => Claim("Starter Pack", 1000, 1, 1, 1, 3600));
            y += 226;

            var mega = Box(c, "MegaPack", 23, y, 366, 206, "#FFF4E2", "#F5E1B8", 24, 4, "#FFD54A", 6, "#00000059").rectTransform;
            // Clip the ribbon to the card's rounded shape (a RectMask2D would leave square corners).
            mega.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            // Diagonal "BEST" ribbon across the top-left corner, clipped by the card's rounded mask.
            var best = Box(mega, "Best", 24 - 56, 24 - 12, 112, 24, "#FF5A4E", "#D3231C", 0, 2, Cream);
            Text(best.rectTransform, "Label", "BEST", 0, 0, 112, 24, 15, "#FFFFFF", "#000000");
            Rotate(best.rectTransform, 45);
            Icon(mega, "ic_coins", 36, 10, 140, 106); Text(mega, "Coins", "10,000", 26, 98, 160, 34, 28, "#FFFFFF", "#000000");
            Icon(mega, "ic_infinite_heart", 248, 10, 56, 50); Text(mega, "Time", "24h", 272, 46, 50, 24, 18, "#FFFFFF", "#000000");
            Item(mega, "booster_bigroad", 196, 72, 44, 44, "x5"); Item(mega, "booster_showline", 252, 72, 44, 44, "x5"); Item(mega, "ic_heart", 306, 74, 40, 36, "x5");
            // Footer sits inside the 4 px border; its bottom corners use the border's inner radius (24 - 4).
            var footer = Box(mega, "Footer", 4, 134, 358, 68, "#3F86F5", "#1448D0", 20);
            footer.SetSquareCorners(true, false);
            var bar = footer.rectTransform;
            Box(bar, "Line", 0, 0, 358, 3, Cream);
            Text(bar, "Name", "Mega Pack", 16, 9, 176, 52, 28, "#FFF7E6", "#0B2F96", TextAlignmentOptions.Left);
            BuyButton(bar, 196, 13, 146, 44, 22, "Mega Pack", "ic_coins", MegaPrice, () => Claim("Mega Pack", 10000, 5, 5, 5, 86400));
            y += 222;

            Section(c, y, "Coins", "#FFC24A", "#F07A12", "#9A3F05"); y += 56;
            int[] amounts = { 100, 500, 1000, 2500, 5000, 10000 };
            for (int i = 0; i < amounts.Length; i++)
            {
                int amount = amounts[i]; string price = CoinPrices[i], coinIcon = i == 0 ? "ic_coin" : "ic_coins";
                float x = 23 + (i % 3) * 124, yy = y + (i / 3) * 180, sc = .62f + .08f * i;
                var card = Box(c, "Coins" + amount, x, yy, 118, 168, "#3F86F5", "#1448D0", 24, 4, Cream, 6, "#00000059").rectTransform;
                var face = Box(card, "Face", 8, 8, 102, 104, "#FFF4E2", "#F5E1B8", 16).rectTransform;
                Icon(face, coinIcon, 51 - 46 * sc, 6 + (1 - sc) * 30, 92 * sc, 80 * sc);
                Text(face, "Amount", amount.ToString("N0"), 0, 74, 102, 28, 22, "#FFFFFF", "#000000");
                BuyButton(card, 8, 120, 102, 40, 18, amount.ToString("N0") + " Coins", coinIcon, price, () => Claim(amount.ToString("N0") + " coins", amount, 0, 0, 0, 0));
            }
            TitleBand(page, "Shop");
            return page;
        }

        private void Section(RectTransform parent, float y, string label, string top, string bottom, string stroke)
        {
            Box(parent, label + "Bar", 0, y + 17, Width, 6, "#FFE7A8", null, 0, 0, null, 0, null, .9f);
            float w = 34 * 2 + label.Length * 13;
            var plate = Box(parent, label + "Header", (Width - w) / 2, y, w, 40, top, bottom, 14, 3, Cream, 4, "#00000059");
            Text(plate.rectTransform, "Label", label, 0, 0, w, 40, 24, "#FFF7E6", stroke);
        }

        private void Item(RectTransform parent, string sprite, float x, float y, float w, float h, string quantity)
        {
            Icon(parent, sprite, x, y, w, h);
            Text(parent, "Qty", quantity, x + w - 22, y + h - 16, 32, 20, 15, "#FFFFFF", "#000000");
        }

        private void BuyButton(RectTransform parent, float x, float y, float w, float h, float size, string title, string icon, string price, System.Action action)
        {
            // Exam build: the price is shown but no real money is taken; the pack is granted after the player confirms.
            var button = Pill(parent, "Buy", x, y, w, h, "#7EDB3C", "#3CA21A", "#2B7A10", price, size);
            Click(button, () => Confirm(title, icon, "Buy " + title + " for " + price + "?", price, false, action));
        }

        private void Claim(string title, int coins, int bigRoad, int showLine, int hearts, int infiniteSeconds)
        {
            if (coins > 0) GoldInventory.Add(coins);
            if (bigRoad > 0 || showLine > 0) BoosterInventory.Grant(bigRoad, showLine);
            if (hearts > 0) LivesInventory.AddHearts(hearts);
            if (infiniteSeconds > 0) LivesInventory.GrantTimedInfinite(infiniteSeconds);
            if (!GameSfx.Play(GameSfx.Purchase, .85f)) FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.CoinCollect, .6f);
            ShowToast(title + " purchased!");
        }

        // ------------------------------------------------------------------ Rank

        private static readonly (string name, int avatar, string background, string team, int level)[] Rivals =
        {
            ("Player_0815", 2, "#7FD3FF", "Speed Kings", 53), ("Player_2210", 1, "#F07A7A", "Road Masters", 48),
            ("Player_7731", 3, "#9BE07A", "No team", 41), ("Player_5502", 4, "#B79AF0", "Turbo Crew", 39),
            ("Player_1984", 5, "#F0B060", "No team", 37), ("Player_6620", 7, "#7FD3FF", "Drift Club", 35),
            ("Player_4410", 8, "#9BE07A", "No team", 33), ("Player_0099", 0, "#F07A7A", "Drift Club", 30),
            ("Player_3127", 6, "#E3E8EE", "No team", 27), ("Player_8890", 1, "#F0B060", "Turbo Crew", 24),
        };

        private RectTransform BuildRank(RectTransform design)
        {
            var page = Page(design, "RankPage");
            Box(page, "Background", 0, 0, Width, height, "#F3C8FF", "#3D0F73");
            float t = topInset;
            var tabs = Box(page, "MainTabs", 14, 116 + t, 384, 56, "#1F3F99", "#0E1C4A", 20, 4, Cream, 5, "#00000059").rectTransform;
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                var tab = Box(tabs, i == 0 ? "Players" : "Teams", 4 + i * 188, 4, 188, 48, "#4FA8FF", "#1E6BE0", 16);
                Text(tab.rectTransform, "Label", i == 0 ? "Players" : "Teams", 0, 0, 188, 48, 26, "#FFF7E6", "#0B2F96");
                Click(tab.rectTransform, () => { rankTab = index; RefreshRank(); });
            }
            var timer = Box(page, "Timer", 56, 160 + t, 110, 26, "#FF5A4E", "#D3231C", 13, 2, Cream).rectTransform;
            Icon(timer, "clock", 4, 2, 22, 22); Text(timer, "Label", "2d 14h", 28, 0, 80, 26, 17, "#FFFFFF", "#000000", TextAlignmentOptions.Left);
            Box(page, "FilterBar", 10, 198 + t, 392, 58, "#3C0A6E", null, 22, 3, Cream, 0, null, .45f);
            string[] filters = { "Global", "Country", "Hall of Fame" };
            for (int i = 0; i < filters.Length; i++)
            {
                int index = i;
                var pill = Box(page, "Filter" + i, 20 + i * 126, 205 + t, 120, 44, "#C77DFF", "#7A2BD6", 22, 3, Cream, 3, "#4A1585");
                Text(pill.rectTransform, "Label", filters[i], 12, 0, 96, 44, i == 2 ? 16 : 19, "#FFF7E6", "#3A0F70");
                Click(pill.rectTransform, () => { rankFilter = index; RefreshRank(); });
            }
            float listTop = 264 + t;
            var content = Scroll(page, "RankScroll", listTop, Rivals.Length * 77 + 90);
            content.name = "RankList";
            var you = Node(page, "YouRow", 0, height - bottomInset - 84, Width, 76);
            you.gameObject.AddComponent<Image>().color = Color.clear;
            TitleBand(page, "Rank");
            return page;
        }

        private void RefreshRank()
        {
            if (!pages.TryGetValue("Rank", out var page)) return;
            for (int i = 0; i < 2; i++)
            {
                var tab = page.Find("MainTabs/" + (i == 0 ? "Players" : "Teams")).GetComponent<UiRoundedBox>();
                tab.SetColors(C(i == rankTab ? "#4FA8FF" : "#1F3F99"), C(i == rankTab ? "#1E6BE0" : "#0E1C4A"));
            }
            for (int i = 0; i < 3; i++)
            {
                var pill = page.Find("Filter" + i).GetComponent<UiRoundedBox>();
                pill.SetColors(C(i == rankFilter ? "#C77DFF" : "#4B3A7A"), C(i == rankFilter ? "#7A2BD6" : "#2E2258"));
                pill.SetBorder(3, C(i == rankFilter ? Cream : "#8E7BC4"));
            }
            var list = page.Find("RankScroll/RankList") as RectTransform;
            Clear(list);
            int level = HighestLevel, place = 1;
            foreach (var rival in Rivals) if (rival.level > level) place++;
            var rows = new List<(string name, int avatar, string background, string team, int level, bool you)>();
            foreach (var rival in Rivals) rows.Add((rival.name, rival.avatar, rival.background, rival.team, rival.level, false));
            rows.Insert(place - 1, (LocalPlayerProfile.Name, LocalPlayerProfile.Avatar, "#7FD3FF", "No team", level, true));
            if (rankTab == 1)
            {
                rows.Clear();
                rows.Add(("Speed Kings", 2, "#7FD3FF", "12 members", 412, false)); rows.Add(("Road Masters", 1, "#F07A7A", "9 members", 377, false));
                rows.Add(("Turbo Crew", 4, "#B79AF0", "15 members", 351, false)); rows.Add(("Drift Club", 7, "#7FD3FF", "7 members", 298, false));
            }
            for (int i = 0; i < rows.Count; i++) RankRow(list, 4 + i * 77, i + 1, rows[i].avatar, rows[i].background, rows[i].name, rows[i].team, rows[i].level, rows[i].you);
            list.sizeDelta = new Vector2(Width, rows.Count * 77 + 100);
            var you = page.Find("YouRow") as RectTransform;
            Clear(you);
            if (rankTab == 0) RankRow(you, 0, place, LocalPlayerProfile.Avatar, "#7FD3FF", LocalPlayerProfile.Name, "No team", level, true);
        }

        private void RankRow(RectTransform parent, float y, int rank, int avatar, string background, string name, string team, int level, bool you)
        {
            var row = Box(parent, you ? "Row/You" : "Row/" + rank, 12, y, 388, 68, you ? "#9BE86A" : "#FFF8EA", you ? "#4CB82A" : "#F5E1B8", 18, 3, Cream, 5, you ? "#2B7A10" : "#B9A27A").rectTransform;
            if (rank <= 3)
            {
                string[][] medal = { new[] { "#FFE08A", "#F5B31A", "#B4700A" }, new[] { "#E8EEF5", "#9FAEC0", "#5A6B80" }, new[] { "#F5B98A", "#C9733A", "#7A3A12" } };
                var m = medal[rank - 1];
                var outer = Box(row, "Medal", 10, 11, 40, 44, m[0], m[1], 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Hexagon);
                outer.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
                outer.rectTransform.pivot = new Vector2(.5f, .5f); outer.rectTransform.anchoredPosition = new Vector2(31, -34); outer.rectTransform.sizeDelta = new Vector2(44, 40);
                Text(row, "Rank", rank.ToString(), 11, 12, 40, 44, 22, "#FFFFFF", "#000000");
            }
            else Text(row, "Rank", rank.ToString(), 3, 0, 56, 68, rank < 100 ? 24 : 19, you ? "#FFF7E6" : "#16306A", you ? "#000000" : null);
            Avatar(row, avatar, background, 62, 7, 54);
            Text(row, "Name", name, 126, 7, 164, 28, 21, you ? "#0E3A06" : "#16306A", null, TextAlignmentOptions.Left);
            Icon(row, "pf_shield", 126, 37, 20, 22);
            Text(row, "Team", team, 150, 37, 140, 22, 15, you ? "#2B5E12" : "#9A6A3A", null, TextAlignmentOptions.Left);
            Text(row, "LevelLabel", rankTab == 1 ? "Score" : "Level", 294, 7, 82, 20, 14, you ? "#0E3A06" : "#9A6A3A");
            var value = Box(row, "Level", 294, 29, 82, 30, you ? "#1E5A0A" : "#E2D2AE", null, 12, 0, null, 0, null, you ? .5f : 1).rectTransform;
            Text(value, "Value", level.ToString(), 0, 0, 82, 30, 20, you ? "#FFFFFF" : "#16306A", you ? "#000000" : null);
        }

        private void Avatar(RectTransform parent, int avatar, string background, float x, float y, float size)
        {
            float radius = size * .26f;
            var frame = Box(parent, "Avatar", x, y, size, size, "#FFD54A", "#F5A51A", radius, 3, Cream).rectTransform;
            var face = Box(frame, "Face", 4, 4, size - 8, size - 8, background, null, radius - 4).rectTransform;
            Icon(face, "av_" + Mathf.Clamp(avatar, 0, 8), 2, 3, size - 12, size - 14);
        }

        // ------------------------------------------------------------------ Garage

        private RectTransform BuildGarage(RectTransform design)
        {
            var page = Page(design, "GaragePage");
            float t = topInset, stage = 420 + t;
            var sky = Box(page, "Stage", 0, 0, Width, stage, "#5CC6FF", "#BFE9FF").rectTransform;
            Icon(sky, "cloud_1", -30, 120 + t, 130, 60); Icon(sky, "cloud_3", 300, 150 + t, 140, 76); Icon(sky, "cloud_5", 150, 112 + t, 90, 33);
            var coins = Box(sky, "CoinCounter", 290, 118 + t, 112, 40, "#FFF7E0", null, 20, 2, "#E9D7AE", 4, "#1A6FB859").rectTransform;
            Icon(coins, "ic_coin", 4, 5, 30, 30);
            Text(coins, "Count", "0", 36, 0, 72, 40, 19, "#1E4FC2", null, TextAlignmentOptions.Left);
            float g = t - 18;
            Box(sky, "SideDark", 22, 286 + g, 368, 140, "#6B7685", null, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Ellipse);
            Box(sky, "SideDarkFill", 22, 328 + g, 368, 28, "#6B7685");
            Box(sky, "Side", 22, 276 + g, 368, 140, "#8C98A8", null, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Ellipse);
            Box(sky, "SideFill", 22, 328 + g, 368, 20, "#8C98A8");
            foreach (var s in new[] { (60f, 352f, 30f), (150f, 372f, 40f), (260f, 368f, 34f), (330f, 346f, 24f) }) Box(sky, "Streak", s.Item1, s.Item2 + g, s.Item3, 8, "#7A8696", null, 4);
            Box(sky, "Grass", 22, 258 + g, 368, 140, "#6CCB3A", null, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Ellipse);
            Box(sky, "GrassInner", 48, 268 + g, 316, 116, "#7EDB3C", null, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Ellipse);
            Box(sky, "CarShadow", 110, 296 + g, 192, 64, "#1E5A0A", null, 0, 0, null, 0, null, .3f, UiRoundedBox.Shape.Ellipse);
            foreach (var b in new[] { (40f, 262f, 34f), (66f, 254f, 26f), (336f, 262f, 36f), (318f, 254f, 24f) }) Box(sky, "Bush", b.Item1, b.Item2 + g, b.Item3, b.Item3, "#8BE04A", "#2E8A1A", 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Ellipse);
            foreach (var tuft in new[] { (60f, 352f, 1f), (96f, 372f, .8f), (320f, 350f, 1f), (290f, 374f, .8f), (200f, 384f, .7f) })
                foreach (var blade in new[] { (0f, 18f, 18f), (6f, 24f, 0f), (12f, 16f, -20f) })
                {
                    var leaf = Box(sky, "Grass", tuft.Item1 + blade.Item1 * tuft.Item3, tuft.Item2 + g - blade.Item2 * tuft.Item3, 8 * tuft.Item3, blade.Item2 * tuft.Item3, "#3E9A22", null, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Triangle);
                    leaf.rectTransform.localEulerAngles = new Vector3(0, 0, blade.Item3);
                }
            foreach (var f in new[] { (110f, 360f, "#FF5A8A"), (300f, 362f, "#FFD54A"), (250f, 372f, "#FFFFFF") }) Box(sky, "Flower", f.Item1, f.Item2 + g, 10, 10, f.Item3, null, 0, 2, "#FFFFFF", 0, null, 1, UiRoundedBox.Shape.Ellipse);
            Icon(sky, "av_0", 106, 152 + t, 200, 186).name = "SelectedCar";

            Box(page, "ListBackground", 0, stage, Width, height - stage, "#1A6E8A", "#0B3A4E");
            Box(page, "ListLine", 0, stage, Width, 4, Cream);
            Box(page, "FilterBar", 56, stage + 16, 300, 44, "#001E2D", null, 22, 3, Cream, 0, null, .5f);
            string[] filters = { "All", "Owned", "Locked" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var pill = Box(page, "Filter" + i, 60 + i * 97.33f, stage + 20, 97.33f, 36, "#FFD54A", "#F5A51A", 18, 3, Cream, 3, "#B4520A");
                Text(pill.rectTransform, "Label", filters[i], 0, 0, 97.33f, 36, 20, "#FFF7E6", "#B4520A");
                Click(pill.rectTransform, () => { garageFilter = index; RefreshGarage(); });
            }
            var list = Scroll(page, "GarageScroll", stage + 70, 3 * 170);
            list.name = "CarList";
            TitleBand(page, "Garage");
            return page;
        }

        private void RefreshGarage()
        {
            if (!pages.TryGetValue("Garage", out var page)) return;
            int level = HighestLevel, equipped = GarageInventory.Equipped;
            page.Find("Stage/CoinCounter/Count").GetComponent<TMP_Text>().text = GoldInventory.Count.ToString("N0");
            page.Find("Stage/SelectedCar").GetComponent<Image>().sprite = GetSprite("av_" + equipped);
            for (int i = 0; i < 3; i++)
            {
                var pill = page.Find("Filter" + i).GetComponent<UiRoundedBox>();
                bool on = i == garageFilter;
                pill.SetColors(on ? C("#FFD54A") : Color.clear, on ? C("#F5A51A") : Color.clear);
                pill.SetBorder(on ? 3 : 0, C(Cream));
                var label = pill.transform.Find("Label").GetComponent<TMP_Text>();
                var stroke = OutlineMaterial(on ? "#B4520A" : "#0B3A4E");
                if (stroke != null) label.fontSharedMaterial = stroke;
            }
            var list = page.Find("GarageScroll/CarList") as RectTransform;
            Clear(list);
            string[] backgrounds = { "#7FD3FF", "#F07A7A", "#FFE08A", "#9BE07A", "#B79AF0", "#F0B060", "#E3E8EE", "#7FD3FF", "#FFC6D8" };
            int slot = 0;
            for (int car = 0; car < GarageInventory.Count; car++)
            {
                bool owned = GarageInventory.IsOwned(car), locked = GarageInventory.IsLocked(car, level);
                if (garageFilter == 1 && !owned) continue;
                if (garageFilter == 2 && !locked) continue;
                float x = 12 + (slot % 3) * 132, y = 4 + (slot / 3) * 170; slot++;
                bool isEquipped = car == equipped;
                var card = Box(list, "Car" + car, x, y, 124, 158, "#FFF8EA", "#F5E1B8", 20, 4, isEquipped ? "#7EDB3C" : Cream, 5, "#00000059").rectTransform;
                Box(card, "Frame", 8, 8, 108, 82, "#FFD54A", "#F5A51A", 12, 0, null, 3, "#B4700A");
                var face = Box(card, "Face", 12, 12, 100, 74, backgrounds[car], null, 8).rectTransform;
                Icon(face, "av_" + car, 10, 2, 80, 70);
                if (locked)
                {
                    Box(face, "Dim", 0, 0, 100, 74, "#283246", null, 8, 0, null, 0, null, .55f);
                    Icon(card, "booster_locked", 40, 26, 44, 46);
                }
                Text(card, "Name", GarageInventory.Name(car), 4, 93, 116, 22, 15, "#16306A");
                int index = car;
                if (isEquipped) Pill(card, "Equipped", 8, 118, 108, 32, "#7EDB3C", "#3CA21A", "#2B7A10", "Equipped", 15);
                else if (owned) Click(Pill(card, "Select", 8, 118, 108, 32, "#3F86F5", "#1448D0", "#0B2F96", "Select", 16), () => { GarageInventory.Equip(index); GameSfx.Play(GameSfx.Equip, .8f); RefreshGarage(); });
                else if (locked) Click(Pill(card, "Locked", 8, 118, 108, 32, "#8C9AAA", "#5A6B80", "#3A4656", "Lv " + GarageInventory.UnlockLevel(car), 16),
                    () => { Deny(); ShowToast("Reach level " + GarageInventory.UnlockLevel(index) + " to unlock"); });
                else
                {
                    var buy = Pill(card, "Buy", 8, 118, 108, 32, "#7EDB3C", "#3CA21A", "#2B7A10", GarageInventory.Price(car).ToString("N0"), 16);
                    PriceIcon(buy, 108, 32, 22);
                    Click(buy, () =>
                    {
                        int price = GarageInventory.Price(index); string carName = GarageInventory.Name(index);
                        if (GoldInventory.Count < price) { Deny(); ShowToast("Not enough coins"); return; }
                        Confirm(carName, "av_" + index, "Buy " + carName + " for " + price.ToString("N0") + " coins?", price.ToString("N0"), true, () =>
                        {
                            if (GarageInventory.TryBuy(index, HighestLevel))
                            {
                                GarageInventory.Equip(index); ShowToast(carName + " unlocked!");
                                if (!GameSfx.Play(GameSfx.Purchase, .85f)) FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.CoinCollect, .6f);
                            }
                            else { Deny(); ShowToast("Not enough coins"); }
                            RefreshGarage();
                        });
                    });
                }
                if (isEquipped)
                {
                    var check = Box(card, "Check", 102, -8, 28, 28, "#7EDB3C", "#3CA21A", 14, 3, Cream, 0, null, 1, UiRoundedBox.Shape.Ellipse).rectTransform;
                    // Fredoka has no U+2713, so the tick is drawn from two rounded bars instead of a glyph.
                    Rotate(Box(check, "TickShort", 5, 15, 9, 4, "#FFFFFF", null, 2).rectTransform, -45);
                    Rotate(Box(check, "TickLong", 9, 12.5f, 15, 4, "#FFFFFF", null, 2).rectTransform, 48);
                }
            }
            list.sizeDelta = new Vector2(Width, Mathf.Max(1, (slot + 2) / 3) * 170 + 30);
        }

        // ------------------------------------------------------------------ Cards

        private static readonly (string name, string top, string bottom, string light, string reward, string value)[] Albums =
        {
            ("City", "#3F86F5", "#1448D0", "#A9D8FF", "ic_coins", "50"), ("Sport", "#5CCB3A", "#1E7A10", "#C8F5A0", "ic_infinite_heart", "2h"),
            ("Classic", "#2EC4D6", "#0E7F9A", "#B8F2F8", "ic_coins", "100"), ("Eco", "#A85BEB", "#6E25B8", "#E2C6FF", "ic_infinite_heart", "4h"),
            ("Van", "#FFB23A", "#F07A12", "#FFE2A8", "booster_bigroad", "x1"), ("Pickup", "#FF5A8A", "#C21A52", "#FFC6D8", "ic_coins", "200"),
            ("Racing", "#FFD54A", "#E0A012", "#FFF0B0", "ic_coins", "300"), ("Taxi", "#3F86F5", "#1448D0", "#A9D8FF", "booster_showline", "x2"),
            ("Cute", "#5CCB3A", "#1E7A10", "#C8F5A0", "ic_coins", "500"),
        };

        private RectTransform BuildCards(RectTransform design)
        {
            var page = Page(design, "CardsPage");
            float t = topInset;
            var header = Box(page, "Header", 0, 0, Width, 250 + t, "#5CC6FF", "#BFE9FF").rectTransform;
            Icon(header, "cloud_2", -30, 110 + t, 120, 60); Icon(header, "cloud_4", 300, 140 + t, 140, 74); Icon(header, "cloud_6", 120, 30 + t, 90, 40);
            var info = Box(page, "InfoButton", 14, 40 + t, 46, 46, "#4FA8FF", "#1448D0", 23, 3, Cream, 4, "#0B2F96", 1, UiRoundedBox.Shape.Ellipse).rectTransform;
            Text(info, "Label", "i", 0, 0, 46, 46, 30, "#FFFFFF", "#0B2F96");
            Click(info, () => ShowToast("Win levels to collect car cards!"));
            var stars = Box(page, "StarCounter", 326, 34 + t, 72, 72, "#1E6BE0", "#0E1C4A", 36, 4, "#6FD8FF", 0, null, 1, UiRoundedBox.Shape.Ellipse).rectTransform;
            Icon(stars, "star", 12, 10, 48, 48);
            var starCount = Box(page, "StarCount", 330, 90 + t, 64, 24, "#6FD8FF", "#1E9BE8", 12, 2, Cream).rectTransform;
            Text(starCount, "Value", "0", 0, 0, 64, 24, 18, "#FFFFFF", "#000000");
            var plate = Box(page, "TitlePlate", 66, 132 + t, 280, 96, "#5CCB3A", "#1E7A10", 28, 5, "#FFD54A", 8, "#00000059").rectTransform;
            // 28 px side padding so the stroked text never touches the plate's border.
            Text(plate, "Season", "Season 1", 28, 8, 224, 32, 25, "#FFF7E6", "#0E4A06");
            Text(plate, "Title", "CAR COLLECTION", 28, 42, 224, 40, 28, "#FFE07A", "#7A3A05");

            float p = 236 + t;
            Box(page, "PrizeBand", 0, p, Width, 148, "#D93A3A", "#9A1424");
            Box(page, "PrizeLine", 0, p, Width, 4, "#FFD54A");
            Box(page, "PrizePanel", 30, p + 12, 352, 92, "#8A1020", "#6E0C1A", 30);
            Icon(page, "ic_coins", 88, p + 14, 70, 56); Ribbon(page, 82, p + 56, "3000");
            Icon(page, "art_front_car", 172, p + 16, 70, 66);
            Icon(page, "booster_bigroad", 257, p + 16, 46, 48); Icon(page, "booster_showline", 279, p + 22, 42, 44); Ribbon(page, 248, p + 56, "x3");
            var bar = Box(page, "Progress", 51, p + 94, 310, 30, "#16306A", null, 15, 3, "#FFB23A", 3, "#00000059").rectTransform;
            Box(bar, "Fill", 3, 3, 6, 24, "#7EDB3C", "#3CA21A", 10);
            Text(bar, "Value", "2/135", 0, 0, 310, 30, 20, "#FFF7E6", "#000000");
            var prize = Box(page, "GrandPrize", 126, p + 80, 160, 24, "#FFD54A", "#F5A51A", 12, 2, Cream).rectTransform;
            Text(prize, "Label", "Grand Prize", 0, 0, 160, 24, 17, "#7A3A05");
            var card = Box(page, "CardIcon", 16, p + 82, 48, 56, "#F4F0FF", "#D8CCF5", 10, 3, Cream, 3, "#00000059").rectTransform;
            card.localEulerAngles = new Vector3(0, 0, 10); Icon(card, "ic_cards", 4, 8, 36, 36);
            Icon(page, "ic_rank", 340, p + 76, 56, 52);
            float grid = p + 148;
            Box(page, "GridBackground", 0, grid, Width, height - grid, "#16306A", "#0B1A44");
            var timer = Box(page, "Timer", 150, p + 130, 112, 30, "#8A1020", "#6E0C1A", 15, 2, "#FFD54A").rectTransform;
            Icon(timer, "clock", 8, 4, 22, 22); Text(timer, "Label", "52d 14h", 34, 0, 76, 30, 18, "#FFFFFF", "#000000", TextAlignmentOptions.Left);

            var albums = Scroll(page, "AlbumScroll", grid + 18, 3 * 172);
            for (int i = 0; i < Albums.Length; i++)
            {
                var a = Albums[i];
                float x = 6 + (i % 3) * 134, y = 4 + (i / 3) * 172;
                var album = Node(albums, "Album/" + a.name, x, y, 132, 156);
                Box(album, "Border", 4, 0, 124, 112, Cream, null, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Hexagon);
                Box(album, "Outer", 8, 4, 116, 104, a.top, a.bottom, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Hexagon);
                Box(album, "Inner", 18, 13, 96, 86, a.light, a.top, 0, 0, null, 0, null, 1, UiRoundedBox.Shape.Hexagon);
                Icon(album, "av_" + i, 26, 19, 80, 74);
                var label = Box(album, "Label", 12, 86, 108, 32, a.top, a.bottom, 12, 3, Cream, 3, "#00000059").rectTransform;
                Text(label, "Name", a.name, 0, 0, 108, 32, 20, "#FFF7E6", "#0B1A44");
                var progress = Box(album, "Progress", 10, 126, 96, 26, "#16306A", null, 13, 2, "#4FA8FF").rectTransform;
                Text(progress, "Value", "0/9", 0, 0, 84, 26, 18, "#FFFFFF", "#000000");
                Icon(album, a.reward, 88, 116, 40, 36);
                Text(album, "Reward", a.value, 92, 134, 40, 20, 15, "#FFFFFF", "#000000");
                string albumName = a.name;
                Click(album, () => ShowToast(albumName + " album: 0/9 cards"));
            }
            return page;
        }

        private void Ribbon(RectTransform parent, float x, float y, string label)
        {
            var ribbon = Box(parent, "Ribbon", x, y, 82, 26, "#5CCB3A", "#1E7A10", 6, 2, Cream).rectTransform;
            Text(ribbon, "Label", label, 0, 0, 82, 26, 19, "#FFFFFF", "#0E4A06");
        }

        // ------------------------------------------------------------------ purchase confirmation

        private void Confirm(string title, string icon, string question, string price, bool coinPrice, System.Action onConfirm)
        {
            if (toast == null) return;
            CloseConfirm();
            var design = (RectTransform)toast.parent;
            confirm = Node(design, "PurchaseConfirm", 0, 0, Width, height);
            // Dim layer: tapping outside the window cancels. The window is a sibling so its taps do not bubble here.
            var dim = Node(confirm, "Dim", 0, 0, Width, height);
            var dimImage = dim.gameObject.AddComponent<Image>(); dimImage.color = new Color(0, 0, 0, .62f);
            var dimButton = dim.gameObject.AddComponent<Button>(); dimButton.transition = Selectable.Transition.None; dimButton.targetGraphic = dimImage;
            dimButton.onClick.AddListener(CloseConfirm);

            float w = 340, h = 330, x = (Width - w) / 2, y = Mathf.Max(topInset + 40, (height - bottomInset - h) / 2 + 20);
            var window = Box(confirm, "Window", x, y, w, h, "#FFF4E2", "#F5E1B8", 28, 5, "#FFD54A", 7, "#00000066");
            window.raycastTarget = true;
            var plate = Box(window.rectTransform, "Header", 45, -26, 250, 58, "#FFD54A", "#F5A51A", 20, 4, Cream, 5, "#B4520A");
            Text(plate.rectTransform, "Label", "Confirm", 0, 0, 250, 58, 34, "#FFF7E6", "#B4520A");
            Box(window.rectTransform, "IconBack", 120, 46, 100, 88, "#3F86F5", "#1448D0", 20, 3, Cream);
            Icon(window.rectTransform, icon, 128, 52, 84, 76);
            Text(window.rectTransform, "Title", title, 20, 144, w - 40, 36, 28, "#FFFFFF", "#16306A");
            Text(window.rectTransform, "Question", question, 20, 186, w - 40, 30, 20, "#3A4656");

            var cancel = Pill(window.rectTransform, "Cancel", 24, 246, 136, 54, "#FF7A6E", "#D3231C", "#931410", "Cancel", 24);
            Click(cancel, CloseConfirm);
            var buy = Pill(window.rectTransform, "Buy", 180, 246, 136, 54, "#7EDB3C", "#3CA21A", "#2B7A10", coinPrice ? price : "Buy", 24);
            if (coinPrice)
            {
                PriceIcon(buy, 136, 54, 30);
            }
            Click(buy, () => { CloseConfirm(); onConfirm?.Invoke(); });

            // Pop in from the window centre.
            var rect = window.rectTransform;
            rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2));
            confirm.SetAsLastSibling();
            StartCoroutine(PopIn(rect));
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Open, .3f);
        }

        private static void Deny()
        {
            if (!GameSfx.Play(GameSfx.Deny, .7f)) FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Warning, .5f);
        }

        private void CloseConfirm()
        {
            if (confirm == null) return;
            Destroy(confirm.gameObject);
            confirm = null;
        }

        private static IEnumerator PopIn(RectTransform target)
        {
            for (float t = 0; t < .14f && target != null; t += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.one * Mathf.Lerp(.85f, 1f, t / .14f);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ refresh / toast

        private void RefreshPage(string tab)
        {
            lastState = GoldInventory.Count + "|" + LocalPlayerProfile.Avatar + "|" + HighestLevel + "|" + GarageInventory.Version;
            if (tab == "Rank") RefreshRank();
            else if (tab == "Garage") RefreshGarage();
        }

        private void ShowToast(string message)
        {
            if (toast == null) return;
            toastText.text = message;
            toast.SetAsLastSibling();
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            toast.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.6f);
            toast.gameObject.SetActive(false);
            toastRoutine = null;
        }

        // ------------------------------------------------------------------ primitives (Figma px, top-left origin)

        private static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5; rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject);
        }

        private static Color C(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.magenta;
        }

        private UiRoundedBox Box(Transform parent, string name, float x, float y, float w, float h, string top, string bottom = null, float radius = 0,
            float border = 0, string borderColor = null, float shadow = 0, string shadowColor = null, float alpha = 1, UiRoundedBox.Shape shape = UiRoundedBox.Shape.RoundRect)
        {
            var rect = Node(parent, name, x, y, w, h);
            var box = rect.gameObject.AddComponent<UiRoundedBox>();
            box.raycastTarget = false;
            Color a = C(top), b = C(bottom ?? top);
            a.a *= alpha; b.a *= alpha;
            Color s = shadowColor != null ? C(shadowColor) : Color.clear;
            box.Configure(shape, a, b, radius, border, borderColor != null ? C(borderColor) : Color.clear, shadow, s);
            return box;
        }

        /// <summary>
        /// One shared stroked material per outline colour. The project's font uses the TMP "Distance Field - Mobile"
        /// shader, which only draws an outline when the OUTLINE_ON keyword is enabled, so setting TMP_Text.outlineWidth
        /// alone shows nothing. Face dilate pushes the stroke outwards, like Figma's outside stroke.
        /// </summary>
        private Material OutlineMaterial(string hex)
        {
            if (outlineMaterials.TryGetValue(hex, out var material) && material != null) return material;
            var source = font != null ? font.material : null;
            if (source == null) return null;
            material = new Material(source) { name = source.name + " Stroke " + hex };
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_OutlineColor", C(hex));
            material.SetFloat("_OutlineWidth", .32f);
            material.SetFloat("_FaceDilate", .22f);
            outlineMaterials[hex] = material;
            return material;
        }

        private void OnDestroy()
        {
            foreach (var material in outlineMaterials.Values) if (material != null) Destroy(material);
            outlineMaterials.Clear();
        }

        private Image Icon(Transform parent, string sprite, float x, float y, float w, float h)
        {
            var rect = Node(parent, sprite, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = GetSprite(sprite); image.preserveAspect = true; image.raycastTarget = false;
            if (image.sprite == null) image.color = Color.clear;
            return image;
        }

        private Sprite GetSprite(string name)
        {
            if (!sprites.TryGetValue(name, out var sprite)) { sprite = Resources.Load<Sprite>("CarJamUI/" + name); sprites[name] = sprite; }
            return sprite;
        }

        private TMP_Text Text(Transform parent, string name, string value, float x, float y, float w, float h, float size, string color,
            string outline = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rect = Node(parent, name, x, y, w, h);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font; text.text = value; text.fontSize = size; text.color = C(color);
            // Geometry ("Midline") alignment centres the visible glyphs, not the font's ascender/descender box,
            // so labels sit in the visual middle of buttons and plates.
            text.alignment = align == TextAlignmentOptions.Center ? TextAlignmentOptions.Midline
                : align == TextAlignmentOptions.Left ? TextAlignmentOptions.MidlineLeft
                : align == TextAlignmentOptions.Right ? TextAlignmentOptions.MidlineRight : align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = size * .6f;
            var stroke = outline != null ? OutlineMaterial(outline) : null;
            if (stroke != null) text.fontSharedMaterial = stroke;
            return text;
        }

        private RectTransform Pill(Transform parent, string name, float x, float y, float w, float h, string top, string bottom, string edge, string label, float size)
        {
            var box = Box(parent, name, x, y, w, h, top, bottom, h / 2, 3, Cream, 4, edge);
            var text = Text(box.rectTransform, "Label", label, 0, 0, w, h, size, "#FFF7E6", edge);
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            // Keep the label clear of the rounded ends.
            text.rectTransform.offsetMin = new Vector2(h * .35f, 0); text.rectTransform.offsetMax = new Vector2(-h * .35f, 0);
            return box.rectTransform;
        }

        /// <summary>Puts an icon in front of a pill's label and centres icon + label together.</summary>
        private void PriceIcon(RectTransform pill, float w, float h, float iconSize, string sprite = "ic_coin")
        {
            var label = pill.Find("Label").GetComponent<TMP_Text>();
            label.enableAutoSizing = false;
            const float gap = 3;
            float textWidth = label.GetPreferredValues(label.text, 1000, h).x;
            float start = Mathf.Max(4, (w - (iconSize + gap + textWidth)) / 2);
            Icon(pill, sprite, start, (h - iconSize) / 2, iconSize, iconSize);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.rectTransform.offsetMin = new Vector2(start + iconSize + gap, 0);
            label.rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>Rotates a Figma-placed node around its own centre (Figma rotates around the centre too).</summary>
        private static void Rotate(RectTransform rect, float degrees)
        {
            CenterPivot(rect);
            rect.localEulerAngles = new Vector3(0, 0, degrees);
        }

        /// <summary>Moves the pivot to the centre without moving the node, so scaling and rotation happen around the middle.</summary>
        private static void CenterPivot(RectTransform rect)
        {
            var pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition += Vector2.Scale(pivot - rect.pivot, rect.sizeDelta);
            rect.pivot = pivot;
        }

        private static RectTransform Click(RectTransform target, System.Action action)
        {
            var graphic = target.GetComponent<Graphic>();
            if (graphic == null) { graphic = target.gameObject.AddComponent<Image>(); graphic.color = Color.clear; }
            graphic.raycastTarget = true;
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic; button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { FMODAudioManager.Instance?.PlayClick(); action(); });
            CenterPivot(target); // press squash shrinks towards the middle, not the top-left corner
            target.gameObject.AddComponent<UiPressScale>();
            return target;
        }

        private static RectTransform Click(UiRoundedBox target, System.Action action) => Click(target.rectTransform, action);
    }
}
