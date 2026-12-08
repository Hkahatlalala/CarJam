using TMPro;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class LivesStatusView : MonoBehaviour
    {
        [SerializeField] private TMP_Text countLabel, recoveryLabel;
        private int previousCount = -1, previousSeconds = -1;
        private bool previousInfinite;
        private void OnEnable() { previousCount = -1; Refresh(); }
        private void Update() => Refresh();
        private void Refresh()
        {
            int count = LivesInventory.Count, seconds = LivesInventory.SecondsUntilNextHeart;
            bool infinite = LivesInventory.Infinite;
            if (count == previousCount && seconds == previousSeconds && infinite == previousInfinite) return;
            previousCount = count; previousSeconds = seconds; previousInfinite = infinite;
            countLabel.text = infinite ? "INF" : count + " / " + LivesInventory.Maximum;
            recoveryLabel.text = infinite ? "INFINITE" : count == LivesInventory.Maximum ? "FULL" : "+1 IN " + LivesInventory.RecoveryClock;
        }
    }
}
