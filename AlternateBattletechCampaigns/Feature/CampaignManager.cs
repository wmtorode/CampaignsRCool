using System.Collections.Generic;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Data.Campaign;
using BattleTech;
using IRBTModUtils.Logging;
using JwTweaks.Data;
using JwTweaks.Features;

namespace AlternateBattletechCampaigns.Feature;

public class CampaignManager
{
    
    private const string AbcSaveBlockName = "ABC-SaveBlock";
    
    private static CampaignManager _instance;
    private bool hasInitialized = false;
    private DeferringLogger logger;
    private ActiveCampaignHandler campaignHandler =  new ActiveCampaignHandler();
    
    public List<string> validationErrors = new List<string>();
    
    private AbcSaveBlock saveBlock = new AbcSaveBlock();
    
    
    
    public static CampaignManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new CampaignManager();
            }
            return _instance;
        }
    }

    public void Initialize(DeferringLogger logger)
    {
        this.logger = logger;
        var block = new JsonSaveBlock<AbcSaveBlock>();
        block.Data = saveBlock;
        SaveSerializationManager.RegisterCustomSaveBlock(block, AbcSaveBlockName);
        hasInitialized = true;
    }

    public void AddCampaign(Campaign campaign, string filePath)
    {
        campaign.Validate(filePath);
        campaignHandler.AddCampaign(campaign);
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