using System;
using System.Collections.Generic;
using System.Linq;
using BattleTech;

namespace AlternateBattletechCampaigns.Feature;

public class SystemOwnershipHelper
{

    private static Dictionary<StarSystem, FactionValue> _deferredSystems = new Dictionary<StarSystem, FactionValue>();

    public static void ApplyDeferredOwnershipChanges()
    {
        foreach (var keyval in _deferredSystems)
        {
            ChangeSystemOwnership(keyval.Key, keyval.Value);
        }
        _deferredSystems.Clear();
    }

    public static void ClearDeferredOwnershipChanges()
    {
        _deferredSystems.Clear();
    }

    public static void ChangeSystemOwnership(StarSystem system, FactionValue factionValue, SimGameState simGameState)
    {
        // Starmap is null in post-contract events; this means we can't check nearby systems, and
        // we need to defer applying the new owner until the simgame UI is reattached.
        if (simGameState.Starmap == null) {
            ABCCore.modLog.Info?.Write($"Deferring applyOwner() until Starmap.PopulateMap when we return to simgame");
            _deferredSystems.Add(system, factionValue);
        } else {
            ChangeSystemOwnership(system, factionValue);
        }
    }

    public static void ChangeSystemOwnership(StarSystem system, FactionValue factionValue)
    {
        FactionValue previousOwner = system.OwnerValue;
        ABCCore.modLog.Trace?.Write($"Changing Owners for: {system.Name} to {factionValue}");
        system.Def.OwnerValue = factionValue;
        system.Tags.Remove(GetFactionTag(previousOwner));
        system.Tags.Add(GetFactionTag(factionValue));
        system.Def.contractEmployerIDs = GetEmployersOrTargets(system, UnityGameInstance.BattleTechGame.Simulation, false);
        system.Def.contractTargetIDs = GetEmployersOrTargets(system, UnityGameInstance.BattleTechGame.Simulation, true);
        system.RefreshSystem();
    }
    
    
     private static List<string> GetEmployersOrTargets(StarSystem system, SimGameState Sim, bool targets) {
        try {
            List<string> employees = new List<string>();
            if (Sim.Starmap != null)
            {
                if (targets) employees.Add(FactionEnumeration.GetAuriganPiratesFactionValue().Name);
                
                // If a faction owns the planet, add the owning faction and local government
                if (system.OwnerValue != FactionEnumeration.GetNoFactionValue()) {
                    employees.Add(FactionEnumeration.GetFactionByName("Locals").Name);
                    if (system.OwnerValue != FactionEnumeration.GetFactionByName("Locals")) {
                        employees.Add(system.OwnerValue.Name);
                    }
                }

                // Look across neighboring systems, and add employees of factions that border this system
                List<StarSystem> neighboringWarSystems = Sim.Starmap.GetAvailableNeighborSystem(system);
                
                List<FactionValue> distinctNeighbors = neighboringWarSystems
                    .Select(s => s.OwnerValue)
                    .Where(f => f != FactionEnumeration.GetNoFactionValue() && f != system.OwnerValue 
                                                                            && f != FactionEnumeration.GetFactionByName("Locals"))
                    .Distinct()
                    .ToList();
                

                foreach (FactionValue neighbour in distinctNeighbors)
                {
                    if (!ABCCore.settings.UntargetableFactions.Contains(neighbour.Name))
                    {
                        employees.Add(neighbour.Name);
                    }
                }
                
            }
            return employees;
        }
        catch (Exception ex) {
            ABCCore.modLog.Error?.Write(ex);
            return null;
        }
    }
    
    private static string GetFactionTag(FactionValue factionValue)
    {
        return "planet_faction_" + factionValue.Name.ToLower();
    }
    
}