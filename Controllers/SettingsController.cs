using CafeSystem.Data;
using CafeSystem.Models;
using CafeSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly Services.ISystemSettingsService _settingsService;

        public SettingsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, Services.ISystemSettingsService settingsService)
        {
            _context = context;
            _userManager = userManager;
            _settingsService = settingsService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Fetch System Settings (Singleton record)
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new SystemSetting(); // Defaults
                _context.SystemSettings.Add(settings);
                await _context.SaveChangesAsync();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var model = new SettingsViewModel
            {
                CafeName = settings.CafeName,
                Currency = settings.Currency,
                LowStockThreshold = settings.LowStockThreshold,
                AreNotificationsEnabled = settings.AreNotificationsEnabled,
                FullName = user.FullName ?? "",
                Email = user.Email ?? ""
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(SettingsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            // Update System Settings
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new SystemSetting();
                _context.SystemSettings.Add(settings);
            }

            settings.CafeName = model.CafeName;
            settings.Currency = model.Currency;
            settings.LowStockThreshold = model.LowStockThreshold;
            settings.AreNotificationsEnabled = model.AreNotificationsEnabled;

            // Update User Profile
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                user.FullName = model.FullName;
                user.Email = model.Email;
                user.UserName = model.Email; // Keep sync if desired, or separate.
                
                if (!string.IsNullOrWhiteSpace(model.NewPassword))
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error.Description);
                        }
                        return View("Index", model);
                    }
                }
                
                await _userManager.UpdateAsync(user);
            }

            await _context.SaveChangesAsync();
            await _settingsService.InvalidateCacheAsync();
            TempData["Success"] = "Settings updated successfully!";
            return RedirectToAction("Index");
        }
    }
}
