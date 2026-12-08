using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarController))]
    public sealed class CarVisualController : MonoBehaviour
    {
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private Renderer[] paintedParts;
        [SerializeField] private Renderer directionMarker;
        [SerializeField] private ParticleSystem exhaust;
        [SerializeField] private GameObject oilLeakMarker;
        [SerializeField] private Transform oilOutlet;
        [SerializeField] private ParticleSystem oilDrips;
        [SerializeField, Min(.01f)] private float wheelRadius = .065f;

        private CarController car;
        private GameManager game;
        private MaterialPropertyBlock paint;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private float wheelAngle;
        private float steering;
        private Vector2 lean;
        private Vector3 bodyPosition;
        private float poseAge,impactAge=5f,launchAge=5f;
        private bool wasRunning;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color[] Palette =
        {
            new Color32(54, 117, 221, 255),
            new Color32(255, 194, 42, 255),
            new Color32(250, 106, 75, 255),
            new Color32(151, 104, 229, 255),
            new Color32(51, 151, 232, 255),
            new Color32(238, 95, 163, 255)
        };

        public static int PaletteCount => Palette.Length;
        public static Color PaletteColor(int index) => Palette[((index % Palette.Length) + Palette.Length) % Palette.Length];

        public ParticleSystem Exhaust => exhaust;
        public Renderer DirectionMarker => directionMarker;
        public float WheelAngle => wheelAngle;
        public Vector3 OilTrailEmissionPosition => oilOutlet != null ? oilOutlet.position : transform.TransformPoint(new Vector3(0f, 0f, -.28f));

        private void Awake()
        {
            car = GetComponent<CarController>();
            game = FindFirstObjectByType<GameManager>();
            if(bodyPivot!=null)bodyPosition=bodyPivot.localPosition;
            ResetPose();
        }

        public void SetPalette(int index)
        {
            if (paintedParts == null) return;
            paint ??= new MaterialPropertyBlock();
            Color color = PaletteColor(index);
            foreach (Renderer part in paintedParts)
            {
                if (part == null) continue;
                part.GetPropertyBlock(paint);
                paint.SetColor(BaseColor, color);
                paint.SetColor(ColorId, color);
                part.SetPropertyBlock(paint);
            }
        }

        public void ResetPose()
        {
            previousPosition = transform.position;
            previousRotation = transform.rotation;
            wheelAngle = steering = 0f;
            poseAge=0f;impactAge=launchAge=5f;wasRunning=false;
            if(bodyPivot!=null){bodyPivot.localScale=Vector3.one;bodyPivot.localPosition=bodyPosition;}
            lean = Vector2.zero;
            if (bodyPivot != null) bodyPivot.localRotation = Quaternion.identity;
            if (wheels != null)
                foreach (Transform wheel in wheels)
                    if (wheel != null) wheel.localRotation = Quaternion.identity;
            if (exhaust != null)
                exhaust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (oilDrips != null)
                oilDrips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void PlayImpact() { impactAge=0f; }

        internal void RefreshOilLeakMarker()
        {
            if (oilLeakMarker != null)
            {
                if (car == null) car = GetComponent<CarController>();
                bool showOil = car != null && car.LeaksOil && !car.IsFinished && car.CarCollider != null && car.CarCollider.enabled;
                if (oilLeakMarker.activeSelf != showOil) oilLeakMarker.SetActive(showOil);
            }
        }

        private void LateUpdate()
        {
            RefreshOilLeakMarker();
            bool planning = car != null && !car.IsFinished && car.CarCollider != null &&
                car.CarCollider.enabled && (game == null || game.State == GameState.Planning);
            if (directionMarker != null)
            {
                directionMarker.enabled = planning;
                if (directionMarker.gameObject.activeSelf != planning)
                    directionMarker.gameObject.SetActive(planning);
            }

            float delta = Time.deltaTime;
            // Scaled time freezes the wheels, body lean and existing smoke in Settings/tutorial pause.
            if (delta <= 0f) return;
            Vector3 displacement = transform.position - previousPosition;
            float distance = displacement.magnitude;
            bool moving = car != null && car.IsRunning && !car.IsTeleporting && distance > .00001f && distance < 2f;
            if (oilDrips != null)
            {
                bool dripping = moving && car.LeaksOil && !car.IsFinished;
                if (dripping && !oilDrips.isEmitting) oilDrips.Play(true);
                else if (!dripping && oilDrips.isEmitting) oilDrips.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            float yaw = Mathf.DeltaAngle(previousRotation.eulerAngles.y, transform.eulerAngles.y);
            previousPosition = transform.position;
            previousRotation = transform.rotation;

            float blend = 1f - Mathf.Exp(-12f * delta);
            float desiredSteering = car != null && car.IsRunning ? Mathf.Clamp(yaw / delta * .045f, -24f, 24f) : 0f;
            steering = Mathf.Lerp(steering, desiredSteering, blend);
            if (moving) wheelAngle = Mathf.Repeat(wheelAngle + distance / wheelRadius * Mathf.Rad2Deg, 360f);
            if (wheels != null)
                for (int i = 0; i < wheels.Length; i++)
                    if (wheels[i] != null)
                        wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? steering : 0f, 0f) *
                            Quaternion.AngleAxis(wheelAngle, Vector3.right);

            Vector2 desiredLean = new Vector2(moving ? -1.5f : 0f,
                car != null && car.IsRunning ? Mathf.Clamp(-yaw / delta * .012f, -3.5f, 3.5f) : 0f);
            lean = Vector2.Lerp(lean, desiredLean, blend);
            bool running=car!=null&&car.IsRunning;
            if(running&&!wasRunning)launchAge=0f;
            wasRunning=running;poseAge+=delta;launchAge+=delta;impactAge+=delta;
            if(bodyPivot!=null)
            {
                float impact=impactAge<.4f?Mathf.Sin(impactAge*55f)*(1-impactAge/.4f):0f;
                float launch=launchAge<.35f?Mathf.Sin(launchAge/.35f*Mathf.PI)*.055f:0f;
                float spawn=1f-Mathf.Pow(1f-Mathf.Clamp01(poseAge/.28f),3f);
                bodyPivot.localScale=new Vector3(1f+launch*.4f,Mathf.Lerp(.8f,1f,spawn)-launch,1f+launch);
                bodyPivot.localPosition=bodyPosition+new Vector3(impact*.009f,moving?Mathf.Sin(poseAge*20f)*.0018f:0f,0);
                bodyPivot.localRotation=Quaternion.Euler(lean.x-launch*45f,0f,lean.y+impact*5f);
            }

            if (exhaust != null)
            {
                if (moving && !exhaust.isEmitting) exhaust.Play(true);
                else if (!moving && exhaust.isEmitting)
                    exhaust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
