using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Data.Campaign;
using BattleTech;
using BattleTech.UI;
using ColourfulFlashPoints.Data;
using IRBTModUtils.Logging;
using JwTweaks.Data;
using JwTweaks.Features;
using Newtonsoft.Json;

namespace AlternateBattletechCampaigns.Feature;

public class CampaignManager
{
    
    private const string AbcSaveBlockName = "ABC-SaveBlock";
    private static Regex LEGACY_SERIALIZED_TAG = new Regex("^WIIC-Campaign:(?<json>\\{.*\\})$", RegexOptions.Compiled);
    
    private static CampaignManager _instance;
    private bool hasInitialized = false;
    private DeferringLogger logger;
    private ActiveCampaignHandler campaignHandler =  new ActiveCampaignHandler();
    private IMapManager mapManager;
    
    public List<string> validationErrors = new List<string>();
    
    private AbcSaveBlock saveBlock = new AbcSaveBlock();

    public void ReplaceMapManager(IMapManager mapManager)
    {
        this.mapManager = mapManager;
    }

    public bool MigratedFromWiic
    {
        get
        {
            return saveBlock.MigratedFromWiic;
        }
        set 
        {
            saveBlock.MigratedFromWiic = value;
        }
    }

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
        mapManager = new BuiltInMapManager();
    }

    public void MigrateWiicCampaign(string tag)
    {
        MatchCollection matches = LEGACY_SERIALIZED_TAG.Matches(tag);
        string json = matches[0].Groups["json"].Value;

        ActiveCampaign newCampaign = JsonConvert.DeserializeObject<ActiveCampaign>(json);
        saveBlock.Campaigns.Add(newCampaign);
    }

    public void AddCampaign(Campaign campaign, string filePath)
    {
        campaign.Validate(filePath);
        campaignHandler.AddCampaign(campaign);
    }

    public void RemoveCampaign(ActiveCampaign campaign)
    {
        saveBlock.Campaigns.Remove(campaign);
    }
    
    public FactionValue GetFactionValueByName(string factionName, StarSystem system = null)
    {
        if (factionName == "OWNER") {
            system ??= UnityGameInstance.BattleTechGame.Simulation.CurSystem;
            return system.OwnerValue.FactionDef.FactionValue;
        }
        return FactionEnumeration.GetFactionByName(factionName);
    }

    public void RedrawCampaignMarkers()
    {
        var markers = new List<MapMarker>();

        foreach (var campaign in saveBlock.Campaigns)
        {
            var currentEntry = campaignHandler.GetActiveCampaignEntry(campaign);
            if (currentEntry.fakeFlashpoint != null)
            {
                MapMarker marker = new MapMarker(currentEntry.fakeFlashpoint.at, ABCCore.settings.mapMarker);
                markers.Add(marker);
            }
        }
        
        mapManager.RedrawMapMarkers(markers);
        
    }

    public void AddGlobalContract(Contract contract)
    {
        mapManager.AddGlobalContract(contract);
    }
    
    public void GiveReward(string itemCollection) {
        if (itemCollection != null) {
            try {
                SimGameInterruptManager queue = UnityGameInstance.BattleTechGame.Simulation.GetInterruptQueue();
                queue.QueueRewardsPopup(itemCollection);
            } catch (Exception e) {
                logger.Error?.Write(e);
            }
        }
    }
    
    public void SendToCommandCenter(bool disableRoomChange = false) {
        logger.Info?.Write($"    sendToCommandCenter - disableRoomChange={disableRoomChange}");

        UnityGameInstance.BattleTechGame.Simulation.RoomManager.SetQueuedUIActivationID(DropshipMenuType.Contract, DropshipLocation.CMD_CENTER, true);
        UnityGameInstance.BattleTechGame.Simulation.SetSimRoomState(DropshipLocation.CMD_CENTER);

        if (disableRoomChange) {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.LeftDrawerWidget.gameObject.SetActive(false);
        }
    }
    
    
}