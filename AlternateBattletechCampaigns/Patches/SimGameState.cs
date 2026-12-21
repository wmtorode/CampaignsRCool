using System;
using System.Linq;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.Save;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SimGameState), "InitCompanyStats")]
public static class SimGameState_InitCompanyStats
{
    public static void Postfix(SimGameState __instance)
    {
        CampaignManager.Instance.ResetForNewLoad();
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
    public static bool Prefix(ref bool __result, Contract c) {
        try {
            bool? shouldBlock = CampaignManager.Instance.ShouldBlockContract(c);
            if (shouldBlock != null) {
                ABCCore.modLog.Info?.Write($"ContractUserMeetsReputation_Patch. c.Override.ID={c.Override.ID}, shouldBlock={shouldBlock}");
                __result = !(bool)shouldBlock;
                return false;
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }

        return true;
    }
}