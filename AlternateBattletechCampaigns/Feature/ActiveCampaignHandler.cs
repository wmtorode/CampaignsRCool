using System;
using System.Collections.Generic;
using System.Linq;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Data.Campaign;
using BattleTech;
using BattleTech.StringInterpolation;
using BattleTech.UI;
using ColourfulFlashPoints.Data;
using UnityEngine;
using isogame;
using Localize;
using Random = System.Random;

namespace AlternateBattletechCampaigns.Feature;

public class ActiveCampaignHandler
{
    private Dictionary<string, Campaign> campaigns = new Dictionary<string, Campaign>();


    public void AddCampaign(Campaign campaign)
    {
        campaigns.Add(campaign.name, campaign);
    }

    public Campaign GetCampaign(string campaignId)
    {
        if (campaigns.TryGetValue(campaignId, out var campaign))
        {
            return campaign;
        }
        return null;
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
        RunEntry(campaign);

        if (oldFp != GetCurrentFlashpoint(campaign)) {
            // If we've just moved away from a fakeFP, it might still be lingering on the map.
            CampaignManager.Instance.RedrawCampaignMarkers();
        }

        // We might need to remove a previous work order
        if (GetWorkOrder(campaign) == null) {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.RefreshTimeline(false);
        } else {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.AddWorkQueueEntry(GetWorkOrder(campaign));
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
        RunEntry(campaign);

        // We might need to remove a previous work order
        if (GetWorkOrder(campaign) == null) {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.RefreshTimeline(false);
        } else {
            UnityGameInstance.BattleTechGame.Simulation.RoomManager.AddWorkQueueEntry(GetWorkOrder(campaign));
        }
    }
    
    public void RunEntry(ActiveCampaign campaign) {

            CampaignEntry e = GetActiveCampaignEntry(campaign);
            ABCCore.modLog.Info?.Write($"{campaign.campaign}: Running nodes[{campaign.node}][{campaign.nodeIndex}].");

            if (e == null) {
                throw new Exception("Ran into null currentEntry. This should be impossible.");
            }

            if (e.@if != null && !e.@if.Check()) {
                ABCCore.modLog.Info?.Write($"    \"if\" failed. Continuing to next entry in {campaign.node}.");
                EntryComplete(campaign);
                return;
            }

            if (e.@goto != null) {
                if (e.@goto == "Exit") {
                    ABCCore.modLog.Info?.Write($"    goto Exit. Campaign complete!");
                    CampaignManager.Instance.RemoveCampaign(campaign);
                    return;
                }

                ABCCore.modLog.Info?.Write($"    goto {e.@goto}. Starting new node.");
                campaign.node = e.@goto;
                campaign.nodeIndex = 0;
                RunEntry(campaign);
                return;
            }

            if (e.@event != null) {
                // entryComplete will be triggered from SimGameState_OnEventDismissed_Patch
                ABCCore.modLog.Info?.Write($"    event {e.@event.id}.");
                CampaignManager.Instance.SetActiveCampaignEventId(campaign.campaign);
                e.@event.Run();
                return;
            }

            if (e.video != null) {
                // entryComplete will be triggered from SimGameState_OnVideoComplete_Patch
                ABCCore.modLog.Info?.Write($"    video {e.video}.");
                UnityGameInstance.BattleTechGame.Simulation.PlayVideo(e.video);
                return;
            }

            if (e.reward != null) {
                // entryComplete will be triggered from SimGameInterruptManager_PopupClose_Patch
                ABCCore.modLog.Info?.Write($"    reward {e.reward}.");
                CampaignManager.Instance.GiveReward(e.reward);
                return;
            }

            if (e.fakeFlashpoint != null) {
                // entryComplete will be triggered from SimGameState_SetActiveFlashpoint_Patch
                ABCCore.modLog.Info?.Write($"    fakeFlashpoint {e.fakeFlashpoint.name}.");
                UnityGameInstance.BattleTechGame.Simulation.RoomManager.ShipRoom.AddEventToast(new Text($"{e.fakeFlashpoint.name} available at {GetCurrentFlashpoint(campaign).CurSystem.Name}"));

                // No action to take; the flashpoint is added to the starmap via SGNavigationScreen_ShowFlashpointSystems_patch
                // and when the system is clicked via SimGameState_SetActiveFlashpoint_Patch
                return;
            }

            if (e.contract != null) {
                ABCCore.modLog.Info?.Write($"    contract {e.contract.id}.");
                FactionValue employer = CampaignManager.Instance.GetFactionValueByName(e.contract.employer);
                FactionValue target = CampaignManager.Instance.GetFactionValueByName(e.contract.target);
                Contract contract = GetContractByName(e.contract.id, employer, target, e.contract.mapName, e.contract.encounterLayer);
                CampaignManager.Instance.AddGlobalContract(contract, campaign.campaign);

                if (e.contract.withinDays != null || e.contract.immediate) {
                    campaign.entryCountdown = e.contract.withinDays ?? 0;
                    contract.SetExpiration(e.contract.withinDays ?? 0);
                }

                CampaignManager.Instance.SendToCommandCenter(e.contract.immediate);

                // entryComplete will be triggered from SimGameState_OnAttachUXComplete_Patch
                return;
            }

            if (e.conversation != null) {
                CampaignConversation conv = e.conversation;
                ABCCore.modLog.Info?.Write($"    conversation {conv.id}.");

                conv.characters.Apply();
                UnityGameInstance.BattleTechGame.Simulation.DataManager.SimGameConversations.TryGet(conv.id, out Conversation conversation);

                if (conversation == null) {
                    ABCCore.modLog.Info?.Write($"    Cannot find conversation; prompting to continue or exit.");
                    GenericPopupBuilder.Create("WIIC Campaign Error", $"Unable to find conversation {conv.id}. Skip to next entry or exit game?")
                        .AddButton("Skip", delegate {
                            ABCCore.modLog.Info?.Write($"    Player chose to skip conversation; running entryComplete.");
                            EntryComplete(campaign);
                        }, true)
                        .AddButton("Exit", UnityGameInstance.Instance.ShutdownGame, false)
                        .Render();

                    return;
                }
                UnityGameInstance.BattleTechGame.Simulation.interruptQueue.QueueConversation(conversation, conv.header, conv.subheader);

                // entryComplete will be triggered from SimGameConversationManager_EndConversation_Patch
                return;
            }

            if (e.wait != null) {
                campaign.entryCountdown = e.wait.days;

                // entryComplete will be triggered from SimGameState_OnDayPassed_Patch
                return;
            }

            if (e.popup != null) {
                string title = Interpolator.Interpolate(e.popup.title, UnityGameInstance.BattleTechGame.Simulation.Context);
                string message = Interpolator.Interpolate(e.popup.message, UnityGameInstance.BattleTechGame.Simulation.Context);
                Sprite sprite = UnityGameInstance.BattleTechGame.Simulation.DataManager.SpriteCache.GetSprite(e.popup.sprite);

                UnityGameInstance.BattleTechGame.Simulation.GetInterruptQueue().QueueTravelPauseNotification(title, message, sprite, "notification_travelcomplete", delegate {
                    ABCCore.modLog.Info?.Write($"Popup dismissed");
                    EntryComplete(campaign);
                }, "Continue");

                UnityGameInstance.BattleTechGame.Simulation.GetInterruptQueue().DisplayIfAvailable();

                // entryComplete will be triggered from the deligate above
                return;
            }
            
    }
    
    public virtual WorkOrderEntry_Notification GetWorkOrder(ActiveCampaign campaign) {
        string curIdx = $"{campaign.node}.{campaign.nodeIndex}";
        var currentEntry = GetActiveCampaignEntry(campaign);
        if (campaign.workOrderIndex != curIdx) {
            ABCCore.modLog.Info?.Write($"Generating work order for {campaign} nodes.{curIdx}");
            if (currentEntry.contract?.withinDays != null) {
                Contract contract = UnityGameInstance.BattleTechGame.Simulation.GlobalContracts.Find(c => c.Override.ID == currentEntry.contract.id);
                campaign.workOrder = new WorkOrderEntry_Notification(WorkOrderType.NotificationCmdCenter, $"campaignContract-{campaign.campaign}", contract?.Name ?? campaign.campaign);
            } else if (currentEntry.wait?.workOrder != null) {
                campaign.workOrder = new WorkOrderEntry_Notification(WorkOrderType.NotificationCmdCenter, $"campaignWait-{campaign.campaign}", currentEntry.wait.workOrder);
            } else {
                campaign.workOrder = null;
            }
            campaign.workOrderIndex = curIdx;
        }

        campaign.workOrder?.SetCost(campaign.entryCountdown ?? 0);
        return campaign.workOrder;
    }
    
    private Contract GetContractByName(string contractName, FactionValue employer, FactionValue target, string mapName = null, string encounterLayer = null) {
        ABCCore.modLog.Info?.Write($"getContractByName contractName={contractName} employer={employer?.Name} target={target?.Name} mapName={mapName} encounterLayer={encounterLayer}");

        SimGameState.AddContractData addContractData = UnityGameInstance.BattleTechGame.Simulation.ParseContractActionData(contractName, new[] { target.Name, employer.Name, null, null, mapName });
        var hostileFactions = FactionEnumeration.PossibleHostileToAllList.Where(f => !employer.Equals(f) && !target.Equals(f)).ToList();
        FactionValue hostile = hostileFactions[new Random().Next(hostileFactions.Count)];
        addContractData.HostileToAll = hostile.Name;
        addContractData.IsGlobal = false;
        if (mapName != null) {
            addContractData.Map = mapName;
        }

        if (encounterLayer != null) {
            addContractData.EncounterGuid = encounterLayer;
        }

        // because it adds then quickly removes the contract this shouldn't interfere with Wiic or RTO
        // if it does then will have to move this to the IMapManager to handle
        Contract contract = UnityGameInstance.BattleTechGame.Simulation.AddContract(addContractData);
        UnityGameInstance.BattleTechGame.Simulation.CurSystem.SystemContracts.Remove(contract);
        return contract;
    }
}