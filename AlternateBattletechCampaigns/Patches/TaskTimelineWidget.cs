using System;
using System.Linq;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.UI;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(TaskTimelineWidget), "RemoveEntry")]
public static class TaskTimelineWidget_RemoveEntry_Patch {
    static void Prefix(ref bool __runOriginal, WorkOrderEntry entry) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns)
            {
                var workOrder = CampaignManager.Instance.CampaignHandler.GetWorkOrder(ac);
                if (workOrder == entry)
                {
                    __runOriginal = false;
                    return;
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(TaskTimelineWidget), "RegenerateEntries")]
public static class TaskTimelineWidget_RegenerateEntries_Patch {
    static void Postfix(TaskTimelineWidget __instance) {
        ABCCore.modLog.Info?.Write("TaskTimelineWidget.RegenerateEntries");

        try {
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                var workOrder = CampaignManager.Instance.CampaignHandler.GetWorkOrder(ac);
                if (workOrder != null)
                {
                    __instance.AddEntry(workOrder, false);
                }
            }

            __instance.RefreshEntries();
        }
        catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}

[HarmonyPatch(typeof(TaskTimelineWidget), "OnTaskDetailsClicked")]
public static class TaskTimelineWidget_OnTaskDetailsClicked_Patch {
    static void Postfix(TaskManagementElement element) {
        try {
            
            if (element.Entry.ID.StartsWith("campaignContract"))
            {
                var sim = UnityGameInstance.BattleTechGame.Simulation;
                ABCCore.modLog.Info?.Write($"Sent to command center from task timeline widget");
                sim.SetTimeMoving(false);
                sim.RoomManager.SetQueuedUIActivationID(DropshipMenuType.Contract, DropshipLocation.CMD_CENTER, true);
                sim.RoomManager.ForceShipRoomChangeOfRoom(DropshipLocation.CMD_CENTER);
                return;
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}