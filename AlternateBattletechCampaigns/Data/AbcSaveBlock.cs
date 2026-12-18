using System.Collections.Generic;

namespace AlternateBattletechCampaigns.Data;

public class AbcSaveBlock
{
    public List<ActiveCampaign> Campaigns = new List<ActiveCampaign>();
    public bool MigratedFromWiic = false;
    public List<OwnershipOverrides> OwnershipOverrides = new List<OwnershipOverrides>();
    
    void ClearForNewGame()
    {
        Campaigns.Clear();
        MigratedFromWiic = true;
    }
}