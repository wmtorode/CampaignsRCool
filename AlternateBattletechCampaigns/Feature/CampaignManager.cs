using System.Collections.Generic;
using AlternateBattletechCampaigns.Data.Campaign;
using BattleTech;
using IRBTModUtils.Logging;

namespace AlternateBattletechCampaigns.Feature;

public class CampaignManager
{
  
    private static CampaignManager _instance;
    private bool hasInitialized = false;
    private DeferringLogger logger;
    private Dictionary<string, Campaign> campaigns = new Dictionary<string, Campaign>();
    
    public List<string> validationErrors = new List<string>();
    
    
    
    public static CampaignManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new CampaignManager();
                _instance.Initialize(ABCCore.modLog);
            }
            return _instance;
        }
    }

    private void Initialize(DeferringLogger logger)
    {
        this.logger = logger;
        hasInitialized = true;
    }

    public void AddCampaign(Campaign campaign, string filePath)
    {
        campaign.Validate(filePath);
        campaigns.Add(campaign.name, campaign);
    }
    
    public FactionValue GetFactionValueByName(string factionName, StarSystem system = null)
    {
        if (factionName == "OWNER") {
            system ??= UnityGameInstance.BattleTechGame.Simulation.CurSystem;
            return system.OwnerValue.FactionDef.FactionValue;
        }
        return FactionEnumeration.GetFactionByName(factionName);
    }
    
    
}