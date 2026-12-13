using System.Collections.Generic;
using IRBTModUtils.Logging;

namespace AlternateBattletechCampaigns.Feature;

public class CampaignManager
{
  
    private static CampaignManager _instance;
    private bool hasInitialized = false;
    private DeferringLogger logger;
    
    public List<string> validationErrors = new List<string>();
    
    
    public static CampaignManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new CampaignManager();
                _instance.Initialize(ABCCore.modLog);
            }
            return _instance;
        }
    }

    private void Initialize(DeferringLogger logger)
    {
        this.logger = logger;
        hasInitialized = true;
    }
    
    
}