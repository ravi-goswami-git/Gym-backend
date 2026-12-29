namespace GymManagement.Api.Common;

public static class DotEnv
{
    /// <summary>Loads NAME=value lines into environment variables. Variables that are already set win.</summary>
    public static void Load(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        foreach (var line in File.ReadAllLines(path))
        {
            var split = line.IndexOf('=');
            if (split < 1 || line.TrimStart().StartsWith('#'))
            {
                 continue;
            }
            var name = line[..split].Trim();
            if (Environment.GetEnvironmentVariable(name) == null)
            {
                Environment.SetEnvironmentVariable(name, line[(split + 1)..].Trim());
            }
        }
    }
}
