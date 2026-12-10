using CafeSystem.Models;
using CafeSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CafeSystem.Repositories;

namespace CafeSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IRepository<Order> _orderRepo;
        private readonly IRepository<Product> _productRepo;

        public AdminController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IRepository<Order> orderRepo, IRepository<Product> productRepo)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _orderRepo = orderRepo;
            _productRepo = productRepo;
        }

        public async Task<IActionResult> Dashboard()
        {
            // 1. Fetch Data
            var allOrders = (await _orderRepo.GetAllAsync()).ToList();
            var allProducts = await _productRepo.GetAllAsync();

            // 2. Calculate Stats
            // Revenue: Sum of TotalAmount for Completed orders (checking both status and payment for robustness, or just OrderStatus as requested)
            // Request said: "Orders.Where(Status == "Completed").Sum(TotalAmount)"
            var revenue = allOrders
                .Where(o => o.OrderStatus == "Completed")
                .Sum(o => o.TotalAmount);

            var totalOrders = allOrders.Count();
            
            var activeProducts = allProducts.Count(p => p.StockQuantity > 0);

            // 3. Get Recent Orders
            var recentOrders = allOrders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToList();

            // 4. Load User info for recent orders
            foreach (var order in recentOrders)
            {
                if (!string.IsNullOrEmpty(order.UserId))
                {
                    order.User = await _userManager.FindByIdAsync(order.UserId);
                }
            }

            // 5. Build ViewModel
            var model = new DashboardViewModel
            {
                TotalRevenue = revenue,
                TotalOrders = totalOrders,
                ActiveProducts = activeProducts,
                CustomerSatisfaction = 4.8, // Placeholder as requested
                RecentOrders = recentOrders
            };

            return View(model);
        }

        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.ToListAsync();
            var userRoles = new Dictionary<string, IList<string>>();

            foreach (var user in users)
            {
                userRoles[user.Id] = await _userManager.GetRolesAsync(user);
            }

            ViewBag.UserRoles = userRoles;
            return View(users);
        }
        
        // Simple Role Toggling for MVP
        public async Task<IActionResult> ManageRoles(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var roles = await _roleManager.Roles.ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(user);

            var model = new UserRolesViewModel
            {
                UserId = user.Id,
                Email = user.Email,
                Roles = roles.Select(r => new RoleSelection
                {
                    RoleName = r.Name,
                    IsSelected = userRoles.Contains(r.Name)
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ManageRoles(UserRolesViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return NotFound();

            var userRoles = await _userManager.GetRolesAsync(user);
            
            // Add selected roles
            var selectedRoles = model.Roles.Where(x => x.IsSelected).Select(x => x.RoleName);
            var result = await _userManager.AddToRolesAsync(user, selectedRoles.Except(userRoles));
            
            // Remove unselected roles
            if (result.Succeeded)
            {
                var removedRoles = userRoles.Except(selectedRoles);
                await _userManager.RemoveFromRolesAsync(user, removedRoles);
            }

            return RedirectToAction("Users");
        }
    }
}
