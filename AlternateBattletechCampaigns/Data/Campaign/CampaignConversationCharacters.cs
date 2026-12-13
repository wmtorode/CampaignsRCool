using BattleTech;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignConversationCharacters {
    public bool Darius = true;
    public bool Farah = true;
    public bool Sumire = true;
    public bool Yang = true;
    public bool Kamea = false;
    public bool Alexander = false;

    public void Apply() {
        
        var sim = UnityGameInstance.BattleTechGame.Simulation;
        
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.DARIUS, Darius);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.FARAH, Farah);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.SUMIRE, Sumire);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.YANG, Yang);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.KAMEA, Kamea);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.ALEXANDER, Alexander);
    }

    public void Reset() {
        
        var sim = UnityGameInstance.BattleTechGame.Simulation;
        
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.DARIUS, true);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.FARAH, true);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.SUMIRE, true);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.YANG, true);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.KAMEA, false);
        sim.SetCharacterVisibility(SimGameState.SimGameCharacterType.ALEXANDER, false);
    }
}