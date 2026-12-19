using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech.UI;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SimGameInterruptManager), "PopupClosed")]
public static class SimGameInterruptManager_PopupClosed_Patch {
    public static void Postfix(SimGameInterruptManager.Entry popup) {
        try {
            SimGameInterruptManager.RewardsPopupEntry reward = popup as SimGameInterruptManager.RewardsPopupEntry;
            if (reward == null) {
                return;
            }

            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                ABCCore.modLog.Info?.Write($"SimGameInterruptManager_PopupClosed_Patch: node={ac.node} nodeIndex={ac.nodeIndex}");
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                if (currentEntry.reward == null) {
                    ABCCore.modLog.Info?.Write($"    Rewards popup, but not a campaign lootbox for {ac.campaign}");
                    continue;
                }
                
                CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}