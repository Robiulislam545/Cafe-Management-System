using System.ComponentModel.DataAnnotations;

namespace CafeSystem.ViewModels
{
    public class SettingsViewModel
    {
        // System Settings
        [Display(Name = "Cafe Name")]
        public string CafeName { get; set; } = string.Empty;

        [Display(Name = "Currency Symbol")]
        public string Currency { get; set; } = "$";

        [Display(Name = "Low Stock Threshold")]
        public int LowStockThreshold { get; set; }

        [Display(Name = "Enable Notifications")]
        public bool AreNotificationsEnabled { get; set; }

        // Admin Profile Settings (Optional for MVP but good to have)
        [Display(Name = "Your Name")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;
        
        [DataType(DataType.Password)]
        [Display(Name = "New Password (leave blank to keep current)")]
        public string? NewPassword { get; set; }
        
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("NewPassword", ErrorMessage = "The password and confirmation password do not match.")]
        public string? ConfirmPassword { get; set; }
    }
}
