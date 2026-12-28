namespace Ares.Editor.Release;

/// <summary>
/// Release helper for the packaging script: <c>zip</c> (see <see cref="ReleaseZip"/>) makes a reproducible zip.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["zip", { } folder, { } name, { } output, { } unixTime] => ReleaseZip.Run(folder, name, output, unixTime),
                _ => Usage(),
            };
        }
        catch (Exception e) when (e is IOException or ArgumentException)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }

    private static int Usage()
    {
        Console.Error.WriteLine("usage: zip <folder> <name> <output> <unix time>");
        return 2;
    }
}
