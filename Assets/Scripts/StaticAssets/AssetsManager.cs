
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using System.Text;
using ICSharpCode.SharpZipLib.Zip;
using Simulator.Database;
using Simulator.Database.Services;
using Simulator.Web;


namespace Simulator.StaticAssets
{

    
    public static class AssetsManager
    {
        public static string DefaultAssetsDirectory = "DefaultAssets";
        public static string ExtraAssetsDirectory = "ExtraAssets";
        static AssetService assetService = new AssetService();
        
        public static void LoadDefaultAssets()
        {
            string[] assets = Directory.GetFiles(DefaultAssetsDirectory)
                .Where(file => !file.EndsWith(".meta"))
                .ToArray();
           foreach (string asset in assets) 
           {
               try
               {
                   ZipFile assetZip = new ZipFile(asset);
                   Manifest manifest;
                   ZipEntry entry = assetZip.GetEntry("manifest.json");
                   using (var ms = assetZip.GetInputStream(entry))
                   {
                       int streamSize = (int)entry.Size;
                       byte[] buffer = new byte[streamSize];
                       streamSize = ms.Read(buffer, 0, streamSize);
                       manifest = Newtonsoft.Json.JsonConvert.DeserializeObject<Manifest>(Encoding.UTF8.GetString(buffer));
                   }
                   if(manifest != null)
                   {
                       var found = assetService.Get(manifest.assetGuid);  //check if asset in database
                       if (found == null)
                       {
                           var model = new AssetModel()
                           {
                               AssetGuid = manifest.assetGuid,
                               Type = manifest.assetType,
                               IsDefault = true,
                               Name = manifest.assetName,
                               LocalPath = asset,
                               DateAdded = DateTime.UtcNow.ToString()
                           };
                           assetService.Add(model);
                       }
                   }
               }
               catch (Exception e)
               {
                   Debug.Log(e);
                   Debug.Log(asset);
               }

           }

        }
        

        public static List<AssetModel> LoadVehicles()
        {
            assetService = new AssetService();
            return assetService.GetAllVehicles();

        }

        public static List<AssetModel> LoadMaps()
        {
            assetService = new AssetService();
            return assetService.GetAllMaps();

        }
        public static AssetModel GetAsset(string assetGuid)
        {
            assetService = new AssetService();
            return assetService.Get(assetGuid);

        }
        public static AssetModel GetAssetByName(string assetGuid)
        {
            assetService = new AssetService();
            return assetService.Get(assetGuid);

        }



        
        public static void LoadSensors()
        {
            if(Directory.Exists(ExtraAssetsDirectory))
            {
                string[] assets = Directory.GetFiles(ExtraAssetsDirectory)
                    .Where(file => !file.EndsWith(".meta"))
                    .ToArray();
                foreach (string asset in assets)
                {

                    ZipFile assetZip = new ZipFile(Path.Combine(DefaultAssetsDirectory, asset));
                    Manifest manifest;
                    ZipEntry entry = assetZip.GetEntry("manifest.json");
                    using (var ms = assetZip.GetInputStream(entry))
                    {
                        int streamSize = (int)entry.Size;
                        byte[] buffer = new byte[streamSize];
                        streamSize = ms.Read(buffer, 0, streamSize);
                        manifest = Newtonsoft.Json.JsonConvert.DeserializeObject<Manifest>(
                            Encoding.UTF8.GetString(buffer));
                    }

                    if (manifest != null)
                    {
                        var found = assetService.Get(manifest.assetGuid); //check if asset in database
                        if (found != null)
                        {
                            var model = new AssetModel()
                            {
                                AssetGuid = manifest.assetGuid,
                                Type = manifest.assetType,
                                Name = manifest.assetName,
                                IsDefault = false,
                                LocalPath = asset,
                                DateAdded = DateTime.UtcNow.ToString()
                            };
                            assetService.Add(model);
                        }
                    }
                }
            }
        }

    }
}