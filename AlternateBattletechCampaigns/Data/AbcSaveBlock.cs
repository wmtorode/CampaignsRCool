using System.Collections.Generic;

namespace AlternateBattletechCampaigns.Data;

public class AbcSaveBlock
{
    List<ActiveCampaign>  campaigns = new List<ActiveCampaign>();
    
    void ClearForNewGame()
    {
        campaigns.Clear();
    }
}