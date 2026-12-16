using System.Collections.Generic;
using BattleTech;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public class BuiltInMapManager: IMapManager
{
    public void RedrawMapMarkers(List<MapMarker> markers)
    {
        ColourfulFlashPoints.Main.clearMapMarkers();
        foreach (var marker in markers)
        {
            ColourfulFlashPoints.Main.addMapMarker(marker);
        }
    }

    public void AddGlobalContract(Contract contract)
    {
        UnityGameInstance.BattleTechGame.Simulation.GlobalContracts.Add(contract);
    }
}