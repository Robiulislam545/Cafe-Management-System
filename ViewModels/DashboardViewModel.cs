using CafeSystem.Models;

namespace CafeSystem.ViewModels
{
    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int ActiveProducts { get; set; }
        public double CustomerSatisfaction { get; set; } // Placeholder
        public List<Order> RecentOrders { get; set; } = new List<Order>();
    }
}
