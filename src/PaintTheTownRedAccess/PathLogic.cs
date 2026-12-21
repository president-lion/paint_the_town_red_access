namespace PaintTheTownRedAccess;

/// <summary>
/// What the path sounds play, without Unity types (unit tested). Setsuna's wall radar, reworked
/// for first person: each of the four directions around you has a reading - blocked close by, an
/// open way, or a door - and a sound is wanted only when a reading changes and the new one has
/// held for a moment. Distances in between keep the last reading, so a wall at the edge of
/// "close" does not flicker. The first readings after a reset are taken silently.
///
/// Setsuna's directions are fixed to the screen; here they turn with you, and turning on the
/// spot would set off all four at once. So during a turn only straight ahead is judged, with a
/// much shorter hold: sweep round and the rush of air marks the gap. The other three are taken
/// silently when the turn ends.
/// </summary>
internal sealed class PathLogic
{
    public enum Reading { Unknown, Wall, Open, Door }

    public const int Ahead = 0, Right = 1, Behind = 2, Left = 3;

    // Free walking under this is blocked; the way is open from OpenFrom on (the same 3 m as J).
    // Wider than Setsuna's 1 and 2 m: the player moves faster here.
    public const float WallWithin = 1.5f, OpenFrom = 3f;
    // A door this close counts; once heard it holds out to DoorKeep.
    public const float DoorWithin = 5f, DoorKeep = 6f;
    public const float Hold = 0.15f, HoldTurning = 0.03f;

    private readonly Reading[] _state = new Reading[4];
    private readonly Reading[] _pending = new Reading[4];
    private readonly float[] _since = new float[4];
    private bool _wasTurning;

    public Reading State(int dir) => _state[dir];

    public void Reset()
    {
        Array.Clear(_state, 0, 4);
        Array.Clear(_pending, 0, 4);
        Array.Clear(_since, 0, 4);
        _wasTurning = false;
    }

    /// <summary>What one direction reads, given what it read before.</summary>
    public static Reading Read(Reading before, float free, float door)
    {
        if (door <= DoorWithin || (before == Reading.Door && door <= DoorKeep)) return Reading.Door;
        if (free < WallWithin) return Reading.Wall;
        if (free >= OpenFrom) return Reading.Open;
        return before is Reading.Unknown or Reading.Door ? Reading.Wall : before;
    }

    /// <summary>
    /// One look round: free walking distance and distance to the nearest door each way
    /// (float.MaxValue for none). <paramref name="movingAway"/> is the direction being walked away
    /// from (-1 for none): a wall there giving way is only the wall left behind, so it is quiet.
    /// While <paramref name="turning"/>, only the Ahead entries are looked at.
    /// Returns the directions to sound now, blocked ways first.
    /// </summary>
    public List<(int Dir, Reading Reading)> Update(float now, float[] free, float[] door, int movingAway, bool turning)
    {
        var cues = new List<(int Dir, Reading Reading)>();
        var settle = _wasTurning && !turning;
        _wasTurning = turning;
        for (var d = 0; d < (turning ? 1 : 4); d++)
        {
            var cur = _state[d];
            if (settle && d != Ahead)
            {
                // These point somewhere new after the turn: start over, silently.
                _state[d] = _pending[d] = Read(Reading.Unknown, free[d], door[d]);
                continue;
            }
            var seen = Read(cur, free[d], door[d]);
            if (seen == cur) { _pending[d] = cur; continue; }
            if (seen != _pending[d]) { _pending[d] = seen; _since[d] = now; continue; }
            if (now - _since[d] < (turning ? HoldTurning : Hold)) continue;
            _state[d] = seen;
            if (cur == Reading.Unknown) continue;
            if (d == movingAway && seen == Reading.Open) continue;
            cues.Add((d, seen));
        }
        cues.Sort((a, b) => Rank(a.Reading).CompareTo(Rank(b.Reading)));
        return cues;
    }

    private static int Rank(Reading r) => r == Reading.Wall ? 0 : r == Reading.Door ? 1 : 2;
}
