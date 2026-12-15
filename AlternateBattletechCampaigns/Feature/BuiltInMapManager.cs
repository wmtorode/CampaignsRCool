using System.Collections.Generic;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public class BuiltInMapManager: IMapManager
{
    public void redrawMapMarkers(List<MapMarker> markers)
    {
        ColourfulFlashPoints.Main.clearMapMarkers();
        foreach (var marker in markers)
        {
            ColourfulFlashPoints.Main.addMapMarker(marker);
        }
    }
}