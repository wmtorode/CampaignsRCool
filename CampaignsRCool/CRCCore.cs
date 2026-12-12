using System.Reflection;
using IRBTModUtils.Logging;
using Newtonsoft.Json;

namespace CampaignsRCool;

public class CRCCore
{
    internal static DeferringLogger modLog;
    internal static string modDir;
    // internal static Settings settings;

    public static void Init(string modDirectory, string settingsJSON)
    {
            
        modDir = modDirectory;
        
        // if this fails, we are in a bad state so just fail and let modtek worry about it
        // settings = JsonConvert.DeserializeObject<Settings>(settingsJSON);
        
        modLog = new DeferringLogger(modDirectory, "CampaignsRCool", "CRC", false);
        
        modLog.Info?.Write("CampaignsRCool starting");
        

        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), "ca.jwolf.CampaignsRCool");

    }
}