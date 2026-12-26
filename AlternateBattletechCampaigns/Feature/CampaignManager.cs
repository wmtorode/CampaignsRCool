using System;
using System.Collections.Generic;
using System.Linq;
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
using UnityEngine;

namespace AlternateBattletechCampaigns.Feature;

public class CampaignManager
{
    
    private const string AbcSaveBlockName = "ABC-SaveBlock";
    private static Regex LEGACY_SERIALIZED_TAG = new Regex("^WIIC-Campaign:(?<json>\\{.*\\})$", RegexOptions.Compiled);

    public const string LegacyTag = "WIIC-Campaign:";
    // WIIC_give_starsystemdef_Terra_to_Clan Wolf
    private static Regex GIVE_SYSTEM = new Regex("^WIIC_give_(?<system>.*?)_to_(?<faction>.*)$", RegexOptions.Compiled);
    // WIIC_begin_campaign Sword of Restoration
    private static Regex BEGIN_CAMPAIGN_TAG = new Regex("^WIIC_begin_campaign (?<name>.*?)$", RegexOptions.Compiled);
    
    private static CampaignManager _instance;
    private bool hasInitialized = false;
    private DeferringLogger logger;
    private ActiveCampaignHandler campaignHandler =  new ActiveCampaignHandler();
    private IMapManager mapManager;
    
    public List<string> validationErrors = new List<string>();
    
    private AbcSaveBlock saveBlock = new AbcSaveBlock();
    
    private List<(string, string)> eventResultsCache = new List<(string, string)>();

    public bool NeedsOwnershipReapply = true;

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

    public int ActiveCampaignCount => saveBlock.Campaigns.Count;

    public List<ActiveCampaign> ActiveCampaigns => saveBlock.Campaigns;
    
    public ActiveCampaignHandler CampaignHandler => campaignHandler;
    
    public IMapManager MapManager => mapManager;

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
        if (hasInitialized) return;
        
        this.logger = logger;
        var block = new JsonSaveBlock<AbcSaveBlock>
        {
            Data = saveBlock
        };
        SaveSerializationManager.RegisterCustomSaveBlock(block, AbcSaveBlockName);
        hasInitialized = true;
        mapManager = new BuiltInMapManager();
    }

    public bool MigrateWiicCampaign(string tag)
    {
        MatchCollection matches = LEGACY_SERIALIZED_TAG.Matches(tag);
        if (matches.Count == 0) return false;
        
        string json = matches[0].Groups["json"].Value;

        ActiveCampaign newCampaign = JsonConvert.DeserializeObject<ActiveCampaign>(json);
        saveBlock.Campaigns.Add(newCampaign);
        return true;
    }

    public void AddCampaign(Campaign campaign, string filePath)
    {
        campaign.Validate(filePath);
        campaignHandler.AddCampaign(campaign);
    }

    public void RemoveCampaign(ActiveCampaign campaign)
    {
        saveBlock.Campaigns.Remove(campaign);
        mapManager.EndCampaign(campaign.campaign);
    }

    public void ClearEventResultCache()
    {
        eventResultsCache.Clear();
    }

    public CampaignEntry GetCampaignEntryForWorkOrder(string workOrderId, string prefix)
    {
        foreach (ActiveCampaign campaign in saveBlock.Campaigns)
        {
            if (workOrderId == $"{prefix}-{campaign.campaign}")
            {
                return campaignHandler.GetActiveCampaignEntry(campaign);
            }
        }
        return null;
    }

    public CampaignEntry GetActiveCampaignEntry(ActiveCampaign campaign)
    {
        return campaignHandler.GetActiveCampaignEntry(campaign);
    }
    
    
    public FactionValue GetFactionValueByName(string factionName, StarSystem system = null)
    {
        if (factionName == "OWNER") {
            system ??= UnityGameInstance.BattleTechGame.Simulation.CurSystem;
            return system.OwnerValue.FactionDef.FactionValue;
        }
        return FactionEnumeration.GetFactionByName(factionName);
    }
    
    public FactionValue GetFactionValueByFactionID(string id, StarSystem system = null) {
        try {
            if (id == "OWNER")
            {
                system ??= UnityGameInstance.BattleTechGame.Simulation.CurSystem;
                return system.OwnerValue.FactionDef.FactionValue;
            }
            return UnityGameInstance.BattleTechGame.Simulation.DataManager.Factions.FirstOrDefault(x => x.Value.FactionValue.Name == id).Value.FactionValue;
        } catch (Exception e) {
            logger.Error?.Write($"Error getting faction: {id}");
            throw e;
        }
    }
    
    public Sprite GetFactionSpriteByName(string factionName, StarSystem system = null)
    {
        if (factionName == "OWNER") {
            system ??= UnityGameInstance.BattleTechGame.Simulation.CurSystem;
            return system.OwnerValue.FactionDef.GetSprite();
        }
        return UnityGameInstance.BattleTechGame.Simulation.GetFactionDef(factionName).GetSprite();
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

    public void AddGlobalContract(Contract contract, string campaignId)
    {
        mapManager.AddGlobalContract(contract, campaignId);
    }

    public void SetActiveCampaignEventId(string campaignId)
    {
        mapManager.ActiveCampaignId = campaignId;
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

    public void HandleCompanyTags(ref SimGameEventResult result)
    {
        
        foreach (var tag in result.AddedTags.ToList())
        {
            try {
                var matches = GIVE_SYSTEM.Matches(tag);
                if (matches.Count > 0 && mapManager.HandlesSystemOwnership) {
                    string systemId = matches[0].Groups["system"].Value;
                    string factionID = matches[0].Groups["faction"].Value;

                    StarSystem system = GetSystem(systemId);

                    FactionValue faction = GetFactionValueByFactionID(factionID);
                    logger.Info?.Write($"ApplySimGameEventResult GIVE_SYSTEM: systemId={systemId}, factionID={factionID}, system={system}, faction={faction}");
                    
                    mapManager.ChangeSystemOwnership(system, faction);
                    var ownerShipOverride = new OwnershipOverrides()
                    {
                        CampaignId = mapManager.ActiveCampaignId,
                        FactionId = faction.factionDef.factionID,
                        SystemCoreId = system.Def.CoreSystemID
                    };
                    
                    saveBlock.OwnershipOverrides[ownerShipOverride.SystemCoreId] =  ownerShipOverride;

                    eventResultsCache.Add(($"[[DM.Factions[faction_{factionID}],{faction.FactionDef.CapitalizedName}]] take{anS(faction)} control of", $"[[DM.SystemDefs[{systemId}],{system.Name}]]"));
                    result.AddedTags.Remove(tag);
                    continue;
                }
                
                matches = BEGIN_CAMPAIGN_TAG.Matches(tag);
                if (matches.Count > 0) {
                    string name = matches[0].Groups["name"].Value;
                    var campaign = campaignHandler.GetCampaign(name);

                    if (campaign == null) {
                        throw new Exception($"Unable to find campaign '{name}'.");
                    }

                    foreach (ActiveCampaign existing in saveBlock.Campaigns) {
                        if (existing.campaign == name) {
                            throw new Exception($"Campaign '{name}' already active; each campaign can only be active once. Not doing anything.");
                        }
                    }

                    ActiveCampaign ac = new ActiveCampaign
                    {
                        campaign = name,
                    };
                    saveBlock.Campaigns.Add(ac);
                    campaignHandler.RunEntry(ac);
                    
                    // Workaround for WorkOrder not being added if a time-limited contract is the first point in a campaign as entryComplete() is never called.
                    var currentEntry = campaignHandler.GetActiveCampaignEntry(ac);
                    if (currentEntry.contract != null && (currentEntry.contract.withinDays != null || currentEntry.contract.immediate))
                    {
                        var workOrder = campaignHandler.GetWorkOrder(ac);
                        UnityGameInstance.BattleTechGame.Simulation.RoomManager.AddWorkQueueEntry(workOrder);
                    }

                    StarSystem system = UnityGameInstance.BattleTechGame.Simulation.GetSystemById(campaign.beginsAt);
                    eventResultsCache.Add(($"{name} campaign begins at", $"[[DM.SystemDefs[{system.ID}],{system.Name}]]"));
                    result.AddedTags.Remove(tag);
                    continue;
                }
            } catch (Exception e) {
                logger.Error?.Write($"Error while processing tag '{tag}'");
                logger.Error?.Write(e);
            }
        }
    }
    
    public List<string> GetEventResults() {
        // Break up the list generated by the raw tags into "Davion offers a contract at": ["Terra", "Wolf 395"]
        var byFactionAction = new Dictionary<string,List<string>>();
        foreach (var (factionAction, location) in eventResultsCache) {
            if (!byFactionAction.ContainsKey(factionAction)) {
                byFactionAction[factionAction] = new List<string>();
            }
            byFactionAction[factionAction].Add(location);
        }

        // If the same thing is happening at 4+ worlds, group them together into a single entry.
        var results = new List<string>();
        foreach (KeyValuePair<string, List<string>> factionAction in byFactionAction) {
            if (factionAction.Value.Count > 3) {
                results.Add($"{factionAction.Key} {factionAction.Value.Count} star systems");
            } else {
                foreach (string location in factionAction.Value) {
                    results.Add($"{factionAction.Key} {location}");
                }
            }
        }
        
        eventResultsCache.Clear();
        return results;
    }

    public void ApplyDeferredStarMapChanges()
    {
        if (mapManager.HandlesSystemOwnership)
        {
            SystemOwnershipHelper.ApplyDeferredOwnershipChanges();
        }
    }

    public void ReapplyAllOwnershipChanges()
    {
        if (mapManager.HandlesSystemOwnership && NeedsOwnershipReapply)
        {
            foreach (var keyVal in saveBlock.OwnershipOverrides)
            {
                var ownershipOverride = keyVal.Value;
                var system = GetSystem(ownershipOverride.SystemCoreId);
                var faction = GetFactionValueByFactionID(ownershipOverride.FactionId);
                SystemOwnershipHelper.ChangeSystemOwnership(system, faction);
            }
            
            NeedsOwnershipReapply = false;
        }
    }

    public void ResetForNewLoad(bool resetSaveBlock = false)
    {
        SystemOwnershipHelper.ClearDeferredOwnershipChanges();
        NeedsOwnershipReapply = true;
        eventResultsCache.Clear();

        if (resetSaveBlock)
        {
            saveBlock.Campaigns.Clear();
            saveBlock.OwnershipOverrides.Clear();
            saveBlock.MigratedFromWiic = true;
        }
        
    }
    
    public bool? ShouldBlockContract(Contract contract) {
        
        List<CampaignEntry> blockingCampaigns = new List<CampaignEntry>();
        foreach (var campaign in saveBlock.Campaigns)
        {
            var currentEntry = campaignHandler.GetActiveCampaignEntry(campaign);
            var campaignContract = currentEntry?.contract;
            if (campaignContract?.withinDays != null || campaignContract?.immediate == true)
            {
                blockingCampaigns.Add(currentEntry);
            }
        }
        
        if (blockingCampaigns.Count > 0) {
            bool isCampaignContract = blockingCampaigns.Exists(ac => ac.contract.id == contract.Override.ID);
            return !isCampaignContract;
        }

        return null;
    }
    
    private StarSystem GetSystem(string systemId) {
        if (systemId == "HERE") {
            return UnityGameInstance.BattleTechGame.Simulation.CurSystem;
        } else {
            return UnityGameInstance.BattleTechGame.Simulation.GetSystemById(systemId);
        }
    }
    
    private FactionDef GetEmployer(Contract c) {
        // yes magic number because thats just what HBS does
        return c.GetTeamFaction("ecc8d4f2-74b4-465d-adf6-84445e5dfc230").FactionDef;
    }
    
    public string anS(FactionValue faction) {
        if (faction.FactionDef.Name.EndsWith("s")) { return ""; }
        return "s";
    }
    
    
    
}