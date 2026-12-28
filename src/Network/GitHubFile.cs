using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using Il2CppInterop.Runtime.Attributes;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace BetterAmongUs.Network;

/// <summary>
/// Provides methods for downloading files from GitHub repositories.
/// </summary>
internal static class GitHubFile
{
    private const string ConnectivityCheckUrl = "https://clients3.google.com/generate_204";
    private const float ConnectivityCheckTimeout = 10f;
    private const int MaxConnectivityAttempts = 17;

    /// <summary>
    /// Waits until there is an internet connection, without freezing the game while checking.
    /// </summary>
    /// <param name="callback">Called once with true when online, or false after running out of attempts.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    internal static IEnumerator CoWaitForInternet(Action<bool> callback)
    {
        float delay = 0f;

        for (int attempt = 1; attempt <= MaxConnectivityAttempts; attempt++)
        {
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                var www = UnityWebRequest.Get(ConnectivityCheckUrl);
                var operation = www.SendWebRequest();
                float startTime = Time.time;

                while (!operation.isDone && Time.time - startTime < ConnectivityCheckTimeout)
                {
                    yield return null;
                }

                bool online = operation.isDone && www.result == UnityWebRequest.Result.Success && www.responseCode == 204;
                www.Dispose();

                if (online)
                {
                    callback.Invoke(true);
                    yield break;
                }
            }

            if (delay < 30f) delay += 2.5f;
            yield return new WaitForSeconds(delay);
        }

        callback.Invoke(false);
    }

    /// <summary>
    /// Downloads an individual file from the remote repository and saves it locally.
    /// </summary>
    /// <param name="url">The URL of the file to download.</param>
    /// <param name="localFilePath">The local file path to save the downloaded file to.</param>
    /// <param name="callback">Optional callback to execute after successful download.</param>
    /// <param name="showProgress">Whether to show a progress bar during download.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    /// <remarks>
    /// Handles errors and logs any failed downloads to avoid missing assets.
    /// </remarks>
    [HideFromIl2Cpp]
    internal static IEnumerator CoDownloadFile(string url, string localFilePath, Action<string>? callback = null, bool showProgress = false)
    {
        var www = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET)
        {
            downloadHandler = new DownloadHandlerBuffer()
        };

        if (showProgress)
        {
            CustomLoadingBarManager.ToggleLoadingBar(true);
            CustomLoadingBarManager.SetLoadingPercent(0f, "Starting download...");
        }

        var operation = www.SendWebRequest();

        // Track progress while downloading
        while (!operation.isDone)
        {
            if (showProgress)
            {
                int dotCount = (int)(Time.time * 2f) % 4;
                string dots = new('.', dotCount);
                float progress = www.downloadProgress * 100f;
                if (progress < 1f)
                {
                    CustomLoadingBarManager.SetLoadingPercent(0f, $"Starting Download{dots}");
                }
                CustomLoadingBarManager.SetLoadingPercent(progress, $"Downloading{dots}");
            }
            yield return null;
        }

        if (www.result == UnityWebRequest.Result.Success)
        {
            if (showProgress)
            {
                CustomLoadingBarManager.SetLoadingPercent(100f, "Saving File!");
                yield return new WaitForSeconds(1f);
                CustomLoadingBarManager.ToggleLoadingBar(false);
            }
        }
        else
        {
            BAUPlugin.Logger.Error($"Error downloading file from URL '{url}': {www.error} (Response Code: {(int)www.responseCode})");
            if (showProgress)
            {
                CustomLoadingBarManager.SetLoadingPercent(100f, "Download Failed!");
                yield return new WaitForSeconds(2f);
                CustomLoadingBarManager.ToggleLoadingBar(false);
            }
            www.Dispose();
            yield break;
        }

        byte[] bytes = www.downloadHandler.GetNativeData().ToArray();
        www.Dispose();
        File.WriteAllBytes(localFilePath, bytes);

        BAUPlugin.Logger.Log($"Saved file: {localFilePath}");
        callback?.Invoke(localFilePath);
    }

    /// <summary>
    /// Downloads a text file from the remote repository.
    /// </summary>
    /// <param name="url">The URL of the text file to download.</param>
    /// <param name="Callback">Callback to execute with the downloaded text.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    [HideFromIl2Cpp]
    internal static IEnumerator CoFetchTextFile(string url, Action<string> Callback)
    {
        var www = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET)
        {
            downloadHandler = new DownloadHandlerBuffer()
        };
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            BAUPlugin.Logger.Error($"Error downloading {url}: {www.error}");
            www.Dispose();
            yield break;
        }

        var response = www.downloadHandler.text;
        www.Dispose();
        Callback.Invoke(response);
    }
}