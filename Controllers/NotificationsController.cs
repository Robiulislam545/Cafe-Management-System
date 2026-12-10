using CafeSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CafeSystem.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetUnread()
        {
            // For now, assume Admin sees all relevant notifications or use current User ID
            // For this task, "Admin sees system alerts", so we can fetch all or specific to admin.
            // Using generic null for system-wide alerts + User ID logic if needed.
            // Since requirements say "Notify admin", assume current user is admin.
            // We'll pass current userId to filter, but also show global (null userId) ones.
            
            // Actually, for simplicity and meeting the "Admin Dashboard" requirement,
            // we will fetch notifications where UserId is null (System) or matches current User.
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var notifications = await _notificationService.GetUnreadAsync(userId);
            var count = await _notificationService.GetUnreadCountAsync(userId);
            
            return Json(new { count, notifications });
        }

        [HttpPost]
        public async Task<IActionResult> MarkRead(int id)
        {
            await _notificationService.MarkAsReadAsync(id);
            return Ok();
        }
    }
}
