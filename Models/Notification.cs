using System.ComponentModel.DataAnnotations;
using CafeSystem.Models;

namespace CafeSystem.Models
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Message { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = "General"; // Order, Stock, User

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Optional: Link to a specific user (e.g. for user-specific notifications)
        // For Admin global notifications, this might be null or a specific admin ID.
        // For this requirement ("Notify admin"), we can leave it null for "Global Admin Notification"
        // or assign it to all admins. Simple approach: Null = System/Admin notification.
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }
        
        // Optional links to entities
        public int? RelatedEntityId { get; set; } // OrderId, ProductId etc.
    }
}
