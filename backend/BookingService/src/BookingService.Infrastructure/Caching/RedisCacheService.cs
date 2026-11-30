using BookingService.Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;
using System.Text.Json;

namespace BookingService.Infrastructure.Caching
{
    /// <inheritdoc />
    public class RedisCacheService(IDistributedCache cache, IConnectionMultiplexer redis) : ICacheService
    {
        private readonly IDistributedCache _cache = cache;
        private readonly IConnectionMultiplexer _redis = redis;

        /// <inheritdoc />
        public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan expiration)
        {
            var cachedData = await _cache.GetStringAsync(key);
            if (!string.IsNullOrEmpty(cachedData))
            {
                return JsonSerializer.Deserialize<T>(cachedData);
            }

            var data = await factory();
            if (data != null)
            {
                var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration };

                await _cache.SetStringAsync(key, JsonSerializer.Serialize(data), options);
            }

            return data;
        }

        /// <inheritdoc />
        public async Task<bool> TryLockSeatAsync(Guid showId, string seatNo, TimeSpan expiration)
        {
            var db = _redis.GetDatabase();
            string lockKey = $"lock_show_{showId}_seat_{seatNo}";

            // StringSetAsync with When.NotExists is a single ATOMIC operation in Redis.
            // It returns true only if the key was successfully set (i.e., it didn't exist).
            return await db.StringSetAsync(lockKey, "locked", expiration, When.NotExists);
        }

        /// <inheritdoc />
        public async Task ReleaseSeatLockAsync(Guid showId, string seatNo)
        {
            var db = _redis.GetDatabase();
            await db.KeyDeleteAsync($"lock_show_{showId}_seat_{seatNo}");
        }
    }
}