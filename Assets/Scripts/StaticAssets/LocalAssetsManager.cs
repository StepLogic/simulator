/**
 * Copyright (c) 2019-2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */
using System;
using System.IO;
using System.Net;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using UnityEngine;
using UnityEngine.Assertions;
using System.Linq;
using Simulator.Database.Services;
using Simulator.Database;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Simulator.Web
{
    public static class LocalAssetManager
    {

        static bool cancelled;
        public static string localAssetsPath = "~BaseAssets";
        static bool initialized = false;

        private static void Init()
        {
            if (initialized)
            {
                return;
            }

            
        }

        public static IProgressTask AddDownloadToQueue(Uri uri, string path, string description)
        {
            // Init();
            // var download = new Download(uri, path, description);
            // downloads.Enqueue(download);
            // return download;
            return null;
        }

        public static Task<AssetModel> GetAsset(BundleConfig.BundleTypes type, string assetGuid, string name = null,
            IProgress<Tuple<string, float>> progressCallback = null)
        {
            Assert.IsNotNull(assetGuid, $"{nameof(assetGuid)} must not be null when trying to get ${BundleConfig.singularOf(type)} asset.");
            Init();
            var assetService = new AssetService();
            var found = assetService.Get(assetGuid);
            if (found != null)
            {
                if (File.Exists(found.LocalPath))
                {
                    return Task.FromResult(found);
                }
                else
                {
                    Debug.Log($"removing stale entry from assetService due to missing file: {found.LocalPath}");
                    assetService.Delete(assetGuid);
                }
            }
            //Summary if asset not found search
            var typeString = BundleConfig.singularOf(type);
            Debug.Log($"Loading asset type{typeString}");
            var directories = Directory.GetDirectories(localAssetsPath);
            if (directories.Any(s=>assetGuid.Contains(s)))
            {
                    try
                    {
                        var model = new AssetModel()
                        {
                            AssetGuid = assetGuid,
                            Type = typeString,
                            Name = name,
                            LocalPath = localAssetsPath + "/" + assetGuid,
                            DateAdded = DateTime.UtcNow.ToString()
                        };
                        assetService.Add(model);
                        Debug.Log($"{name} Download Complete.");
                        progressCallback?.Report(new Tuple<string, float>(name, 100));
                        // t.TrySetResult(model);
                        return Task.FromResult(model);
                    }
                    catch (Exception e)
                    {
                        // t.TrySetException(e);
                    }
            }
            
            // var typeString = BundleConfig.singularOf(type);
            //
            // if (name == null) name = typeString;
            //
            // string localPath = WebUtilities.GenerateLocalPath(assetGuid, type);
            //
            // Uri uri = new Uri(Config.CloudUrl + "/api/v1/assets/download/bundle/" + assetGuid);
            //
            // var progressState = new Tuple<string, float>(name, 0.0f);
            // progressCallback?.Report(new Tuple<string, float>(name, 0.0f));
            // Debug.Log($"{name} Download at 0%");
            // var t = new TaskCompletionSource<AssetModel>();
            // var download = new Download(uri, localPath, name);
            //
            // download.OnUpdated += (IProgressTask t) =>
            // {
            //     progressCallback?.Report(new Tuple<string, float>(name, t.Progress * 100));
            //     Debug.Log($"{name} Download at {t.Progress * 100}%");
            // };
            //
            // download.OnCompleted += (IProgressTask pt, bool success, Exception ex) =>
            // {
                // if (success)
                // {
                //     try
                //     {
                //         var model = new AssetModel()
                //         {
                //             AssetGuid = assetGuid,
                //             Type = typeString,
                //             Name = name,
                //             LocalPath = localPath,
                //             DateAdded = DateTime.UtcNow.ToString()
                //         };
                //         assetService.Add(model);
                //         Debug.Log($"{name} Download Complete.");
                //         progressCallback?.Report(new Tuple<string, float>(name, 100));
                //         t.TrySetResult(model);
                //     }
                //     catch (Exception e)
                //     {
                //         t.TrySetException(e);
                //     }
                // }
                // else if (ex != null)
                // {
                //     t.TrySetException(ex);
                // }
            // };

            // downloads.Enqueue(download);
            // TaskProgressManager.Instance.AddTask(download);
            // return t.Task;
            return null;
        }

        public static void StopAssetDownload(string assetGuid)
        {
            // var uri = new Uri(Config.CloudUrl + "/api/v1/assets/download/bundle/" + assetGuid);
            // StopDownload(uri.OriginalString);
        }

        public static void StopDownload(string url)
        {
            // if (url == currentUrl)
            // {
            //     cancelled = true;
            //     client.CancelAsync();
            // }
            // else
            // {
            //     Download download = downloads.FirstOrDefault(d => d.uri.OriginalString == url);
            //     if (download == null)
            //     {
            //         Debug.LogWarning($"Cannot remove download from download queue: {url} is not in the download queue.");
            //         return;
            //     }
            //
            //     download.valid = false;
            // }
        }

        static async void ManageDownloads()
        {
            // initialized = true;
            // while (true)
            // {
            //     if (downloads.TryDequeue(out Download download))
            //     {
            //         if (download.valid)
            //         {
            //             currentUrl = download.uri.OriginalString;
            //             await DownloadFile(download);
            //         }
            //         else
            //         {
            //             download.Cancelled();
            //         }
            //     }
            //     else
            //     {
            //         await Task.Delay(1000);
            //     }
            // }
        }

        
    }
}
