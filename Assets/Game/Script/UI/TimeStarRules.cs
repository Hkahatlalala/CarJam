using UnityEngine;

namespace CarJam
{
    public static class TimeStarRules
    {
        public static int CountStars(float remaining,float duration)
        {
            if(duration<=0f||float.IsNaN(remaining)||float.IsNaN(duration))return 0;
            float ratio=Mathf.Clamp01(remaining/duration);
            return ratio>.70f?3:ratio>.50f?2:ratio>.10f?1:0;
        }
    }
}
