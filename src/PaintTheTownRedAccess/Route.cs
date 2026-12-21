using Il2Cpp;
using Il2CppPathfinding;
using UnityEngine;

namespace PaintTheTownRedAccess;

/// <summary>
/// One walking route asked of the game's A* graph. The levels use recast graphs, and a path
/// requested directly (without the Seeker and FunnelModifier the enemies have) only lists the
/// centres of the floor triangles it runs through. Points() turns that into the line you would
/// walk, with Corridor. Ask, poll Done, then read.
/// </summary>
internal sealed class Route
{
    private readonly ABPath _path;

    private Route(ABPath path) => _path = path;

    /// <summary>Null when the level has no graph.</summary>
    public static Route Ask(Vector3 from, Vector3 to)
    {
        if (AstarPath.active == null) return null;
        var path = ABPath.Construct(from, to, null);
        AstarPath.StartPath(path, false);
        return new Route(path);
    }

    public bool Done => _path.IsDone();
    public string Error => _path.error ? _path.errorLog ?? "" : null;

    /// <summary>The walking line, a point at least every Corridor.Spacing metres. Empty when there is no way.</summary>
    public List<Vector3> Points()
    {
        var line = new List<Vector3>();
        var nodes = _path.path;
        if (_path.error || nodes == null || nodes.Count == 0) return line;

        var start = Of(_path.startPoint);
        var end = Of(_path.endPoint);
        var portals = new List<Corridor.Portal>();
        var left = new Il2CppSystem.Collections.Generic.List<Vector3>();
        var right = new Il2CppSystem.Collections.Generic.List<Vector3>();
        for (var i = 0; i + 1 < nodes.Count; i++)
        {
            GraphNode a = nodes[i], b = nodes[i + 1];
            left.Clear();
            right.Clear();
            if (a.GetPortal(b, left, right, false) && left.Count > 0 && right.Count > 0)
            {
                portals.Add(new Corridor.Portal(Of(left[0]), Of(right[0]), Centre(a)));
                continue;
            }
            // No shared edge: a link between floors. Its own points are walked through, but not
            // the centre of the triangle it lands on.
            if (b.TryCast<PointNode>() != null || a.TryCast<PointNode>() == null)
                portals.Add(new Corridor.Portal(Centre(b), Centre(b), Centre(a)));
        }
        var pts = Corridor.Pull(start, end, portals);

        // A* costs a route by triangle centres, so over open floor it may choose a row of triangles
        // that bends. If nothing on the graph is in between, go straight. A much shorter straight
        // line means the graph check passed under or over something: then keep the route.
        var straight = Corridor.Flat(start, end);
        if (portals.Count > 0 && Mathf.Abs(start.Y - end.Y) < 0.3f && Corridor.Length(pts) is var len &&
            len > straight * 1.02f && len < straight * 1.5f && Clear())
            pts = Corridor.Pull(start, end, Array.Empty<Corridor.Portal>());

        foreach (var p in pts) line.Add(new Vector3(p.X, p.Y, p.Z));
        return line;
    }

    private bool Clear()
    {
        var graph = AstarPath.active?.astarData?.recastGraph;
        return graph != null && !graph.Linecast(_path.startPoint, _path.endPoint, _path.startNode);
    }

    public static float Length(List<Vector3> pts)
    {
        var sum = 0f;
        for (var i = 1; i < pts.Count; i++)
        {
            var d = pts[i] - pts[i - 1];
            d.y = 0f;
            sum += d.magnitude;
        }
        return sum;
    }

    private static Corridor.P Of(Vector3 v) => new(v.x, v.y, v.z);

    // GraphNode.position is an Int3 in millimetres.
    private static Corridor.P Centre(GraphNode n)
    {
        var p = n.position;
        return new Corridor.P(p.x * 0.001f, p.y * 0.001f, p.z * 0.001f);
    }
}
