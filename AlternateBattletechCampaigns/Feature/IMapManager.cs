using System.Collections.Generic;
using BattleTech;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public interface IMapManager
{
    
    public void RedrawMapMarkers(List<MapMarker> markers);
    
    public void AddGlobalContract(Contract contract);
    
}