using Dalamud.Plugin.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CharacterSelectPlugin
{
    /// <summary>
    /// Manages fetching and caching CS+ names for other players.
    /// Used for shared name replacement feature.
    /// </summary>
    public class SharedNameManager : IDisposable
    {
        private readonly Plugin plugin;
        private readonly IPluginLog log;
        private readonly HttpClient httpClient;

        private readonly Dictionary<string, SharedNameEntry?> nameCache = new();
        // Names from Simple Heels tags, checked before the server's
        private readonly Dictionary<string, SharedNameEntry?> tagNames = new();
        private readonly object cacheLock = new();
        private readonly HashSet<string> pendingLookups = new();
        private readonly object pendingLock = new();

        private DateTime lastLookupTime = DateTime.MinValue;
        private static readonly TimeSpan LookupCooldown = TimeSpan.FromMilliseconds(500); // Reduced for faster initial name display
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan NegativeCacheDuration = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan PositiveRefreshInterval = TimeSpan.FromSeconds(10);
        // Negative cache refresh every 60s (vs positive's 10s). Non-CS+ nearby players are the vast
        // majority of lookups, and re-checking them every 10s dominates server load without any benefit
        // for the common case. Cost: newly-opted-in users take up to 60s to appear to nearby clients
        // (already-cached hits still update on the 10s positive path).
        private static readonly TimeSpan NegativeRefreshInterval = TimeSpan.FromSeconds(60);

        private const string ApiBaseUrl = "https://character-select-profile-server-production.up.railway.app";
        private const int MaxBatchSize = 30; // Increased to reduce number of batches needed

        private bool inFailureState;

        public class SharedNameEntry
        {
            public string CSName { get; set; } = "";
            public Vector3 NameplateColor { get; set; } = Vector3.One;
            public Vector3 NameTextColor { get; set; } = Vector3.One;
            public DateTime CachedAt { get; set; }
            public bool IsNegativeCache { get; set; } // True if we know there's no profile
        }

        public SharedNameManager(Plugin plugin, IPluginLog log)
        {
            this.plugin = plugin;
            this.log = log;
            this.httpClient = new HttpClient();
            this.httpClient.Timeout = TimeSpan.FromSeconds(10);
            this.httpClient.DefaultRequestHeaders.Add("X-Plugin-Auth", "cs-plus-gallery-client");
            this.httpClient.DefaultRequestHeaders.Add("User-Agent", "CharacterSelectPlus/1.2.0");
        }

        /// <summary>Queues a character for name lookup. Re-queues after refresh interval.</summary>
        public void QueueLookup(string physicalCharacterName)
        {
            if (string.IsNullOrEmpty(physicalCharacterName))
                return;

            lock (cacheLock)
            {
                if (GetTagName(physicalCharacterName) != null)
                    return;

                if (nameCache.TryGetValue(physicalCharacterName, out var entry))
                {
                    if (entry != null)
                    {
                        var age = DateTime.Now - entry.CachedAt;
                        var maxDuration = entry.IsNegativeCache ? NegativeCacheDuration : CacheDuration;
                        var refreshInterval = entry.IsNegativeCache ? NegativeRefreshInterval : PositiveRefreshInterval;

                        if (age < maxDuration && age < refreshInterval)
                            return;
                    }
                }
            }

            lock (pendingLock)
            {
                pendingLookups.Add(physicalCharacterName);
            }
        }

        // Call inside cacheLock
        private SharedNameEntry? GetTagName(string physicalName) =>
            tagNames.TryGetValue(physicalName, out var entry) && entry != null && DateTime.Now - entry.CachedAt <= CacheDuration
                ? entry : null;

        // Returns true when a shown name changed
        public bool UpdateTagNames(Dictionary<string, SharedNameEntry?> found, HashSet<string> visible)
        {
            bool changed = false;
            lock (cacheLock)
            {
                foreach (var (physicalName, entry) in found)
                {
                    var old = GetTagName(physicalName);
                    if (old == null || old.CSName != entry!.CSName || old.NameplateColor != entry.NameplateColor || old.NameTextColor != entry.NameTextColor)
                        changed = true;
                    tagNames[physicalName] = entry;
                }

                foreach (var physicalName in tagNames.Keys.Where(n => !found.ContainsKey(n)).ToList())
                {
                    if (visible.Contains(physicalName))
                    {
                        // Tag was taken away, so the server's saved name is out of date too
                        nameCache[physicalName] = new SharedNameEntry { CachedAt = DateTime.Now, IsNegativeCache = true };
                    }
                    else if (GetTagName(physicalName) != null)
                    {
                        continue; // out of range, kept like a server name
                    }

                    tagNames.Remove(physicalName);
                    changed = true;
                }
            }
            return changed;
        }

        public bool ClearTagNames()
        {
            lock (cacheLock)
            {
                bool any = tagNames.Count > 0;
                tagNames.Clear();
                return any;
            }
        }

        /// <summary>Gets a cached CS+ name. Returns null if not found or user is blocked.</summary>
        public SharedNameEntry? GetCachedName(string physicalCharacterName)
        {
            if (string.IsNullOrEmpty(physicalCharacterName))
                return null;

            if (plugin.Configuration.BlockedCSUsers.Contains(physicalCharacterName))
                return null;

            lock (cacheLock)
            {
                if (GetTagName(physicalCharacterName) is { } tagEntry)
                    return tagEntry;

                if (nameCache.TryGetValue(physicalCharacterName, out var entry))
                {
                    if (entry == null)
                        return null;

                    var duration = entry.IsNegativeCache ? NegativeCacheDuration : CacheDuration;
                    if (DateTime.Now - entry.CachedAt > duration)
                    {
                        nameCache.Remove(physicalCharacterName);
                        return null;
                    }

                    if (entry.IsNegativeCache)
                        return null;

                    return entry;
                }
            }

            return null;
        }

        /// <summary>Gets a cached CS+ name by character name only (without world).</summary>
        public SharedNameEntry? GetCachedNameByCharacterName(string characterName)
        {
            if (string.IsNullOrEmpty(characterName))
                return null;

            lock (cacheLock)
            {
                foreach (var kvp in tagNames.Concat(nameCache))
                {
                    var atIndex = kvp.Key.IndexOf('@');
                    if (atIndex <= 0)
                        continue;

                    var cachedCharName = kvp.Key.Substring(0, atIndex);
                    if (cachedCharName.Equals(characterName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (plugin.Configuration.BlockedCSUsers.Contains(kvp.Key))
                            continue;

                        var entry = kvp.Value;
                        if (entry == null || entry.IsNegativeCache)
                            continue;

                        var duration = entry.IsNegativeCache ? NegativeCacheDuration : CacheDuration;
                        if (DateTime.Now - entry.CachedAt > duration)
                            continue;

                        return entry;
                    }
                }
            }

            return null;
        }

        /// <summary>Searches text for any cached character name and returns the match.</summary>
        public (SharedNameEntry entry, string originalName)? FindCachedNameInText(string text, string? excludeName = null)
        {
            if (string.IsNullOrEmpty(text))
                return null;

            lock (cacheLock)
            {
                foreach (var kvp in tagNames.Concat(nameCache))
                {
                    var atIndex = kvp.Key.IndexOf('@');
                    if (atIndex <= 0)
                        continue;

                    var cachedCharName = kvp.Key.Substring(0, atIndex);

                    if (!string.IsNullOrEmpty(excludeName) &&
                        cachedCharName.Equals(excludeName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (plugin.Configuration.BlockedCSUsers.Contains(kvp.Key))
                        continue;

                    // Use word boundary check to avoid substring matches (e.g., "Alice" matching "Alexis")
                    if (ContainsFullName(text, cachedCharName))
                    {
                        var entry = kvp.Value;
                        if (entry == null || entry.IsNegativeCache)
                            continue;

                        var duration = entry.IsNegativeCache ? NegativeCacheDuration : CacheDuration;
                        if (DateTime.Now - entry.CachedAt > duration)
                            continue;

                        return (entry, cachedCharName);
                    }
                }
            }

            return null;
        }

        /// <summary>Checks if name is a full match (not substring of another word).</summary>
        private bool ContainsFullName(string text, string name)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(name))
                return false;

            var index = text.IndexOf(name, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return false;

            // Check character before (must not be a letter)
            if (index > 0)
            {
                var charBefore = text[index - 1];
                if (char.IsLetter(charBefore))
                    return false;
            }

            // Check character after
            var endIndex = index + name.Length;
            if (endIndex < text.Length)
            {
                var charAfter = text[endIndex];
                if (char.IsLetter(charAfter))
                {
                    // Special case: Cross-world names may have world appended directly
                    // e.g., "Alice SmithBalmung" when the cross-world icon is stripped.
                    // If the name is a full "FirstName LastName" (contains space) and
                    // what follows starts with uppercase (world name), allow it.
                    if (name.Contains(' ') && char.IsUpper(charAfter))
                    {
                        return true;
                    }
                    return false;
                }
            }

            return true;
        }

        /// <summary>Process pending lookups. Call periodically.</summary>
        public async Task ProcessPendingLookups()
        {
            if (!Plugin.IsServerEnabled())
                return;
            if (DateTime.Now - lastLookupTime < LookupCooldown)
                return;

            List<string> batch;
            lock (pendingLock)
            {
                if (pendingLookups.Count == 0)
                    return;

                batch = new List<string>(pendingLookups);
                if (batch.Count > MaxBatchSize)
                    batch = batch.GetRange(0, MaxBatchSize);

                foreach (var name in batch)
                    pendingLookups.Remove(name);
            }

            lastLookupTime = DateTime.Now;

            try
            {
                await PerformBatchLookup(batch);
            }
            catch (Exception ex)
            {
                // Don't re-queue on failure - prevents retry storm
                // Stale refresh will naturally retry later
                if (!inFailureState)
                {
                    inFailureState = true;
                    log.Debug($"Shared name lookup failing: {ex.Message}. Suppressing further messages until recovery.");
                }
            }
        }

        private async Task PerformBatchLookup(List<string> characters)
        {
            if (characters.Count == 0)
                return;

            var requestBody = new { characters };
            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync($"{ApiBaseUrl}/names/lookup", content);

            if (!response.IsSuccessStatusCode)
            {
                if (!inFailureState)
                {
                    inFailureState = true;
                    log.Debug($"Names lookup returned {response.StatusCode}. Suppressing further messages until recovery.");
                }
                return;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<LookupResponse>(responseJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Results == null)
                return;

            if (inFailureState)
            {
                inFailureState = false;
                log.Debug("Shared name lookup recovered.");
            }

            lock (cacheLock)
            {
                foreach (var kvp in result.Results)
                {
                    var entry = new SharedNameEntry
                    {
                        CSName = kvp.Value.CsName,
                        NameplateColor = ParseColor(kvp.Value.NameplateColor),
                        CachedAt = DateTime.Now,
                        IsNegativeCache = false
                    };
                    nameCache[kvp.Key] = entry;
                }

                // Update cache for names that returned no result
                // Important: This MUST overwrite existing positive entries when server returns nothing
                // (e.g., user enabled ExcludeFromNameSync)
                foreach (var name in characters)
                {
                    if (!result.Results.ContainsKey(name))
                    {
                        nameCache[name] = new SharedNameEntry
                        {
                            CachedAt = DateTime.Now,
                            IsNegativeCache = true
                        };
                    }
                }
            }

        }

        private Vector3 ParseColor(float[]? colorArray)
        {
            if (colorArray == null || colorArray.Length < 3)
                return Vector3.One;

            return new Vector3(colorArray[0], colorArray[1], colorArray[2]);
        }

        /// <summary>Clear all cached data.</summary>
        public void ClearCache()
        {
            lock (cacheLock)
            {
                nameCache.Clear();
                tagNames.Clear();
            }

            lock (pendingLock)
            {
                pendingLookups.Clear();
            }
        }

        /// <summary>
        /// Queues all cached entries that are past their refresh interval.
        /// Call this periodically to ensure names refresh even without nameplate updates.
        /// </summary>
        public void QueueStaleEntriesForRefresh()
        {
            var namesToQueue = new List<string>();

            lock (cacheLock)
            {
                foreach (var kvp in nameCache)
                {
                    var entry = kvp.Value;
                    if (entry == null) continue;

                    var age = DateTime.Now - entry.CachedAt;
                    var refreshInterval = entry.IsNegativeCache ? NegativeRefreshInterval : PositiveRefreshInterval;

                    if (age >= refreshInterval)
                    {
                        namesToQueue.Add(kvp.Key);
                        // Update timestamp NOW to prevent re-queuing until next interval
                        entry.CachedAt = DateTime.Now;
                    }
                }
            }

            if (namesToQueue.Count > 0)
            {
                lock (pendingLock)
                {
                    foreach (var name in namesToQueue)
                    {
                        if (!pendingLookups.Contains(name))
                        {
                            pendingLookups.Add(name);
                        }
                    }
                }
            }
        }

        public void Dispose()
        {
            httpClient?.Dispose();
        }

        private class LookupResponse
        {
            public Dictionary<string, LookupEntry> Results { get; set; } = new();
        }

        private class LookupEntry
        {
            public string CsName { get; set; } = "";
            public float[]? NameplateColor { get; set; }
        }
    }
}
