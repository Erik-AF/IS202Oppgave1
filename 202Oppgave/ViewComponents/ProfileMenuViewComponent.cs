using _202Oppgave.Services;
using Microsoft.AspNetCore.Mvc;

namespace _202Oppgave.ViewComponents;

public class ProfileMenuViewComponent(ApprovalNotifications notifications) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var counts = await notifications.GetCountsAsync(HttpContext.User);
        return View(counts.Values.Sum());
    }
}
