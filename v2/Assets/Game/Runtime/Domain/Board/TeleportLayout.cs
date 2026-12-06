namespace SnakeApple.Domain.Board
{
    // The V1 teleporter character carries the side of its hidden pocket (a wall cell in every shipped level); the mouth
    // is on the opposite side. Upper case is a second group with the same layout.
    //   c: pocket above      d: pocket below      e: pocket on the left      f: pocket on the right
    public static class TeleportLayout
    {
        public static bool IsTeleport(char value)
        {
            return TryGetPocketDirection(value, out _);
        }

        // direction is in canonical domain coordinates (Y grows upward).
        public static bool TryGetPocketDirection(char value, out GridPos direction)
        {
            switch (value)
            {
                case 'c': case 'C': direction = new GridPos(0, 1); return true;
                case 'd': case 'D': direction = new GridPos(0, -1); return true;
                case 'e': case 'E': direction = new GridPos(-1, 0); return true;
                case 'f': case 'F': direction = new GridPos(1, 0); return true;
                default: direction = default; return false;
            }
        }
    }
}
