using System;
using System.Collections.Generic;
using System.Linq;
using AlternateBattletechCampaigns.Feature;
using BattleTech;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignIf {
        public string companyHasTag;
        public string companyDoesNotHaveTag;
        public List<string> companyHasAnyTag;
        public List<string> companyHasAllTags;
        public List<string> companyDoesNotHaveTags;
        
        
        public void Validate(string path) {
            if (String.IsNullOrEmpty(companyHasTag) && String.IsNullOrEmpty(companyDoesNotHaveTag) 
                                                               && companyHasAnyTag == null
                                                               && companyHasAllTags == null 
                                                               && companyDoesNotHaveTags == null) {
                CampaignManager.Instance.validationErrors.Add($"{path} must have at least one condition, such as \"companyHasTag\" or its variants.");
            }

            if (companyHasAnyTag != null && companyHasAnyTag.Count < 2) {
                CampaignManager.Instance.validationErrors.Add($"{path}.companyHasAnyTag must have at least two tags if present. If you only want one, use \"companyHasTag\" instead.");
            }

            if (companyHasAllTags != null && companyHasAllTags.Count < 2) {
                CampaignManager.Instance.validationErrors.Add($"{path}.companyHasAllTags must have at least two tags if present. If you only want one, use \"companyHasTag\" instead.");
            }

            if (companyDoesNotHaveTags != null && companyDoesNotHaveTags.Count == 0) {
                CampaignManager.Instance.validationErrors.Add($"{path}.companyDoesNotHaveTags must have at least two tags if present. If you only want one, use \"companyDoesNotHaveTag\" instead.");
            }
        }

        public bool Check()
        {
            var sim = UnityGameInstance.BattleTechGame.Simulation;
            
            if (!String.IsNullOrEmpty(companyHasTag) && !sim.CompanyTags.Contains(companyHasTag)) {
                ABCCore.modLog.Info?.Write($"    Company does not have {companyHasTag}, which is required");
                return false;
            }

            if (!String.IsNullOrEmpty(companyDoesNotHaveTag) && sim.CompanyTags.Contains(companyDoesNotHaveTag)) {
                ABCCore.modLog.Info?.Write($"    Company has {companyHasTag}, which is not allowed");
                return false;
            }

            if (companyHasAnyTag != null && !sim.CompanyTags.Intersect(companyHasAnyTag).Any()) {
                ABCCore.modLog.Info?.Write($"    Company has none of the tags: \"{String.Join("\", \"", companyHasAnyTag.ToArray())}\", any of which is required");
                return false;
            }

            if (companyHasAllTags != null && !companyHasAllTags.Except(sim.CompanyTags).Any()) {
                ABCCore.modLog.Info?.Write($"    Company missing one of: \"{String.Join("\", \"", companyHasAllTags.ToArray())}\", all of which are required");
                return false;
            }

            if (companyDoesNotHaveTags != null && companyDoesNotHaveTags.Intersect(sim.CompanyTags).Any()) {
                ABCCore.modLog.Info?.Write($"    Company has at least one of the tags: \"{String.Join("\", \"", companyDoesNotHaveTags.ToArray())}\", none of which are allowed");
                return false;
            }

            return true;
        }
    }