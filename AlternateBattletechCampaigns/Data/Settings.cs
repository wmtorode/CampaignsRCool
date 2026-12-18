using System.Collections.Generic;
using ColourfulFlashPoints.Data;

namespace AlternateBattletechCampaigns.Data;

public class Settings
{
    public bool debugLogging = false;
    public FpMarker mapMarker = new FpMarker();
    public List<string> UntargetableFactions = new List<string>();
}