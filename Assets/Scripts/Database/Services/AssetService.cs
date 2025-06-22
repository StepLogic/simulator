/**
 * Copyright (c) 2020 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using PetaPoco;
using System.Collections.Generic;

namespace Simulator.Database.Services
{
    public class AssetService : IAssetService
    {
        public AssetModel Get(string assetGuid)
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("assetGuid = @0", assetGuid);
                return db.SingleOrDefault<AssetModel>(sql);
            }
        }
        
        public AssetModel GetByName(string name)
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("name = @0", name);
                return db.SingleOrDefault<AssetModel>(sql);
            }
        }
        public List<AssetModel> GetAllVehicles()
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("type = @0", "vehicle");
                return db.Fetch<AssetModel>(sql);
            }
        }
        public List<AssetModel> GetAllMaps()
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("type = @0", "map");
                return db.Fetch<AssetModel>(sql);
            }
        }
        public List<AssetModel> GetAllSensors()
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("type = @0", "sensor");
                return db.Fetch<AssetModel>(sql);
            }
        }
        public List<AssetModel> GetAllBridges()
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("type = @0", "bridge");
                return db.Fetch<AssetModel>(sql) ?? new List<AssetModel>();
                
                

            }
        }
        public void Add(AssetModel asset)
        {
            using (var db = DatabaseManager.Open())
            {
                db.Insert(asset);
            }
        }

        public int Update(AssetModel asset)
        {
            using (var db = DatabaseManager.Open())
            {
                return db.Update(asset);
            }
        }

        public int Delete(string assetGuid)
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("assetGuid = @0", assetGuid);
                int result = db.Delete<AssetModel>(sql);
                return result;
            }
        }

        public int DeleteCategory(BundleConfig.BundleTypes type)
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("type = @0", BundleConfig.singularOf(type));
                int result = db.Delete<AssetModel>(sql);
                return result;
            }
        }

        public IEnumerable<AssetModel> List(BundleConfig.BundleTypes type)
        {
            using (var db = DatabaseManager.Open())
            {
                var sql = Sql.Builder.Where("type = @0", BundleConfig.singularOf(type));
                return db.Query<AssetModel>(sql);
            }
        }

    }
}
