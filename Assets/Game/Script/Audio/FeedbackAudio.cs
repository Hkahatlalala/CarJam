using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace CarJam
{
    public enum FeedbackCue { Rotate, Start, Arrive, Lose, Warning, Open, Close, ButtonPress, BarrierLift, PortalIn, PortalOut, OilSlip, BombBurst, EngineLoop, Horn, CoinCollect }

    [DisallowMultipleComponent]
    public sealed class FeedbackAudio : MonoBehaviour
    {
        [SerializeField] private EventReference[] events;
        private struct Voice
        {
            public EventInstance Instance;
            public FeedbackCue Cue;
            public float Gain;
            public bool Gameplay, Loop;
            public int Id;
        }
        private readonly List<Voice> voices=new List<Voice>(32);
        private readonly Dictionary<FeedbackCue,float> mechanicTimes=new Dictionary<FeedbackCue,float>();
        private readonly HashSet<FeedbackCue> warned=new HashSet<FeedbackCue>();
        private FMODAudioManager owner;
        private int nextLoopId=1;
        private bool gameplayPaused;
        private float lastRotate=-1f,lastWarning=-1f;
        public int ActiveVoices=>voices.Count;
        public static string EventPath(FeedbackCue cue)=>"event:/SFX/Feedback/"+cue;
        private void Awake()=>owner=GetComponent<FMODAudioManager>();

        public void Play(FeedbackCue cue,float gain=.55f)
        {
            if(!CanPlay(cue)||cue==FeedbackCue.EngineLoop)return;
            if(cue!=FeedbackCue.CoinCollect&&(int)cue>=(int)FeedbackCue.ButtonPress&&mechanicTimes.TryGetValue(cue,out float last)&&Time.unscaledTime-last<(cue==FeedbackCue.Horn?.4f:.04f))return;
            if(cue==FeedbackCue.Rotate&&Time.unscaledTime-lastRotate<.045f)return;
            if(cue==FeedbackCue.Warning&&Time.unscaledTime-lastWarning<.7f)return;
            if(!StartVoice(cue,gain,false,0,1,0))return;
            if((int)cue>=(int)FeedbackCue.ButtonPress)mechanicTimes[cue]=Time.unscaledTime;
            if(cue==FeedbackCue.Rotate)lastRotate=Time.unscaledTime;
            if(cue==FeedbackCue.Warning)lastWarning=Time.unscaledTime;
        }
        private bool CanPlay(FeedbackCue cue)=>owner!=null&&owner.SoundEnabled&&owner.SfxVolume>0&&(!IsGameplay(cue)||!gameplayPaused);
        public void PlayUiDenied()
        {
            if(owner==null||!owner.SoundEnabled||owner.SfxVolume<=0)return;
            StartVoice(FeedbackCue.Warning,.6f,false,0,1,0,true);
        }
        private bool StartVoice(FeedbackCue cue,float gain,bool loop,int id,float pitch,float pan,bool ui=false)
        {
            int index=(int)cue;
            if(events==null||index<0||index>=events.Length||events[index].IsNull){Warn(cue,"Studio event is not assigned");return false;}
            RefreshVolumes();
            if(voices.Count>=32){Release(voices[0].Instance);voices.RemoveAt(0);}
            EventInstance instance=default;
            try
            {
                instance=RuntimeManager.CreateInstance(events[index]);
                instance.setVolume(owner.SfxVolume*Mathf.Clamp01(gain));
                if(loop){instance.setPitch(pitch);instance.setParameterByName("EnginePan",Mathf.Clamp(pan,-1,1));}
                var result=instance.start();
                if(result!=FMOD.RESULT.OK){Release(instance);Warn(cue,result.ToString());return false;}
                voices.Add(new Voice{Instance=instance,Cue=cue,Gain=Mathf.Clamp01(gain),Gameplay=!ui&&IsGameplay(cue),Loop=loop,Id=id});
                return true;
            }
            catch(Exception e){Release(instance);Warn(cue,e.Message);return false;}
        }
        private void Warn(FeedbackCue cue,string message)
        {
            if(warned.Add(cue))Debug.LogWarning("[CarJam][Feedback] "+EventPath(cue)+": "+message,this);
        }
        private static bool Alive(EventInstance instance)=>instance.isValid()&&instance.getPlaybackState(out PLAYBACK_STATE state)==FMOD.RESULT.OK&&state!=PLAYBACK_STATE.STOPPED;
        private static void Release(EventInstance instance)
        {
            if(!instance.isValid())return;
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);instance.release();
        }
        public void RefreshVolumes()
        {
            if(owner==null)return;
            float volume=owner.SoundEnabled?owner.SfxVolume:0;
            for(int i=voices.Count-1;i>=0;i--)
            {
                var voice=voices[i];
                if(!Alive(voice.Instance)){Release(voice.Instance);voices.RemoveAt(i);continue;}
                voice.Instance.setVolume(volume*voice.Gain);
                voice.Instance.setPaused(voice.Gameplay&&gameplayPaused);
            }
        }
        public int StartEngineLoop(float gain,float pitch,float pan)
        {
            if(!CanPlay(FeedbackCue.EngineLoop))return 0;
            int id=nextLoopId++;if(nextLoopId<=0)nextLoopId=1;
            return StartVoice(FeedbackCue.EngineLoop,gain,true,id,pitch,pan)?id:0;
        }
        public bool UpdateEngineLoop(int id,float gain,float pitch,float pan)
        {
            for(int i=0;i<voices.Count;i++)if(voices[i].Loop&&voices[i].Id==id)
            {
                var voice=voices[i];if(!Alive(voice.Instance))return false;
                voice.Gain=Mathf.Clamp01(gain);voices[i]=voice;
                voice.Instance.setVolume((owner.SoundEnabled?owner.SfxVolume:0)*voice.Gain);
                voice.Instance.setPitch(pitch);voice.Instance.setParameterByName("EnginePan",Mathf.Clamp(pan,-1,1));return true;
            }
            return false;
        }
        public void StopEngineLoop(int id)
        {
            for(int i=voices.Count-1;i>=0;i--)if(voices[i].Loop&&voices[i].Id==id){Release(voices[i].Instance);voices.RemoveAt(i);break;}
        }
        private static bool IsGameplay(FeedbackCue cue)=>cue!=FeedbackCue.Lose&&cue!=FeedbackCue.Open&&cue!=FeedbackCue.Close&&cue!=FeedbackCue.CoinCollect;
        public void SetGameplayPaused(bool paused){gameplayPaused=paused;RefreshVolumes();}
        public void StopGameplayVoices(bool includeOutcome=false)
        {
            for(int i=voices.Count-1;i>=0;i--)if(includeOutcome||voices[i].Gameplay){Release(voices[i].Instance);voices.RemoveAt(i);}
        }
        private void Update()=>RefreshVolumes();
        private void OnDestroy(){foreach(var voice in voices)Release(voice.Instance);voices.Clear();}
    }
}
