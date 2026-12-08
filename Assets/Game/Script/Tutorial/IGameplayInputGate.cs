namespace CarJam
{
    public interface IGameplayInputGate
    {
        bool AllowsRun { get; }
        bool AllowsRotation(RoadTile tile);
    }
}
