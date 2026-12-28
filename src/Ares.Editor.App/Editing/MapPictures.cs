using Ares.Editor.Core;
using Ares.Editor.Core.GameData;
using Ares.Editor.Core.Geometry;

namespace Ares.Editor.App.Editing;

/// <summary>
/// Pictures of the maps from above, drawn once per map from its collision file while the editor runs. Reading that file takes
/// seconds and a lot of memory, so one map is drawn at a time.
/// </summary>
/// <param name="files">Where the pictures are served from.</param>
public sealed class MapPictures(GeometryFiles files) : IDisposable
{
    private const int Pixels = 2560;

    private readonly Dictionary<(string Map, bool Inside), string> _drawn = [];
    private readonly SemaphoreSlim _turn = new(1, 1);
    private EditorGameData? _gameData;

    /// <summary>The picture of a map, when it is drawn already.</summary>
    /// <param name="gameData">The game data the map belongs to.</param>
    /// <param name="map">The map's world name.</param>
    /// <param name="inside">Whether it shows the insides of buildings, not their roofs.</param>
    /// <returns>Its page-relative address, or null.</returns>
    public string? Find(EditorGameData gameData, string map, bool inside) => ReferenceEquals(gameData, _gameData) ? _drawn.GetValueOrDefault((map, inside)) : null;

    /// <summary>Draws a square of a map, unless it is drawn already.</summary>
    /// <param name="gameData">The game data the map belongs to.</param>
    /// <param name="map">The map's world name.</param>
    /// <param name="inside">Whether to show the insides of buildings, not their roofs.</param>
    /// <param name="frame">The square, in Unreal centimetres; always the same one for a map.</param>
    /// <param name="cancellation">Stops the drawing.</param>
    /// <returns>A task that completes once <see cref="Find"/> has the picture.</returns>
    /// <exception cref="EditorDataException">The map's collision file is missing or unreadable.</exception>
    /// <exception cref="OperationCanceledException">The drawing was cancelled.</exception>
    public async Task DrawAsync(EditorGameData gameData, string map, bool inside, (double Left, double Top, double Size) frame, CancellationToken cancellation)
    {
        await _turn.WaitAsync(cancellation);
        try
        {
            if (!ReferenceEquals(gameData, _gameData))
            {
                foreach (string old in _drawn.Values)
                {
                    files.RemovePicture(old);
                }

                _drawn.Clear();
                _gameData = gameData;
            }

            if (_drawn.ContainsKey((map, inside)))
            {
                return;
            }

            // Raiders reach the loot, so its places tell which floor to show.
            WorldVector[] places = inside ? [.. gameData.Maps.Where(loot => loot.Name == map).SelectMany(loot => loot.Containers).Select(container => container.Location)] : [];
            byte[] png = await Task.Run(() => MapPicture.Draw(MapGeometry.Load(gameData, map, cancellation), frame.Left, frame.Top, frame.Size, Pixels, places, cancellation), cancellation);
            _drawn.Add((map, inside), files.AddPicture(png));
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _turn.Dispose();
}
