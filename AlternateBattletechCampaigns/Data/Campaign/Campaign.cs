using System;
using System.Collections.Generic;
using AlternateBattletechCampaigns.Feature;
using BattleTech;
using HBS;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class Campaign {
    public string name;
    public CampaignNodes nodes = new CampaignNodes();
    public string beginsAt;

    public static List<string> loadSprites = new List<string>();

    public void Validate(string filepath) {
        if (String.IsNullOrEmpty(name) || String.IsNullOrEmpty(beginsAt)) {
            CampaignManager.Instance.validationErrors.Add($"{filepath} is missing a \"name\" or \"beginsAt\"");
        }

        if (!nodes.ContainsKey("Start")) {
            CampaignManager.Instance.validationErrors.Add($"{name}.nodes[\"Start\"] is required; campaign needs a starting point");
        }

        if (nodes.ContainsKey("Exit")) {
            CampaignManager.Instance.validationErrors.Add($"{name}.nodes[\"Exit\"] is not allowed; it is a reserved name");
        }

        foreach (string nodeKey in nodes.Keys) {
            List<CampaignEntry> node = nodes[nodeKey];
            if (node.Count == 0) {
                CampaignManager.Instance.validationErrors.Add($"{name}.nodes[\"{nodeKey}\"] must have at least one entry");
            }

            for (int i = 0; i < node.Count; i++) {
                node[i].Validate($"{name}.nodes.{nodeKey}.{i}", nodes, i == node.Count - 1);
            }
        }
    }

    public static bool DefExists(BattleTechResourceType type, string id) {
        BattleTechResourceLocator rl = SceneSingletonBehavior<DataManagerUnityInstance>.Instance.DataManager.ResourceLocator;

        if (type == BattleTechResourceType.Sprite) {
            loadSprites.Add(id);
        }
        return rl.EntryByID(id, type) != null;
    }
}