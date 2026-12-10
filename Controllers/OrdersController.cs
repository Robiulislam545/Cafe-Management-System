using CafeSystem.Data;
using CafeSystem.Models;
using CafeSystem.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CafeSystem.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly IRepository<Order> _orderRepo;
        private readonly IRepository<OrderItem> _orderItemRepo;
        private readonly IRepository<Cart> _cartRepo;
        private readonly IRepository<CartItem> _cartItemRepo;
        private readonly IRepository<Product> _productRepo;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly Services.INotificationService _notificationService;

        private readonly ApplicationDbContext _context;

        public OrdersController(
            IRepository<Order> orderRepo,
            IRepository<OrderItem> orderItemRepo,
            IRepository<Cart> cartRepo,
            IRepository<CartItem> cartItemRepo,
            IRepository<Product> productRepo,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            Services.INotificationService notificationService)
        {
            _orderRepo = orderRepo;
            _orderItemRepo = orderItemRepo;
            _cartRepo = cartRepo;
            _cartItemRepo = cartItemRepo;
            _productRepo = productRepo;
            _userManager = userManager;
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            IEnumerable<Order> orders;
            if (User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Cashier"))
            {
                orders = await _orderRepo.GetAllAsync();
            }
            else
            {
                orders = await _orderRepo.FindAsync(o => o.UserId == user.Id);
            }
            
            return View(orders.OrderByDescending(o => o.OrderDate));
        }
        
        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderRepo.GetByIdAsync(id);
            if (order == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (!User.IsInRole("Admin") && !User.IsInRole("Manager") && order.UserId != user.Id)
            {
                return Forbid();
            }

            var items = await _orderItemRepo.FindAsync(oi => oi.OrderId == order.Id);
            order.OrderItems = items.ToList();
            
            foreach(var item in order.OrderItems)
            {
                 item.Product = await _productRepo.GetByIdAsync(item.ProductId);
            }
            
            return View(order);
        }

        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var carts = await _cartRepo.FindAsync(c => c.UserId == user.Id);
            var cart = carts.FirstOrDefault();
            if (cart == null || !cart.CartItems.Any()) 
            {
                var items = cart != null ? await _cartItemRepo.FindAsync(ci => ci.CartId == cart.Id) : new List<CartItem>();
                if (cart != null) cart.CartItems = items.ToList();
                
                if (cart == null || !cart.CartItems.Any())
                    return RedirectToAction("Index", "Cart");
            }
            
            decimal total = 0;
            foreach(var item in cart.CartItems)
            {
                item.Product = await _productRepo.GetByIdAsync(item.ProductId);
                total += item.Product.Price * item.Quantity;
            }

            ViewBag.Total = total;
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var carts = await _cartRepo.FindAsync(c => c.UserId == user.Id);
            var cart = carts.FirstOrDefault();
            if (cart == null) return RedirectToAction("Index", "Cart");

            var items = await _cartItemRepo.FindAsync(ci => ci.CartId == cart.Id);
            var cartItems = items.ToList();
            if (!cartItems.Any()) return RedirectToAction("Index", "Cart");

            // === PART 1: PRE-VALIDATE STOCK BEFORE TRANSACTION ===
            var outOfStockItems = new List<string>();
            decimal total = 0;
            
            foreach (var item in cartItems)
            {
                var product = await _productRepo.GetByIdAsync(item.ProductId);
                if (product == null)
                {
                    outOfStockItems.Add($"Product (ID: {item.ProductId}) not found");
                    continue;
                }
                
                // Load product into cart item for view rendering
                item.Product = product;
                
                // Check stock availability
                if (product.StockQuantity < item.Quantity)
                {
                    outOfStockItems.Add($"{product.Name} (Available: {product.StockQuantity}, Requested: {item.Quantity})");
                }
                
                total += product.Price * item.Quantity;
            }

            // === PART 2: RETURN TO CHECKOUT WITH ERRORS IF VALIDATION FAILS ===
            if (outOfStockItems.Any())
            {
                cart.CartItems = cartItems;
                ViewBag.Total = total;
                
                var errorMessage = "Unable to place order. The following items are out of stock or have insufficient quantity:\n" + 
                                   string.Join("\n", outOfStockItems.Select(item => "• " + item)) +
                                   "\n\nPlease remove these items or reduce quantities in your cart.";
                
                ModelState.AddModelError("", errorMessage);
                TempData["Error"] = errorMessage;
                
                return View("Checkout", cart);
            }

            // === PART 3: PROCEED WITH TRANSACTION ONLY IF VALIDATION PASSED ===
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var productsToUpdate = new List<Product>();

                // Reload products for transaction
                foreach (var item in cartItems)
                {
                    var product = await _productRepo.GetByIdAsync(item.ProductId);
                    productsToUpdate.Add(product);
                }

                // Create Order
                var order = new Order
                {
                    UserId = user.Id,
                    OrderDate = DateTime.UtcNow,
                    TotalAmount = total,
                    OrderStatus = "Pending",
                    PaymentStatus = "Pending"
                };
                await _orderRepo.AddAsync(order);

                // Create OrderItems, Deduct Stock, and Clear Cart
                foreach (var item in cartItems)
                {
                    var product = productsToUpdate.First(p => p.Id == item.ProductId);
                    
                    var orderItem = new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price
                    };
                    await _orderItemRepo.AddAsync(orderItem);

                    product.StockQuantity -= item.Quantity;
                    if (product.StockQuantity == 0) product.IsAvailable = false;
                    
                    // Stock Warning Notification
                    if (product.StockQuantity <= 5) // Low stock threshold hardcoded for now or use settings
                    {
                         await _notificationService.CreateNotificationAsync($"Low Stock Warning: {product.Name} has only {product.StockQuantity} left.", "Stock");
                    }

                    await _productRepo.UpdateAsync(product);
                    
                    await _cartItemRepo.DeleteAsync(item.Id);
                }

                await transaction.CommitAsync();

                // Notification: New Order
                await _notificationService.CreateNotificationAsync($"New Order #{order.Id} placed by {user.FullName} ({total:C})", "Order");
                
                TempData["Success"] = "Order placed successfully!";
                return RedirectToAction("Details", new { id = order.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                
                // Reload cart items for display on error
                var reloadedItems = await _cartItemRepo.FindAsync(ci => ci.CartId == cart.Id);
                cart.CartItems = reloadedItems.ToList();
                foreach (var item in cart.CartItems)
                {
                    item.Product = await _productRepo.GetByIdAsync(item.ProductId);
                }
                
                ViewBag.Total = total;
                ModelState.AddModelError("", "An error occurred while processing your order. Please try again.");
                TempData["Error"] = "An error occurred while processing your order. Please try again.";
                
                return View("Checkout", cart);
            }
        }

        // Admin/Staff Action
        [HttpPost]
        [Authorize(Roles = "Admin,Manager,Cashier")]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var order = await _orderRepo.GetByIdAsync(id);
            if (order != null)
            {
                order.OrderStatus = status;
                if (status == "Completed") order.PaymentStatus = "Paid";
                await _orderRepo.UpdateAsync(order);
                
                // Notification: Order Status Updated (optional, maybe not needed for admin if admin did it, but good for log)
                // actually the user asked for "A new order is placed", "A product stock...", "A new user...", "An order status is updated"
                // So adding it here.
                await _notificationService.CreateNotificationAsync($"Order #{id} updated to {status}", "Order");
            }
            return RedirectToAction("Details", new { id = id });
        }
    }
}
