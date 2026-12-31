using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace CharacterSelectPlugin
{
    // Name Sync over Simple Heels tags, carried by whichever sync service players are paired on
    public class HeelsNameSync : IDisposable
    {
        private const string TagName = "CharacterSelectPlus.Name";
        private const int MaxNameLength = 50;
        private const int MaxNameBytes = 100;
        private const int MaxPayloadLength = 1024;
        private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

        private readonly Plugin plugin;
        private readonly ICallGateSubscriber<int, string, string, object?> setTag;
        private readonly ICallGateSubscriber<int, string, string?> getTag;
        private readonly ICallGateSubscriber<int, string, object?> removeTag;
        private readonly ICallGateSubscriber<int, string, string?, object?> tagChanged;

        private DateTime nextCheck = DateTime.MinValue;
        private bool failing;

        private class Payload
        {
            public string? Name { get; set; }
            public float[]? Color { get; set; }
            public float[]? TextColor { get; set; }
        }

        public HeelsNameSync(Plugin plugin, IDalamudPluginInterface pluginInterface)
        {
            this.plugin = plugin;
            setTag = pluginInterface.GetIpcSubscriber<int, string, string, object?>("SimpleHeels.SetTag");
            getTag = pluginInterface.GetIpcSubscriber<int, string, string?>("SimpleHeels.GetTag");
            removeTag = pluginInterface.GetIpcSubscriber<int, string, object?>("SimpleHeels.RemoveTag");
            tagChanged = pluginInterface.GetIpcSubscriber<int, string, string?, object?>("SimpleHeels.TagChanged");
            tagChanged.Subscribe(OnTagChanged);
        }

        private void OnTagChanged(int objectIndex, string tag, string? value)
        {
            if (tag == TagName) nextCheck = DateTime.MinValue;
        }

        // Framework thread only
        public void Update()
        {
            if (DateTime.Now < nextCheck) return;
            nextCheck = DateTime.Now + CheckInterval;

            try
            {
                if (getTag.HasFunction)
                    Send();
                Receive();
                failing = false;
            }
            catch (Exception ex)
            {
                if (!failing) Plugin.Log.Debug($"[HeelsNameSync] {ex.Message}");
                failing = true;
            }
        }

        private void Send()
        {
            var wanted = BuildPayload();
            var current = getTag.InvokeFunc(0, TagName);
            if (wanted == current) return;

            if (wanted == null)
                removeTag.InvokeAction(0, TagName);
            else
                setTag.InvokeAction(0, TagName, wanted);
            Plugin.Log.Debug($"[HeelsNameSync] Sharing: {wanted ?? "nothing"}");
        }

        private string? BuildPayload()
        {
            if (!plugin.Configuration.AllowOthersToSeeMyCSName) return null;

            var character = plugin.GetActiveCharacter();
            if (character == null || plugin.IsNameSyncExcluded(character)) return null;
            if (character.RPProfile == null || character.RPProfile.Sharing == ProfileSharing.NeverShare) return null;

            var name = CleanName(!string.IsNullOrWhiteSpace(character.Alias) ? character.Alias : character.Name);
            if (name == null) return null;

            var c = character.NameplateColor;
            var t = character.NameTextColor;
            return JsonSerializer.Serialize(new Payload
            {
                Name = name,
                Color = new[] { c.X, c.Y, c.Z },
                TextColor = new[] { t.X, t.Y, t.Z }
            });
        }

        private static Vector3 ReadColor(float[]? value) =>
            value is { Length: >= 3 } c && c.All(float.IsFinite)
                ? Vector3.Clamp(new Vector3(c[0], c[1], c[2]), Vector3.Zero, Vector3.One)
                : Vector3.One;

        private void Receive()
        {
            if (plugin.SharedNameManager is not { } names) return;

            if (!plugin.Configuration.EnableSharedNameReplacement || !getTag.HasFunction)
            {
                if (names.ClearTagNames()) Plugin.NamePlateGui.RequestRedraw();
                return;
            }

            var found = new Dictionary<string, SharedNameManager.SharedNameEntry?>();
            var visible = new HashSet<string>();

            for (int i = 1; i < 200; i++)
            {
                if (Plugin.ObjectTable[i] is not IPlayerCharacter player || !player.HomeWorld.IsValid) continue;

                var physicalName = $"{player.Name.TextValue}@{player.HomeWorld.Value.Name}";
                visible.Add(physicalName);

                var entry = Read(getTag.InvokeFunc(i, TagName));
                if (entry != null) found[physicalName] = entry;
            }

            if (names.UpdateTagNames(found, visible))
                Plugin.NamePlateGui.RequestRedraw();
        }

        private static SharedNameManager.SharedNameEntry? Read(string? value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MaxPayloadLength) return null;

            Payload? payload;
            try { payload = JsonSerializer.Deserialize<Payload>(value); }
            catch (JsonException) { return null; }

            var name = CleanName(payload?.Name);
            if (name == null) return null;

            return new SharedNameManager.SharedNameEntry
            {
                CSName = name,
                NameplateColor = ReadColor(payload!.Color),
                NameTextColor = ReadColor(payload.TextColor),
                CachedAt = DateTime.Now
            };
        }

        private static string? CleanName(string? name)
        {
            if (name == null) return null;

            int bytes = 0;
            var clean = string.Concat(name.Trim().EnumerateRunes()
                .Where(r => Rune.GetUnicodeCategory(r) is not (
                    UnicodeCategory.Control or
                    UnicodeCategory.Format or
                    UnicodeCategory.LineSeparator or
                    UnicodeCategory.ParagraphSeparator))
                .Take(MaxNameLength)
                .TakeWhile(r => (bytes += r.Utf8SequenceLength) <= MaxNameBytes)).Trim();

            return clean.Length == 0 ? null : clean;
        }

        public void Dispose()
        {
            tagChanged.Unsubscribe(OnTagChanged);
            Plugin.Framework.RunOnFrameworkThread(() =>
            {
                try
                {
                    if (removeTag.HasAction) removeTag.InvokeAction(0, TagName);
                }
                catch (Exception ex)
                {
                    Plugin.Log.Debug($"[HeelsNameSync] Could not clear tag: {ex.Message}");
                }
            });
        }
    }
}
