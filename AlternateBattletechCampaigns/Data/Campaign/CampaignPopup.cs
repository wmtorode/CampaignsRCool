using AlternateBattletechCampaigns.Feature;
using BattleTech;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignPopup {
    public string title;
    public string sprite;
    public string message;

    public void Validate(string path) {
        if (title == null || sprite == null || message == null) {
            CampaignManager.Instance.validationErrors.Add($"{path} must have all of [title, sprite, message]");
        }

        if (!Campaign.DefExists(BattleTechResourceType.Sprite, sprite)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.sprite \"{sprite}\" does not seem to be a valid sprite");
        }
    }
}