using System.Collections.Generic;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public interface IMapManager
{
    
    public void redrawMapMarkers(List<MapMarker> markers);
    
    
}