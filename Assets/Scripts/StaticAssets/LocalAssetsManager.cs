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
using Simulator.StaticAssets;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Simulator.StaticAssets
{
    public static class LocalAssetsManager
    {

        static bool cancelled;
        public static string localAssetsPath = "BaseAssets";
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

        public static Task<AssetModel> GetAsset(BundleConfig.BundleTypes type, StaticAssetType staticAssetTypetype,string assetGuid, string name = null,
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
            string[] assets;
            if (staticAssetTypetype == StaticAssetType.hdmaps)
            {
                 assets = Directory.GetDirectories(Path.Combine(localAssetsPath,staticAssetTypetype.ToString()));
            }
            else
            {
                 assets = Directory.GetFiles(Path.Combine(localAssetsPath , staticAssetTypetype.ToString()));
            }
            
            if (assets.Any(s=>s.Contains(assetGuid)))
            {
                    try
                    {
                        var model = new AssetModel()
                        {
                            AssetGuid = assetGuid,
                            Type = typeString,
                            Name = name,
                            LocalPath = Path.Combine(localAssetsPath,staticAssetTypetype.ToString(), assetGuid),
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
                        Debug.LogError(e);
                    }
            }
            return null;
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

        public static string CopyAssetToBaseAssets(string sourcePath, string assetType,string uuid)
{
    try
    {

        
        // Normalize asset type to lowercase
        assetType = assetType.ToLower();

        // Create base assets directory if it doesn't exist
        string baseAssetsPath = Path.Combine(LocalAssetsManager.localAssetsPath, assetType);
        Directory.CreateDirectory(baseAssetsPath);

        // Determine if source is file or directory
        bool isDirectory = Directory.Exists(sourcePath);
        bool isFile = File.Exists(sourcePath);

        if (!isDirectory && !isFile)
        {
            throw new FileNotFoundException($"Source path not found: {sourcePath}");
        }

        string destinationPath;
        if (isFile)
        {
            // For files, keep original extension
            string extension = Path.GetExtension(sourcePath);
            destinationPath = Path.Combine(baseAssetsPath, uuid + extension);
            
            // Copy file
            File.Copy(sourcePath, destinationPath, true);
        }
        else
        {
            // For directories, use UUID as folder name
            destinationPath = Path.Combine(baseAssetsPath, uuid);
            
            // Copy directory and all contents
            CopyDirectory(sourcePath, destinationPath);
        }

        Debug.Log($"Successfully copied asset to: {destinationPath}");
        return destinationPath;
    }
    catch (Exception ex)
    {
        Debug.LogError($"Failed to copy asset: {ex.Message}");
        return null;
    }
}

    // Helper method to copy directory and its contents
    private static void CopyDirectory(string sourceDir, string destinationDir)
    {
        // Create destination directory
        Directory.CreateDirectory(destinationDir);

        // Copy all files
        foreach (string file in Directory.GetFiles(sourceDir))
        {
            string fileName = Path.GetFileName(file);
            string destFile = Path.Combine(destinationDir, fileName);
            File.Copy(file, destFile, true);
        }

        // Copy all subdirectories recursively
        foreach (string dir in Directory.GetDirectories(sourceDir))
        {
            string dirName = Path.GetFileName(dir);
            string destDir = Path.Combine(destinationDir, dirName);
            CopyDirectory(dir, destDir);
        }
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
