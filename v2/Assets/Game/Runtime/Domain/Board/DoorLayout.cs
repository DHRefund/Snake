namespace SnakeApple.Domain.Board
{
    // A V1 door is not a single cell. The door cell holds the latch (pin) fixed to a wall, and the bar extends away from
    // that wall to close the whole doorway: in every shipped level it covers exactly two cells (the door cell and the next
    // one). The character tells which way the bar extends away from the wall:
    //   m: wall above, bar hangs down      o: wall on the left, bar extends right
    //   l: wall below, bar rises up        n: wall on the right, bar extends left
    // (m and o are the only ones used by the 367 legacy levels; l and n follow by symmetry.)
    public static class DoorLayout
    {
        public const int Length = 2;

        // direction is in canonical domain coordinates (Y grows upward).
        public static bool TryGetExtension(char doorChar, out GridPos direction)
        {
            switch (doorChar)
            {
                case 'm': direction = new GridPos(0, -1); return true;
                case 'l': direction = new GridPos(0, 1); return true;
                case 'o': direction = new GridPos(1, 0); return true;
                case 'n': direction = new GridPos(-1, 0); return true;
                default: direction = default; return false;
            }
        }
    }
}
