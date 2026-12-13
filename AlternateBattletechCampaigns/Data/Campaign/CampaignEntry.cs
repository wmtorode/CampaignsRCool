using AlternateBattletechCampaigns.Feature;

namespace AlternateBattletechCampaigns.Data.Campaign;

public class CampaignEntry {
    public CampaignIf @if;
    public string @goto;
    public CampaignEvent @event;
    public string video;
    public string reward;
    public CampaignFakeFlashpoint fakeFlashpoint;
    public CampaignContract contract;
    public CampaignConversation conversation;
    public CampaignWait wait;
    public CampaignPopup popup;

    public void Validate(string path, CampaignNodes nodes, bool isLastEntry) {
        int count = 0;
        count += @goto == null ? 0 : 1;
        count += @event == null ? 0 : 1;
        count += video == null ? 0 : 1;
        count += reward == null ? 0 : 1;
        count += fakeFlashpoint == null ? 0 : 1;
        count += contract == null ? 0 : 1;
        count += conversation == null ? 0 : 1;
        count += wait == null ? 0 : 1;
        count += popup == null ? 0 : 1;

        if (count != 1) {
            CampaignManager.Instance.validationErrors.Add($"{path} must have exactly one of [goto, event, video, reward, fakeFlashpoint, contract, conversation, wait, popup]. It has {count} of them");
        }
        if (@goto != null && @goto != "Exit" && !nodes.ContainsKey(@goto)) {
            CampaignManager.Instance.validationErrors.Add($"{path}.goto must point to another node or be \"Exit\"; \"{@goto}\" is unknown");
        }

        @if?.Validate($"{path}.if");
        @event?.Validate($"{path}.event");
        fakeFlashpoint?.Validate($"{path}.fakeFlashpoint");
        contract?.Validate($"{path}.contract", nodes);
        conversation?.Validate($"{path}.conversation");
        wait?.Validate($"{path}.wait");
        popup?.Validate($"{path}.popup");

        if (isLastEntry) {
            if (@goto == null) {
                CampaignManager.Instance.validationErrors.Add($"{path} is the last entry in the node, and is missing \"goto\". You must say what happens next! Use \"goto: Exit\" if this the end of the campaign");
            }

            if ( @if != null) {
                CampaignManager.Instance.validationErrors.Add($"{path} is the last entry in the node, and cannot have an \"if\" clause");
            }
        }
    }
}