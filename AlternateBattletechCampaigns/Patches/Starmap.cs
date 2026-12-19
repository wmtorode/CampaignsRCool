using System;
using System.Collections.Generic;
using AlternateBattletechCampaigns.Feature;
using BattleTech;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(Starmap), "PopulateMap", new Type[] { typeof(SimGameState) })]
    public static class Starmap_PopulateMap_Patch {
        
        static void Postfix(Starmap __instance) {
            try {
                
                CampaignManager.Instance.ApplyDeferredStarMapChanges();
                CampaignManager.Instance.ReapplyAllOwnershipChanges();
                
                CampaignManager.Instance.RedrawCampaignMarkers();
               
            } catch (Exception e) {
                ABCCore.modLog.Error?.Write(e);
            }
        }
    }