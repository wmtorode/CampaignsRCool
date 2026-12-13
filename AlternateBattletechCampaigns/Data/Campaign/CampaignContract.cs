using System;
using System.Linq;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.Data;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignContract {
    public string id;
    public string employer;
    public string target;
    public string mapName;
    public string encounterLayer;
    public string onFailGoto;
    public string postContractEvent;

    public bool immediate;
    public int? withinDays;

    public void Validate(string path, CampaignNodes nodes) {
        if (String.IsNullOrEmpty(id) || String.IsNullOrEmpty(employer) || String.IsNullOrEmpty(target) || String.IsNullOrEmpty(onFailGoto)) {
            CampaignManager.Instance.validationErrors.Add($"{path} must have all of [id, employer, target, onFailGoto]");
            return;
        }

        if (MetadataDatabase.Instance.Query<Contract_MDD>("SELECT * from Contract WHERE ContractID = @ID", new { ID = id }).ToArray().Length == 0) {
            CampaignManager.Instance.validationErrors.Add($"{path}.id \"{id}\" does not appear to exist");
        }

        if (employer != "OWNER" && !Campaign.DefExists(BattleTechResourceType.FactionDef, "faction_" + employer)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.employer \"{employer}\" does not seem to be 'EMPLOYER' or a valid factionDef");
        }
        if (target != "OWNER" &&!Campaign.DefExists(BattleTechResourceType.FactionDef, "faction_" + target)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.target \"{target}\" does not seem to be 'EMPLOYER' or a valid factionDef");
        }

        if (onFailGoto != "Exit" && !nodes.ContainsKey(onFailGoto)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.onFailGoto must point to another node or be \"Exit\"; \"{onFailGoto}\" is unknown");
        }

        if (postContractEvent != null && MetadataDatabase.Instance.GetEventDef(postContractEvent) == null) {
            CampaignManager.Instance.validationErrors.Add($"{path}.postContractEvent \"{postContractEvent}\" does not seem to exist");
        }

        if (immediate && withinDays != null) {
            CampaignManager.Instance.validationErrors.Add($"{path} can only have onee of [immediate, withinDays]");
        }

        if (withinDays < 0) {
            CampaignManager.Instance.validationErrors.Add($"{path}.withinDays must be >= 0");
        }
    }
}