using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(Contract), "OnDayPassed")]
public static class Contract_OnDayPassed_Patch {
    public static void Postfix(Contract __instance, ref bool __result) {
        try {
            if (__instance.UsingExpiration) {
                foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns)
                {
                    var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                    if (currentEntry?.contract?.id == __instance.Override.ID)
                    {
                        ABCCore.modLog.Info?.Write(
                            $"Contract_OnDayPassed_Patch - ensuring {__instance.Override.ID} is not removed because it belongs to {ac.campaign}");
                        __result = false;
                    }
                }
            }
        }
        catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}