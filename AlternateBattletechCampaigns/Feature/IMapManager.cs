using System.Collections.Generic;
using BattleTech;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public interface IMapManager
{

    public bool HandlesSystemOwnership { get; }
    
    public string ActiveCampaignId { get; set; }
    
    public void RedrawMapMarkers(List<MapMarker> markers);
    
    public void AddGlobalContract(Contract contract, string campaignId);
    
    public void ChangeSystemOwnership(StarSystem system, FactionValue factionValue);
    
    public void EndCampaign(string campaignId);
    
}