using TMPro;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class PortalTile : MonoBehaviour
    {
        [SerializeField] private Transform swirl;
        [SerializeField] private Transform[] flowArrows;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Renderer[] tintedParts;
        [SerializeField] private Renderer[] tagFillParts;
        [SerializeField] private Renderer[] tagBorderParts;
        public RoadTile Tile { get; private set; }
        public int Id { get; private set; }
        public bool IsEntrance { get; private set; }
        public PortalTile Destination { get; private set; }
        public string PairLabel { get; private set; }
        public Color PairColor { get; private set; }
        private MaterialPropertyBlock tint;
        private float pulse;
        private float flowTime;

        public void Configure(RoadTile tile, int id, bool entrance)
        {
            Tile = tile; Id = id; IsEntrance = entrance; tile.SetPortal(this);
            flowTime = .17f; RefreshFlow();
            ConfigureAppearance(id);
        }
        // The loader supplies the sorted pair rank so sparse IDs still show A, B, C...
        public void ConfigureAppearance(int pairIndex)
        {
            pairIndex = Mathf.Max(0, pairIndex);
            Color32[] palette = {
                new Color32(166, 97, 244, 255), new Color32(255, 145, 48, 255),
                new Color32(28, 197, 220, 255), new Color32(241, 89, 160, 255),
                new Color32(69, 195, 103, 255), new Color32(78, 133, 250, 255),
                new Color32(239, 82, 70, 255), new Color32(211, 188, 35, 255) };
            PairColor = pairIndex < palette.Length ? palette[pairIndex] :
                Color.HSVToRGB(Mathf.Repeat(.78f + pairIndex * .61803399f, 1), .65f, .95f);
            long value = pairIndex + 1L; PairLabel = "";
            while (value > 0) { value--; PairLabel = (char)('A' + value % 26) + PairLabel; value /= 26; }
            if (tint == null) tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", PairColor);
            if (tintedParts != null) foreach (Renderer part in tintedParts) if (part != null) part.SetPropertyBlock(tint);
            PaintTag(tagFillParts, IsEntrance ? PairColor : Color.white);
            PaintTag(tagBorderParts, IsEntrance ? Color.white : PairColor);
            if (label != null) { label.text = PairLabel; label.color = IsEntrance ? Color.white : PairColor; }
        }
        private void PaintTag(Renderer[] parts, Color color)
        {
            if (parts == null) return;
            tint.SetColor("_BaseColor", color);
            foreach (var part in parts) if (part != null) part.SetPropertyBlock(tint);
        }
        public void PairWith(PortalTile destination) => Destination = IsEntrance ? destination : null;
        public void Pulse() => pulse = 1f;
        private void Update()
        {
            flowTime += Time.deltaTime * .75f;
            RefreshFlow();
            pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);
            if (swirl != null) swirl.localScale = new Vector3(1f + pulse * .16f, 1, 1f + pulse * .16f);
        }
        private void RefreshFlow()
        {
            if (flowArrows == null) return;
            float progress = Mathf.Repeat(flowTime, 1);
            for (int i = 0; i < flowArrows.Length; i++)
            {
                Transform arrow = flowArrows[i]; if (arrow == null) continue;
                float angle = (90 + i * 360f / flowArrows.Length) * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float radius = Mathf.Lerp(IsEntrance ? .23f : .025f, IsEntrance ? .025f : .23f, progress);
                arrow.localPosition = radial * radius + Vector3.up * .158f;
                arrow.localRotation = Quaternion.LookRotation(IsEntrance ? -radial : radial, Vector3.up);
                // Grow from the source, then shrink into the centre (or at the outer rim).
                arrow.localScale = Vector3.one * (1.2f * Mathf.Sin(progress * Mathf.PI));
            }
        }
        private void LateUpdate()
        {
            if (label != null && Camera.main != null) label.transform.parent.rotation = Camera.main.transform.rotation;
        }
    }
}
