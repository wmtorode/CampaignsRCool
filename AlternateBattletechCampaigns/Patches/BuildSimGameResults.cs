using System;
using System.Collections.Generic;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using Localize;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(SimGameState), "BuildSimGameResults", new Type[] {
        typeof(SimGameEventResult[]),
        typeof(GameContext),
        typeof(SimGameStatDescDef.DescriptionTense?),
        typeof(Pilot)
    })]
public static class SimGameState_BuildSimGameResult_Patch {
    public static void Postfix(ref List<ResultDescriptionEntry> __result, ref SimGameEventResult[] resultsList, GameContext context) {
        try {
            foreach (string resultText in CampaignManager.Instance.GetEventResults()) {
                __result.Add(new ResultDescriptionEntry(new Text("{1} {2}{0}", Environment.NewLine, "•", resultText), context));
            }

        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
        
    }
}