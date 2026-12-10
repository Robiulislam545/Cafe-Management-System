using System.ComponentModel.DataAnnotations;

namespace CafeSystem.Models
{
    public class SystemSetting
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Cafe Name")]
        public string CafeName { get; set; } = "Cafe Arena";

        [Display(Name = "Currency Symbol")]
        public string Currency { get; set; } = "$";

        [Display(Name = "Low Stock Threshold")]
        public int LowStockThreshold { get; set; } = 5;

        [Display(Name = "Enable Notifications")]
        public bool AreNotificationsEnabled { get; set; } = true;
    }
}
