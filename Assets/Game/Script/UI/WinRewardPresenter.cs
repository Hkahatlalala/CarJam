using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class WinRewardPresenter : MonoBehaviour
    {
        [SerializeField] private LevelLoader loader;
        [SerializeField] private HomeSkinAssets skin;
        [SerializeField] private RectTransform artwork, pile, goldTarget, goldBadge;
        [SerializeField] private TMP_Text level, goldCount, heartCount, heartStatus, rewardCount;
        [SerializeField] private Image heart;
        [SerializeField] private Button next;
        [SerializeField] private CanvasGroup artworkGroup;
        [SerializeField] private GoldCoinBurst arrivalBurst;
        [SerializeField] private Image[] coins;
        private bool collecting;
        private string shownReceipt;
        private int displayedGold, reward;
        private float appearedAt, pulseAt = -100;
        private readonly float[] flightProgress = new float[GoldInventory.MaximumWinReward];
        public bool IsCollecting => collecting;
        public int ArrivedCoins { get; private set; }

        public void Prepare(string receipt, int oldBalance)
        {
            if (shownReceipt == receipt) return;
            shownReceipt = receipt; displayedGold = oldBalance;
            reward = Mathf.Clamp(GoldInventory.Count - oldBalance, 0, GoldInventory.MaximumWinReward);
            ArrivedCoins = 0;
        }
        private void OnEnable()
        {
            appearedAt = Time.unscaledTime; collecting = false;
            if (next != null) next.interactable = true;
            if (artworkGroup != null) artworkGroup.alpha = 0;
            if (level != null) level.SetText("LEVEL {0}", loader.CurrentLevelIndex + 1);
            rewardCount.text = GoldInventory.RewardFor(loader.LoadedLevel.diff).ToString();
            if (shownReceipt == null) displayedGold = GoldInventory.Count;
            for (int i = 0; i < coins.Length; i++) { coins[i].gameObject.SetActive(false); flightProgress[i] = -1; }
            RefreshBadges();
        }
        private void Update()
        {
            RefreshBadges();
            float appear = Mathf.Clamp01((Time.unscaledTime - appearedAt) / .26f);
            if (artworkGroup != null) artworkGroup.alpha = Mathf.Clamp01(appear * 2);
            artwork.localScale = Vector3.one * Mathf.Lerp(.93f, 1, 1 - Mathf.Pow(1 - appear, 3));
            float pulse = Mathf.Clamp01((Time.unscaledTime - pulseAt) / .18f);
            goldTarget.localScale = Vector3.one * (1 + .18f * Mathf.Sin(pulse * Mathf.PI));
        }
        private void RefreshBadges()
        {
            goldCount.text = displayedGold.ToString("N0");
            bool infinite = LivesInventory.Infinite;
            heart.sprite = infinite ? skin.infiniteHeart : skin.homePlainHeart != null ? skin.homePlainHeart : skin.heart;
            heartCount.gameObject.SetActive(!infinite); heartCount.text = LivesInventory.Count.ToString();
            heartStatus.text = LivesInventory.CheatInfinite ? "Cheat" : LivesInventory.TimedInfinite ? LivesInventory.TimedInfiniteClock :
                LivesInventory.Count == LivesInventory.Maximum ? "Full" : LivesInventory.RecoveryClock;
        }
        public void Continue()
        {
            if (collecting || loader == null || !loader.CanContinueWin) return;
            collecting = true; next.interactable = false;
            FMODAudioManager.Instance?.PlayClick();
            StartCoroutine(Collect());
        }
        private IEnumerator Collect()
        {
            const float flightSeconds = .62f, interval = .045f;
            int count = Mathf.Min(reward, coins.Length);
            float elapsed = 0;
            var arrived = new bool[count];
            while (ArrivedCoins < count)
            {
                // A slow frame or focus return must not skip the entire collection.
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                for (int i = 0; i < count; i++)
                {
                    float t = (elapsed - i * interval) / flightSeconds;
                    if (t < 0 || arrived[i]) continue;
                    var coin = coins[i]; var rect = coin.rectTransform;
                    if (t >= 1)
                    {
                        arrived[i] = true; ArrivedCoins++; displayedGold++;
                        goldCount.text = displayedGold.ToString("N0"); flightProgress[i] = -1;
                        coin.gameObject.SetActive(false); pulseAt = Time.unscaledTime;
                        arrivalBurst.Burst();
                        // Each arrival is a UI event in the FMOD Studio SFX bank.
                        FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.CoinCollect, .5f);
                        continue;
                    }
                    coin.gameObject.SetActive(true);
                    flightProgress[i] = t;
                }
                RefreshFlights();
                yield return null;
            }
            displayedGold = GoldInventory.Count; RefreshBadges();
            yield return new WaitForSecondsRealtime(.25f);
            loader.CompleteWinProgression();
            // A no-lives guard may prevent transition; allow a later retry without replaying rewards.
            if (isActiveAndEnabled) { reward = 0; collecting = false; next.interactable = true; }
        }
        private void LateUpdate()
        {
            if (!collecting) return;
            GetComponent<WinPopupLayout>().Refresh();
            RefreshFlights();
        }
        // Reprojects active flights after a safe-area/resolution change without
        // restarting the animation or emitting additional arrivals/audio.
        public void RefreshFlights()
        {
            if (!collecting) return;
            RectTransform root = (RectTransform)transform;
            Vector2 start = root.InverseTransformPoint(pile.position), end = root.InverseTransformPoint(goldTarget.position);
            for (int i = 0; i < coins.Length; i++)
            {
                float t = flightProgress[i]; if (t < 0 || t >= 1 || !coins[i].gameObject.activeSelf) continue;
                RectTransform rect = coins[i].rectTransform;
                float side = (i % 5 - 2) * 18f * goldBadge.localScale.x;
                Vector2 bend = Vector2.Lerp(start, end, .5f) + new Vector2(100 * goldBadge.localScale.x + side, 60 * goldBadge.localScale.x);
                rect.anchoredPosition = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * bend + t * t * end;
                rect.sizeDelta = Vector2.one * 64 * goldBadge.localScale.x;
                rect.localScale = new Vector3(Mathf.Lerp(1, .65f, t) * (.85f + .15f * Mathf.Abs(Mathf.Cos(t * Mathf.PI * 3))), Mathf.Lerp(1, .65f, t), 1);
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 2) * 12);
            }
        }
        private void OnDisable()
        {
            StopAllCoroutines(); collecting = false;
            displayedGold = GoldInventory.Count; reward = 0;
            if (coins != null) foreach (Image coin in coins) if (coin != null) coin.gameObject.SetActive(false);
        }
    }
}
