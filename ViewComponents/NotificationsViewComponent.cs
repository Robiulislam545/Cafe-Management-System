using CafeSystem.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CafeSystem.ViewComponents
{
    public class NotificationsViewComponent : ViewComponent
    {
        private readonly INotificationService _notificationService;

        public NotificationsViewComponent(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            // Assuming we display recent unread items in the list, or just the count.
            // The Layout usually calls InvokeAsync. We can return a view with the list and count.
            var notifications = await _notificationService.GetUnreadAsync(userId);
            var count = await _notificationService.GetUnreadCountAsync(userId);
            
            ViewBag.UnreadCount = count;
            return View(notifications);
        }
    }
}
