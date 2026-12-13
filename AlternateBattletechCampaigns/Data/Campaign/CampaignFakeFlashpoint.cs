using System;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using BattleTech.Data;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignFakeFlashpoint {
    public string name;
    public string employer;
    public string employerPortrait;
    public string target;
    public int difficulty;
    public string at;
    public string description;
    public string image;

    public void Validate(string path) {
        if (String.IsNullOrEmpty(name) || String.IsNullOrEmpty(employer) || String.IsNullOrEmpty(employerPortrait) ||  String.IsNullOrEmpty(target) ||  String.IsNullOrEmpty(at) ||  String.IsNullOrEmpty(description)) {
            CampaignManager.Instance.validationErrors.Add($"{path} must have all of [name, employer, employerPortrait, target, at, description]");
            return;
        }

        if (!Campaign.DefExists(BattleTechResourceType.CastDef, employerPortrait)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.employerPortrait \"{employerPortrait}\" does not seem to be a valid castDef");
        }
        if (employer != "OWNER" && !Campaign.DefExists(BattleTechResourceType.FactionDef, "faction_" + employer)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.employer \"{employer}\" does not seem to be a valid factionDef");
        }
        if (target != "OWNER" && !Campaign.DefExists(BattleTechResourceType.FactionDef, "faction_" + target)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.target \"{target}\" does not seem to be a valid factionDef");
        }
        if (!Campaign.DefExists(BattleTechResourceType.StarSystemDef, at)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.at \"{at}\" does not seem to be a valid star system");
        }
    }

    public Flashpoint ToFlashpoint() {
        
        var sim = UnityGameInstance.BattleTechGame.Simulation;
        
        Flashpoint fp = new Flashpoint();
        fp.GUID = "CampaignFakeFlashpoint";
        fp.CurStatus = Flashpoint.Status.WAITING_FOR_DATA;
        fp.CurSystem = sim.GetSystemById(at);
        fp.EmployerValue = CampaignManager.Instance.GetFactionValueByName(employer, fp.CurSystem);

        fp.Def = new FlashpointDef();

        // Use the HM prefix to style it in green, differentiating from normal campaign flashpoints
        fp.Def.Description = new BaseDescriptionDef("fp_HM_" + name, name, description, image ?? "uixTxrSpot_campaignOutcomeVictory");
        fp.Def.Difficulty = difficulty;
        fp.Def.TargetFaction = target  == "OWNER" ? CampaignManager.Instance.GetFactionValueByName(target, fp.CurSystem).FactionDef.factionID : target;
        fp.Def.FlashpointDescriberCastDefId = employerPortrait;
        fp.Def.FlashpointLength = FlashpointDef.EngagementLength.CAMPAIGN;
        fp.Def.AllowRefitTime = true;
        fp.Def.FlashpointShortDescription = description;
        fp.Def.InternalName = name;

        LoadRequest request = sim.DataManager.CreateLoadRequest();
        request.AddLoadRequest<CastDef>(BattleTechResourceType.CastDef, employerPortrait, (string id, CastDef castDef) => {
            fp.FlashpointDescriberCastDef = castDef;
            fp.CurStatus = Flashpoint.Status.AVAILABLE;
        });
        request.ProcessRequests();

        return fp;
    }
}