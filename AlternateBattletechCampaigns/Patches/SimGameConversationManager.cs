using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SimGameConversationManager), "EndConversation")]
public static class SimGameConversationManager_EndConversation_Patch {
    public static void Postfix() {
        try {
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                ABCCore.modLog.Info?.Write($"SimGameConversationManager_EndConversation_Patch: ac={ac}");
                
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                if (currentEntry.conversation != null) {
                    ABCCore.modLog.Info?.Write($"    Conversation complete!");
                    currentEntry.conversation?.characters.Reset();
                    CampaignManager.Instance.CampaignHandler.EntryComplete(ac);
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}