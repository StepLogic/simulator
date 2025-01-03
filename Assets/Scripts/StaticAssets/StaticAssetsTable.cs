
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json.Linq;
// using System.Linq;
using System.Collections;
namespace Simulator.StaticAssets{

#if UNITY_EDITOR
#endif
public enum StaticAssetType
{
    plugins,
    vehicles,
    maps
}
public class StaticAssetsTable
{
  
    public Hashtable GUIDTable;
  
      public StaticAssetsTable()
    {
            string[] files = Directory.GetFiles("~Constants", "*.json", SearchOption.AllDirectories);// load all constants
            GUIDTable=new Hashtable();
            Debug.Log("Loading GUID Table");
            foreach (string file in files) 
            {
                string fileName=file.Split('/')[1].Split('.')[0];
                GUIDTable.Add(fileName,JArray.Parse(File.ReadAllText(file)));
            }   
        Console.WriteLine("Loaded Asset Table");
    }

    public JArray GetLibrary(StaticAssetType assetType)
    {
            return (JArray)GUIDTable[assetType.ToString()];
    }

public bool IsAssetNull(StaticAssetType assetType)
{
    if (!GUIDTable.ContainsKey(assetType))
    {
        return true;
    }
    Debug.Log(GUIDTable[assetType]);
    return GUIDTable[assetType] != null;
}

    public JToken  GetByIdOrName(string searchValue, bool ignoreCase, StaticAssetType assetType)
    {
            JArray GUIDArray=(JArray)GUIDTable[assetType.ToString()];
            return InternalGetByIdOrName(GUIDArray,searchValue,ignoreCase);
    }

 private  JToken InternalGetByIdOrName(JArray jarray, string searchValue, bool ignoreCase)
{
    return jarray.FirstOrDefault(x => x is JObject jObj && IsMatch(jObj, searchValue, ignoreCase));
}

private  bool IsMatch(JObject jObj, string searchValue, bool ignoreCase)
{
    // Check direct ID fields
    if (HasMatchingKey(jObj, "id", searchValue, ignoreCase) ||
        HasMatchingKey(jObj, "cid", searchValue, ignoreCase) ||
        HasMatchingKey(jObj.SelectToken("_id.$oid"), searchValue, ignoreCase))
    {
        return true;
    }

    // Check name field
    if (HasMatchingKey(jObj, "name", searchValue, ignoreCase))
    {
        return true;
    }

    // Check nested data object
    var dataObj = jObj["data"] as JObject;
    if (dataObj != null)
    {
        if (HasMatchingKey(dataObj, "id", searchValue, ignoreCase) ||
            HasMatchingKey(dataObj, "name", searchValue, ignoreCase))
        {
            return true;
        }
    }

    return false;
}

private  bool HasMatchingKey(JToken value, string searchValue, bool ignoreCase)
{
    if (value == null)
        return false;

    // Handle different value types
    string stringValue = value.Type switch
    {
        JTokenType.String => value.Value<string>(),
        JTokenType.Integer => value.Value<long>().ToString(),
        JTokenType.Float => value.Value<double>().ToString(),
        _ => value.ToString()
    };

    return ignoreCase 
        ? stringValue.Equals(searchValue, StringComparison.OrdinalIgnoreCase)
        : stringValue.Equals(searchValue);
}

private  bool HasMatchingKey(JObject jObj, string propertyName, string searchValue, bool ignoreCase)
{
    if (!jObj.TryGetValue(propertyName, out JToken value))
        return false;

    return HasMatchingKey(value, searchValue, ignoreCase);
} 

}

}