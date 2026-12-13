using System;
using AlternateBattletechCampaigns.Feature;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignConversation {
    public string id;
    public string header;
    public string subheader;
    public CampaignConversationCharacters characters = new CampaignConversationCharacters();

    public void Validate(string path) {
        if (String.IsNullOrEmpty(id) || String.IsNullOrEmpty(header) || String.IsNullOrEmpty(subheader)) {
            CampaignManager.Instance.validationErrors.Add($"{path} must have all of [id, header, subheader]");
            return;
        }
    }
}