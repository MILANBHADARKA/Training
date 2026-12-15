// Module Name: CacheService.cs
// Purpose: Server-side in-memory caching service.
// Description: Wraps MemoryCache to provide typed get-or-set data caching with configurable
//              Time-To-Live (TTL) and programmatic cache invalidation on write operations.
// Author: Milan Bhadarka

using System;
using System.Runtime.Caching;

namespace BasicApiDemoFramework.Services
{
    /// <summary>
    /// Provides thread-safe in-memory caching for API query performance optimization.
    /// </summary>
    public static class CacheService
    {
        private static readonly ObjectCache Cache = MemoryCache.Default;

        /// <summary>
        /// Retrieves an item from cache if present; otherwise executes the factory function,
        /// stores the result, and returns it.
        /// </summary>
        /// <remarks>
        /// Called from: BatchesController, ReconciliationController
        /// Process Logic:
        /// 1. Checks if cache contains the specified key.
        /// 2. If found, returns the cached object directly.
        /// 3. If missing, executes fetchFunction() to query the database.
        /// 4. Stores retrieved data into MemoryCache with specified TTL.
        /// 5. Returns retrieved data.
        /// </remarks>
        /// <typeparam name="T">The type of the item being cached.</typeparam>
        /// <param name="key">Unique cache key.</param>
        /// <param name="fetchFunction">Delegate producing data if cache misses.</param>
        /// <param name="durationSeconds">Cache validity duration in seconds (default 120s).</param>
        /// <returns>The cached or freshly fetched value.</returns>
        public static T GetOrSet<T>(string key, Func<T> fetchFunction, int durationSeconds = 120)
        {
            if (Cache.Contains(key))
            {
                var cachedItem = Cache.Get(key);
                if (cachedItem is T typedItem)
                {
                    return typedItem;
                }
            }

            T freshData = fetchFunction();
            if (freshData != null)
            {
                var policy = new CacheItemPolicy
                {
                    AbsoluteExpiration = DateTimeOffset.UtcNow.AddSeconds(durationSeconds)
                };
                Cache.Set(key, freshData, policy);
            }

            return freshData;
        }

        /// <summary>
        /// Programmatically removes an entry from the cache (used upon POST/PUT/DELETE operations).
        /// </summary>
        /// <remarks>
        /// Called from: Controllers after data mutations
        /// Process Logic:
        /// 1. Checks if key exists in memory cache.
        /// 2. Removes key to force fresh database read on subsequent requests.
        /// </remarks>
        /// <param name="key">The cache key to invalidate.</param>
        public static void Invalidate(string key)
        {
            if (Cache.Contains(key))
            {
                Cache.Remove(key);
            }
        }
    }
}
