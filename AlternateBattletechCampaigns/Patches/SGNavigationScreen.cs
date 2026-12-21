using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.UI;
using Localize;
using UnityEngine;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SGNavigationScreen), "OnTravelCourseAccepted")]
public static class SGNavigationScreen_OnTravelCourseAccepted_patch {
    private static void Prefix(ref bool __runOriginal, SGNavigationScreen __instance) {
        
        if (!__runOriginal)
        {
            return;
        }
        
        try {

            void cleanup() {
                __instance.uiManager.ResetFader(UIManagerRootType.PopupRoot);
                UnityGameInstance.BattleTechGame.Simulation.Starmap.Screen.AllowInput(true);
            }

            Sprite sumire = UnityGameInstance.BattleTechGame.Simulation.GetCrewPortrait(SimGameCrew.Crew_Sumire);

            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns) {
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                if (currentEntry?.contract != null)
                {
                    string cTitle = Strings.T("Navigation not allowed");
                    string cMessage =
                        Strings.T("We can't leave {0} while we have an important contract pending, Commander.",
                            UnityGameInstance.BattleTechGame.Simulation.CurSystem.Name);
                    PauseNotification.Show(cTitle, cMessage, sumire, "", true, cleanup);
                    __runOriginal = false;
                    return;
                }
            }
            
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}


[HarmonyPatch(typeof(SGNavigationScreen), "ShowFlashpointSystems")]
public static class SGNavigationScreen_ShowFlashpointSystems_patch {
    private static void Postfix(SGNavigationScreen __instance) {
        try {
            ABCCore.modLog.Info?.Write($"SGNavigationScreen_ShowFlashpointSystems_patch acs={CampaignManager.Instance.ActiveCampaignCount}");
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns)
            {
                Flashpoint fp = CampaignManager.Instance.CampaignHandler.GetCurrentFlashpoint(ac);
                if (fp != null) {
                    ABCCore.modLog.Info?.Write("Adding fakeFlashpoint {fp.Def.Description.Name} for {ac.campaign} to {fp.CurrSystem.ID}");
                    __instance.GetSystemFlashpoint(fp);
                }
            }
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}