namespace UsagiGame
{
    public readonly struct OverflowCause
    {
        public readonly DropItemActor Actor;
        public readonly float DangerY;
        public readonly bool Escaped;

        public OverflowCause(DropItemActor actor, float dangerY, bool escaped)
        {
            Actor = actor;
            DangerY = dangerY;
            Escaped = escaped;
        }
    }
}
