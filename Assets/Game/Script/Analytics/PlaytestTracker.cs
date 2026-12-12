using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Playtest data for the level-design report. One row per level attempt (load -> win / time out / quit)
    /// is appended to a local CSV (persistentDataPath/playtest_log.csv) and posted to a Google Apps Script
    /// web app that writes it into a Google Sheet (device builds only; Editor play keeps rows local). Rows that fail to send wait in playtest_queue.txt and are
    /// retried on the next launch / next attempt. The URL lives in Resources/CarJamPlaytestUrl.txt; when that
    /// file is empty, rows are only kept locally.
    /// Player id: a short hash of SystemInfo.deviceUniqueIdentifier (Android ID), so it survives reinstalls
    /// of the same signed APK and only changes on a factory reset. Shown bottom-left as "ID CJ-XXXXXX".
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlaytestTracker : MonoBehaviour
    {
        private const string UrlResource = "CarJamPlaytestUrl";
        private const string AttemptKeyPrefix = "CarJam.Playtest.Attempts.L";
        private static readonly string[] Columns =
        {
            "client_time", "player_id", "session_id", "app_version", "device", "level", "difficulty", "attempt",
            "result", "play_seconds", "time_limit", "time_left", "runs", "crashes", "rotations",
            "big_road_used", "show_line_used", "freeze_time_used"
        };

        public static PlaytestTracker Instance { get; private set; }
        public static string PlayerId { get; private set; }

        private string url, logPath, queuePath, sessionId;
        private bool sending;
        private Text idLabel;

        // Current attempt.
        private LevelLoader loader;
        private GameManager game;
        private LevelData attemptLevel;
        private int attemptLevelNumber;
        private float attemptStart;
        private int runs, crashes, rotations, bigRoadUsed, showLineUsed, freezeUsed;
        private int lastBigRoad, lastShowLine, lastFreeze;
        private readonly List<RoadTile> watchedTiles = new List<RoadTile>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Instance != null) return;
            var go = new GameObject("PlaytestTracker");
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytestTracker>();
        }

        private void Awake()
        {
            Instance = this;
            PlayerId = MakePlayerId();
            sessionId = Guid.NewGuid().ToString("N").Substring(0, 8);
            var urlAsset = Resources.Load<TextAsset>(UrlResource);
            url = urlAsset != null ? urlAsset.text.Trim() : "";
            if (Application.isEditor) url = ""; // Editor play-tests stay in the local CSV; only device builds post to the Sheet.
            logPath = Path.Combine(Application.persistentDataPath, "playtest_log.csv");
            queuePath = Path.Combine(Application.persistentDataPath, "playtest_queue.txt");
            SceneManager.sceneLoaded += (s, m) => { EndAttempt("quit"); loader = null; game = null; BuildIdLabel(); };
            BuildIdLabel();
            StartCoroutine(Flush());
        }

        private static string MakePlayerId()
        {
            string raw = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(raw) || raw == SystemInfo.unsupportedIdentifier)
            {
                raw = PlayerPrefs.GetString("CarJam.Playtest.FallbackId", "");
                if (raw.Length == 0) { raw = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("CarJam.Playtest.FallbackId", raw); PlayerPrefs.Save(); }
            }
            using (var sha = SHA1.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes("CarJam:" + raw));
                return "CJ-" + BitConverter.ToString(hash, 0, 3).Replace("-", "");
            }
        }

        private void Update()
        {
            if (loader == null) loader = FindFirstObjectByType<LevelLoader>();
            if (loader == null) return;
            if (game == null)
            {
                game = FindFirstObjectByType<GameManager>();
                if (game != null) game.StateChanged += OnStateChanged;
            }
            // A new LevelData instance means a new attempt (first load, retry, next level).
            if (loader.LoadedLevel != null && !ReferenceEquals(loader.LoadedLevel, attemptLevel))
            {
                EndAttempt("quit");
                BeginAttempt();
            }
            if (attemptLevel == null) return;
            TrackBooster(BoosterInventory.BigRoadCount, ref lastBigRoad, ref bigRoadUsed);
            TrackBooster(BoosterInventory.ShowLineCount, ref lastShowLine, ref showLineUsed);
            TrackBooster(BoosterInventory.FreezeTimeCount, ref lastFreeze, ref freezeUsed);
        }

        private static void TrackBooster(int now, ref int last, ref int used)
        {
            if (now < last) used += last - now;
            last = now;
        }

        private void BeginAttempt()
        {
            attemptLevel = loader.LoadedLevel;
            attemptLevelNumber = loader.CurrentLevelIndex + 1;
            attemptStart = Time.realtimeSinceStartup;
            runs = crashes = rotations = bigRoadUsed = showLineUsed = freezeUsed = 0;
            lastBigRoad = BoosterInventory.BigRoadCount;
            lastShowLine = BoosterInventory.ShowLineCount;
            lastFreeze = BoosterInventory.FreezeTimeCount;
            UnwatchTiles();
            var grid = FindFirstObjectByType<GridManager>();
            if (grid != null && grid.Tiles != null)
                foreach (RoadTile tile in grid.Tiles)
                    if (tile != null) { tile.RotationStarted += OnRotation; watchedTiles.Add(tile); }
        }

        private void OnRotation(RoadTile tile, float duration) { if (game == null || game.State == GameState.Planning) rotations++; }

        private void UnwatchTiles()
        {
            foreach (RoadTile tile in watchedTiles) if (tile != null) tile.RotationStarted -= OnRotation;
            watchedTiles.Clear();
        }

        private void OnStateChanged(GameState state)
        {
            if (attemptLevel == null) return;
            if (state == GameState.Running) runs++;
            else if (state == GameState.Resetting) crashes++;
            else if (state == GameState.Won) EndAttempt("win");
            else if (state == GameState.Lost) EndAttempt("timeout");
        }

        private void EndAttempt(string result)
        {
            if (attemptLevel == null) return;
            // A level left before any interaction is just browsing, not an attempt.
            if (result == "quit" && runs == 0 && rotations == 0) { attemptLevel = null; UnwatchTiles(); return; }
            string key = AttemptKeyPrefix + attemptLevelNumber;
            int attempt = PlayerPrefs.GetInt(key, 0) + 1;
            PlayerPrefs.SetInt(key, attempt);
            PlayerPrefs.Save();
            float timeLeft = game != null ? game.RemainingTimeSeconds : 0f;
            var values = new Dictionary<string, string>
            {
                ["client_time"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + "Z",
                ["player_id"] = PlayerId,
                ["session_id"] = sessionId,
                ["app_version"] = Application.version,
                ["device"] = SystemInfo.deviceModel,
                ["level"] = attemptLevelNumber.ToString(),
                ["difficulty"] = attemptLevel.diff ?? "",
                ["attempt"] = attempt.ToString(),
                ["result"] = result,
                ["play_seconds"] = (Time.realtimeSinceStartup - attemptStart).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                ["time_limit"] = attemptLevel.timer.ToString("0", System.Globalization.CultureInfo.InvariantCulture),
                ["time_left"] = timeLeft.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                ["runs"] = runs.ToString(),
                ["crashes"] = crashes.ToString(),
                ["rotations"] = rotations.ToString(),
                ["big_road_used"] = bigRoadUsed.ToString(),
                ["show_line_used"] = showLineUsed.ToString(),
                ["freeze_time_used"] = freezeUsed.ToString(),
            };
            attemptLevel = null;
            UnwatchTiles();
            Record(values);
        }

        private void Record(Dictionary<string, string> values)
        {
            var cells = new List<string>();
            foreach (string c in Columns) cells.Add(values.TryGetValue(c, out string v) ? v.Replace(",", ";") : "");
            string line = string.Join(",", cells);
            try
            {
                if (!File.Exists(logPath)) File.AppendAllText(logPath, string.Join(",", Columns) + "\n");
                File.AppendAllText(logPath, line + "\n");
                File.AppendAllText(queuePath, line + "\n");
            }
            catch (Exception e) { Debug.LogWarning("[CarJam][Playtest] " + e.Message); }
            if (isActiveAndEnabled) StartCoroutine(Flush());
        }

        private IEnumerator Flush()
        {
            if (sending || string.IsNullOrEmpty(url) || !File.Exists(queuePath)) yield break;
            sending = true;
            string[] lines;
            try { lines = File.ReadAllLines(queuePath); } catch { sending = false; yield break; }
            int sent = 0;
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) { sent++; continue; }
                var form = new WWWForm();
                string[] cells = line.Split(',');
                for (int i = 0; i < Columns.Length && i < cells.Length; i++) form.AddField(Columns[i], cells[i]);
                using (UnityWebRequest request = UnityWebRequest.Post(url, form))
                {
                    request.timeout = 15;
                    yield return request.SendWebRequest();
                    // Apps Script answers with a redirect after running doPost; any non-error answer means stored.
                    if (request.result == UnityWebRequest.Result.ConnectionError) break;
                    if (request.result == UnityWebRequest.Result.ProtocolError && request.responseCode != 302) break;
                }
                sent++;
            }
            try
            {
                var rest = new List<string>(lines).GetRange(sent, lines.Length - sent);
                if (rest.Count == 0) File.Delete(queuePath); else File.WriteAllLines(queuePath, rest);
            }
            catch (Exception e) { Debug.LogWarning("[CarJam][Playtest] " + e.Message); }
            sending = false;
        }

        private void OnApplicationPause(bool paused) { if (!paused) StartCoroutine(Flush()); }

        private void BuildIdLabel()
        {
            if (idLabel != null) return;
            var canvasGo = new GameObject("PlaytestIdCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f;
            var textGo = new GameObject("PlaytestId", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0);
            rect.anchoredPosition = new Vector2(14, 6);
            rect.sizeDelta = new Vector2(400, 34);
            idLabel = textGo.GetComponent<Text>();
            idLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            idLabel.fontSize = 22;
            idLabel.color = new Color(1f, 1f, 1f, .55f);
            idLabel.raycastTarget = false;
            idLabel.text = "ID " + PlayerId;
        }
    }
}
