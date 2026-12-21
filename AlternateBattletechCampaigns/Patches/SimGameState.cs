using System;
using System.Collections.Generic;
using System.Linq;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Data.Campaign;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.Save;
using BattleTech.UI;
using HBS;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SimGameState), "InitCompanyStats")]
public static class SimGameState_InitCompanyStats
{
    public static void Postfix(SimGameState __instance)
    {
        CampaignManager.Instance.ResetForNewLoad(true);
    }
}

[HarmonyPatch(typeof(SimGameState), "Rehydrate")]
public static class SimGameState_RehydratePatch {
    public static void Postfix(GameInstanceSave gameInstanceSave, SimGameState __instance) {
        try {
            CampaignManager.Instance.ResetForNewLoad();
            
            if (!CampaignManager.Instance.MigratedFromWiic)
            {
                foreach (string tag in __instance.CompanyTags.ToList())
                {
                    var wasCampaign = CampaignManager.Instance.MigrateWiicCampaign(tag);
                    if (wasCampaign)
                    {
                        __instance.CompanyTags.Remove(tag);
                    }
                }
                
                CampaignManager.Instance.MigratedFromWiic = true;
            }
            

            ABCCore.modLog.Info?.Write($"Loaded {CampaignManager.Instance.ActiveCampaignCount} campaigns");
            CampaignManager.Instance.RedrawCampaignMarkers();
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "ContractUserMeetsReputation")]
public static class SimGameState_ContractUserMeetsReputation_Patch {
    public static void Prefix(ref bool __runOriginal, ref bool __result, Contract c) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {
            bool? shouldBlock = CampaignManager.Instance.ShouldBlockContract(c);
            if (shouldBlock != null) {
                ABCCore.modLog.Info?.Write($"ContractUserMeetsReputation_Patch. c.Override.ID={c.Override.ID}, shouldBlock={shouldBlock}");
                __result = !(bool)shouldBlock;
                __runOriginal = false;
                return;
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
        
    }
}

[HarmonyPatch(typeof(SimGameState), "ApplySimGameEventResult",
    new Type[] { typeof(SimGameEventResult), typeof(List<object>), typeof(SimGameEventTracker) })]
public static class SimGameState_ApplySimGameEventResult_Patch
{
    public static void Prefix(ref bool __runOriginal, ref SimGameEventResult result) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        CampaignManager.Instance.ClearEventResultCache();

        if (result.Scope == EventScope.Company && result.AddedTags != null) {
            CampaignManager.Instance.HandleCompanyTags(ref result);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "_OnAttachUXComplete")]
public static class SimGameState_OnAttachUXComplete_Patch {
    public static void Postfix(SimGameState __instance) {
        try {
            StarSystem system = __instance.CurSystem;
            ABCCore.modLog.Info?.Write($"_OnAttachUXComplete: Loaded SimGame. system={system.ID}");

            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                if (currentEntry?.contract?.immediate == true && __instance.GlobalContracts.Exists(c => c.Override.ID == currentEntry?.contract?.id)) {
                    ABCCore.modLog.Info?.Write($"    ActiveCampaign loaded and we're pre-drop in an immediate contract.");
                    CampaignManager.Instance.SendToCommandCenter(true);
                    return;
                }

                if (
                    (currentEntry?.contract != null && !__instance.GlobalContracts.Exists(c => c.Override.ID == currentEntry?.contract?.id))
                    || currentEntry?.@event != null
                ) {
                    ABCCore.modLog.Info?.Write($"    ActiveCampaign loaded and we're in a post-contract or post-event save; running entryComplete() to trigger next step.");
                    CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                    return;
                } 
                
                if (currentEntry?.conversation != null) {
                    ABCCore.modLog.Info?.Write($"    ActiveCampaign loaded and we're at a conversation node somehow; running runEntry() to retrigger the conversation.");
                    CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                    return;
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "ResolveCompleteContract")]
public static class SimGameState_ResolveCompleteContract_Patch
{
    private static string _campaignName;
    private static bool _won = false;
    public static void Prefix(ref bool __runOriginal, SimGameState __instance) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        _campaignName = null;
        foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
            var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
            if (currentEntry?.contract?.id == __instance.CompletedContract.Override.ID)
            {
                _won = __instance.CompletedContract.State == Contract.ContractState.Complete;
                _campaignName = ac.campaign;
                return;
            }
        }
        
    }
    
    public static void Postfix(SimGameState __instance, Contract __state) {
        try {
            // Re-enable the left drawer, in case we've come in from an `immediate` campaign mission.
            __instance.RoomManager.LeftDrawerWidget.gameObject.SetActive(true);
            
            if (!string.IsNullOrEmpty(_campaignName)) {
                var campaign = CampaignManager.Instance.ActiveCampaigns.Where(ac => string.Equals(ac.campaign, _campaignName)).FirstOrDefault();
                ABCCore.modLog.Info?.Write($"    ActiveCampaign contract; won={_won}.");
                if (_won) {
                    CampaignManager.Instance.CampaignHandler.EntryComplete(campaign);
                } else {
                    CampaignManager.Instance.CampaignHandler.ContractFailed(campaign);
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "OnDayPassed")]
public static class SimGameState_OnDayPassed_Patch {
    private static void Postfix(SimGameState __instance) {
        try {
            Dictionary<WorkOrderEntry, TaskManagementElement> activeItems = __instance.RoomManager.timelineWidget.ActiveItems;
            
            TaskManagementElement taskManagementElement;
            

            __instance.RoomManager.RefreshTimeline(false);

            // If an active campaign is currently counting down towards a contract,
            // pause time passing when the counter reaches 0.
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns.Where(ac => ac.entryCountdown != null).ToArray()) {
                ac.entryCountdown--;
                var workOrder = CampaignManager.Instance.CampaignHandler.GetWorkOrder(ac);
                if (workOrder != null && activeItems.TryGetValue(workOrder, out taskManagementElement)) {
                    taskManagementElement.UpdateItem(0);
                    taskManagementElement.UpdateTaskInfo();
                }

                if (ac.entryCountdown <= 0) {
                    __instance.SetTimeMoving(false);
                    var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                    if (currentEntry?.wait != null) {
                        CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                    }
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "GetFlashpointInSystem")]
public static class SimGameState_GetFlashpointInSystem_Patch {
    public static void Prefix(ref bool __runOriginal, ref Flashpoint __result, StarSystem theSystem) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                var fakeFp = CampaignManager.Instance.CampaignHandler.GetCurrentFlashpoint(ac);
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                ABCCore.modLog.Info?.Write($"SimGameState_GetFlashpointInSystem_Patch. theSystem.ID={theSystem.ID} ac={ac} currentFakeFlashpoint={fakeFp}");

                if (currentEntry?.fakeFlashpoint?.at == theSystem.ID) {
                    __result = fakeFp;
                    __runOriginal = false;
                    return;
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "SetActiveFlashpoint")]
public static class SimGameState_SetActiveFlashpoint_Patch {
    public static void Prefix(ref bool __runOriginal, SimGameState __instance, Flashpoint fp) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {
            ABCCore.modLog.Info?.Write($"SimGameState_SetActiveFlashpoint_Patch begin");
            if (fp is null || __instance is null) {
                ABCCore.modLog.Info?.Write($"SimGameState_SetActiveFlashpoint_Patch - null exit. fp is null={fp is null}, __instance is null={__instance is null}");
                return;
            }
            ABCCore.modLog.Info?.Write($"SimGameState_SetActiveFlashpoint_Patch. fp={fp} fp.GUID={fp?.GUID}, CurSystem.ID={__instance?.CurSystem?.ID}");
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                var fakeFp = CampaignManager.Instance.CampaignHandler.GetCurrentFlashpoint(ac);
                if (fakeFp == fp)
                {
                    ABCCore.modLog.Info?.Write($"    ac={ac}");
                    CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                    __instance.RoomManager.NavRoom.RefreshData();
                    __runOriginal = false;
                    return;
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
        
    }
}

[HarmonyPatch(typeof(SimGameState), "OnEventDismissed")]
public static class SimGameState_OnEventDismissed_Patch {
    public static void Postfix(SimGameInterruptManager.EventPopupEntry entry) {
        try {
            SimGameEventDef eventDef = entry.parameters[0] as SimGameEventDef;
            string id = eventDef?.Description?.Id;
            ABCCore.modLog.Info?.Write($"SimGameState_OnEventDismissed_Patch: {id} dismissed.");

            if (postContractEvent()) { return; }
            if (campaignEntryEvent(id)) { return; }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }

    private static bool postContractEvent() {
        Contract contract = AAR_ContractObjectivesWidget_Init.contract;
        if (contract == null) {
            ABCCore.modLog.Info?.Write($"    Not a postContractEvent.");
            return false;
        }

        ABCCore.modLog.Info?.Write($"    postContractEvent {contract.Name} dismissed, proceeding with AAR.");

        // Clear out the module we created, so that it doesn't confuse things when the simgame starts up again
        SGEventPanel eventPopup = LazySingletonBehavior<UIManager>.Instance.GetOrCreatePopupModule<SGEventPanel>();
        eventPopup.gameObject.transform.SetParent(AAR_ContractObjectivesWidget_Init.oldParent);
        eventPopup.gameObject.SetActive(false);

        AAR_ContractResults_Screen screen = AAR_ContractObjectivesWidget_Init.centerPanel.transform.parent.parent.gameObject.GetComponent<AAR_ContractResults_Screen>();

        AAR_ContractObjectivesWidget_Init.centerPanel = null;
        AAR_ContractObjectivesWidget_Init.contract = null;
        AAR_ContractObjectivesWidget_Init.oldParent = null;

        screen.missionResultParent.AdvanceAARState();
        return true;
    }

    private static bool campaignEntryEvent(string eventId) {
        foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns)
        {
            var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
            if (currentEntry?.@event?.id == eventId)
            {
                CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                return true;
            }
        }

        return false;
    }
}

[HarmonyPatch(typeof(SimGameState), "OnVideoComplete")]
public static class SimGameState_OnVideoComplete_Patch {
    public static void Postfix(string videoName) {
        try {
            ABCCore.modLog.Info?.Write($"SimGameState_OnVideoComplete_Patch: video={videoName}.");
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                if ($"Video/{currentEntry.video}" == videoName)
                {
                    ABCCore.modLog.Info?.Write(
                        $"SimGameState_OnVideoComplete_Patch: node={ac.node} nodeIndex={ac.nodeIndex}");
                    CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                    return;
                }
            }

            ABCCore.modLog.Info?.Write($"    Not a campaign video.");
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(SimGameState), "RefreshInjuries")]
public static class SimGameState_RefreshInjuries_Patch {
    public static void Prefix(ref bool __runOriginal, SimGameState __instance) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {
            // timelineWidget is null in post-contract events; this means we can't add/remove workorders for injuries.
            if (__instance.RoomManager?.timelineWidget == null) {
                ABCCore.modLog.Info?.Write($"SimGameState_RefreshInjuries_Patch, blocking refresh because we're in a post-contract event");
                __runOriginal = false;
                return;
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}