using System.Collections.Generic;
using AlternateBattletechCampaigns.Data;
using AlternateBattletechCampaigns.Data.Campaign;

namespace AlternateBattletechCampaigns.Feature;

public class ActiveCampaignHandler
{
    private Dictionary<string, Campaign> campaigns = new Dictionary<string, Campaign>();


    public void AddCampaign(Campaign campaign)
    {
        campaigns.Add(campaign.name, campaign);
    }
    
    private CampaignEntry GetActiveCampaignEntry(ActiveCampaign campaign)
    {
        return campaigns[campaign.campaign].nodes[campaign.node][campaign.nodeIndex];
    }
}