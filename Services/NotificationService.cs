using CafeSystem.Data;
using CafeSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeSystem.Services
{
    public interface INotificationService
    {
        Task CreateNotificationAsync(string message, string type, string? userId = null);
        Task<IEnumerable<Notification>> GetUnreadAsync(string? userId = null);
        Task MarkAsReadAsync(int id);
        Task<int> GetUnreadCountAsync(string? userId = null);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task CreateNotificationAsync(string message, string type, string? userId = null)
        {
            var notification = new Notification
            {
                Message = message,
                Type = type,
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Notification>> GetUnreadAsync(string? userId = null)
        {
            return await _context.Notifications
                .Where(n => !n.IsRead && (n.UserId == null || n.UserId == userId))
                .OrderByDescending(n => n.CreatedAt)
                .Take(10) // Limit for UI dropdown
                .ToListAsync();
        }

        public async Task MarkAsReadAsync(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification != null)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }
        }
        
        public async Task<int> GetUnreadCountAsync(string? userId = null)
        {
             return await _context.Notifications
                .CountAsync(n => !n.IsRead && (n.UserId == null || n.UserId == userId));
        }
    }
}
