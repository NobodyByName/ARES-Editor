using System.Numerics;
using System.Runtime.InteropServices;
using Ares.Editor.Core.GameData;

namespace Ares.Editor.Core.Geometry;

/// <summary>
/// A map from straight above, drawn from its collision geometry: the ground and what stands on it, lit from the northwest with
/// cast shadows, transparent where the map has nothing. Data layers are left out, because they stand only in some raids.
/// </summary>
public static class MapPicture
{
    // Rows a thread draws at once.
    private const int BandRows = 64;

    // How far a shadow can fall, in pixels, and how much height a ray of light loses over one metre.
    private const int ShadowReach = 40;
    private const float ShadowSlope = 0.9f;

    private const float CentimetresToMetres = 0.01f;

    private static readonly Vector3 s_light = Vector3.Normalize(new Vector3(-0.55f, 1f, -0.55f));

    // Low ground, high ground, and what stands on it, as red, green and blue.
    private static readonly Vector3 s_low = new(48, 68, 60);
    private static readonly Vector3 s_high = new(148, 140, 104);
    private static readonly Vector3 s_objects = new(150, 158, 172);

    // Walls cut through.
    private static readonly Vector3 s_wall = new(34, 38, 46);

    /// <summary>Draws a square of a map.</summary>
    /// <param name="geometry">The map's geometry.</param>
    /// <param name="left">The square's smallest Unreal X, in centimetres.</param>
    /// <param name="top">Its smallest Unreal Y, in centimetres.</param>
    /// <param name="size">Its side, in centimetres.</param>
    /// <param name="pixels">The picture's side, in pixels.</param>
    /// <param name="inside">Places raiders reach, in Unreal centimetres: the picture is cut open a little above the nearest ones, to look into buildings. Empty to see the roofs.</param>
    /// <param name="cancellation">Stops the drawing.</param>
    /// <returns>The picture as a PNG file; X goes right and Y goes down.</returns>
    /// <exception cref="OperationCanceledException">The drawing was cancelled.</exception>
    public static byte[] Draw(MapGeometry geometry, double left, double top, double size, int pixels, IReadOnlyCollection<WorldVector> inside, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        ArgumentNullException.ThrowIfNull(inside);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixels);
        Canvas canvas = new(pixels, (float)(left * CentimetresToMetres), (float)(top * CentimetresToMetres), (float)(size * CentimetresToMetres / pixels));
        GeometryChunk[] chunks = [.. geometry.Chunks.Where(chunk => chunk.Layers.Count == 0)];
        ParallelOptions options = new() { CancellationToken = cancellation };
        if (inside.Count > 0)
        {
            canvas.CutAbove([.. inside.Select(place => new Vector3((float)place.X, (float)place.Z, (float)place.Y) * CentimetresToMetres)], options);
        }

        Parallel.For(0, (pixels + BandRows - 1) / BandRows, options, band =>
        {
            int from = band * BandRows;
            int to = Math.Min(pixels, from + BandRows);
            foreach (GeometryChunk chunk in chunks)
            {
                if (canvas.Row(chunk.Maximum.Z) >= from && canvas.Row(chunk.Minimum.Z) <= to)
                {
                    canvas.Add(chunk, from, to);
                }
            }
        });
        return PngFile.Write(pixels, pixels, Shade(canvas, options));
    }

    private static byte[] Shade(Canvas canvas, ParallelOptions options)
    {
        int side = canvas.Side;
        (float low, float high) = canvas.GroundRange();
        byte[] colors = new byte[side * side * PngFile.Channels];
        Parallel.For(0, side, options, y =>
        {
            for (int x = 0; x < side; x++)
            {
                int at = (y * side) + x;
                float height = canvas.Heights[at];
                Vector3 color = s_wall;
                if (!canvas.IsWall(at))
                {
                    if (float.IsNegativeInfinity(height))
                    {
                        continue;
                    }

                    float rise = Math.Clamp((height - low) / Math.Max(1, high - low), 0, 1);
                    color = canvas.Objects[at] ? Vector3.Lerp(s_objects * 0.82f, s_objects, rise) : Vector3.Lerp(s_low, s_high, rise);
                    color *= (0.45f + (0.75f * canvas.Lights[at])) * (InShadow(canvas, x, y, height) ? 0.58f : 1);
                }

                int pixel = at * PngFile.Channels;
                colors[pixel] = (byte)Math.Clamp(color.X, 0, 255);
                colors[pixel + 1] = (byte)Math.Clamp(color.Y, 0, 255);
                colors[pixel + 2] = (byte)Math.Clamp(color.Z, 0, 255);
                colors[pixel + 3] = 255;
            }
        });
        return colors;
    }

    // Whether something towards the light is high enough to stand in its way.
    private static bool InShadow(Canvas canvas, int x, int y, float height)
    {
        float step = canvas.Metres * MathF.Sqrt(2) * ShadowSlope;
        for (int distance = 1; distance <= ShadowReach && x >= distance && y >= distance; distance++)
        {
            if (canvas.Heights[((y - distance) * canvas.Side) + x - distance] > height + 0.5f + (distance * step))
            {
                return true;
            }
        }

        return false;
    }

    // The highest surface of each pixel, in the geometry's own space: metres, Y up.
    private sealed class Canvas
    {
        // Side of the squares that share a cut height, in pixels; how far a place counts, and how far above it the cut is, in metres.
        private const int CutSquare = 8;
        private const float CutReach = 12;
        private const float CutHeight = 2.2f;

        private readonly float _left;
        private readonly float _top;
        private float[]? _cuts;

        // Whether the surfaces above the cut are odd in number: then the cut goes through something solid.
        private bool[] _solid = [];

        public Canvas(int side, float left, float top, float metres)
        {
            Side = side;
            Metres = metres;
            _left = left;
            _top = top;
            Heights = new float[side * side];
            Lights = new float[side * side];
            Objects = new bool[side * side];
            Array.Fill(Heights, float.NegativeInfinity);
        }

        public int Side { get; }

        // Side of a pixel, in metres.
        public float Metres { get; }

        public float[] Heights { get; }

        public float[] Lights { get; }

        public bool[] Objects { get; }

        public float Row(float z) => (z - _top) / Metres;

        public bool IsWall(int at) => _cuts is not null && _solid[at];

        // Leaves out what is above the highest place nearby, or above the nearest one.
        public void CutAbove(Vector3[] places, ParallelOptions options)
        {
            int squares = CutSquares;
            float[] cuts = new float[squares * squares];
            Parallel.For(0, squares, options, row =>
            {
                for (int column = 0; column < squares; column++)
                {
                    float x = _left + ((column + 0.5f) * CutSquare * Metres);
                    float z = _top + ((row + 0.5f) * CutSquare * Metres);
                    float nearest = float.PositiveInfinity;
                    float height = float.NegativeInfinity;
                    float highest = float.NegativeInfinity;
                    foreach (Vector3 place in places)
                    {
                        float distance = ((place.X - x) * (place.X - x)) + ((place.Z - z) * (place.Z - z));
                        if (distance < nearest)
                        {
                            (nearest, height) = (distance, place.Y);
                        }

                        if (distance < CutReach * CutReach)
                        {
                            highest = Math.Max(highest, place.Y);
                        }
                    }

                    cuts[(row * squares) + column] = Math.Max(height, highest) + CutHeight;
                }
            });
            _cuts = cuts;
            _solid = new bool[Side * Side];
        }

        private int CutSquares => (Side + CutSquare - 1) / CutSquare;

        public void Add(GeometryChunk chunk, int from, int to)
        {
            ReadOnlySpan<byte> data = chunk.Data.Span;
            ReadOnlySpan<Vector3> positions = MemoryMarshal.Cast<byte, Vector3>(data)[..chunk.VertexCount];
            ReadOnlySpan<byte> indices = data[(chunk.VertexCount * 3 * sizeof(float))..];
            ReadOnlySpan<ushort> shorts = MemoryMarshal.Cast<byte, ushort>(indices);
            ReadOnlySpan<int> longs = MemoryMarshal.Cast<byte, int>(indices);
            bool objects = chunk.Kind == GeometryKind.Objects;
            for (int index = 0; index < chunk.IndexCount; index += 3)
            {
                (int a, int b, int c) = chunk.ShortIndices ? (shorts[index], shorts[index + 1], shorts[index + 2]) : (longs[index], longs[index + 1], longs[index + 2]);
                Add(positions[a], positions[b], positions[c], objects, from, to);
            }
        }

        // The heights of the ground, without its few lowest and highest places.
        public (float Low, float High) GroundRange()
        {
            float[] ground = [.. Heights.Where((height, index) => index % 7 == 0 && !Objects[index] && !float.IsNegativeInfinity(height)).Order()];
            return ground.Length == 0 ? (0, 1) : (ground[ground.Length / 50], ground[ground.Length - 1 - (ground.Length / 50)]);
        }

        private void Add(Vector3 a, Vector3 b, Vector3 c, bool objects, int from, int to)
        {
            (float ax, float ay, float bx, float by, float cx, float cy) = ((a.X - _left) / Metres, Row(a.Z), (b.X - _left) / Metres, Row(b.Z), (c.X - _left) / Metres, Row(c.Z));
            float area = ((bx - ax) * (cy - ay)) - ((by - ay) * (cx - ax));
            int top = Math.Max(from, (int)MathF.Ceiling(MathF.Min(ay, MathF.Min(by, cy)) - 0.5f));
            int bottom = Math.Min(to - 1, (int)MathF.Floor(MathF.Max(ay, MathF.Max(by, cy)) - 0.5f));
            if (MathF.Abs(area) < 1e-6f || top > bottom)
            {
                return;
            }

            int left = Math.Max(0, (int)MathF.Ceiling(MathF.Min(ax, MathF.Min(bx, cx)) - 0.5f));
            int right = Math.Min(Side - 1, (int)MathF.Floor(MathF.Max(ax, MathF.Max(bx, cx)) - 0.5f));
            Vector3 normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            float light = Math.Max(0, Vector3.Dot(normal.Y < 0 ? -normal : normal, s_light));
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float ofA = (((bx - px) * (cy - py)) - ((by - py) * (cx - px))) / area;
                    float ofB = (((cx - px) * (ay - py)) - ((cy - py) * (ax - px))) / area;
                    float ofC = 1 - ofA - ofB;
                    if (ofA < 0 || ofB < 0 || ofC < 0)
                    {
                        continue;
                    }

                    float height = (ofA * a.Y) + (ofB * b.Y) + (ofC * c.Y);
                    int at = (y * Side) + x;
                    if (_cuts is not null && objects && height > _cuts[(y / CutSquare * CutSquares) + (x / CutSquare)])
                    {
                        _solid[at] = !_solid[at];
                    }
                    else if (height > Heights[at])
                    {
                        Heights[at] = height;
                        Lights[at] = light;
                        Objects[at] = objects;
                    }
                }
            }
        }
    }
}
