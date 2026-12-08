using TMPro;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarController))]
    public sealed class CarBombView : MonoBehaviour
    {
        [SerializeField] private GameObject cargo;
        [SerializeField] private Transform counterFace;
        [SerializeField] private TMP_Text count;
        [SerializeField] private ParticleSystem explosion;
        private CarController car;
        private Camera viewCamera;
        private bool exploded;
        private float pulseAge = 1f;
        private void Awake() { car = GetComponent<CarController>(); viewCamera = Camera.main; }
        private void OnEnable()
        {
            if (car == null) car = GetComponent<CarController>();
            car.BombStepsChanged += RefreshCount; car.BombExploded += Explode;
        }
        private void OnDisable()
        {
            if (car != null) { car.BombStepsChanged -= RefreshCount; car.BombExploded -= Explode; }
        }
        private void Start() => RefreshCount(car.RemainingBombSteps);
        private void RefreshCount(int steps)
        {
            exploded = false; pulseAge = 0f;
            if (count != null) { count.SetText("{0}", steps); count.color = steps <= 1 ? new Color32(255, 95, 69, 255) : new Color32(255, 236, 168, 255); }
            if (explosion != null) explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            RefreshPresentation();
            if (count != null && car.HasBomb) count.ForceMeshUpdate(true);
        }
        private void Explode()
        {
            exploded = true;
            if (explosion != null) { explosion.transform.position = cargo.transform.position; explosion.Play(true); }
            RefreshPresentation();
        }
        private void LateUpdate()
        {
            pulseAge += Time.deltaTime;
            RefreshPresentation();
        }
        private void RefreshPresentation()
        {
            if (car == null || cargo == null) return;
            bool visible = car.HasBomb && !car.IsFinished && !exploded && car.CarCollider != null && car.CarCollider.enabled;
            if (cargo.activeSelf != visible) cargo.SetActive(visible);
            if (!visible) return;
            bool combined = car.LeaksOil;
            cargo.transform.localPosition = combined ? new Vector3(0f, .165f, .19f) : new Vector3(0f, .31f, -.025f);
            cargo.transform.localScale = Vector3.one * (combined ? .76f : 1f);
            if (viewCamera == null) viewCamera = Camera.main;
            if (counterFace != null && viewCamera != null)
            {
                float scale = Mathf.Abs(cargo.transform.lossyScale.x);
                counterFace.position = cargo.transform.position - viewCamera.transform.forward * (.116f * scale);
                counterFace.rotation = viewCamera.transform.rotation;
                float pulse = 1f + (pulseAge < .22f ? Mathf.Sin(pulseAge / .22f * Mathf.PI) * .12f : 0f);
                counterFace.localScale = Vector3.one * pulse;
            }
        }
    }
}
