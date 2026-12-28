using BetterAmongUs.Attributes;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Network.Configs;
using Il2CppInterop.Runtime.Attributes;
using System.Collections;
using System.Text.Json;
using UnityEngine;

namespace BetterAmongUs.Network.Loaders;

/// <summary>
/// Handles downloading and processing of update data from a remote repository.
/// </summary>
[RegisterInIl2Cpp]
internal sealed class BAUUpdateLoader : MonoBehaviour
{
    /// <summary>
    /// Gets the update information retrieved from the remote repository.
    /// </summary>
    /// <value>The update data, or null if not loaded.</value>
    internal static BAUUpdateData? UpdateInfo { get; private set; }

    /// <summary>
    /// Coroutine to fetch update data from the remote repository.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    [HideFromIl2Cpp]
    internal IEnumerator CoFetchUpdateData()
    {
        bool online = false;
        yield return GitHubFile.CoWaitForInternet(result => online = result);
        if (!online)
        {
            Destroy(this);
            yield break;
        }

        string callBack = "";
        yield return GitHubFile.CoFetchTextFile(GitUrlPath.RepositoryApi.Combine("update-V2.json").ToString(), (string text) =>
        {
            callBack = text;
        });

        if (string.IsNullOrEmpty(callBack))
            yield break;

        var options = new JsonSerializerOptions
        {
            AllowTrailingCommas = true,
        };

        var response = JsonSerializer.Deserialize<BAUUpdateData>(callBack, options);

        if (response != null)
        {
            UpdateInfo = response;
            BAUPlugin.Logger.Log($"Loaded update info");
        }

        BAUUpdateManager.Init();

        Destroy(this);
    }
}