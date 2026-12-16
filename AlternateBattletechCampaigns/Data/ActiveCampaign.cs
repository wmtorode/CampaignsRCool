using BattleTech;
using Newtonsoft.Json;

namespace AlternateBattletechCampaigns.Data;

public class ActiveCampaign
{
    public string campaign;
    public string node = "Start";
    public int nodeIndex = 0;
    public int? entryCountdown;

    [JsonIgnore]
    public Flashpoint fp = null;
    
    [JsonIgnore]
    public WorkOrderEntry_Notification workOrder = null;
    
    [JsonIgnore]
    public string workOrderIndex = null;
}