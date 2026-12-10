using UnityEngine;
namespace CarJam
{
    public sealed class HomeSkinAssets : ScriptableObject
    {
        public Sprite edgeLeft,edgeRight,edgeTop,edgeBottom;
        public Sprite backdrop,play,hardPlay,veryHardPlay,settings,plus,coin,heart,infiniteHeart,close,edit,target,team,calendar;
        public Sprite[] avatars,navigation;
        public Sprite homeCar,homeCoin,homeHeart,homeGear;
        public Sprite[] homeNavigation;
        public Sprite[] homeAvatars;
        public Rect[] homeAvatarBounds;
        public Sprite homePlainHeart;
        public Sprite hardLevelBase,veryHardLevelBase;
    }
}
