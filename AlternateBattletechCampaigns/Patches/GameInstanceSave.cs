using System;
using System.Linq;
using AlternateBattletechCampaigns.Data.Campaign;
using BattleTech;
using BattleTech.Data;
using BattleTech.Save;
using UnityEngine;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(GameInstanceSave), "HandleFlashpointData")]
public static class GameInstanceSave_HandleFlashpointData_Patch {
    public static void Prefix(GameInstanceSave __instance, DataManager dataManager) {
        ABCCore.modLog.Info?.Write("GameInstanceSave_HandleFlashpointData_Patch: Loading campaign sprites");

        try {
            LoadRequest loadRequest = dataManager.CreateLoadRequest();

            foreach (string id in Campaign.loadSprites.Distinct()) {
                loadRequest.AddLoadRequest<Sprite>(BattleTechResourceType.Sprite, id, delegate (string id, Sprite sprite) {
                    ABCCore.modLog.Info?.Write($"Loaded sprite {id}");
                });
            }

            loadRequest.ProcessRequests();
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}