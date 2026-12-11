using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class GameplayPolish : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureFramePacing() { Application.targetFrameRate=60; }
        [SerializeField] private GameManager game;
        [SerializeField] private LevelLoader loader;
        [SerializeField] private AudioSettingsPanel settings;
        [SerializeField] private TMP_Text arrivals;
        [SerializeField] private TMP_Text winDetail;
        [SerializeField] private Image timerFill;
        [SerializeField] private RectTransform timerFace;
        [SerializeField] private CelebrationGraphic confetti;
        [SerializeField] private HudIconGraphic[] timeStars;
        [SerializeField] private HudIconGraphic[] winStars;
        public int CurrentStars { get; private set; }=3;
        public int WonStars { get; private set; }=-1;
        private RectTransform tutorialPrompt,hudHeader;
        private readonly Vector3[] headerCorners=new Vector3[4];
        private void Awake()
        {
            tutorialPrompt=transform.Find("TutorialVisuals/TutorialPromptCard") as RectTransform;
            hudHeader=transform.Find("SafeArea/GameplayHUD/Header") as RectTransform;
        }
        private void LateUpdate()
        {
            if(tutorialPrompt==null||hudHeader==null||!tutorialPrompt.gameObject.activeInHierarchy)return;
            hudHeader.GetWorldCorners(headerCorners);
            float limit=((RectTransform)transform).InverseTransformPoint(headerCorners[0]).y-20f;
            float top=tutorialPrompt.anchoredPosition.y+tutorialPrompt.rect.height*.5f;
            if(top>limit)tutorialPrompt.anchoredPosition=new Vector2(tutorialPrompt.anchoredPosition.x,limit-tutorialPrompt.rect.height*.5f);
        }
        private LevelData previousData;
        private int previousFinished=-1,lastWarning=-1;
        private float runningTime;
        private void OnEnable() { if(game!=null)game.StateChanged+=HandleState; }
        private void OnDisable() { if(game!=null)game.StateChanged-=HandleState;if(timerFace!=null)timerFace.localScale=Vector3.one; }
        private void Update()
        {
            if(game==null||loader==null||loader.LoadedLevel==null)return;
            if(!ReferenceEquals(previousData,loader.LoadedLevel))
            {
                previousData=loader.LoadedLevel;previousFinished=-1;lastWarning=-1;runningTime=0f;WonStars=-1;
            }
            int finished=0;
            for(int i=0;i<game.Cars.Count;i++)if(game.Cars[i]!=null&&game.Cars[i].IsFinished)finished++;
            if(finished!=previousFinished)
            {
                previousFinished=finished;
                if(arrivals!=null)arrivals.SetText("{0}/{1}",finished,game.Cars.Count);
            }
            CurrentStars=TimeStarRules.CountStars(game.RemainingTimeSeconds,loader.LoadedLevel.timer);
            SetStars(timeStars,CurrentStars);
            if(timerFill!=null)
            {
                float ratio=game.RemainingTimeSeconds/Mathf.Max(1f,loader.LoadedLevel.timer);
                timerFill.fillAmount=ratio;
                // Icy blue while a Freeze Time booster holds the clock.
                timerFill.color=game.TimerFrozen?new Color32(110,205,255,255):ratio<.15f?new Color32(242,92,65,255):new Color32(105,197,78,255);
            }
            bool active=game.TimerStarted&&!game.TimerFrozen&&!game.IsPaused&&game.State!=GameState.Won&&game.State!=GameState.Lost&&game.State!=GameState.Resetting;
            if(active)runningTime+=Time.deltaTime;
            int seconds=Mathf.CeilToInt(game.RemainingTimeSeconds);
            if(active&&seconds>0&&seconds<=5&&seconds!=lastWarning)
            { lastWarning=seconds;FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Warning,.3f); }
            if(timerFace!=null)
                timerFace.localScale=Vector3.one*(active&&seconds<=10?1f+Mathf.Sin(runningTime*8f)*.018f:1f);
            FMODAudioManager.Instance?.SetMusicFocus(settings!=null&&settings.IsOpen ? .68f :
                game.State==GameState.Lost ? .4f : game.State==GameState.Won ? .72f : 1f);
        }
        private void HandleState(GameState state)
        {
            if(state==GameState.Resetting)
            {
                for(int i=0;i<game.Cars.Count;i++)
                    if(game.Cars[i]!=null)game.Cars[i].GetComponent<CarVisualController>()?.PlayImpact();
            }
            if(state==GameState.Won)
            {
                WonStars=TimeStarRules.CountStars(game.RemainingTimeSeconds,loader.LoadedLevel.timer);
                SetStars(winStars,WonStars);
                confetti?.Burst();
                if(winDetail!=null)winDetail.text=loader.HasNextLevel?$"Level {loader.CurrentLevelIndex+1} complete":"All routes complete!";
            }
        }
        private static void SetStars(HudIconGraphic[] icons,int count)
        {
            if(icons==null)return;
            for(int i=0;i<icons.Length;i++)if(icons[i]!=null)icons[i].SetLit(i<count);
        }
    }
}
