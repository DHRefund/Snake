using SnakeApple.Domain.Board;

namespace SnakeApple.Domain.Rules
{
    public enum LaserHit
    {
        None,
        Block,
        Movable,
        Snake
    }

    // Where one laser beam currently travels. Used by the view to draw beams; the rules compute the same ray in
    // TraceLasers when they decide whether the snake dies.
    public readonly struct LaserBeamPath
    {
        public LaserBeamPath(GridPos emitter, GridPos direction, bool active, int freeCells, LaserHit hit, GridPos hitCell)
        {
            Emitter = emitter;
            Direction = direction;
            Active = active;
            FreeCells = freeCells;
            Hit = hit;
            HitCell = hitCell;
        }

        public GridPos Emitter { get; }
        public GridPos Direction { get; }

        // False while a rock/bomb sits on the gun (the beam is switched off at the source).
        public bool Active { get; }

        // Cells the beam passes through before it stops (not counting the emitter or the cell it stops at).
        public int FreeCells { get; }

        public LaserHit Hit { get; }

        // The movable or snake cell the beam stopped at (meaningful for Movable / Snake).
        public GridPos HitCell { get; }
    }
}
