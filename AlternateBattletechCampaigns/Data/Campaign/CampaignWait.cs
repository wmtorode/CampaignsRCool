using AlternateBattletechCampaigns.Feature;
using BattleTech;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignWait {
    public int days;
    public string workOrder;
    public string sprite;

    public void Validate(string path) {
        if (days < 1) {
            CampaignManager.Instance.validationErrors.Add($"{path}.days must be > 0  (currently {days})");
        }

        if (workOrder == null && sprite != null) {
            CampaignManager.Instance.validationErrors.Add($"{path}.sprite does not make sense without \"workOrder\" also set");
        }

        if (sprite != null && !Campaign.DefExists(BattleTechResourceType.Sprite, sprite)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.sprite \"{sprite}\" does not seem to be a valid sprite");
        }
    }
}