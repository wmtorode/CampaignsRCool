using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech.UI;
using BattleTech.UI.Tooltips;
using UnityEngine;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SGContractsListItem), "setMode")]
public static class SGContractsListItem_setMode_Patch {
    
    private const string blockReason = "Campaign";
    
    public static bool Prefix(SGContractsListItem __instance) {
        try {
            if (CampaignManager.Instance.ShouldBlockContract(__instance.Contract) == true) {
                __instance.enableObjects.ForEach((GameObject obj) => obj.SetActive(false));
                __instance.disableObjects.ForEach((GameObject obj) => tweakTooltip(obj, blockReason));
                __instance.button.SetState(ButtonState.Unavailable, true);

                return false;
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }

        return true;
    }

    public static void tweakTooltip(GameObject obj, string reason) {
        obj.SetActive(true);
        HBSTooltip tooltip = obj.GetComponent<HBSTooltip>();
        if (tooltip != null) {
            tooltip.defaultStateData.stringValue = $"DM.BaseDescriptionDefs[ContractBlockedBecause{reason}]";
        }
    }
}

[HarmonyPatch(typeof(SGContractsListItem), "OnClicked")]
public static class SGContractsListItem_OnClicked_Patch {
    public static bool Prefix(SGContractsListItem __instance) {
        try {
            if (CampaignManager.Instance.ShouldBlockContract(__instance.Contract) == true) {
                return false;
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }

        return true;
    }
}