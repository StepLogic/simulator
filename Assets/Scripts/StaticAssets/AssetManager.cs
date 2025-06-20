using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Simulator.Utilities;
using Simulator;
using Simulator.Api;
using Simulator.Controllable;
using Simulator.Analysis;
using Simulator.Components;
using Simulator.Network.Core.Messaging.Data;
using Simulator.Sensors;
using UnityEngine.SceneManagement;
using static Simulator.Web.Config;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Simulator.Database.Services;
using UnityEngine;
using UnityEngine.UI;

namespace Simulator.StaticAssets
{
    
    
    

    public class AssetManager : MonoBehaviour
    {
        public Dropdown AssetTypeDropdown;
        public Button ActionButton;
        public Button ClearButton;
        public Button ExitButton;
        public Text AssetDetails;
        public InputField AssetName;
        public InputField AssetDescription;
        public static AssetManager instance;
        public StaticAssetsTable AssetsTable;
        public  Transform ScrollContent;
        public GameObject AssetItemPrefab;
        public JToken ActiveAsset;
        public InputField AssetPath;
        // public LocalAssetsManager localAssetManager;
        public void Awake()
        {
            if (instance != null)
            {
                Destroy(gameObject);
                return;
            }

            // SimulatorVersionText.text = $"Simulator Version: {CloudAPI.GetInfo().version}";
            // UnityVersionText.text = $"Unity Version: {Application.unityVersion}";
            // ColorUtility.TryParseHtmlString("#1F2940", out offlineColor);
            // ColorUtility.TryParseHtmlString("#FFFFFF", out onlineColor);
            // statusButtonIcon.material.color = Color.white;
            instance = this;
            AssetsTable = new StaticAssetsTable();
            // statusButton.onClick.AddListener(OnStatusButtonClicked);
            // statusMenuButton.onClick.AddListener(OnStatusMenuButtonClicked);
            // linkButton.onClick.AddListener(OnLinkButtonClicked);
            // offlineStartButton.onClick.AddListener(OnOfflineStartButtonClicked);
            // offlineStopButton.onClick.AddListener(OnOfflineStopButtonClicked);
            // clearAssetCacheButton.onClick.AddListener(() =>
            // {
            //     CacheControlWindow.gameObject.SetActive(true);
            // });
            // LoadedAssetsButton.onClick.AddListener(() =>
            // {
            //     LoadedAssetsWindow.SetActive(true);
            // });
            // unlinkButton.onClick.AddListener(OnUnlinkButtonClicked);
            // quitButton.onClick.AddListener(OnQuitButtonClicked);
            // SettingsButton.onClick.AddListener(OnSettingsButtonClicked);
            // UpdateDropdown();
            // offlineDropdown.onValueChanged.AddListener(OnDropdownValueChanged);
            // UpdateStatus(ConnectionManager.Status, "");
            // TaskProgressManager.Instance.OnUpdate += UpdateDownloadProgress;
            // ConnectionManager.OnStatusChanged += UpdateStatus;
            // string uuid = System.Guid.NewGuid().ToString();
            RebuildList();
            // Setup Action button listener
            if (ActionButton != null)
            {
                ActionButton.onClick.AddListener(OnActionButtonClick);
            }
            else
            {
                Debug.LogError("Action Button not assigned!");
            }
            if (ClearButton != null)
            {
                ClearButton.onClick.AddListener(ClearInputs);
            }
            else
            {
                Debug.LogError("Clear Button not assigned!");
            }
            if (ExitButton != null)
            {
                ExitButton.onClick.AddListener(Exit);
            }
            else
            {
                Debug.LogError("Exit Button not assigned!");
            }
        }

    

private void OnActionButtonClick()
{
    if (!ValidateInputs()) return;
    
    try
    {
        SaveAsset();
    }
    catch (Exception ex)
    {
        Debug.LogError($"Failed to save asset: {ex.Message}");
    }
}

private bool ValidateInputs()
{
    // Check if required inputs are assigned and not empty
    if (AssetName == null || string.IsNullOrWhiteSpace(AssetName.text))
    {
        Debug.LogError("Asset Name is required!");
        return false;
    }

    if (AssetDescription == null || string.IsNullOrWhiteSpace(AssetDescription.text))
    {
        Debug.LogError("Asset Description is required!");
        return false;
    }

    if (AssetPath == null || string.IsNullOrWhiteSpace(AssetPath.text))
    {
        Debug.LogError("Asset Path is required!");
        return false;
    }

    if (AssetTypeDropdown == null || AssetTypeDropdown.value < 0)
    {
        Debug.LogError("Asset Type must be selected!");
        return false;
    }

    return true;
}

    private void SaveAsset()
    {
        string assetType = AssetTypeDropdown.options[AssetTypeDropdown.value].text.ToLower();
        string uuid = System.Guid.NewGuid().ToString();
        string assetPath=LocalAssetsManager.CopyAssetToBaseAssets(AssetPath.text, assetType, uuid);
        JObject newAsset = new JObject
        {
            ["data"] = new JObject
            {
                ["id"] = uuid,
                ["assetGuid"] = uuid,
                ["name"] = AssetName.text,
                ["description"] = AssetDescription.text,
                ["path"] = assetPath,
                ["type"] = assetType,
                ["createdAt"] = DateTime.UtcNow.ToString("o")
            }
        };
        if (assetType == StaticAssetType.vehicles.ToString())
        {
            newAsset["data"]["vehicle"] = "ground";
        }

        // Add to GUIDTable
        if (!AssetsTable.GUIDTable.ContainsKey(assetType))
        {
            AssetsTable.GUIDTable[assetType] = new JArray();
        }
        
        ((JArray)AssetsTable.GUIDTable[assetType]).Add(newAsset);

        // Save to file
        if (AssetsTable.SaveGUIDTable(assetType))
        {
            Debug.Log($"Successfully saved asset: {AssetName.text}");
            ClearInputs();
        }
        else
        {
            Debug.LogError("Failed to save asset to file!");
        }
    }

private void ClearInputs()
{
    if (AssetName != null) AssetName.text = "";
    if (AssetDescription != null) AssetDescription.text = "";
    if (AssetPath != null) AssetPath.text = "";
}
        
        private void ClearList()
{
    // Destroy all child objects in ScrollContent
    foreach (Transform child in ScrollContent)
    {
        Destroy(child.gameObject);
    }
}

    public void RebuildList()
    {
        // Clear existing items first
        ClearList();

        // Your existing foreach loops with the list building logic
        foreach (DictionaryEntry s in AssetsTable.GUIDTable)
        {
            foreach (var asset in (JArray)s.Value)
            {
                try
                {
                    var details = asset?["data"];
                    if (details == null) continue;

                    var item = Instantiate(AssetItemPrefab);
                    if (item == null)
                    {
                        Debug.LogError("Failed to instantiate asset item prefab");
                        continue;
                    }

                    string id = details["id"]?.ToString() ?? "Unknown ID";
                    string name = details["name"]?.ToString() ?? "Unknown Name";

                    var text = item.GetComponentsInChildren<Text>();
                    if (text == null)
                    {
                        Debug.LogError($"Text component missing for asset {id}");
                        Destroy(item);
                        continue;
                    }

                    text[0].text = $"Name: {name}";

                    if (ScrollContent != null)
                    {
                        item.transform.SetParent(ScrollContent, false);
                    }
                    else
                    {
                        Debug.LogError("ScrollContent is null");
                        Destroy(item);
                        continue;
                    }

                    var buttons = item.GetComponentsInChildren<Button>();
                    if (buttons.Length < 2)
                    {
                        Debug.LogError($"Not enough buttons found for asset {id}");
                        Destroy(item);
                        continue;
                    }

                    buttons[0].onClick.AddListener(() => SetActiveAsset(details));
                    buttons[1].onClick.AddListener(() =>
                    {
                        try
                        {
                            ((JArray)s.Value).Remove(asset);
                            DeleteActiveAsset(s.Key.ToString());
                            RebuildList(); // Rebuild the list after deletion
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"Failed to delete asset {id}: {ex.Message}");
                        }
                    });
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error processing asset: {ex.Message}");
                    continue;
                }
            }
        }
    }
        public void SetActiveAsset(JToken details)
        {
            if (details == null) return;
            ActiveAsset = details;
            Debug.Log($"Active asset: {ActiveAsset}");
            AssetName.text = details["name"]?.ToString() ?? "Unknown Name";
            AssetDescription.text = details["description"]?.ToString() ?? "Unknown Description";
            AssetDetails.text = details?.ToString() ?? "Unknown Details";
            
        }
        
        public void DeleteActiveAsset(string assetType)
        {
            AssetsTable.SaveGUIDTable(assetType);

        }
        public void Exit()
        {
            Loader.Instance.ExitAssetManager();

        }
    }
    
}