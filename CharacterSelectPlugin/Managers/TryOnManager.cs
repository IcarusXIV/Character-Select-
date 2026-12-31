using System;
using System.Collections.Generic;
using System.Linq;
using CharacterSelectPlugin.Windows;
using Newtonsoft.Json.Linq;

namespace CharacterSelectPlugin.Managers
{
    // Wears another character's outfit without switching character
    public sealed class TryOnManager
    {
        private const string Source = "Character Select+ Try On";
        private const int PenumbraKey = 0x43535454;
        private const uint GlamourerKey = 0x43535454;

        // Glamourer ApplyFlag
        private const ulong Once = 0x01;
        private const ulong Equipment = 0x02;
        private const ulong Customization = 0x04;

        private static readonly (string Slot, uint Index)[] KeepableSlots =
        {
            ("Head", 0), ("Ears", 5), ("Neck", 6), ("Wrists", 7), ("RFinger", 8), ("LFinger", 9), ("Glasses", 16)
        };

        private readonly Plugin plugin;
        private readonly List<string> modsSet = new();
        private readonly Dictionary<string, (bool, bool, int, Dictionary<string, List<string>>)> replacedTemps = new();
        private Guid collectionId;
        private string savedLook = "";

        public Guid? DesignId { get; private set; }
        public string DesignName { get; private set; } = "";

        // Mods on for the try on, with their options.
        public IReadOnlyDictionary<string, Dictionary<string, List<string>>> ModsOn { get; private set; } =
            new Dictionary<string, Dictionary<string, List<string>>>();

        public TryOnManager(Plugin plugin) => this.plugin = plugin;

        public void Start(Character owner, CharacterDesign design)
        {
            Stop(redraw: false);

            try
            {
                var player = Plugin.ObjectTable.LocalPlayer;
                if (player == null) return;
                int index = player.ObjectIndex;

                var designs = Plugin.PluginInterface.GetIpcSubscriber<Dictionary<Guid, string>>("Glamourer.GetDesignList.V2").InvokeFunc();
                var glamourerName = GetGlamourerDesign(design);
                var glamourerId = Guid.TryParse(glamourerName, out var id) && designs.ContainsKey(id)
                    ? id
                    : designs.FirstOrDefault(d => string.Equals(d.Value, glamourerName, StringComparison.OrdinalIgnoreCase)).Key;
                if (glamourerId == Guid.Empty)
                {
                    Plugin.ChatGui.PrintError(glamourerName.Length == 0
                        ? $"[Character Select+] Can't try on {design.Name}: it has no Glamourer design set."
                        : $"[Character Select+] Can't try on {design.Name}: Glamourer has no design called \"{glamourerName}\".");
                    return;
                }

                var (stateResult, look) = Plugin.PluginInterface.GetIpcSubscriber<int, uint, (int, string?)>("Glamourer.GetStateBase64").InvokeFunc(index, 0);
                if (stateResult != 0 || string.IsNullOrEmpty(look))
                {
                    Plugin.ChatGui.PrintError($"[Character Select+] Can't try on {design.Name}: Glamourer couldn't read your current look.");
                    return;
                }

                var own = GetState(index);

                savedLook = look;
                DesignId = design.Id;
                DesignName = design.Name;

                SetMods(owner, design);

                // The keyed apply clears old advanced dyes, the second makes it a normal manual change
                var applyDesign = Plugin.PluginInterface.GetIpcSubscriber<Guid, int, uint, ulong, int>("Glamourer.ApplyDesign");
                int first = applyDesign.InvokeFunc(glamourerId, index, GlamourerKey, Equipment);
                int second = applyDesign.InvokeFunc(glamourerId, index, 0u, Once | Equipment);
                int body = ApplyLook(index, 0u, Once | Customization);
                var kept = KeepOwnPieces(index, own);
                Plugin.Log.Debug($"[TryOn] {design.Name}: apply {first}/{second}, own body {body}, {modsSet.Count} mods, kept {(kept.Count > 0 ? string.Join(", ", kept) : "nothing")}");

                plugin.TriggerPenumbraRedraw();
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"[TryOn] Failed to start: {ex}");
                Stop();
            }
        }

        public void Stop(bool redraw = true, bool restoreLook = true)
        {
            if (DesignId == null) return;
            DesignId = null;

            ClearMods();

            try
            {
                var player = Plugin.ObjectTable.LocalPlayer;
                if (restoreLook && player != null)
                {
                    int first = ApplyLook(player.ObjectIndex, GlamourerKey, Equipment | Customization);
                    int second = ApplyLook(player.ObjectIndex, 0u, Once | Equipment | Customization);
                    Plugin.Log.Debug($"[TryOn] Stopped, look restored {first}/{second}");

                    if (redraw) plugin.TriggerPenumbraRedraw();
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"[TryOn] Failed to restore look: {ex}");
            }

            savedLook = "";
        }

        private int ApplyLook(int index, uint key, ulong flags) =>
            Plugin.PluginInterface.GetIpcSubscriber<object, int, uint, ulong, int>("Glamourer.ApplyState")
                .InvokeFunc(savedLook, index, key, flags);

        // Designs made with a new character only have it in the macro
        private static string GetGlamourerDesign(CharacterDesign design)
        {
            if (!string.IsNullOrWhiteSpace(design.GlamourerDesign)) return design.GlamourerDesign.Trim();

            const string command = "/glamour apply ";
            var macro = design.IsAdvancedMode && !string.IsNullOrWhiteSpace(design.AdvancedMacro) ? design.AdvancedMacro : design.Macro;
            return (macro ?? "").Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.StartsWith(command, StringComparison.OrdinalIgnoreCase))
                .Select(l => l[command.Length..].Split('|')[0].Trim())
                .LastOrDefault(n => !n.Equals("no clothes", StringComparison.OrdinalIgnoreCase)) ?? "";
        }

        private static JObject? GetState(int index)
        {
            var (result, state) = Plugin.PluginInterface.GetIpcSubscriber<int, uint, (int, JObject?)>("Glamourer.GetState").InvokeFunc(index, 0);
            return result == 0 ? state : null;
        }

        // Head, accessories and glasses stay on where the design has Nothing
        private static List<string> KeepOwnPieces(int index, JObject? own)
        {
            var kept = new List<string>();
            var worn = GetState(index);
            if (own == null || worn == null) return kept;

            var keptIndices = new HashSet<uint>();
            foreach (var (slot, slotIndex) in KeepableSlots)
            {
                if (!IsNothing(worn, slot) || IsNothing(own, slot)) continue;
                kept.Add(slot);
                keptIndices.Add(slotIndex);
            }
            if (kept.Count == 0) return kept;

            foreach (var group in new[] { "Equipment", "Bonus" })
            {
                if (own[group] is not JObject pieces) continue;
                foreach (var piece in pieces.Properties())
                {
                    if (piece.Value is not JObject values) continue;
                    bool keep = kept.Contains(piece.Name) || (piece.Name is "Hat" or "Visor" && kept.Contains("Head"));
                    foreach (var apply in new[] { "Apply", "ApplyStain", "ApplyCrest" })
                        if (values.ContainsKey(apply)) values[apply] = keep;
                }
            }

            // Advanced dye keys: object type, slot, material, row
            if (own["Materials"] is JObject dyes)
                foreach (var dye in dyes.Properties().ToList())
                {
                    ulong key = Convert.ToUInt64(dye.Name, 16);
                    if (key >> 24 != 1 || !keptIndices.Contains((uint)(key >> 16) & 0xFF))
                        dye.Remove();
                }

            int result = Plugin.PluginInterface.GetIpcSubscriber<object, int, uint, ulong, int>("Glamourer.ApplyState")
                .InvokeFunc(own, index, 0u, Once | Equipment);
            if (result != 0) Plugin.Log.Warning($"[TryOn] Glamourer wouldn't put your own pieces back: {result}");
            return kept;
        }

        private static bool IsNothing(JObject state, string slot)
        {
            if (slot == "Glasses")
                return ((state["Bonus"]?[slot]?["BonusId"]?.Value<ulong>() ?? 0) & 0xFFFF) == 0;

            // Glamourer's Nothing is uint.MaxValue - 128 - slot
            ulong id = state["Equipment"]?[slot]?["ItemId"]?.Value<ulong>() ?? 0;
            return id == 0 || (id <= uint.MaxValue - 128 && id > uint.MaxValue - 160);
        }

        private void SetMods(Character owner, CharacterDesign design)
        {
            if (!plugin.Configuration.EnableConflictResolution || design.SecretModState == null) return;
            if (plugin.PenumbraIntegration?.IsPenumbraAvailable != true) return;

            var wanted = design.SecretModState.Where(m => m.Value && IsOutfitMod(m.Key)).Select(m => m.Key).ToList();
            if (wanted.Count == 0) return;

            var (found, current, _) = plugin.PenumbraIntegration.GetPlayerCollection();
            if (!found || current == Guid.Empty) return;
            collectionId = current;

            var mine = GetSettings(current);
            var theirCollection = FindCollection(owner.PenumbraCollection) ?? current;
            var theirs = GetSettings(theirCollection);

            // Above everything already on, keeping the design's own order
            long top = mine.Where(m => m.Value.Enabled).Select(m => (long)m.Value.Priority).DefaultIfEmpty(0).Max();
            long lowest = wanted.Select(m => (long)(theirs.TryGetValue(m, out var s) ? s.Priority : 0)).Min();

            var query = Plugin.PluginInterface.GetIpcSubscriber<Guid, string, string, int,
                (int, (bool, bool, int, Dictionary<string, List<string>>)?, string)>("Penumbra.QueryTemporaryModSettings.V5");

            var modsOn = new Dictionary<string, Dictionary<string, List<string>>>();
            foreach (var mod in wanted)
            {
                var options = new Dictionary<string, List<string>>();
                int priority = 0;
                if (theirs.TryGetValue(mod, out var saved))
                {
                    priority = saved.Priority;
                    options = plugin.GetUsualModOptions(theirCollection, mod)
                        ?? new Dictionary<string, List<string>>(saved.Options);
                }
                var plainOptions = new Dictionary<string, List<string>>(options);
                if (design.ModOptionSettings?.TryGetValue(mod, out var chosen) == true
                    || owner.ModOptionSettings?.TryGetValue(mod, out chosen) == true)
                    foreach (var (group, picks) in chosen)
                        options[group] = picks;

                int raised = (int)Math.Min(int.MaxValue, top + 1 + priority - lowest);

                var (queryResult, existing, _) = query.InvokeFunc(current, mod, "", PenumbraKey);
                int result = SetTemporary(mod, false, true, raised, options, Source, PenumbraKey);
                if (result != 0)
                {
                    options = plainOptions;
                    result = SetTemporary(mod, false, true, raised, options, Source, PenumbraKey);
                }

                if (result != 0)
                {
                    Plugin.Log.Warning($"[TryOn] Penumbra wouldn't turn on {mod}: {result}");
                    continue;
                }

                modsSet.Add(mod);
                modsOn[mod] = options;
                if (queryResult == 0 && existing != null)
                    replacedTemps[mod] = existing.Value;
            }
            ModsOn = modsOn;
        }

        private void ClearMods()
        {
            try
            {
                var remove = Plugin.PluginInterface.GetIpcSubscriber<Guid, string, string, int, int>("Penumbra.RemoveTemporaryModSettings.V5");
                foreach (var mod in modsSet)
                {
                    remove.InvokeFunc(collectionId, mod, "", PenumbraKey);
                    if (replacedTemps.TryGetValue(mod, out var old))
                        SetTemporary(mod, old.Item1, old.Item2, old.Item3, old.Item4, Source, 0);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"[TryOn] Failed to turn mods back off: {ex}");
            }

            modsSet.Clear();
            replacedTemps.Clear();
            ModsOn = new Dictionary<string, Dictionary<string, List<string>>>();
        }

        private int SetTemporary(string mod, bool inherit, bool enabled, int priority,
            Dictionary<string, List<string>> options, string source, int key)
        {
            IReadOnlyDictionary<string, IReadOnlyList<string>> settings =
                options.ToDictionary(o => o.Key, o => (IReadOnlyList<string>)o.Value);
            return Plugin.PluginInterface.GetIpcSubscriber<Guid, string, string,
                    (bool, bool, int, IReadOnlyDictionary<string, IReadOnlyList<string>>), string, int, int>("Penumbra.SetTemporaryModSettings.V5")
                .InvokeFunc(collectionId, mod, "", (inherit, enabled, priority, settings), source, key);
        }

        // Hair, body and face mods belong to the other character
        private bool IsOutfitMod(string mod)
        {
            if (plugin.modCategorizationCache == null || !plugin.modCategorizationCache.TryGetValue(mod, out var type))
                return true;
            return type is ModType.Gear or ModType.Other or ModType.Unknown;
        }

        private static Guid? FindCollection(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var match = Plugin.PluginInterface.GetIpcSubscriber<Dictionary<Guid, string>>("Penumbra.GetCollections.V5").InvokeFunc()
                .FirstOrDefault(c => string.Equals(c.Value, name, StringComparison.OrdinalIgnoreCase));
            return match.Key == Guid.Empty ? null : match.Key;
        }

        private static Dictionary<string, (bool Enabled, int Priority, Dictionary<string, List<string>> Options)> GetSettings(Guid collection)
        {
            var (_, all) = Plugin.PluginInterface.GetIpcSubscriber<Guid, bool, bool, int,
                    (int, Dictionary<string, (bool, int, Dictionary<string, List<string>>, bool, bool)>?)>("Penumbra.GetAllModSettings")
                .InvokeFunc(collection, false, true, 0);
            return all?.ToDictionary(m => m.Key, m => (m.Value.Item1, m.Value.Item2, m.Value.Item3)) ?? new();
        }
    }
}
