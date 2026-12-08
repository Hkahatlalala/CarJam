using UnityEngine;

namespace CarJam
{
    [CreateAssetMenu(menuName = "CarJam/Tutorial Definition", fileName = "LevelOneTutorial")]
    public sealed class TutorialDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int levelNumber = 1;
        [SerializeField] private Vector2Int targetCoordinate = new Vector2Int(1, 1);
        [SerializeField] private RoadType targetRoadType = RoadType.L;
        [SerializeField, Range(0, 3)] private int initialQuarterTurns;
        [SerializeField, Range(0, 3)] private int targetQuarterTurns = 1;
        [SerializeField, TextArea] private string rotatePrompt = "Tap to rotate the road";
        [SerializeField, TextArea] private string timerPrompt = "Your first move starts the timer. Finish before time runs out.";
        [SerializeField, TextArea] private string runPrompt = "Path ready? Tap LET'S GO";

        public int LevelNumber => levelNumber;
        public Vector2Int TargetCoordinate => targetCoordinate;
        public RoadType TargetRoadType => targetRoadType;
        public int InitialQuarterTurns => initialQuarterTurns;
        public int TargetQuarterTurns => targetQuarterTurns;
        public string RotatePrompt => rotatePrompt;
        public string TimerPrompt => timerPrompt;
        public string RunPrompt => runPrompt;
    }
}
