using BetterAmongUs.Modules;
using Semver;
using System.Collections;
using System.Text.Json.Serialization;

namespace BetterAmongUs.Network.Configs;

/// <summary>
/// Represents update data retrieved from the remote repository.
/// </summary>
[Serializable]
internal sealed class BAUUpdateData
{
    /// <summary>
    /// Gets or sets whether this update is ready to be offered to players.
    /// </summary>
    [JsonPropertyName("valid")]
    public bool Valid { get; set; } = false;

    /// <summary>
    /// Gets or sets the download link for the updated DLL file.
    /// </summary>
    [JsonPropertyName("dllLink")]
    public string DllLink { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the version string of the update.
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Determines if this update is newer than the currently installed version.
    /// </summary>
    /// <returns>True if the update is newer, false otherwise.</returns>
    internal bool IsNewUpdate()
    {
        try
        {
            if (!Valid)
            {
                return false;
            }

            var updateVersion = SemVersion.Parse(Version);
            var modVersion = BAUPlugin.ModInfo.SemVersion;

            return updateVersion.ComparePrecedenceTo(modVersion) > 0;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error($"Update check failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Downloads and applies the update.
    /// </summary>
    /// <param name="callback">Called once with whether the update was installed.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    /// <remarks>
    /// Downloads the new DLL file, renames the current DLL to .old,
    /// and replaces it with the downloaded file.
    /// </remarks>
    internal IEnumerator CoDownload(Action<bool> callback)
    {
        bool online = false;
        yield return GitHubFile.CoWaitForInternet(result => online = result);

        // The callback below never runs if the download fails, so this stays false
        bool installed = false;
        if (online)
        {
            var dllPath = BAUPlugin.ModInfo.Assembly.Location;
            yield return GitHubFile.CoDownloadFile(DllLink, dllPath + ".temp", path => installed = TryInstall(path, dllPath), true);
        }

        callback.Invoke(installed);
    }

    /// <summary>
    /// Swaps the current DLL for the downloaded one, putting the current one back if anything goes wrong.
    /// </summary>
    private static bool TryInstall(string downloadedPath, string dllPath)
    {
        var oldPath = dllPath + ".old";

        try
        {
            if (!IsDll(downloadedPath))
            {
                BAUPlugin.Logger.Error("Downloaded update is not a valid DLL file");
                File.Delete(downloadedPath);
                return false;
            }

            File.Move(dllPath, oldPath, true);
            File.Move(downloadedPath, dllPath);
            return true;
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error($"Failed to install update: {ex}");

            if (!File.Exists(dllPath) && File.Exists(oldPath))
            {
                File.Move(oldPath, dllPath);
            }

            return false;
        }
    }

    /// <summary>
    /// Checks for the "MZ" signature every DLL starts with.
    /// </summary>
    private static bool IsDll(string path)
    {
        using var stream = File.OpenRead(path);
        return stream.ReadByte() == 'M' && stream.ReadByte() == 'Z';
    }

    /// <summary>
    /// Returns a string representation of the update data.
    /// </summary>
    /// <returns>A formatted string containing version information.</returns>
    public override string ToString()
    {
        return $"{SemVersion.Parse(Version)}";
    }
}