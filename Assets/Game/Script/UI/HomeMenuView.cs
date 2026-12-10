using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class HomeMenuView : MonoBehaviour
    {
        [SerializeField] private HomeSkinAssets skin;
        [SerializeField] private SettingsSkinAssets editSkin;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private HomeScreenController home;
        [SerializeField] private AudioSettingsPanel settings;
        private GameObject profile,edit,notice;
        private Image homeAvatar,profileAvatar,draftAvatar,heart,playImage;
        private AvatarBackdropGraphic homeAvatarBackdrop,profileAvatarBackdrop,draftAvatarBackdrop;
        private TMP_Text goldCount,levelLabel,heartCount,heartStatus,profileName,profileLevel,joined,playHint,draftName,error,noticeTitle,noticeBody;
        private TMP_InputField nameInput;
        private Button playButton;
        private HomeDifficultyGraphic difficultyArt;private string playDifficulty="normal";
        private Color playLabelColor;
        private int draftAvatarIndex,activeTab,lastLevel=-1,lastHeartCount=-1;
        private string draftPlayerName,lastState;
        private bool livesNotice;
        public bool IsProfileOpen=>profile!=null&&profile.activeSelf;
        public bool IsEditing=>edit!=null&&edit.activeSelf;
        public bool IsNoticeOpen=>notice!=null&&notice.activeSelf;
        public int SelectedAvatar=>draftAvatarIndex;
        public int EditTab=>activeTab;
        public string ActiveNavigation { get; private set; }="Home";
        private T Find<T>(string path) where T:Component=>transform.Find(path).GetComponent<T>();
        private GameObject Object(string path)=>transform.Find(path).gameObject;
        private void Click(string path,UnityEngine.Events.UnityAction action,bool sound=true)
        {
            Find<Button>(path).onClick.AddListener(()=>{if(sound)FMODAudioManager.Instance?.PlayClick();action();});
        }
        private void Awake()
        {
            profile=Object("ProfileModal");edit=Object("EditModal");notice=Object("NoticeModal");
            homeAvatar=Find<Image>("Header/ProfileButton/Avatar");profileAvatar=Find<Image>("ProfileModal/Window/UserCard/Avatar/Art");draftAvatar=Find<Image>("EditModal/Window/Preview/Avatar/Art");
            homeAvatarBackdrop=transform.Find("Header/ProfileButton/SharedAvatarBackground")?.GetComponent<AvatarBackdropGraphic>();profileAvatarBackdrop=transform.Find("ProfileModal/Window/UserCard/Avatar/Inset")?.GetComponent<AvatarBackdropGraphic>();draftAvatarBackdrop=transform.Find("EditModal/Window/Preview/Avatar/FrameBackground")?.GetComponent<AvatarBackdropGraphic>();
            goldCount=Find<TMP_Text>("Header/Coins/Count");
            heart=Find<Image>("Header/Hearts/Heart");heartCount=Find<TMP_Text>("Header/Hearts/Count");heartStatus=Find<TMP_Text>("Header/Hearts/Status");
            levelLabel=Find<TMP_Text>("PlayButton/LevelLabel");playLabelColor=levelLabel.color;playHint=Find<TMP_Text>("PlayHint");playButton=Find<Button>("PlayButton");playImage=playButton.GetComponent<Image>();
            var reference=playButton.transform.Find("ReferenceArt");if(reference!=null)playImage=reference.GetComponent<Image>();
            var content=playButton.transform.Find("Content");if(content!=null)difficultyArt=content.GetComponent<HomeDifficultyGraphic>();
            profileName=Find<TMP_Text>("ProfileModal/Window/UserCard/Name");profileLevel=Find<TMP_Text>("ProfileModal/Window/UserCard/LevelRibbon/Number");joined=Find<TMP_Text>("ProfileModal/Window/UserCard/Joined");
            draftName=Find<TMP_Text>("EditModal/Window/Preview/Name");error=Find<TMP_Text>("EditModal/Window/Error");nameInput=Find<TMP_InputField>("EditModal/Window/NameContent/NameInput");
            noticeTitle=Find<TMP_Text>("NoticeModal/Window/Title");noticeBody=Find<TMP_Text>("NoticeModal/Window/Body");
            profile.SetActive(false);edit.SetActive(false);notice.SetActive(false);
            Click("PlayButton",Play,false);Click("Header/ProfileButton",OpenProfile,false);Click("Header/SettingsButton",OpenSettings,false);
            Click("Header/Coins/PlusButton",()=>SelectNavigation("Shop"));Click("Header/Hearts/PlusButton",OpenLives,false);
            string[] tabs={"Shop","Rank","Home","Garage","Cards"};
            foreach(string tab in tabs){string label=tab;Click("Navigation/"+tab,()=>SelectNavigation(label));}
            Click("ProfileModal/Window/CloseButton",CloseProfile,false);Click("ProfileModal/Window/UserCard/EditButton",OpenEdit,false);
            Click("EditModal/Window/CloseButton",CancelEdit,false);Click("EditModal/Window/SaveButton",SaveProfile,false);
            Click("EditModal/Window/Preview/EditNameButton",()=>SelectTab(3));
            for(int i=0;i<4;i++){int index=i;Click("EditModal/Window/Tabs/Tab"+i,()=>SelectTab(index));}
            for(int i=0;i<9;i++){int index=i;Click("EditModal/Window/AvatarContent/Avatar"+i,()=>SelectAvatar(index),false);}
            Click("NoticeModal/Window/CloseButton",CloseNotice,false);Click("NoticeModal/Window/OkayButton",CloseNotice,false);
            nameInput.onValueChanged.AddListener(value=>{draftPlayerName=value;RefreshDraft();});
            nameInput.onSubmit.AddListener(_=>SaveProfile());
            pages=GetComponent<HomeTabPages>();if(pages==null)pages=gameObject.AddComponent<HomeTabPages>();pages.Initialize(this,catalog);
            Refresh(true);
        }
        private HomeTabPages pages;
        public bool IsTabPageOpen=>pages!=null&&pages.IsOpen;
        private void OnDisable(){if(profile!=null)profile.SetActive(false);if(edit!=null)edit.SetActive(false);if(notice!=null)notice.SetActive(false);}
        private void Update()
        {
            Refresh();GetComponent<HomeSkinLayout>()?.TintEdges(1f);
            if(CheatMenuController.IsModalOpen)return;
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if(IsNoticeOpen)CloseNotice();else if(IsEditing)CancelEdit();else if(IsProfileOpen)CloseProfile();else if(IsTabPageOpen&&!pages.HandleBack())SelectNavigation("Home");
            }
        }
        private void Refresh(bool force=false)
        {
            int highest=LevelProgress.GetHighestUnlockedLevelNumber(catalog.Count),count=LivesInventory.Count;
            bool infinite=LivesInventory.Infinite;string recovery=LivesInventory.RecoveryClock;
            string state=GoldInventory.Count+"|"+highest+"|"+count+"|"+infinite+"|"+LivesInventory.CheatInfinite+"|"+LivesInventory.TimedInfiniteClock+"|"+recovery+"|"+LocalPlayerProfile.Name+"|"+LocalPlayerProfile.Avatar;
            if(!force&&state==lastState)return;lastState=state;
            goldCount.text=GoldInventory.Count.ToString("N0");
            if(lastHeartCount>=0&&count>lastHeartCount){var fx=transform.Find("Header/Hearts/RecoveryFX");if(fx!=null)fx.GetComponent<HomeUiAccent>().Burst();}lastHeartCount=count;
            levelLabel.text="Level "+highest;profileLevel.text=highest.ToString();RefreshPlayLabelState();profileAvatar.sprite=skin.homeAvatars!=null&&skin.homeAvatars.Length==9?skin.homeAvatars[LocalPlayerProfile.Avatar]:skin.avatars[LocalPlayerProfile.Avatar];homeAvatar.sprite=skin.homeAvatars!=null&&skin.homeAvatars.Length==9?skin.homeAvatars[LocalPlayerProfile.Avatar]:LocalPlayerProfile.Avatar==0&&skin.homeCar!=null?skin.homeCar:skin.avatars[LocalPlayerProfile.Avatar];
            profileName.text=LocalPlayerProfile.Name;joined.text=LocalPlayerProfile.Joined;
            homeAvatarBackdrop?.SetAvatar(LocalPlayerProfile.Avatar);profileAvatarBackdrop?.SetAvatar(LocalPlayerProfile.Avatar);
            heart.sprite=infinite?skin.infiniteHeart:skin.homePlainHeart!=null?skin.homePlainHeart:skin.homeHeart!=null?skin.homeHeart:skin.heart;heartCount.gameObject.SetActive(!infinite);heartCount.text=count.ToString();
            heartStatus.text=LivesInventory.CheatInfinite?"Cheat":LivesInventory.TimedInfinite?LivesInventory.TimedInfiniteClock:count==LivesInventory.Maximum?"Full":recovery;
            playButton.interactable=LivesInventory.CanPlay;playHint.text="";
            var nativePlay=playButton.transform.Find("Content")?.GetComponent<Graphic>();if(nativePlay!=null)nativePlay.color=LivesInventory.CanPlay?Color.white:new Color(.62f,.62f,.62f,.85f);
            if(playDifficulty!="normal")playImage.color=LivesInventory.CanPlay?Color.white:new Color(.62f,.62f,.62f,.85f);
            if(highest!=lastLevel){lastLevel=highest;var data=JsonUtility.FromJson<LevelData>(catalog.GetLevel(highest-1).text);SetPlayDifficulty(data.diff);}
            if(livesNotice&&IsNoticeOpen)noticeBody.text=LivesInventory.CheatInfinite?"Cheat infinite hearts are active.":LivesInventory.TimedInfinite?"Infinite hearts remaining: "+LivesInventory.TimedInfiniteClock:count==LivesInventory.Maximum?"Your hearts are full. Ready to play!":"Hearts: "+count+" / "+LivesInventory.Maximum+"\nNext heart in "+recovery+"\nOne heart recovers every 15 minutes.";
        }
        private void RefreshPlayLabelState()
        {
            if(levelLabel==null)return;
            levelLabel.gameObject.SetActive(true);
            levelLabel.color=LivesInventory.CanPlay?playLabelColor:playLabelColor*new Color(.62f,.62f,.62f,.85f);
        }
        private void AlignLevelLabel(bool normal)
        {
            if(levelLabel==null||playButton==null)return;
            float width=((RectTransform)playButton.transform).rect.width;
            float left=width*(normal?.33f:.36f);
            var rect=levelLabel.rectTransform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(left,-21);
            rect.sizeDelta=new Vector2(width*.96f-left,144);
        }
        public void SetPlayDifficulty(string difficulty)
        {
            difficulty=(difficulty??"normal").Trim().ToLowerInvariant();
            bool normal=difficulty!="hard"&&difficulty!="very hard";
            AlignLevelLabel(normal);
            RefreshPlayLabelState();
            var hard=skin.hardLevelBase!=null?skin.hardLevelBase:skin.hardPlay;
            var veryHard=skin.veryHardLevelBase!=null?skin.veryHardLevelBase:skin.veryHardPlay;
            playDifficulty=difficulty;
            if(difficultyArt!=null)
            {
                difficultyArt.Configure(HomeDifficultyGraphic.Difficulty.Normal);difficultyArt.gameObject.SetActive(normal);
                if(playImage.transform!=playButton.transform)playImage.gameObject.SetActive(!normal);
                playImage.sprite=normal?null:difficulty=="hard"?hard:veryHard;playImage.preserveAspect=true;playImage.color=normal?Color.clear:LivesInventory.CanPlay?Color.white:new Color(.62f,.62f,.62f,.85f);return;
            }
            var native=playButton.transform.Find("Content");
            if(native!=null)
            {
                native.gameObject.SetActive(normal);playImage.sprite=normal?null:difficulty=="hard"?hard:veryHard;playImage.color=normal?Color.clear:Color.white;return;
            }
            playImage.sprite=difficulty=="very hard"?veryHard:difficulty=="hard"?hard:skin.play;playImage.preserveAspect=true;
        }
        public void Play(){CloseAll();home.PlayHighestUnlockedLevel();}
        public void OpenSettings(){CloseAll();settings.Open();}
        public void OpenProfile(){CloseAll();profile.SetActive(true);Refresh(true);FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Open,.35f);}
        public void CloseProfile(){if(!IsProfileOpen)return;edit.SetActive(false);profile.SetActive(false);FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Close,.3f);}
        public void OpenEdit()
        {
            draftAvatarIndex=LocalPlayerProfile.Avatar;draftPlayerName=LocalPlayerProfile.Name;nameInput.SetTextWithoutNotify(draftPlayerName);error.text="";
            edit.SetActive(true);SelectTab(0);RefreshDraft();FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Open,.35f);
        }
        public void CancelEdit(){if(!IsEditing)return;edit.SetActive(false);FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Close,.3f);}
        public void SelectAvatar(int index)
        {
            index=Mathf.Clamp(index,0,8);
            if(LocalPlayerProfile.IsAvatarLocked(index)){Find<AvatarChoiceView>("EditModal/Window/AvatarContent/Avatar"+index)?.Deny();return;}
            draftAvatarIndex=index;RefreshDraft();FMODAudioManager.Instance?.PlayClick();
        }
        public void SelectTab(int index)
        {
            activeTab=Mathf.Clamp(index,0,3);
            Object("EditModal/Window/AvatarContent").SetActive(activeTab==0);
            Object("EditModal/Window/ComingContent").SetActive(activeTab==1||activeTab==2);
            Object("EditModal/Window/NameContent").SetActive(activeTab==3);
            for(int i=0;i<4;i++){var tab=Object("EditModal/Window/Tabs/Tab"+i);if(editSkin!=null&&tab.GetComponent<Image>()!=null)tab.GetComponent<Image>().sprite=editSkin.controls[i==activeTab?8:9];else tab.GetComponent<HomeSurfaceGraphic>().Configure(i==activeTab?HomeSurfaceGraphic.Surface.Blue:HomeSurfaceGraphic.Surface.Dark,18);}
            if(activeTab==3){nameInput.Select();nameInput.ActivateInputField();}
        }
        private void RefreshDraft()
        {
            draftAvatar.sprite=skin.homeAvatars!=null&&skin.homeAvatars.Length==9?skin.homeAvatars[draftAvatarIndex]:skin.avatars[draftAvatarIndex];draftName.text=draftPlayerName;
            draftAvatarBackdrop?.SetAvatar(draftAvatarIndex);
            for(int i=0;i<9;i++){var tile=Object("EditModal/Window/AvatarContent/Avatar"+i);var choice=tile.GetComponent<AvatarChoiceView>();if(choice!=null)choice.Refresh(i,i==draftAvatarIndex);else{tile.GetComponent<HomeSurfaceGraphic>().Configure(i==draftAvatarIndex?HomeSurfaceGraphic.Surface.Green:HomeSurfaceGraphic.Surface.Silver,28);tile.transform.Find("Selected").gameObject.SetActive(i==draftAvatarIndex);}}
        }
        public void SaveProfile()
        {
            if(!LocalPlayerProfile.Save(draftPlayerName,draftAvatarIndex)){error.text="Please enter a name.";SelectTab(3);return;}
            edit.SetActive(false);Refresh(true);FMODAudioManager.Instance?.PlayClick();
        }
        public void ComingSoon(string feature)
        {
            livesNotice=false;noticeTitle.text=feature;noticeBody.text="Coming soon\nThis feature is not available yet.";notice.SetActive(true);FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Open,.25f);
        }
        public void OpenLives(){livesNotice=true;noticeTitle.text="Lives";notice.SetActive(true);Refresh(true);FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Open,.3f);}
        public void SelectNavigation(string tab)
        {
            ActiveNavigation=tab;RefreshNavigation();if(tab=="Home"){CloseAll();pages?.Hide();}else{edit.SetActive(false);profile.SetActive(false);notice.SetActive(false);livesNotice=false;if(pages!=null)pages.Show(tab);else ComingSoon(tab);}
        }
        private void RefreshNavigation(){var motion=GetComponent<HomeMenuMotion>();if(motion!=null)motion.RefreshNavigation();}
        public void CloseNotice(){notice.SetActive(false);livesNotice=false;if(!IsTabPageOpen){ActiveNavigation="Home";RefreshNavigation();}FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Close,.25f);}
        private void CloseAll(){edit.SetActive(false);profile.SetActive(false);notice.SetActive(false);livesNotice=false;pages?.Hide();ActiveNavigation="Home";RefreshNavigation();}
    }
}
