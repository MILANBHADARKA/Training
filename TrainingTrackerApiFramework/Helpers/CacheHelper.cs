// Module Name: CacheHelper.cs
// Purpose: Thread-safe server-side in-memory cache helper for read endpoints.
// Description: Wraps System.Runtime.Caching.MemoryCache with generic GetOrSet retrieval and
//              prefix/key-based cache invalidation on write operations.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;

namespace TrainingTrackerApiFramework.Helpers
{
    /// <summary>
    /// Manages server-side in-memory caching for Web API queries.
    /// </summary>
    public static class CacheHelper
    {
        private static readonly ObjectCache Cache = MemoryCache.Default;

        /// <summary>
        /// Fetches cached entry by key or executes factory delegate and caches result.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch, BLModule
        /// Process Logic:
        /// 1. Returns cached typed object if key exists.
        /// 2. Executes fetchFunction() on cache miss and stores result with TTL policy.
        /// </remarks>
        /// <typeparam name="T">Cached payload type.</typeparam>
        /// <param name="key">Unique cache key.</param>
        /// <param name="fetchFunction">Factory delegate executed on cache miss.</param>
        /// <param name="durationSeconds">Absolute expiration duration in seconds.</param>
        /// <returns>Cached or freshly queried item.</returns>
        public static T GetOrSet<T>(string key, Func<T> fetchFunction, int durationSeconds = 60)
        {
            if (Cache.Contains(key))
            {
                object existing = Cache.Get(key);
                if (existing is T typed)
                {
                    return typed;
                }
            }

            T fresh = fetchFunction();
            if (fresh != null)
            {
                var policy = new CacheItemPolicy
                {
                    AbsoluteExpiration = DateTimeOffset.UtcNow.AddSeconds(durationSeconds)
                };
                Cache.Set(key, fresh, policy);
            }

            return fresh;
        }

        /// <summary>
        /// Removes a specific cache entry when data changes.
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AfterSave(), BLBatch.Delete(), BLModule.AfterSave()
        /// Process Logic:
        /// 1. Removes matching cache key from MemoryCache if present.
        /// </remarks>
        /// <param name="key">Cache key to evict.</param>
        public static void Invalidate(string key)
        {
            if (Cache.Contains(key))
            {
                Cache.Remove(key);
            }
        }

        /// <summary>
        /// Removes all cache entries starting with a given prefix (e.g. paged cache keys).
        /// </summary>
        /// <remarks>
        /// Called from: BLBatch.AfterSave(), BLBatch.Delete()
        /// Process Logic:
        /// 1. Enumerates matching cache keys by prefix and removes each one.
        /// </remarks>
        /// <param name="prefix">Cache key prefix.</param>
        public static void InvalidateByPrefix(string prefix)
        {
            List<string> keys = Cache.Select(kvp => kvp.Key)
                                     .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                                     .ToList();

            foreach (string key in keys)
            {
                Cache.Remove(key);
            }
        }
    }
}
