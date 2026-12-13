using System;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.Data;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignEvent {
    public string id;

    public void Validate(string path) {
        if (String.IsNullOrEmpty(id)) {
            CampaignManager.Instance.validationErrors.Add($"{path} must have an \"id\"");
            return;
        }

        EventDef_MDD eventDefMDD = MetadataDatabase.Instance.GetEventDef(id);
        if (eventDefMDD == null) {
            CampaignManager.Instance.validationErrors.Add($"{path}.id \"{id}\" does not seem to exist");
        }

        EventScope scope = eventDefMDD.EventScopeEntry.EventScope;
        if (scope != EventScope.Company && scope != EventScope.Commander) {
            CampaignManager.Instance.validationErrors.Add($"{path}.id has scope \"{scope}\". Only Company and Commander events are supported");
        }
    }

    public void Run() {
        
        var sim = UnityGameInstance.BattleTechGame.Simulation;
        
        sim.DataManager.SimGameEventDefs.TryGet(id, out SimGameEventDef eventDef);

        SimGameEventTracker eventTracker = new SimGameEventTracker();
        eventTracker.Init(new[] { eventDef.Scope }, 0, 0, SimGameEventDef.SimEventType.NORMAL, sim);

        sim.GetInterruptQueue().QueueEventPopup(eventDef, eventDef.Scope, eventTracker);
    }
}