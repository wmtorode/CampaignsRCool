using System.IO;
using System.Reflection;
using AlternateBattletechCampaigns.Data;
using IRBTModUtils.Logging;
using Newtonsoft.Json;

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
        

        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), "ca.jwolf.AlternateBattletechCampaigns");

    }
}