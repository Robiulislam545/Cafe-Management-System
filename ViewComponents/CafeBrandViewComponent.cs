using CafeSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace CafeSystem.ViewComponents
{
    public class CafeBrandViewComponent : ViewComponent
    {
        private readonly ISystemSettingsService _settingsService;

        public CafeBrandViewComponent(ISystemSettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        public async Task<IViewComponentResult> InvokeAsync(string type = "Full")
        {
            var cafeName = await _settingsService.GetCafeNameAsync();
            
            // Can pass different types: "Full" (Icon + Text), "TextOnly", "Admin" (Admin specific styling)
            ViewBag.CafeName = cafeName;
            ViewBag.Type = type;
            
            return View();
        }
    }
}
