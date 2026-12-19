using System.Collections.Generic;

namespace AlternateBattletechCampaigns.Data;

public class AbcSaveBlock
{
    public List<ActiveCampaign> Campaigns = new List<ActiveCampaign>();
    public bool MigratedFromWiic = false;
    public Dictionary<string, OwnershipOverrides> OwnershipOverrides = new Dictionary<string, OwnershipOverrides>();
    
    void ClearForNewGame()
    {
        Campaigns.Clear();
        MigratedFromWiic = true;
    }
}