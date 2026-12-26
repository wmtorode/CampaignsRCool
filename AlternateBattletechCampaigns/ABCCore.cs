using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AlternateBattletechCampaigns.Data.Campaign;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using IRBTModUtils.Logging;
using Newtonsoft.Json;
using YamlDotNet.Serialization;
using Settings = AlternateBattletechCampaigns.Data.Settings;

namespace AlternateBattletechCampaigns;

public class ABCCore
{
    internal static DeferringLogger modLog;
    internal static string modDir;
    internal static Settings settings;

    public static void Init(string modDirectory, string settingsJSON)
    {
            
        modDir = modDirectory;
        
        // if this fails, we are in a bad state so just fail and let modtek worry about it
        using (StreamReader reader = new StreamReader($"{modDir}/settings.json"))
        {
            string jdata = reader.ReadToEnd();
            settings = JsonConvert.DeserializeObject<Settings>(jdata);
        }
        
        modLog = new DeferringLogger(modDirectory, "AlternateBattletechCampaigns", "ABC", settings.debugLogging);
        
        modLog.Info?.Write("AlternateBattletechCampaigns starting");

        try
        {
            CampaignManager.Instance.Initialize(modLog);
        }
        catch (Exception e)
        {
            modLog.Error?.Write("Failed to initialize one or more ABC core component(s):");
            modLog.Error?.Write(e);
        }
        

        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), "ca.jwolf.AlternateBattletechCampaigns");

    }

    public static void RegisterMapManager(IMapManager manager)
    {
        CampaignManager.Instance.Initialize(modLog);
        CampaignManager.Instance.ReplaceMapManager(manager);
    }

    public static void FinishedLoading(Dictionary<string, Dictionary<string, VersionManifestEntry>> customResources)
    {
        if (customResources != null && customResources.ContainsKey("Campaign")) {
            
            IDeserializer deserializer = new DeserializerBuilder().Build();
            
            foreach (VersionManifestEntry entry in customResources["Campaign"].Values) {
                modLog.Info?.Write($"Loading Campaign from {entry.FilePath}.");
                try {
                    string yaml;
                    using (StreamReader reader = new StreamReader(entry.FilePath)) {
                        yaml = reader.ReadToEnd();
                    }

                    Campaign campaign = deserializer.Deserialize<Campaign>(yaml);
                    CampaignManager.Instance.AddCampaign(campaign, entry.FilePath);
                } catch (Exception e) {
                    modLog.Error?.Write(e);
                    CampaignManager.Instance.validationErrors.Add($"{entry.FilePath} failed to load.");
                }
            }
        }
    }
}