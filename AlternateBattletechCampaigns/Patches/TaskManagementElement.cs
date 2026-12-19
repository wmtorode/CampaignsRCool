using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.UI;
using UnityEngine;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(TaskManagementElement), "UpdateTaskInfo")]
public static class TaskManagementElement_UpdateTaskInfo_Patch {
    
    private const string CampaignContractPrefix = "campaignContract";
    private const string CampaignWaitPrefix = "campaignWait";
    
    static void Postfix(TaskManagementElement __instance) {
        try {
            WorkOrderEntry entry = __instance.entry;
            Sprite sprite = null;
            
            if (entry.ID.StartsWith(CampaignContractPrefix))
            {
                var currentEntry = CampaignManager.Instance.GetCampaignEntryForWorkOrder(entry.ID, CampaignContractPrefix);
                if (currentEntry?.contract?.withinDays != null)
                {
                    string employer = currentEntry.contract.employer;
                    sprite = CampaignManager.Instance.GetFactionSpriteByName(employer);
                }
            } else if (entry.ID.StartsWith(CampaignWaitPrefix)) {
                var currentEntry = CampaignManager.Instance.GetCampaignEntryForWorkOrder(entry.ID, CampaignWaitPrefix);
                if (currentEntry?.wait?.sprite != null)
                {
                    sprite = UnityGameInstance.BattleTechGame.Simulation.DataManager.SpriteCache
                        .GetSprite(currentEntry.wait.sprite);
                }
            }

            if (sprite != null) {
                __instance.SetIcon(sprite);
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}