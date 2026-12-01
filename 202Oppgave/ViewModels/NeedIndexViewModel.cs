namespace _202Oppgave.ViewModels;

public class NeedIndexViewModel
{
    public List<Models.Need> Needs { get; set; } = new();
    public Dictionary<int, List<string>> AllocatedResources { get; set; } = new();
    public Dictionary<int, int> PendingApprovals { get; set; } = new();
}
