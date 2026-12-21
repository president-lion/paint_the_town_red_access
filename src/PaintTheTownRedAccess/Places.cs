using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// Names where you are in the fixed levels (MapData): said when you walk into a new place, unless
/// someone is fighting you, and with T. Also gives the scanner its places category and J the name
/// of where an open way leads. Settings.PlaceNames turns off only the automatic announcement.
/// </summary>
internal static class Places
{
    private const float Settle = 0.4f;      // seconds in a place before it is said

    private static MapData.Map _map;
    private static bool _looked;
    private static Transform[] _spots;
    private static int _at = -1, _next = -1;
    private static float _nextAt, _tickAt;
    private static string _said;

    public static void OnSceneLoaded()
    {
        _map = null;
        _looked = false;
        _spots = null;
        _at = _next = -1;
        _tickAt = 0f;
        _said = null;
    }

    private static MapData.Map Map
    {
        get
        {
            if (_looked) return _map;
            _looked = true;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            _map = MapData.For(scene);
            Log.Info("Places", _map == null ? $"no places for {scene}" : $"{_map.Places.Length} places in {scene}");
            return _map;
        }
    }

    public static void Tick()
    {
        var now = Time.unscaledTime;
        if (now < _tickAt || !Game.InPlay || Map == null) return;
        _tickAt = now + 0.1f;
        var here = Find(_at);
        if (here < 0 || here == _at) { _next = -1; }
        else if (here != _next) { _next = here; _nextAt = now + Settle; }
        else if (now >= _nextAt) { _at = here; _next = -1; Log.Info("Places", $"in {_map.Places[here].Name}"); }

        // Held back during a fight; said afterwards if you are still there.
        var name = _at < 0 ? null : _map.Places[_at].Name;
        if (name == null || name == _said || PathSounds.InFight(Game.Player, now)) return;
        _said = name;
        if (Settings.PlaceNames) Speech.Say(name, interrupt: false);
    }

    /// <summary>The name of the place you are in, null when it has none.</summary>
    public static string Here()
    {
        if (!Game.InPlay || Map == null) return null;
        var here = Find(_at);
        return here < 0 ? null : _map.Places[here].Name;
    }

    /// <summary>The place an open way leads to, null when it stays in this one or has no name.</summary>
    public static string LeadsTo(Vector3 dir, float dist)
    {
        if (!Game.InPlay || Map == null) return null;
        var feet = Game.Feet(Game.Player.transform.position);
        var here = Find(_at);
        var to = _map.LeadsTo(here, feet.x, feet.y, feet.z, dir.x, dir.z, dist);
        if (to < 0) return null;
        var name = _map.Places[to].Name;
        return here >= 0 && _map.Places[here].Name == name ? null : name;
    }

    /// <summary>A spot to walk to in every place, for the scanner. The prison's eighty cells are left out.</summary>
    public static IEnumerable<(Transform Spot, string Name)> Spots()
    {
        if (Map == null) yield break;
        if (_spots == null || (_spots.Length > 0 && _spots[0] == null))
            _spots = _map.Places.Select(p =>
            {
                var go = new GameObject("PttrAccessPlace " + p.Name);
                go.transform.position = new Vector3(p.X, p.Y + 1f, p.Z); // body height, like the player's own position
                return go.transform;
            }).ToArray();
        for (var i = 0; i < _spots.Length; i++)
            if (_map.Places[i].Name != MapData.Cell) yield return (_spots[i], _map.Places[i].Name);
    }

    private static int Find(int current)
    {
        var feet = Game.Feet(Game.Player.transform.position);
        return _map.At(feet.x, feet.y, feet.z, current);
    }
}
