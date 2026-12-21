using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech.UI;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SGTimePlayPause), "SetTimeMoving")]
public static class SGTimePlayPause_SetTimeMoving_Patch {
    [HarmonyPrefix]
    static void Prefix(ref bool __runOriginal, bool isPlaying, SGTimePlayPause __instance) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {
            if (!isPlaying || __instance.TimeMoving) {
                return;
            }
            
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                ABCCore.modLog.Info?.Write($"SGTimePlayPause_SetTimeMoving_Patch: entryCountdown={ac.entryCountdown}, isPlaying={isPlaying}");
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                
                if (currentEntry?.contract?.withinDays != null && (ac.entryCountdown == 0 || ac.entryCountdown == null)) {
                    ABCCore.modLog.Info?.Write($"    Overriding original SetTimeMoving and sending player to the command center.");
                    CampaignManager.Instance.SendToCommandCenter();
                    __runOriginal = false;
                    return;
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}