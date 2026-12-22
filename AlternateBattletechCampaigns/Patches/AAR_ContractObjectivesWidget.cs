using System;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.UI;
using HBS;
using HBS.Extensions;
using UnityEngine;

namespace AlternateBattletechCampaigns.Patches;

[HarmonyPatch(typeof(AAR_ContractObjectivesWidget), "Init")]
public static class AAR_ContractObjectivesWidget_Init {
    internal static Contract contract;
    internal static Transform oldParent;
    internal static GameObject centerPanel;

    private static void Postfix(AAR_ContractObjectivesWidget __instance) {
        try {
            ABCCore.modLog.Info?.Write($"AAR_ContractObjectivesWidget_Init: ID={__instance.theContract.Override.ID}");

            string eventId = null;
            
            foreach (ActiveCampaign ac in CampaignManager.Instance.ActiveCampaigns)
            {
                var currentEntry = CampaignManager.Instance.GetActiveCampaignEntry(ac);
                if (currentEntry?.contract?.postContractEvent != null && currentEntry?.contract?.id == __instance.theContract.Override.ID) {
                    eventId = currentEntry.contract.postContractEvent;
                    CampaignManager.Instance.SetActiveCampaignEventId(ac.campaign);
                    ABCCore.modLog.Info?.Write($"    ac eventId={eventId}");
                }
            }

            if (eventId == null) {
                return;
            }

            contract = __instance.theContract;
            ABCCore.modLog.Info?.Write($"    Displaying {eventId} instead of normal contract results.");

            centerPanel = __instance.gameObject.transform.parent.gameObject;
            GameObject representation = centerPanel.transform.parent.gameObject;
            GameObject contractResultsText = representation.FindFirstChildNamed("contractResultsText");
            GameObject nextButton = representation.FindFirstChildNamed("buttonPanel (1)");

            centerPanel.SetActive(false);
            contractResultsText.SetActive(false);
            nextButton.SetActive(false);

            __instance.simState.DataManager.SimGameEventDefs.TryGet(eventId, out SimGameEventDef eventDef);
            if (eventDef.Scope != EventScope.Company && eventDef.Scope != EventScope.StarSystem) {
                ABCCore.modLog.Error?.Write($"AAR_ContractObjectivesWidget_Init: event {eventId} is not Company or StarSystem scope; Scope {eventDef.Scope} is not supported.");
                return;
            }

            SimGameEventTracker eventTracker = new SimGameEventTracker();
            eventTracker.Init(new[] { EventScope.Company }, 0, 0, SimGameEventDef.SimEventType.NORMAL, UnityGameInstance.BattleTechGame.Simulation);
            SimGameInterruptManager.EventPopupEntry entry = new SimGameInterruptManager.EventPopupEntry(eventDef, eventDef.Scope, eventTracker);

            SGEventPanel eventPopup = LazySingletonBehavior<UIManager>.Instance.GetOrCreatePopupModule<SGEventPanel>();
            eventPopup.Init(__instance.simState);

            oldParent = eventPopup.gameObject.transform.parent;
            eventPopup.gameObject.transform.SetParent(representation.transform);
            eventPopup.SetEvent(eventDef, eventDef.Scope, eventTracker, entry);
            eventPopup.gameObject.SetActive(true);
        } catch (Exception e) {
            ABCCore.modLog.Error?.Write(e);
        }
    }
}