using System;
using System.Collections.Generic;
using System.Linq;
using BattleTech;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Feature;

public class BuiltInMapManager: IMapManager
{
    public bool HandlesSystemOwnership => true;
    public string ActiveCampaignId { get; set; }

    public void RedrawMapMarkers(List<MapMarker> markers)
    {
        ColourfulFlashPoints.Main.clearMapMarkers();
        foreach (var marker in markers)
        {
            ColourfulFlashPoints.Main.addMapMarker(marker);
        }
    }

    public void AddGlobalContract(Contract contract, string campaignId)
    {
        UnityGameInstance.BattleTechGame.Simulation.GlobalContracts.Add(contract);
    }

    public void ChangeSystemOwnership(StarSystem system, FactionValue factionValue)
    {
        SystemOwnershipHelper.ChangeSystemOwnership(system, factionValue, UnityGameInstance.BattleTechGame.Simulation);
    }

    public void EndCampaign(string campaignId)
    {
        // Nothing to do
    }
    
   
}