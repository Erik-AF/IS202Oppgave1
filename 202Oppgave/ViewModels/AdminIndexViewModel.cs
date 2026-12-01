namespace _202Oppgave.ViewModels;

public class AdminIndexViewModel
{
    public string SelectedTable { get; set; } = "behov";
    public List<Models.Entities.Need> Needs { get; set; } = new();
    public List<AdminUserRow>? Users { get; set; }
    public List<AdminResourceRow>? Resources { get; set; }
    public int UserCount { get; set; }
    public int ResourceCount { get; set; }
}

public class AdminUserRow
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
}

public class AdminResourceRow
{
    public string Type { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string Status { get; set; } = string.Empty;
}
