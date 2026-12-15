using System;
using System.Collections.Generic;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Data.Campaign;
using BattleTech;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public class ActiveCampaignHandler
{
    private Dictionary<string, Campaign> campaigns = new Dictionary<string, Campaign>();


    public void AddCampaign(Campaign campaign)
    {
        campaigns.Add(campaign.name, campaign);
    }
    
    public CampaignEntry GetActiveCampaignEntry(ActiveCampaign campaign)
    {
        return campaigns[campaign.campaign].nodes[campaign.node][campaign.nodeIndex];
    }

    private void AddMarkerToMap(CampaignEntry currentEntry)
    {
        if (currentEntry.fakeFlashpoint != null)
        {
            MapMarker marker = new MapMarker(currentEntry.fakeFlashpoint.at, ABCCore.settings.mapMarker);
            ColourfulFlashPoints.Main.addMapMarker(marker);
        }
    }
    
    public Flashpoint GetCurrentFlashpoint(ActiveCampaign campaign)
    {
        var entry = GetActiveCampaignEntry(campaign);
        var fakeFp = entry.fakeFlashpoint;

        if (campaign.fp != null)
        {
            // Ensure that any OWNER values are kept up to date; if the system owner has changed, invalidate the cache.
            if (fakeFp?.employer == "OWNER" && campaign.fp.EmployerValue != CampaignManager.Instance.GetFactionValueByName(fakeFp.employer, campaign.fp.CurSystem)) 
            {
                campaign.fp = null;
            }

            if (fakeFp?.target == "OWNER" && campaign.fp.Def.TargetFaction != CampaignManager.Instance.GetFactionValueByName(fakeFp.target, campaign.fp.CurSystem).FactionDef.factionID) 
            {
                campaign.fp = null;
            }
        }

        // If fakeFp is null, this will null out fp as well.
        if (campaign.fp?.Def.Description.Name != fakeFp?.name)
        {
            campaign.fp = fakeFp?.ToFlashpoint();
        }
        
        return  campaign.fp;

    }
    
    public void EntryComplete(ActiveCampaign campaign) {
        
        
        Flashpoint oldFp = GetCurrentFlashpoint(campaign);

        campaign.entryCountdown = null;
        campaign.nodeIndex++;
        runEntry(campaign);

        if (oldFp != GetCurrentFlashpoint(campaign)) {
            // If we've just moved away from a fakeFP, it might still be lingering on the map.
            CampaignManager.Instance.RedrawCampaignMarkers();
        }

        // We might need to remove a previous work order
        if (workOrder == null) {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.RefreshTimeline(false);
        } else {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.AddWorkQueueEntry(workOrder);
        }
    }

    public void ContractFailed(ActiveCampaign campaign)
    {
        var currentEntry = GetActiveCampaignEntry(campaign);
        if (currentEntry.contract == null) {
            ABCCore.modLog.Info?.Write($"{campaign.campaign}: contractFailed called, but not current contract? On nodes[{campaign.node}][{campaign.nodeIndex}].");
            return;
        }

        campaign.entryCountdown = null;

        campaign.node = currentEntry.contract.onFailGoto;
        campaign.nodeIndex = 0;
        runEntry();

        // We might need to remove a previous work order
        if (workOrder == null) {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.RefreshTimeline(false);
        } else {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.AddWorkQueueEntry(workOrder);
        }
    }
}