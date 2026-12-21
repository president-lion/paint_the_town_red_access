namespace PaintTheTownRedAccess;

/// <summary>
/// The spoken lines of one scene, each at a time counted from the scene's start. Runs on whatever
/// clock it is given (the game's own, so a pause holds the lines back too).
/// Pure logic - no Unity types - so it is unit tested.
/// </summary>
internal sealed class Narration
{
    private readonly Queue<(float at, string text)> _lines = new();
    private float _start;

    public bool Done => _lines.Count == 0;

    /// <summary>Starts a scene. What an earlier scene still had to say is dropped.</summary>
    public void Start(float now, params (float at, string text)[] lines)
    {
        _lines.Clear();
        _start = now;
        foreach (var l in lines.OrderBy(l => l.at)) _lines.Enqueue(l);
    }

    public void Stop() => _lines.Clear();

    /// <summary>The next line that is due, or null. Call until it gives null.</summary>
    public string Next(float now) =>
        _lines.Count > 0 && now - _start >= _lines.Peek().at ? _lines.Dequeue().text : null;
}

/// <summary>
/// A caption the game types out letter by letter: gives the whole line once, when it has stopped growing.
/// </summary>
internal sealed class TypedCaption
{
    private readonly float _still;
    private string _text = "", _said = "";
    private float _since;

    public TypedCaption(float still) => _still = still;

    public string Next(string shown, float now)
    {
        shown = (shown ?? "").Trim();
        if (shown != _text)
        {
            _text = shown;
            _since = now;
            // Cleared: the same words may come again.
            if (shown.Length == 0) _said = "";
            return null;
        }
        if (shown.Length == 0 || shown == _said || now - _since < _still) return null;
        return _said = shown;
    }
}

/// <summary>Gives true once each time a flag goes from off to on.</summary>
internal struct Rise
{
    private bool _was;

    public bool Up(bool on)
    {
        var up = on && !_was;
        _was = on;
        return up;
    }
}
