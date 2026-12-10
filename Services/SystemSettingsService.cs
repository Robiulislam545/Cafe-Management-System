using CafeSystem.Data;
using CafeSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeSystem.Services
{
    public interface ISystemSettingsService
    {
        Task<SystemSetting> GetSettingsAsync();
        Task<string> GetCafeNameAsync();
        Task InvalidateCacheAsync(); // Placeholder for future caching
    }

    public class SystemSettingsService : ISystemSettingsService
    {
        private readonly ApplicationDbContext _context;
        // Simple in-memory cache for this request/scoped lifetime or potentially singleton if careful with updates.
        // For now, simpler to fetch from DB or cached per request (Scoped).
        // Since it's scoped, no need for complex caching unless we use IMemoryCache for cross-request.
        // Let's stick to DB fetch for correctness first, optimal for traffic later.
        
        public SystemSettingsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SystemSetting> GetSettingsAsync()
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                // Return default without saving to DB to avoid side effects in GET
                settings = new SystemSetting(); 
            }
            return settings;
        }

        public async Task<string> GetCafeNameAsync()
        {
            var settings = await GetSettingsAsync();
            return settings.CafeName ?? "Cafe Arena";
        }

        public Task InvalidateCacheAsync()
        {
            // Future implementation
            return Task.CompletedTask;
        }
    }
}
