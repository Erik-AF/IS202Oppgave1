namespace _202Oppgave.ViewModels;

public class PublicActorNeedsViewModel
{
    public List<Models.Entities.Need> Needs { get; set; } = new();
    public Dictionary<int, int> PendingApprovals { get; set; } = new();
}
