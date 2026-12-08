using UnityEngine;

namespace CarJam
{
    [DefaultExecutionOrder(250),DisallowMultipleComponent,RequireComponent(typeof(CarController))]
    public sealed class CarDriveAudio : MonoBehaviour
    {
        private CarController car;
        private GameManager game;
        private FeedbackAudio feedback;
        private Camera view;
        private Vector3 previous,velocity;
        private int loopId;
        private float smoothSpeed,nextSense,nextHorn;
        private void Awake(){car=GetComponent<CarController>();game=FindFirstObjectByType<GameManager>();view=Camera.main;previous=transform.position;}
        private void OnDisable(){StopEngine();velocity=Vector3.zero;}
        private void StopEngine(){if(feedback!=null&&loopId!=0)feedback.StopEngineLoop(loopId);loopId=0;}
        private void LateUpdate()
        {
            Vector3 now=transform.position;
            if(game==null||game.State!=GameState.Running||!car.IsRunning||car.IsFinished||car.IsTeleporting||!car.CarCollider.enabled)
            {StopEngine();previous=now;velocity=Vector3.zero;smoothSpeed=0;return;}
            if(game.IsPaused){previous=now;return;}
            velocity=Time.deltaTime>0?(now-previous)/Time.deltaTime:Vector3.zero;previous=now;velocity.y=0;
            if(feedback==null&&FMODAudioManager.Instance!=null)feedback=FMODAudioManager.Instance.GetComponent<FeedbackAudio>();
            float unit=Mathf.Max(.01f,game.GridManager.WorldUnitsPerTile);
            smoothSpeed=Mathf.Lerp(smoothSpeed,Mathf.Clamp01(velocity.magnitude/(2*unit)),1-Mathf.Exp(-10*Time.deltaTime));
            int driving=0;foreach(var other in game.Cars)if(other!=null&&other.IsRunning&&!other.IsFinished&&!other.IsTeleporting)driving++;
            float gain=Mathf.Lerp(.06f,.22f,smoothSpeed)/Mathf.Sqrt(Mathf.Max(1,driving));
            float pitch=.82f+.40f*smoothSpeed+(car.ColorId%6)*.018f;
            float pan=view!=null?Mathf.Clamp((view.WorldToViewportPoint(now).x-.5f)*1.2f,-.6f,.6f):0;
            if(feedback!=null)
            {
                if(loopId!=0&&!feedback.UpdateEngineLoop(loopId,gain,pitch,pan))loopId=0;
                if(loopId==0)loopId=feedback.StartEngineLoop(gain,pitch,pan);
            }
            if(Time.time>=nextSense&&Time.time>=nextHorn&&velocity.sqrMagnitude>.01f)
            {nextSense=Time.time+.08f;if(HasNearCollision(unit)){FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Horn,.65f);nextHorn=Time.time+1.1f;}}
        }
        private bool HasNearCollision(float unit)
        {
            foreach(var other in game.Cars)
            {
                if(other==null||other==car||!other.IsRunning||other.IsFinished||other.IsTeleporting||!other.CarCollider.enabled)continue;
                if(car.TargetHomeTile!=null&&car.TargetHomeTile==other.TargetHomeTile)continue;
                var otherAudio=other.GetComponent<CarDriveAudio>();if(otherAudio==null)continue;
                Vector3 delta=other.transform.position-transform.position;delta.y=0;
                Vector3 extents=car.CarCollider.bounds.extents,otherExtents=other.CarCollider.bounds.extents;
                float radius=(new Vector2(extents.x,extents.z).magnitude+new Vector2(otherExtents.x,otherExtents.z).magnitude)*.85f;
                if((GetInstanceID()<otherAudio.GetInstanceID()||otherAudio.velocity.sqrMagnitude<.01f)&&Approaching(delta,otherAudio.velocity-velocity,radius))return true;
            }
            // Warn about a closed barrier directly ahead, while the car is still approaching it.
            Vector3 forward=velocity.normalized,right=new Vector3(forward.z,0,-forward.x);
            foreach(var road in game.GridManager.Tiles)
            {
                if(road.Mechanic==null||!road.Mechanic.IsClosedDoor)continue;
                Vector3 delta=road.transform.position-transform.position;delta.y=0;
                if(Vector3.Dot(delta,forward)>.15f*unit&&delta.magnitude<1.25f*unit&&Mathf.Abs(Vector3.Dot(delta,right))<.18f*unit)return true;
            }
            return false;
        }
        internal static bool Approaching(Vector3 delta,Vector3 relativeVelocity,float radius)
        {
            delta.y=0;relativeVelocity.y=0;float speed=relativeVelocity.sqrMagnitude;
            if(speed<.0001f||Vector3.Dot(delta,relativeVelocity)>=0)return false;
            float time=-Vector3.Dot(delta,relativeVelocity)/speed;
            return time>0&&time<.45f&&(delta+relativeVelocity*time).sqrMagnitude<radius*radius;
        }
    }
}
