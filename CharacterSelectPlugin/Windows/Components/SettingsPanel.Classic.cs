using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Textures.TextureWraps;
using CharacterSelectPlugin.Windows.Styles;
using CharacterSelectPlugin.Windows.Utils;
using CharacterSelectPlugin.Managers;

namespace CharacterSelectPlugin.Windows.Components
{
    public partial class SettingsPanel
    {
        private bool visualSettingsOpen = false;
        private bool automationSettingsOpen = false;
        private bool behaviorSettingsOpen = false;
        private bool achievementSettingsOpen = false;
        private bool randomGroupsSettingsOpen = false;
        private bool honorificSettingsOpen = false;
        private bool mainCharacterSettingsOpen = false;
        private bool dialogueSettingsOpen = false;
        private bool nameSyncSettingsOpen = false;
        private bool characterAssignmentSettingsOpen = false;
        private bool jobAssignmentSettingsOpen = false;
        private bool conflictResolutionSettingsOpen = false;
        private bool backupSettingsOpen = false;
        private bool communitySettingsOpen = false;
        private bool renameMigrationSettingsOpen = false;
        private int newJobAssignmentCharacterIndex = 0;
        private int newJobAssignmentDesignIndex = 0;

        public void DrawClassicLayout()
{
            if (!plugin.IsSettingsOpen)
            {
                FlushPendingColourSave();
                return;
            }

            // Calculate dynamic height based on expanded sections
            var totalScale = GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier);

            var windowWidth = 480f * totalScale;

            // Calculate height based on actual content
            float baseHeight = 120f * totalScale; // Header + padding
            float sectionHeaderHeight = 30f * totalScale; // Each collapsed section header
            float totalContentHeight = 0f;

            // Add heights for expanded sections
            if (visualSettingsOpen)
                totalContentHeight += 220f * totalScale;
            else
                totalContentHeight += sectionHeaderHeight;

            if (automationSettingsOpen)
                totalContentHeight += 80f * totalScale; // Warning + checkbox
            else
                totalContentHeight += sectionHeaderHeight;

            if (behaviorSettingsOpen)
                totalContentHeight += 150f * totalScale;
            else
                totalContentHeight += sectionHeaderHeight;

            if (mainCharacterSettingsOpen)
                totalContentHeight += 120f * totalScale;
            else
                totalContentHeight += sectionHeaderHeight;

            if (dialogueSettingsOpen)
                totalContentHeight += 200f * totalScale;
            else
                totalContentHeight += sectionHeaderHeight;

            if (characterAssignmentSettingsOpen)
                totalContentHeight += 250f * totalScale;
            else
                totalContentHeight += sectionHeaderHeight;

            if (conflictResolutionSettingsOpen)
                totalContentHeight += 180f * totalScale; // Warnings + checkbox + description
            else
                totalContentHeight += sectionHeaderHeight;

            if (backupSettingsOpen)
                totalContentHeight += 300f * totalScale; // Backup controls + status + file list
            else
                totalContentHeight += sectionHeaderHeight;

            var windowHeight = Math.Min(baseHeight + totalContentHeight, 700f * totalScale); // Cap at reasonable max
            var minHeight = 200f * totalScale; // Minimum height
            windowHeight = Math.Max(windowHeight, minHeight);

            // Center window
            var viewport = ImGui.GetMainViewport();
            var centerPos = new Vector2(
                viewport.Pos.X + (viewport.Size.X - windowWidth) * 0.5f,
                viewport.Pos.Y + (viewport.Size.Y - windowHeight) * 0.5f
            );

            ImGui.SetNextWindowPos(centerPos, ImGuiCond.FirstUseEver);
            ImGui.SetNextWindowSize(new Vector2(windowWidth, windowHeight), ImGuiCond.Always);

            bool isSettingsOpen = plugin.IsSettingsOpen;
            var windowFlags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoScrollbar;

            if (ImGui.Begin("Character Select+ Settings", ref isSettingsOpen, windowFlags))
            {
                if (!isSettingsOpen)
                    plugin.IsSettingsOpen = false;

                ClassicApplyFixedStyles(totalScale);

                try
                {
                    DrawClassicFixedSettingsContent();
                }
                finally
                {
                    ImGui.PopStyleVar(4);
                    ImGui.PopStyleColor(6);
                }
            }
            ImGui.End();
        }

        private void ClassicApplyFixedStyles(float totalScale)
{
            // Styling
            ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0.08f, 0.08f, 0.1f, 0.98f));
            ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vector4(0.1f, 0.1f, 0.12f, 0.95f));
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.95f, 0.95f, 0.95f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(0.16f, 0.16f, 0.2f, 0.9f));
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, new Vector4(0.22f, 0.22f, 0.28f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, new Vector4(0.28f, 0.28f, 0.35f, 1.0f));

            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5.0f * totalScale);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 8.0f * totalScale);
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8 * totalScale, 5 * totalScale));
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6 * totalScale, 3 * totalScale));
        }

        private void DrawClassicFixedSettingsContent()
{
            var totalScale = GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier);
            var contentWidth = ImGui.GetContentRegionAvail().X;
            var labelWidth = 140f * totalScale;
            var inputWidth = contentWidth - labelWidth - (20f * totalScale);

            // Header
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.85f, 0.95f, 1.0f));
            ImGui.Text("Customize your Character Select+ experience");
            ImGui.PopStyleColor();
            ImGui.Separator();
            ImGui.Spacing();

            // Scrollable content area for all settings
            if (ImGui.BeginChild("AllSettings", new Vector2(0, 0), false))
            {
                // Rainbow colour order: Red -> Orange -> Yellow -> Lime -> Green -> Cyan -> Blue -> Indigo -> Purple -> Pink

                // Visual Settings Section (Red)
                visualSettingsOpen = DrawClassicModernCollapsingHeader("Visual Settings", new Vector4(1.0f, 0.35f, 0.35f, 1.0f), visualSettingsOpen, FeatureKeys.CustomTheme);
                if (visualSettingsOpen)
                {
                    DrawClassicVisualSettings(labelWidth, inputWidth);
                }

                // Glamourer Automations Section (Orange)
                automationSettingsOpen = DrawClassicModernCollapsingHeader("Glamourer Automations", new Vector4(1.0f, 0.6f, 0.2f, 1.0f), automationSettingsOpen);
                if (automationSettingsOpen)
                {
                    DrawClassicAutomationSettings();
                }

                // Behavior Settings Section (Yellow)
                behaviorSettingsOpen = DrawClassicModernCollapsingHeader("Behavior Settings", new Vector4(1.0f, 0.9f, 0.3f, 1.0f), behaviorSettingsOpen);
                if (behaviorSettingsOpen)
                {
                    DrawClassicBehaviorSettings();
                }

                // Achievements Section (Gold)
                achievementSettingsOpen = DrawClassicModernCollapsingHeader("Achievements", new Vector4(1.0f, 0.84f, 0.0f, 1.0f), achievementSettingsOpen);
                if (achievementSettingsOpen)
                {
                    DrawClassicAchievementSettings();
                }

                // Random Groups Section (Yellow-Green)
                randomGroupsSettingsOpen = DrawClassicModernCollapsingHeader("Random Groups", new Vector4(0.85f, 0.95f, 0.3f, 1.0f), randomGroupsSettingsOpen);
                if (randomGroupsSettingsOpen)
                {
                    DrawClassicRandomGroupsSettings();
                }

                // Honorific Section (Lime)
                honorificSettingsOpen = DrawClassicModernCollapsingHeader("Honorific", new Vector4(0.7f, 1.0f, 0.3f, 1.0f), honorificSettingsOpen, FeatureKeys.Honorific);
                if (honorificSettingsOpen)
                {
                    DrawClassicHonorificSettings();
                }

                // Main Character Section (Green)
                mainCharacterSettingsOpen = DrawClassicModernCollapsingHeader("Main Character", new Vector4(0.3f, 0.9f, 0.4f, 1.0f), mainCharacterSettingsOpen);
                if (mainCharacterSettingsOpen)
                {
                    DrawClassicMainCharacterSettings(labelWidth, inputWidth);
                }

                // Character Assignments (Cyan)
                characterAssignmentSettingsOpen = DrawClassicModernCollapsingHeader("Character Assignments", new Vector4(0.3f, 0.9f, 0.9f, 1.0f), characterAssignmentSettingsOpen);
                if (characterAssignmentSettingsOpen)
                {
                    DrawClassicCharacterAssignmentSettings();
                }

                // Job Assignments (Teal)
                jobAssignmentSettingsOpen = DrawClassicModernCollapsingHeader("Job Assignments", new Vector4(0.2f, 0.8f, 0.85f, 1.0f), jobAssignmentSettingsOpen, FeatureKeys.JobAssignments);
                if (jobAssignmentSettingsOpen)
                {
                    DrawClassicJobAssignmentSettings();
                }

                // Immersive Dialogue (Blue)
                dialogueSettingsOpen = DrawClassicModernCollapsingHeader("Immersive Dialogue", new Vector4(0.4f, 0.6f, 1.0f, 1.0f), dialogueSettingsOpen);
                if (dialogueSettingsOpen)
                {
                    DrawClassicDialogueSettings();
                }

                // Name Sync (Indigo)
                nameSyncSettingsOpen = DrawClassicModernCollapsingHeader("Name Sync", new Vector4(0.55f, 0.4f, 1.0f, 1.0f), nameSyncSettingsOpen, FeatureKeys.NameSync);
                if (nameSyncSettingsOpen)
                {
                    DrawClassicNameSyncSettings();
                }

                // Conflict Resolution (Purple/Violet)
                conflictResolutionSettingsOpen = DrawClassicModernCollapsingHeader("Conflict Resolution", new Vector4(0.8f, 0.4f, 1.0f, 1.0f), conflictResolutionSettingsOpen);
                if (conflictResolutionSettingsOpen)
                {
                    DrawClassicConflictResolutionSettings();
                }

                // Backup & Restore (Pink/Magenta)
                backupSettingsOpen = DrawClassicModernCollapsingHeader("Backup & Restore", new Vector4(1.0f, 0.45f, 0.7f, 1.0f), backupSettingsOpen);
                if (backupSettingsOpen)
                {
                    DrawClassicBackupSettings();
                }

                renameMigrationSettingsOpen = DrawClassicModernCollapsingHeader("Account & Data", new Vector4(1.0f, 0.55f, 0.55f, 1.0f), renameMigrationSettingsOpen);
                if (renameMigrationSettingsOpen)
                {
                    DrawClassicAccountAndDataSettings();
                }
            }
            ImGui.EndChild();
        }

        private bool DrawClassicModernCollapsingHeader(string title, Vector4 titleColor, bool currentState)
{
            return DrawClassicModernCollapsingHeader(title, titleColor, currentState, null);
        }

        private bool DrawClassicModernCollapsingHeader(string title, Vector4 titleColor, bool currentState, string? featureKey)
        {
            var flags = currentState ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
            flags |= ImGuiTreeNodeFlags.SpanFullWidth;

            if (pendingExpandSection == title)
            {
                ImGui.SetNextItemOpen(true);
                pendingExpandSection = null;
            }

            bool showBadge = !string.IsNullOrEmpty(featureKey) &&
                             !plugin.Configuration.SeenFeatures.Contains(featureKey);

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 1.0f, 1.0f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(titleColor.X * 0.6f, titleColor.Y * 0.6f, titleColor.Z * 0.6f, 0.7f));
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, new Vector4(titleColor.X * 0.7f, titleColor.Y * 0.7f, titleColor.Z * 0.7f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, new Vector4(titleColor.X * 0.8f, titleColor.Y * 0.8f, titleColor.Z * 0.8f, 0.9f));

            bool isOpen = ImGui.CollapsingHeader(title, flags);

            if (showBadge)
            {
                var headerMin = ImGui.GetItemRectMin();
                var headerMax = ImGui.GetItemRectMax();
                var drawList = ImGui.GetWindowDrawList();

                var newText = "NEW";
                var textSize = ImGui.CalcTextSize(newText);
                var textPos = new Vector2(headerMax.X - textSize.X - 10, headerMin.Y + (headerMax.Y - headerMin.Y - textSize.Y) / 2);

                var textColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);
                drawList.AddText(textPos, ImGui.ColorConvertFloat4ToU32(textColor), newText);
            }

            ImGui.PopStyleColor(4);

            if (isOpen && !string.IsNullOrEmpty(featureKey) && !plugin.Configuration.SeenFeatures.Contains(featureKey))
            {
                plugin.Configuration.SeenFeatures.Add(featureKey);
                plugin.Configuration.Save();
            }

            if (isOpen)
            {
                ImGui.Spacing();
            }

            return isOpen;
        }

        private void DrawClassicAccountAndDataSettings()
{
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.9f, 1.0f, 1f));
            ImGui.TextWrapped("If you renamed a character before CS+ gained automatic rename detection, use these options to reclaim likes and RP profile data associated with the old name.");
            ImGui.PopStyleColor();

            ImGui.Spacing();
            ImGui.TextColored(new Vector4(0.6f, 0.7f, 0.9f, 1f), "The migration runs on the next upload of each affected character (i.e. next time you apply it).");
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // --- Flow A: I renamed a CS+ character ---
            ImGui.TextColored(new Vector4(1f, 0.9f, 0.5f, 1f), "I renamed a CS+ character");
            ImGui.Spacing();

            var characters = plugin.Characters;
            if (characters.Count == 0)
            {
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "No CS+ characters to migrate.");
            }
            else
            {
                if (manualMigrationCharacterIndex < 0 || manualMigrationCharacterIndex >= characters.Count)
                    manualMigrationCharacterIndex = 0;

                string currentPreview = characters[manualMigrationCharacterIndex].Name;
                ImGui.SetNextItemWidth(250);
                if (ImGui.BeginCombo("##MigrateCSCharDropdown", currentPreview))
                {
                    for (int i = 0; i < characters.Count; i++)
                    {
                        bool selected = i == manualMigrationCharacterIndex;
                        if (ImGui.Selectable(characters[i].Name, selected))
                            manualMigrationCharacterIndex = i;
                        if (selected) ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }

                ImGui.Text("Was previously named:");
                ImGui.SetNextItemWidth(250);
                ImGui.InputText("##MigratePrevCSName", ref manualMigrationPreviousName, 100);

                ImGui.Spacing();
                bool canApplyCSFlow = !string.IsNullOrWhiteSpace(manualMigrationPreviousName);
                if (!canApplyCSFlow) ImGui.BeginDisabled();
                if (ImGui.Button("Apply CS+ Rename Migration##CS"))
                {
                    ApplyCSRenameMigration();
                }
                if (!canApplyCSFlow) ImGui.EndDisabled();
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // --- Flow B: I renamed my in-game character ---
            ImGui.TextColored(new Vector4(1f, 0.9f, 0.5f, 1f), "I renamed my in-game character");
            ImGui.Spacing();

            ImGui.Text("Previous in-game name:");
            ImGui.SameLine();
            ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "(format: Name@Server)");
            ImGui.SetNextItemWidth(250);
            ImGui.InputText("##MigratePrevPhysical", ref manualMigrationPhysicalName, 100);

            ImGui.TextWrapped("Applies to every CS+ character currently linked to your in-game character.");

            ImGui.Spacing();
            bool canApplyPhysFlow = !string.IsNullOrWhiteSpace(manualMigrationPhysicalName) && manualMigrationPhysicalName.Contains('@');
            if (!canApplyPhysFlow) ImGui.BeginDisabled();
            if (ImGui.Button("Apply In-Game Rename Migration##Physical"))
            {
                ApplyPhysicalRenameMigration();
            }
            if (!canApplyPhysFlow) ImGui.EndDisabled();

            // Status feedback
            if (!string.IsNullOrEmpty(manualMigrationStatusMessage)
                && (DateTime.Now - manualMigrationStatusTime).TotalSeconds < 10)
            {
                ImGui.Spacing();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1f));
                ImGui.TextWrapped(manualMigrationStatusMessage);
                ImGui.PopStyleColor();
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Server Communication
            ImGui.TextColored(new Vector4(1f, 0.9f, 0.5f, 1f), "Server Communication");
            ImGui.Spacing();
            bool disableServer = plugin.Configuration.DisableAllServerCommunication;
            if (ImGui.Checkbox("Disable all server communication", ref disableServer))
            {
                plugin.Configuration.DisableAllServerCommunication = disableServer;
                plugin.Configuration.Save();
            }
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.8f, 1f));
            ImGui.TextWrapped("When on, CS+ stops uploading profiles, looking up other users, fetching the gallery, and submitting reports. Existing data on the server is unaffected (use the delete button below to wipe it).");
            ImGui.PopStyleColor();

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // My Data on the Server
            ImGui.TextColored(new Vector4(1f, 0.9f, 0.5f, 1f), "My Data on the Server");
            ImGui.Spacing();
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.8f, 1f));
            ImGui.TextWrapped("Wipe every CS+ profile this installation has uploaded to the server (RP profile data, image, likes). The server keeps a record of which install owns each profile slot, so this only touches your own data.");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            if (deleteDataInProgress) ImGui.BeginDisabled();
            if (ImGui.Button("Delete my data from server"))
            {
                ImGui.OpenPopup("DeleteMyDataConfirmClassic");
            }
            if (deleteDataInProgress) ImGui.EndDisabled();

            // Confirmation popup
            ImGui.SetNextWindowSize(new Vector2(420, 0));
            if (ImGui.BeginPopupModal("DeleteMyDataConfirmClassic", ImGuiWindowFlags.AlwaysAutoResize))
            {
                ImGui.TextWrapped("This permanently deletes every profile you've uploaded from this installation. The data cannot be recovered from the server.");
                ImGui.Spacing();
                if (ImGui.Button("Cancel", new Vector2(120, 0)))
                {
                    ImGui.CloseCurrentPopup();
                }
                ImGui.SameLine();
                if (ImGui.Button("Delete my data", new Vector2(160, 0)))
                {
                    ImGui.CloseCurrentPopup();
                    _ = RunDeleteMyServerDataAsync();
                }
                ImGui.EndPopup();
            }

            // Delete-my-data status feedback
            if (!string.IsNullOrEmpty(deleteDataStatusMessage)
                && (DateTime.Now - deleteDataStatusTime).TotalSeconds < 15)
            {
                ImGui.Spacing();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1f));
                ImGui.TextWrapped(deleteDataStatusMessage);
                ImGui.PopStyleColor();
            }
        }

        private void DrawClassicCharacterAssignmentSettings()
{
            // Warning if Auto-Apply Last Used Character is disabled
            if (!plugin.Configuration.EnableLastUsedCharacterAutoload)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.7f, 0.3f, 1f));

                // Warning icon
                ImGui.PushFont(UiBuilder.IconFont);
                ImGui.Text("\uf071"); // FontAwesome warning triangle
                ImGui.PopFont();

                ImGui.SameLine();
                ImGui.TextWrapped("Auto-Apply Last Used Character on Login is disabled - Character Assignments require this feature.");
                ImGui.PopStyleColor();

                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.8f, 1f));
                ImGui.TextWrapped("Enable Auto-Apply Last Used Character on Login in the Automation Settings section to use assignments.");
                ImGui.PopStyleColor();

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            // Warning if Main Character Only Mode is enabled
            if (plugin.Configuration.EnableMainCharacterOnly)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.7f, 0.3f, 1f));

                // Warning icon
                ImGui.PushFont(UiBuilder.IconFont);
                ImGui.Text("\uf071"); // FontAwesome warning triangle
                ImGui.PopFont();

                ImGui.SameLine();
                ImGui.TextWrapped("Main Character Only Mode is enabled - Character Assignments will be ignored.");
                ImGui.PopStyleColor();

                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.8f, 1f));
                ImGui.TextWrapped("Disable Main Character Only Mode in the Main Character section to use assignments.");
                ImGui.PopStyleColor();

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.9f, 1.0f, 1f));
            ImGui.TextWrapped("Assign specific CS+ Characters to auto-apply when logging into specific in-game characters.");
            ImGui.PopStyleColor();

            ImGui.Spacing();

            // Display current assignments
            if (plugin.Configuration.CharacterAssignments.Any())
            {
                ImGui.Text("Current Assignments:");
                ImGui.Spacing();

                var toRemove = new List<string>();

                // Calculate button widths for layout
                float editButtonWidth = ImGui.CalcTextSize("Edit").X + ImGui.GetStyle().FramePadding.X * 2 + 4;
                float removeButtonWidth = ImGui.CalcTextSize("Remove").X + ImGui.GetStyle().FramePadding.X * 2 + 4;
                float buttonSpacing = ImGui.GetStyle().ItemSpacing.X;
                float totalButtonWidth = editButtonWidth + removeButtonWidth + buttonSpacing * 2;
                float availableWidth = ImGui.GetContentRegionAvail().X;
                float maxTextWidth = availableWidth - totalButtonWidth - 10; // 10px padding

                foreach (var assignment in plugin.Configuration.CharacterAssignments.ToList())
                {
                    // Build the full display text
                    string displayText;
                    string fullTooltip;

                    if (assignment.Value == "None")
                    {
                        displayText = $"{assignment.Key} → None (No Auto-Apply)";
                        fullTooltip = displayText;
                    }
                    else
                    {
                        var (charName, designName) = ParseCharacterAssignmentValue(assignment.Value);
                        if (!string.IsNullOrEmpty(designName))
                        {
                            displayText = $"{assignment.Key} → {charName} ({designName})";
                        }
                        else
                        {
                            displayText = $"{assignment.Key} → {charName}";
                        }
                        fullTooltip = displayText;
                    }

                    // Truncate if too long
                    string truncatedText = displayText;
                    bool wasTruncated = false;
                    if (ImGui.CalcTextSize(displayText).X > maxTextWidth)
                    {
                        wasTruncated = true;
                        while (truncatedText.Length > 3 && ImGui.CalcTextSize(truncatedText + "...").X > maxTextWidth)
                        {
                            truncatedText = truncatedText.Substring(0, truncatedText.Length - 1);
                        }
                        truncatedText += "...";
                    }

                    // Draw coloured text segments
                    var arrowIndex = truncatedText.IndexOf(" → ");
                    if (arrowIndex > 0)
                    {
                        var inGamePart = truncatedText.Substring(0, arrowIndex);
                        var restPart = truncatedText.Substring(arrowIndex);

                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1f));
                        ImGui.Text(inGamePart);
                        ImGui.PopStyleColor();

                        ImGui.SameLine(0, 0);
                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.8f, 0.6f, 1f));
                        ImGui.Text(restPart);
                        ImGui.PopStyleColor();
                    }
                    else
                    {
                        ImGui.Text(truncatedText);
                    }

                    // Show full text in tooltip if truncated
                    if (wasTruncated && ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip(fullTooltip);
                    }

                    // Position buttons on the right
                    ImGui.SameLine(availableWidth - totalButtonWidth + buttonSpacing);

                    // Edit button
                    ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.6f, 0.8f, 0.6f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.7f, 0.9f, 0.8f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.5f, 0.8f, 1.0f, 1.0f));

                    if (ImGui.SmallButton($"Edit##{assignment.Key}"))
                    {
                        editingAssignmentKey = assignment.Key;
                        var (charName, designName) = ParseCharacterAssignmentValue(assignment.Value);
                        editingAssignmentValue = charName;
                        editingAssignmentUseDesign = !string.IsNullOrEmpty(designName);
                        editingAssignmentDesignBuffer = designName ?? "";
                    }
                    ImGui.PopStyleColor(3);

                    if (ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip($"Edit assignment for {assignment.Key}");
                    }

                    ImGui.SameLine();

                    // Remove button
                    ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.8f, 0.3f, 0.3f, 0.6f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.9f, 0.4f, 0.4f, 0.8f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1.0f, 0.5f, 0.5f, 1.0f));

                    if (ImGui.SmallButton($"Remove##{assignment.Key}"))
                    {
                        toRemove.Add(assignment.Key);
                    }
                    ImGui.PopStyleColor(3);

                    if (ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip($"Remove assignment for {assignment.Key}");
                    }
                }

                foreach (var key in toRemove)
                {
                    plugin.Configuration.CharacterAssignments.Remove(key);
                    plugin.Configuration.Save();
                }

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            // Edit assignment section
            if (!string.IsNullOrEmpty(editingAssignmentKey))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.8f, 0.6f, 1f));
                ImGui.Text($"Editing Assignment: {editingAssignmentKey}");
                ImGui.PopStyleColor();
                ImGui.Spacing();

                ImGui.Text("New CS+ Character:");
                ImGui.SetNextItemWidth(300f);
                if (ImGui.BeginCombo("##EditCSChar", string.IsNullOrEmpty(editingAssignmentValue) ? "Select CS+ Character" : editingAssignmentValue))
                {
                    // Add "None" option first
                    if (ImGui.Selectable("None", editingAssignmentValue == "None"))
                    {
                        editingAssignmentValue = "None";
                        editingAssignmentUseDesign = false;
                        editingAssignmentDesignBuffer = "";
                    }

                    // Add separator
                    ImGui.Separator();

                    // Add CS+ characters
                    foreach (var character in plugin.Configuration.Characters.OrderBy(c => c.Name))
                    {
                        bool isSelected = character.Name == editingAssignmentValue;
                        if (ImGui.Selectable(character.Name, isSelected))
                        {
                            if (editingAssignmentValue != character.Name)
                            {
                                editingAssignmentValue = character.Name;
                                editingAssignmentUseDesign = false;
                                editingAssignmentDesignBuffer = "";
                            }
                        }
                        if (isSelected)
                            ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }

                // Design selection (only show if a valid character is selected)
                var editSelectedChar = plugin.Configuration.Characters.FirstOrDefault(c => c.Name == editingAssignmentValue);
                if (editSelectedChar != null && editSelectedChar.Designs.Any())
                {
                    ImGui.Spacing();
                    if (ImGui.Checkbox("Use specific design##Edit", ref editingAssignmentUseDesign))
                    {
                        if (!editingAssignmentUseDesign)
                            editingAssignmentDesignBuffer = "";
                    }

                    if (editingAssignmentUseDesign)
                    {
                        ImGui.SetNextItemWidth(300f);
                        if (ImGui.BeginCombo("##EditDesign", string.IsNullOrEmpty(editingAssignmentDesignBuffer) ? "Select Design" : editingAssignmentDesignBuffer))
                        {
                            foreach (var design in editSelectedChar.Designs.OrderBy(d => d.Name))
                            {
                                bool isSelected = design.Name == editingAssignmentDesignBuffer;
                                if (ImGui.Selectable(design.Name, isSelected))
                                {
                                    editingAssignmentDesignBuffer = design.Name;
                                }
                                if (isSelected)
                                    ImGui.SetItemDefaultFocus();
                            }
                            ImGui.EndCombo();
                        }
                    }
                }

                ImGui.Spacing();

                // Save and Cancel buttons
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.8f, 0.3f, 0.6f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.9f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.5f, 1.0f, 0.5f, 1.0f));

                if (ImGui.Button("Save Changes"))
                {
                    string designToSave = editingAssignmentUseDesign ? editingAssignmentDesignBuffer : null;
                    plugin.Configuration.CharacterAssignments[editingAssignmentKey] = BuildCharacterAssignmentValue(editingAssignmentValue, designToSave);
                    plugin.Configuration.Save();
                    editingAssignmentKey = "";
                    editingAssignmentValue = "";
                    editingAssignmentUseDesign = false;
                    editingAssignmentDesignBuffer = "";
                }
                ImGui.PopStyleColor(3);

                ImGui.SameLine();

                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.6f, 0.6f, 0.6f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.7f, 0.7f, 0.7f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.8f, 0.8f, 0.8f, 1.0f));

                if (ImGui.Button("Cancel"))
                {
                    editingAssignmentKey = "";
                    editingAssignmentValue = "";
                    editingAssignmentUseDesign = false;
                    editingAssignmentDesignBuffer = "";
                }
                ImGui.PopStyleColor(3);

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            // Add new assignment section
            ImGui.Text("Add New Assignment:");
            ImGui.Spacing();

            // Get list of known real characters from existing tracking
            var knownRealCharacters = plugin.Configuration.LastUsedCharacterByPlayer.Keys.ToList();

            // Add current character if logged in and not already in list
            if (Plugin.ClientState.IsLoggedIn && Plugin.ObjectTable.LocalPlayer != null)
            {
                var player = Plugin.ObjectTable.LocalPlayer;
                if (player.HomeWorld.IsValid)
                {
                    string currentFormat = $"{player.Name.TextValue}@{player.HomeWorld.Value.Name}";
                    if (!knownRealCharacters.Contains(currentFormat))
                    {
                        knownRealCharacters.Insert(0, currentFormat);
                    }
                }
            }

            string newRealCharacter = newRealCharacterBuffer;
            string newCSCharacter = newCSCharacterBuffer;

            ImGui.Text("In-Game Character:");
            ImGui.SetNextItemWidth(300f);

            if (knownRealCharacters.Any())
            {
                // Dropdown of known characters
                if (ImGui.BeginCombo("##RealCharSelect", string.IsNullOrEmpty(newRealCharacter) ? "Select In-Game Character" : newRealCharacter))
                {
                    foreach (var realChar in knownRealCharacters.OrderBy(x => x))
                    {
                        bool isSelected = realChar == newRealCharacter;
                        if (ImGui.Selectable(realChar, isSelected))
                        {
                            newRealCharacterBuffer = realChar;
                        }
                        if (isSelected)
                            ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }
                DrawTooltip("Select from characters the plugin has seen before, or type manually below.");

                // Manual input as backup
                ImGui.Text("Or enter manually:");
                ImGui.SetNextItemWidth(300f);
                if (ImGui.InputTextWithHint("##RealCharManual", "First Last@WorldName", ref newRealCharacter, 100))
                {
                    newRealCharacterBuffer = newRealCharacter;
                }
            }
            else
            {
                // Fallback to manual input if no known characters
                if (ImGui.InputTextWithHint("##RealChar", "First Last@WorldName", ref newRealCharacter, 100))
                {
                    newRealCharacterBuffer = newRealCharacter;
                }
                DrawTooltip("Enter the exact character name and world as it appears in-game.\nExample: James Stone@Hyperion");
            }

            ImGui.Spacing();

            ImGui.Text("CS+ Character:");
            ImGui.SetNextItemWidth(300f);
            if (ImGui.BeginCombo("##CSChar", string.IsNullOrEmpty(newCSCharacter) ? "Select CS+ Character" : newCSCharacter))
            {
                // Add "None" option first
                if (ImGui.Selectable("None", newCSCharacter == "None"))
                {
                    newCSCharacterBuffer = "None";
                    newAssignmentUseDesign = false;
                    newAssignmentDesignBuffer = "";
                }

                // Add separator
                ImGui.Separator();

                // Add all CS+ characters
                foreach (var character in plugin.Characters)
                {
                    if (ImGui.Selectable(character.Name, character.Name == newCSCharacter))
                    {
                        if (newCSCharacterBuffer != character.Name)
                        {
                            newCSCharacterBuffer = character.Name;
                            newAssignmentUseDesign = false;
                            newAssignmentDesignBuffer = "";
                        }
                    }
                }
                ImGui.EndCombo();
            }
            DrawTooltip("Choose which CS+ character should auto-apply for this in-game character.\nSelect 'None' to prevent any auto-application for this character.");

            // Design selection (only show if a valid character is selected)
            var newSelectedChar = plugin.Characters.FirstOrDefault(c => c.Name == newCSCharacterBuffer);
            if (newSelectedChar != null && newSelectedChar.Designs.Any())
            {
                ImGui.Spacing();
                if (ImGui.Checkbox("Use specific design##New", ref newAssignmentUseDesign))
                {
                    if (!newAssignmentUseDesign)
                        newAssignmentDesignBuffer = "";
                }

                if (newAssignmentUseDesign)
                {
                    ImGui.SetNextItemWidth(300f);
                    if (ImGui.BeginCombo("##NewDesign", string.IsNullOrEmpty(newAssignmentDesignBuffer) ? "Select Design" : newAssignmentDesignBuffer))
                    {
                        foreach (var design in newSelectedChar.Designs.OrderBy(d => d.Name))
                        {
                            bool isSelected = design.Name == newAssignmentDesignBuffer;
                            if (ImGui.Selectable(design.Name, isSelected))
                            {
                                newAssignmentDesignBuffer = design.Name;
                            }
                            if (isSelected)
                                ImGui.SetItemDefaultFocus();
                        }
                        ImGui.EndCombo();
                    }
                }
            }

            ImGui.Spacing();

            bool canAdd = !string.IsNullOrWhiteSpace(newRealCharacterBuffer) &&
                          !string.IsNullOrWhiteSpace(newCSCharacterBuffer) &&
                          !plugin.Configuration.CharacterAssignments.ContainsKey(newRealCharacterBuffer);

            if (!canAdd)
                ImGui.BeginDisabled();

            if (ImGui.Button("Add Assignment"))
            {
                string designToSave = newAssignmentUseDesign ? newAssignmentDesignBuffer : null;
                plugin.Configuration.CharacterAssignments[newRealCharacterBuffer] = BuildCharacterAssignmentValue(newCSCharacterBuffer, designToSave);
                plugin.AchievementTracker?.OnAssignmentSet();
                plugin.AchievementTracker?.CheckAssignmentCount();
                plugin.Configuration.Save();
                Plugin.Log.Debug($"[CharacterAssignment] Added: {newRealCharacterBuffer} → {BuildCharacterAssignmentValue(newCSCharacterBuffer, designToSave)}");
                newRealCharacterBuffer = "";
                newCSCharacterBuffer = "";
                newAssignmentUseDesign = false;
                newAssignmentDesignBuffer = "";
            }

            if (!canAdd)
                ImGui.EndDisabled();

            if (!canAdd && !string.IsNullOrWhiteSpace(newRealCharacterBuffer) && plugin.Configuration.CharacterAssignments.ContainsKey(newRealCharacterBuffer))
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.6f, 0.6f, 1f));
                ImGui.Text("Assignment already exists");
                ImGui.PopStyleColor();
            }

            // Show helpful info if no known characters
            if (!knownRealCharacters.Any())
            {
                ImGui.Spacing();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.6f, 1f));
                ImGui.TextWrapped("Tip: The plugin will remember character names after you log into them and use a CS+ character at least once.");
                ImGui.PopStyleColor();
            }

            if (plugin.Configuration.LastUsedCharacterByPlayer.Any())
            {
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();

                if (ImGui.TreeNode("Manage Known In-Game Characters"))
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.9f, 1.0f, 1f));
                    ImGui.TextWrapped("These are the in-game characters CS+ has seen you log into. Remove any that no longer exist or that you want pruned from the dropdowns above and in the Gallery Main Character picker.");
                    ImGui.PopStyleColor();

                    ImGui.Spacing();

                    // Current player, so we can mark it in the list (allowed to delete but it re-adds on next apply)
                    string? currentPlayerKey = null;
                    if (Plugin.ClientState.IsLoggedIn && Plugin.ObjectTable.LocalPlayer is { } player && player.HomeWorld.IsValid)
                    {
                        currentPlayerKey = $"{player.Name.TextValue}@{player.HomeWorld.Value.Name}";
                    }

                    string? toRemoveKey = null;

                    // Layout: match the Character Assignments style above , truncated text on the
                    // left with tooltip, red SmallButton on the right at a fixed position.
                    float removeButtonWidth = ImGui.CalcTextSize("Remove").X + ImGui.GetStyle().FramePadding.X * 2 + 4;
                    float buttonSpacingKnown = ImGui.GetStyle().ItemSpacing.X;
                    float availableWidth = ImGui.GetContentRegionAvail().X;
                    float maxTextWidth = availableWidth - removeButtonWidth - buttonSpacingKnown - 10;

                    foreach (var kvp in plugin.Configuration.LastUsedCharacterByPlayer.OrderBy(k => k.Key))
                    {
                        string physicalKey = kvp.Key;
                        string csMapping = kvp.Value;
                        bool isCurrent = physicalKey == currentPlayerKey;

                        // Build full display text
                        string displayText = physicalKey;
                        if (isCurrent)
                            displayText += " (currently logged in)";
                        if (!string.IsNullOrEmpty(csMapping))
                            displayText += $" → {csMapping}";

                        string fullTooltip = displayText;

                        // Truncate if too long
                        string truncatedText = displayText;
                        bool wasTruncated = false;
                        if (ImGui.CalcTextSize(displayText).X > maxTextWidth)
                        {
                            wasTruncated = true;
                            while (truncatedText.Length > 3 && ImGui.CalcTextSize(truncatedText + "...").X > maxTextWidth)
                                truncatedText = truncatedText.Substring(0, truncatedText.Length - 1);
                            truncatedText += "...";
                        }

                        // Draw coloured text , green for the physical name, grey for the mapping
                        var arrowIndex = truncatedText.IndexOf(" → ");
                        if (arrowIndex > 0)
                        {
                            var namePart = truncatedText.Substring(0, arrowIndex);
                            var restPart = truncatedText.Substring(arrowIndex);

                            ImGui.PushStyleColor(ImGuiCol.Text, isCurrent ? new Vector4(0.7f, 1f, 0.7f, 1f) : new Vector4(0.7f, 0.9f, 0.7f, 1f));
                            ImGui.Text(namePart);
                            ImGui.PopStyleColor();

                            ImGui.SameLine(0, 0);
                            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.7f, 1f));
                            ImGui.Text(restPart);
                            ImGui.PopStyleColor();
                        }
                        else
                        {
                            ImGui.PushStyleColor(ImGuiCol.Text, isCurrent ? new Vector4(0.7f, 1f, 0.7f, 1f) : new Vector4(0.9f, 0.9f, 0.9f, 1f));
                            ImGui.Text(truncatedText);
                            ImGui.PopStyleColor();
                        }

                        if (wasTruncated && ImGui.IsItemHovered())
                            ImGui.SetTooltip(fullTooltip);

                        // Remove button , same red SmallButton style as Character Assignments above
                        ImGui.SameLine(availableWidth - removeButtonWidth + buttonSpacingKnown);

                        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.8f, 0.3f, 0.3f, 0.6f));
                        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.9f, 0.4f, 0.4f, 0.8f));
                        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1.0f, 0.5f, 0.5f, 1.0f));

                        if (ImGui.SmallButton($"Remove##knownChar_{physicalKey}"))
                        {
                            toRemoveKey = physicalKey;
                        }
                        ImGui.PopStyleColor(3);

                        if (ImGui.IsItemHovered())
                            ImGui.SetTooltip($"Remove {physicalKey} from known characters");
                    }

                    if (toRemoveKey != null)
                    {
                        RemoveKnownInGameCharacter(toRemoveKey);
                    }

                    ImGui.TreePop();
                }
            }

            ImGui.Spacing();
        }

        private void DrawClassicBackupSettings()
{
            // Check for pending import file
            if (pendingImportPath != null)
            {
                string importPath;
                lock (this)
                {
                    importPath = pendingImportPath;
                    pendingImportPath = null;
                }

                if (File.Exists(importPath))
                {
                    Plugin.Log.Info($"[Settings] Processing import file: {importPath}");
                    AddImportedFileToBackups(importPath);
                }
                else
                {
                    lastBackupStatusMessage = "❌ Selected file does not exist";
                    lastBackupStatusTime = DateTime.Now;
                }
            }

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.9f, 1.0f, 1f));
            ImGui.TextWrapped("Create manual backups and restore configurations from backup files.");
            ImGui.PopStyleColor();

            ImGui.Spacing();

            // Current backup status (refresh each time)
            var backupInfo = BackupManager.GetBackupInfo();
            RefreshAvailableBackups(); // Make sure we have current data

            ImGui.Text("Backup Status:");
            ImGui.Indent();

            if (backupInfo.BackupExists)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1f));
                ImGui.Text($"Last automatic backup: {backupInfo.LastBackupDate?.ToString("yyyy-MM-dd HH:mm")}");
                ImGui.Text($"Total backups: {availableBackups.Count}"); // Use the current count
                if (!string.IsNullOrEmpty(backupInfo.LastBackupVersion))
                    ImGui.Text($"Version: {backupInfo.LastBackupVersion}");
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.8f, 0.6f, 1f));
                ImGui.Text($"Total backups: {availableBackups.Count}");
                if (availableBackups.Count == 0)
                    ImGui.Text("No backups found");
                ImGui.PopStyleColor();
            }

            ImGui.Unindent();
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Manual backup section
            ImGui.Text("Create Manual Backup:");
            ImGui.Spacing();

            var totalScale = GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier);
            var contentWidth = ImGui.GetContentRegionAvail().X;
            var labelWidth = 120f * totalScale;
            var inputWidth = contentWidth - labelWidth - (20f * totalScale);

            DrawFixedSetting("Backup Name:", labelWidth, inputWidth * 0.7f, () =>
            {
                if (ImGui.InputTextWithHint("##BackupName", "Optional custom name", ref backupNameBuffer, 50))
                {
                    // Sanitize input
                    backupNameBuffer = string.Join("_", backupNameBuffer.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
                }
                DrawTooltip("Optional custom name for the backup. If empty, a timestamp will be used.");
            });

            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.8f, 0.5f, 0.7f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.9f, 0.6f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.5f, 1.0f, 0.7f, 1.0f));

            if (ImGui.Button("Create Manual Backup", new Vector2(200f * totalScale, 30f * totalScale)))
            {
                CreateManualBackup();
            }
            ImGui.PopStyleColor(3);

            DrawTooltip("Creates a backup of your current configuration in the plugin's backup folder that you can restore later.");

            // Show status message if recent
            if (!string.IsNullOrEmpty(lastBackupStatusMessage) &&
                DateTime.Now - lastBackupStatusTime < TimeSpan.FromSeconds(5))
            {
                ImGui.Spacing();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1f));
                ImGui.Text(lastBackupStatusMessage);
                ImGui.PopStyleColor();
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Restore section
            ImGui.Text("Restore Configuration:");
            ImGui.Spacing();

            if (availableBackups.Any())
            {
                ImGui.Text("Available Backups:");
                ImGui.Spacing();

                // Backup list with restore buttons
                if (ImGui.BeginChild("BackupList", new Vector2(0, 120f * totalScale), true))
                {
                    foreach (var backup in availableBackups.Take(10)) // Show only first 10
                    {
                        // Calculate positions for proper alignment
                        var availableWidth = ImGui.GetContentRegionAvail().X;
                        var restoreButtonWidth = 70f * totalScale;
                        var deleteButtonWidth = 60f * totalScale;
                        var buttonSpacing = 5f * totalScale;
                        var totalButtonWidth = restoreButtonWidth + deleteButtonWidth + buttonSpacing;
                        var textWidth = availableWidth - totalButtonWidth - (10f * totalScale); // 10f for spacing

                        var displayColor = backup.IsManual ? new Vector4(0.8f, 0.9f, 1.0f, 1f) : new Vector4(0.7f, 0.7f, 0.8f, 1f);

                        ImGui.PushStyleColor(ImGuiCol.Text, displayColor);

                        // Truncate text if too long
                        var displayText = backup.GetDisplayName();
                        if (displayText.Length > 45) // Adjust for smaller space due to two buttons
                        {
                            displayText = displayText.Substring(0, 42) + "...";
                        }

                        ImGui.Text(displayText);
                        ImGui.PopStyleColor();

                        // Position buttons on the same line
                        ImGui.SameLine();
                        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (textWidth - ImGui.CalcTextSize(displayText).X));

                        // Restore button
                        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.8f, 0.6f, 0.3f, 0.7f));
                        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.9f, 0.7f, 0.4f, 0.8f));
                        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1.0f, 0.8f, 0.5f, 1.0f));

                        if (ImGui.Button($"Restore##{backup.FileName}", new Vector2(restoreButtonWidth, 0)))
                        {
                            RestoreFromBackup(backup.FilePath);
                        }
                        ImGui.PopStyleColor(3);

                        if (ImGui.IsItemHovered())
                        {
                            ImGui.SetTooltip($"Restore configuration from:\n{backup.FileName}\nCreated: {backup.CreatedDate:yyyy-MM-dd HH:mm:ss}");
                        }

                        // Delete button
                        ImGui.SameLine();

                        // Check if Ctrl+Shift is held for delete functionality
                        bool isCtrlShiftHeld = ImGui.GetIO().KeyCtrl && ImGui.GetIO().KeyShift;

                        // Dim the button if Ctrl+Shift is not held
                        if (!isCtrlShiftHeld)
                        {
                            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.2f, 0.2f, 0.4f));
                            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.25f, 0.25f, 0.5f));
                            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.3f, 0.3f, 0.6f));
                        }
                        else
                        {
                            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.8f, 0.3f, 0.3f, 0.7f));
                            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.9f, 0.4f, 0.4f, 0.8f));
                            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1.0f, 0.5f, 0.5f, 1.0f));
                        }

                        bool deleteClicked = ImGui.Button($"Delete##{backup.FileName}", new Vector2(deleteButtonWidth, 0));

                        if (deleteClicked && isCtrlShiftHeld)
                        {
                            DeleteBackup(backup.FilePath, backup.FileName);
                        }
                        ImGui.PopStyleColor(3);

                        if (ImGui.IsItemHovered())
                        {
                            if (isCtrlShiftHeld)
                            {
                                ImGui.SetTooltip($"Delete backup file:\n{backup.FileName}\nThis action cannot be undone!");
                            }
                            else
                            {
                                ImGui.SetTooltip($"Delete backup file:\n{backup.FileName}\n\nHold Ctrl+Shift and click to delete\n(prevents accidental deletion)");
                            }
                        }
                    }
                }
                ImGui.EndChild();
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.7f, 1f));
                ImGui.Text("No backup files found");
                ImGui.PopStyleColor();
            }

            ImGui.Spacing();

            // Import config file button
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.9f, 0.7f, 0.4f, 0.7f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(1.0f, 0.8f, 0.5f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1.0f, 0.9f, 0.6f, 1.0f));

            if (ImGui.Button("Add Config File...", new Vector2(200f * totalScale, 30f * totalScale)))
            {
                ImportConfigurationFile();
            }
            ImGui.PopStyleColor(3);

            DrawTooltip("Opens a file browser to select and add a CharacterSelectPlus configuration file to your Available Backups list.");

            ImGui.Spacing();

            // Warning about restore
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.8f, 0.6f, 1f));

            // Warning icon
            ImGui.PushFont(UiBuilder.IconFont);
            ImGui.Text($"{FontAwesomeIcon.ExclamationTriangle.ToIconString()}");
            ImGui.PopFont();

            ImGui.SameLine();
            ImGui.TextWrapped("Restoring will overwrite your current configuration. A backup will be created automatically before restoring.");
            ImGui.PopStyleColor();

            ImGui.Spacing();
        }

        private void DrawClassicJobAssignmentSettings()
{
            // Enable toggle for Job-based switching
            bool enableJobAssignments = plugin.Configuration.EnableJobAssignments;
            if (ImGui.Checkbox("Enable Job-Based Character Switching", ref enableJobAssignments))
            {
                plugin.Configuration.EnableJobAssignments = enableJobAssignments;
                plugin.Configuration.Save();
            }
            DrawTooltip("Automatically switch CS+ character/design when you change jobs in-game.\nJob-specific assignments take priority over role assignments.");

            // Warning about Glamourer Automations conflict
            if (enableJobAssignments)
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 0.7f, 0.3f, 1.0f));
                ImGui.PushFont(UiBuilder.IconFont);
                ImGui.Text(FontAwesomeIcon.ExclamationTriangle.ToIconString());
                ImGui.PopFont();
                ImGui.PopStyleColor();
                DrawTooltip("WARNING: This feature will conflict with Glamourer's Automations!\n\nBoth features trigger on job change and will fight each other.\nDisable Glamourer Automations if using this feature, or vice versa.");
            }

            // Enable toggle for Gearset assignments
            bool enableGearsetAssignments = plugin.Configuration.EnableGearsetAssignments;
            if (ImGui.Checkbox("Enable Gearset Assignments", ref enableGearsetAssignments))
            {
                plugin.Configuration.EnableGearsetAssignments = enableGearsetAssignments;
                plugin.Configuration.Save();
                if (enableGearsetAssignments) plugin.AchievementTracker?.OnGearsetAssignmentsEnabled();
            }
            DrawTooltip("Allow assigning a gearset to each character/design.\nWhen applied, it will automatically switch to that gearset.\nConfigure gearsets in the Add/Edit Character or Design forms.");

            if (enableJobAssignments || enableGearsetAssignments)
            {
                bool showJobIcons = plugin.Configuration.ShowJobIconsOnCards;
                if (ImGui.Checkbox("Show Job Icons On Character Cards", ref showJobIcons))
                {
                    plugin.Configuration.ShowJobIconsOnCards = showJobIcons;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Show icons for job, role, and gearset assignments in the bottom-right corner of character cards.");

                if (showJobIcons)
                {
                    ImGui.Indent();
                    bool monoIcons = plugin.Configuration.JobIconsMonochrome;
                    if (ImGui.Checkbox("Monochrome Job Icons", ref monoIcons))
                    {
                        plugin.Configuration.JobIconsMonochrome = monoIcons;
                        plugin.Configuration.Save();
                    }
                    DrawTooltip("Use dark neutral job icons that blend with the card instead of role-coloured ones.");
                    ImGui.Unindent();
                }
            }

            if (!enableJobAssignments && !enableGearsetAssignments)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.65f, 1.0f));
                ImGui.TextWrapped("Enable a feature above to configure job/gearset assignments.");
                ImGui.PopStyleColor();
                ImGui.Spacing();
                return;
            }

            // Only show job assignment UI if that feature is enabled
            if (!enableJobAssignments)
            {
                ImGui.Spacing();
                return;
            }

            ImGui.Spacing();

            // Info text
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.8f, 0.9f, 1.0f));
            ImGui.TextWrapped("Assign CS+ characters or designs to specific jobs or roles. When you switch to that job, CS+ will automatically apply the assigned character/design.");
            ImGui.PopStyleColor();

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Current assignments list
            if (plugin.Configuration.JobAssignments.Count > 0)
            {
                ImGui.Text("Current Assignments:");
                ImGui.Spacing();

                // Calculate button width for layout
                float removeButtonWidth = ImGui.CalcTextSize("Remove").X + ImGui.GetStyle().FramePadding.X * 2 + 4;
                float buttonSpacing = ImGui.GetStyle().ItemSpacing.X;
                float jobAvailableWidth = ImGui.GetContentRegionAvail().X;
                float jobMaxTextWidth = jobAvailableWidth - removeButtonWidth - buttonSpacing - 10;

                string? keyToRemove = null;

                foreach (var kvp in plugin.Configuration.JobAssignments)
                {
                    // Parse the key
                    string displayKey;
                    if (kvp.Key.StartsWith("Job_"))
                    {
                        var jobIdStr = kvp.Key.Substring(4);
                        if (uint.TryParse(jobIdStr, out var jobId))
                        {
                            var jobInfo = JobData.FirstOrDefault(j => j.Id == jobId);
                            displayKey = jobInfo.Name ?? $"Job {jobId}";
                        }
                        else
                        {
                            displayKey = kvp.Key;
                        }
                    }
                    else if (kvp.Key.StartsWith("Role_"))
                    {
                        displayKey = $"Role: {kvp.Key.Substring(5)}";
                    }
                    else
                    {
                        displayKey = kvp.Key;
                    }

                    // Parse the value
                    var (charName, designName) = plugin.ParseJobAssignment(kvp.Value);
                    string displayValue = !string.IsNullOrEmpty(designName)
                        ? $"{charName} : {designName}"
                        : charName ?? "(Invalid)";

                    // Build full display text
                    string fullText = $"{displayKey} → {displayValue}";
                    string fullTooltip = fullText;

                    // Truncate if too long
                    string truncatedText = fullText;
                    bool wasTruncated = false;
                    if (ImGui.CalcTextSize(fullText).X > jobMaxTextWidth)
                    {
                        wasTruncated = true;
                        while (truncatedText.Length > 3 && ImGui.CalcTextSize(truncatedText + "...").X > jobMaxTextWidth)
                        {
                            truncatedText = truncatedText.Substring(0, truncatedText.Length - 1);
                        }
                        truncatedText += "...";
                    }

                    // Draw coloured text segments
                    var arrowIndex = truncatedText.IndexOf(" → ");
                    if (arrowIndex > 0)
                    {
                        var keyPart = truncatedText.Substring(0, arrowIndex);
                        var restPart = truncatedText.Substring(arrowIndex);

                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.9f, 0.7f, 1.0f));
                        ImGui.Text(keyPart);
                        ImGui.PopStyleColor();

                        ImGui.SameLine(0, 0);
                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1.0f));
                        ImGui.Text(restPart);
                        ImGui.PopStyleColor();
                    }
                    else
                    {
                        ImGui.Text(truncatedText);
                    }

                    // Show full text in tooltip if truncated
                    if (wasTruncated && ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip(fullTooltip);
                    }

                    // Position button on the right
                    ImGui.SameLine(jobAvailableWidth - removeButtonWidth);
                    ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.3f, 0.6f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.8f, 0.4f, 0.4f, 0.8f));
                    if (ImGui.SmallButton($"Remove##{kvp.Key}"))
                    {
                        keyToRemove = kvp.Key;
                    }
                    ImGui.PopStyleColor(2);
                }

                if (keyToRemove != null)
                {
                    plugin.Configuration.JobAssignments.Remove(keyToRemove);
                    plugin.Configuration.Save();
                }

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            // Add new assignment section
            ImGui.Text("Add New Assignment:");
            ImGui.Spacing();

            // Assignment type (Job or Role)
            ImGui.Text("Type:");
            ImGui.SameLine();
            ImGui.RadioButton("Specific Job", ref newJobAssignmentType, 0);
            ImGui.SameLine();
            ImGui.RadioButton("Job Role", ref newJobAssignmentType, 1);
            DrawTooltip("Specific Job: Triggers only for that exact job.\nJob Role: Triggers for all jobs in that role (e.g., all tanks).");

            ImGui.Spacing();

            // Job/Role selection
            if (newJobAssignmentType == 0)
            {
                // Job dropdown - grouped by role
                ImGui.Text("Job:");
                ImGui.SameLine();
                ImGui.SetNextItemWidth(200f);

                var jobNames = JobData.Select(j => $"{j.Name} ({j.Role})").ToArray();
                if (ImGui.Combo("##JobSelect", ref newJobAssignmentJobIndex, jobNames, jobNames.Length))
                {
                    // Selection changed
                }
            }
            else
            {
                // Role dropdown
                ImGui.Text("Role:");
                ImGui.SameLine();
                ImGui.SetNextItemWidth(200f);
                ImGui.Combo("##RoleSelect", ref newJobAssignmentRoleIndex, RoleNames, RoleNames.Length);
            }

            ImGui.Spacing();

            // Character selection
            var characterNames = plugin.Characters.Select(c => c.Name).ToArray();
            if (characterNames.Length == 0)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 0.7f, 0.4f, 1.0f));
                ImGui.TextWrapped("No CS+ characters found. Create a character first.");
                ImGui.PopStyleColor();
                ImGui.Spacing();
                return;
            }

            ImGui.Text("Character:");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(200f);
            if (ImGui.Combo("##CharacterSelect", ref newJobAssignmentCharacterIndex, characterNames, characterNames.Length))
            {
                // Reset design selection when character changes
                newJobAssignmentDesignIndex = 0;
                newJobAssignmentUseDesign = false;
            }

            // Ensure valid index
            if (newJobAssignmentCharacterIndex >= characterNames.Length)
                newJobAssignmentCharacterIndex = 0;

            ImGui.Spacing();

            // Design selection (optional)
            var selectedCharacter = plugin.Characters.ElementAtOrDefault(newJobAssignmentCharacterIndex);
            if (selectedCharacter != null && selectedCharacter.Designs.Count > 0)
            {
                ImGui.Checkbox("Use specific design", ref newJobAssignmentUseDesign);
                DrawTooltip("If checked, apply a specific design. Otherwise, just apply the character.");

                if (newJobAssignmentUseDesign)
                {
                    var designNames = selectedCharacter.Designs.Select(d => d.Name).ToArray();
                    ImGui.Text("Design:");
                    ImGui.SameLine();
                    ImGui.SetNextItemWidth(200f);
                    ImGui.Combo("##DesignSelect", ref newJobAssignmentDesignIndex, designNames, designNames.Length);

                    if (newJobAssignmentDesignIndex >= designNames.Length)
                        newJobAssignmentDesignIndex = 0;
                }
            }

            ImGui.Spacing();

            // Add button
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.7f, 0.4f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.8f, 0.5f, 0.9f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.5f, 0.9f, 0.6f, 1.0f));

            if (ImGui.Button("+ Add Assignment"))
            {
                // Build the key
                string key;
                if (newJobAssignmentType == 0)
                {
                    // Specific job
                    var selectedJob = JobData.ElementAtOrDefault(newJobAssignmentJobIndex);
                    key = $"Job_{selectedJob.Id}";
                }
                else
                {
                    // Role
                    key = $"Role_{RoleNames[newJobAssignmentRoleIndex]}";
                }

                // Build the value
                string value;
                if (newJobAssignmentUseDesign && selectedCharacter != null)
                {
                    var design = selectedCharacter.Designs.ElementAtOrDefault(newJobAssignmentDesignIndex);
                    if (design != null)
                    {
                        value = $"Design:{selectedCharacter.Name}:{design.Name}";
                    }
                    else
                    {
                        value = $"Character:{selectedCharacter.Name}";
                    }
                }
                else if (selectedCharacter != null)
                {
                    value = $"Character:{selectedCharacter.Name}";
                }
                else
                {
                    value = "";
                }

                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value))
                {
                    plugin.Configuration.JobAssignments[key] = value;
                    plugin.AchievementTracker?.OnJobAssignmentSet();
                    plugin.AchievementTracker?.CheckJobAssignmentCount();
                    plugin.Configuration.Save();
                }
            }
            ImGui.PopStyleColor(3);

            ImGui.Spacing();

            // Info note
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.7f, 1.0f));
            ImGui.TextWrapped("Note: Job-specific assignments take priority over role assignments. If both 'Reapply Last Design on Job Change' and Job Assignments are enabled, Job Assignments are checked first.");
            ImGui.PopStyleColor();

            ImGui.Spacing();
        }

        private void DrawClassicNameSyncSettings()
{
            // Mark feature as seen when this section is opened
            if (!plugin.Configuration.SeenFeatures.Contains(FeatureKeys.NameSync))
            {
                plugin.Configuration.SeenFeatures.Add(FeatureKeys.NameSync);
                plugin.Configuration.Save();
            }

            // Your Name section
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Your Name");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Simple glow option - always visible so users can enable it before the main toggle
            bool simpleGlow = plugin.Configuration.UseSimpleNameplateGlow;
            if (ImGui.Checkbox("Use simple glow (enable if crashing)", ref simpleGlow))
            {
                plugin.Configuration.UseSimpleNameplateGlow = simpleGlow;
                plugin.Configuration.Save();
            }
            DrawTooltip("Use a simple solid glow instead of the animated wave effect.\n\nEnable this if you're experiencing crashes, especially when using\nHonorific's animated gradient titles (Wave/Pulse/Static).\n\nThe game has internal limits on nameplate effects - this option\nreduces the effect complexity to stay within those limits.");

            ImGui.Spacing();

            // Main toggle
            bool enableNameReplacement = plugin.Configuration.EnableNameReplacement;
            if (ImGui.Checkbox("Show my CS+ name to myself", ref enableNameReplacement))
            {
                plugin.Configuration.EnableNameReplacement = enableNameReplacement;
                if (enableNameReplacement) plugin.AchievementTracker?.OnNameSyncEnabled();

                // Set defaults when enabling
                if (enableNameReplacement)
                {
                    plugin.Configuration.NameReplacementNameplate = true;
                    plugin.Configuration.NameReplacementChat = true;
                    plugin.Configuration.NameReplacementPartyList = true;
                    // HideFCTagInNameplate stays at its current value (default false)

                    // Initialize the processor on-demand (deferred from startup for performance)
                    plugin.EnsurePlayerNameProcessorInitialized();
                }

                plugin.Configuration.Save();
            }
            DrawTooltip("Replace your in-game name with your CS+ character name in various UI elements.\nThis is client-side only - other players will not see this unless they also have CS+ and you've opted in.");

            // Sub-options (only show when main toggle enabled)
            if (plugin.Configuration.EnableNameReplacement)
            {
                ImGui.Indent(20f);

                // Nameplate sub-option
                bool nameplateEnabled = plugin.Configuration.NameReplacementNameplate;
                if (ImGui.Checkbox("Nameplate", ref nameplateEnabled))
                {
                    plugin.Configuration.NameReplacementNameplate = nameplateEnabled;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Replace your nameplate above your character with your CS+ name.");

                // Chat sub-option
                bool chatEnabled = plugin.Configuration.NameReplacementChat;
                if (ImGui.Checkbox("Chat messages", ref chatEnabled))
                {
                    plugin.Configuration.NameReplacementChat = chatEnabled;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Replace your name in chat message sender display.");

                // Party list sub-option
                bool partyListEnabled = plugin.Configuration.NameReplacementPartyList;
                if (ImGui.Checkbox("Party list", ref partyListEnabled))
                {
                    plugin.Configuration.NameReplacementPartyList = partyListEnabled;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Replace your name in the party list.");

                // FC tag hiding (only relevant for nameplate)
                ImGui.Spacing();
                bool hideFCTag = plugin.Configuration.HideFCTagInNameplate;
                if (ImGui.Checkbox("Hide FC tag", ref hideFCTag))
                {
                    plugin.Configuration.HideFCTagInNameplate = hideFCTag;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Hide your Free Company tag from your nameplate.\nOnly affects nameplate, not other UI elements.");

                bool skipMatching = plugin.Configuration.SkipNameSyncWhenNamesMatch;
                if (ImGui.Checkbox("Skip when my name already matches", ref skipMatching))
                {
                    plugin.Configuration.SkipNameSyncWhenNamesMatch = skipMatching;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Doesn't sync or replace your name while the applied character's name matches\nyour in-game character's name.");

                ImGui.Unindent(20f);
            }

            // Sharing section
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Sharing");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Opt-in for others seeing your name
            bool allowOthers = plugin.Configuration.AllowOthersToSeeMyCSName;
            if (ImGui.Checkbox("Allow others to see my CS+ name", ref allowOthers))
            {
                plugin.Configuration.AllowOthersToSeeMyCSName = allowOthers;
                if (allowOthers) plugin.AchievementTracker?.OnSharedNameEnabled();
                plugin.Configuration.Save();
                plugin.NotifySyncedNameChanged();
            }
            DrawTooltip("When enabled, other CS+ users who have 'Show other CS+ users' names' turned on\nwill see your CS+ character name instead of your in-game name.\nRequires your profile to be set to 'Direct Sharing' or 'Public'.");

            // Show requirement note
            ImGui.Indent(24);
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.7f, 1.0f));
            ImGui.TextWrapped("Requires RP Profile sharing set to 'Direct Sharing' or 'Public' (not Private).");
            ImGui.PopStyleColor();
            ImGui.Unindent(24);

            // Other users section
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Other CS+ Users");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            bool enableShared = plugin.Configuration.EnableSharedNameReplacement;
            if (ImGui.Checkbox("Show other CS+ users' names", ref enableShared))
            {
                plugin.Configuration.EnableSharedNameReplacement = enableShared;

                // Initialize the processor on-demand (deferred from startup for performance)
                if (enableShared)
                {
                    plugin.EnsurePlayerNameProcessorInitialized();
                }

                plugin.Configuration.Save();
            }
            DrawTooltip("See other CS+ users' character names instead of their in-game names.\nOnly shows for users who have opted in to share their name.\nThis is independent of self name replacement - you can use one without the other.\nAlso works through your sync service with people you're paired with.");

            // Simple glow for others option (only show when shared name replacement is enabled)
            if (plugin.Configuration.EnableSharedNameReplacement)
            {
                ImGui.Indent(20f);
                bool simpleGlowOthers = plugin.Configuration.UseSimpleGlowForOthers;
                if (ImGui.Checkbox("Use simple glow for others", ref simpleGlowOthers))
                {
                    plugin.Configuration.UseSimpleGlowForOthers = simpleGlowOthers;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Use a simple solid glow instead of animated wave effect for other players' nameplates.\n\nThis disables the periodic nameplate refresh that enables smooth animation.\nEnable this if you notice performance issues or crashes with many CS+ users nearby.");
                ImGui.Unindent(20f);
            }

            bool appliedTargets = plugin.Configuration.ShowCSNameOnAppliedTargets;
            if (ImGui.Checkbox("Show CS+ name on Applied targets", ref appliedTargets))
            {
                plugin.Configuration.ShowCSNameOnAppliedTargets = appliedTargets;
                if (!appliedTargets) plugin.LocalTargetOverrides.Clear();
                plugin.Configuration.Save();
            }
            DrawTooltip("When Apply to Target is used on an NPC or mannequin, show the applied CS+ character's name above them.\n\nLocal-only - never sent to other players. Clears on zone change.");

            // Quick Reveal section
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Quick Reveal");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            bool enableRevealKeybind = plugin.Configuration.EnableRevealActualNamesKeybind;
            if (ImGui.Checkbox("Hold key to reveal actual names", ref enableRevealKeybind))
            {
                plugin.Configuration.EnableRevealActualNamesKeybind = enableRevealKeybind;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, hold the selected key to temporarily see actual in-game names\ninstead of CS+ names. Useful for checking who someone really is.");

            if (plugin.Configuration.EnableRevealActualNamesKeybind)
            {
                ImGui.Indent(20f);

                // Get current key display name
                string currentKeyName;
                if (plugin.Configuration.RevealActualNamesCustomKey > 0)
                {
                    currentKeyName = !string.IsNullOrEmpty(plugin.Configuration.RevealActualNamesCustomKeyName)
                        ? plugin.Configuration.RevealActualNamesCustomKeyName
                        : $"Key {plugin.Configuration.RevealActualNamesCustomKey}";
                }
                else
                {
                    currentKeyName = plugin.Configuration.RevealActualNamesKey switch
                    {
                        Configuration.RevealNamesKeyOption.Alt => "Alt",
                        Configuration.RevealNamesKeyOption.Ctrl => "Ctrl",
                        Configuration.RevealNamesKeyOption.Shift => "Shift",
                        _ => "Alt"
                    };
                }

                // Get current modifier display name
                string currentModifierName = plugin.Configuration.RevealActualNamesModifier switch
                {
                    0x11 => "Ctrl",
                    0x10 => "Shift",
                    0x12 => "Alt",
                    _ => "None"
                };

                // Modifier dropdown
                ImGui.Text("Keybind:");
                ImGui.SameLine();

                var modifierOptions = new[] { "None", "Ctrl", "Shift", "Alt" };
                int currentModifierIndex = plugin.Configuration.RevealActualNamesModifier switch
                {
                    0x11 => 1, // Ctrl
                    0x10 => 2, // Shift
                    0x12 => 3, // Alt
                    _ => 0     // None
                };

                ImGui.SetNextItemWidth(70f);
                if (ImGui.Combo("##RevealModifier", ref currentModifierIndex, modifierOptions, modifierOptions.Length))
                {
                    plugin.Configuration.RevealActualNamesModifier = currentModifierIndex switch
                    {
                        1 => 0x11, // Ctrl
                        2 => 0x10, // Shift
                        3 => 0x12, // Alt
                        _ => 0     // None
                    };
                    plugin.Configuration.RevealActualNamesModifierName = currentModifierIndex > 0 ? modifierOptions[currentModifierIndex] : "";
                    plugin.Configuration.Save();
                }

                // Plus sign between modifier and key
                if (currentModifierIndex > 0)
                {
                    ImGui.SameLine();
                    ImGui.Text("+");
                }

                ImGui.SameLine();

                // Key capture button
                if (isCapturingRevealKey)
                {
                    // Check for key press (skip modifier keys when capturing)
                    int? capturedKey = null;
                    foreach (var kvp in KeyNames)
                    {
                        // Skip modifier keys - they should be set via dropdown
                        if (kvp.Key == 0x10 || kvp.Key == 0x11 || kvp.Key == 0x12 ||
                            kvp.Key == 0xA0 || kvp.Key == 0xA1 || kvp.Key == 0xA2 ||
                            kvp.Key == 0xA3 || kvp.Key == 0xA4 || kvp.Key == 0xA5)
                            continue;

                        if ((GetAsyncKeyState(kvp.Key) & 0x8000) != 0)
                        {
                            capturedKey = kvp.Key;
                            break;
                        }
                    }

                    if (capturedKey.HasValue)
                    {
                        plugin.Configuration.RevealActualNamesCustomKey = capturedKey.Value;
                        plugin.Configuration.RevealActualNamesCustomKeyName = KeyNames.TryGetValue(capturedKey.Value, out var name) ? name : $"Key {capturedKey.Value}";
                        plugin.Configuration.Save();
                        isCapturingRevealKey = false;
                    }

                    // Flashing "Press a key..." button
                    float pulse = (float)(Math.Sin(ImGui.GetTime() * 6) * 0.5 + 0.5);
                    ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f + pulse * 0.3f, 0.5f + pulse * 0.2f, 0.8f, 1.0f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f + pulse * 0.3f, 0.6f + pulse * 0.2f, 0.9f, 1.0f));
                    if (ImGui.Button("Press a key...", new Vector2(100f, 0f)))
                    {
                        isCapturingRevealKey = false;
                    }
                    ImGui.PopStyleColor(2);

                    ImGui.SameLine();
                    if (ImGui.SmallButton("Cancel"))
                    {
                        isCapturingRevealKey = false;
                    }
                }
                else
                {
                    // Normal button showing current key
                    ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.25f, 0.25f, 0.3f, 1.0f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.35f, 0.35f, 0.45f, 1.0f));
                    if (ImGui.Button($"{currentKeyName}##RevealKey", new Vector2(100f, 0f)))
                    {
                        isCapturingRevealKey = true;
                    }
                    ImGui.PopStyleColor(2);
                }
                DrawTooltip("Set your keybind. Use the dropdown for a modifier (Ctrl/Shift/Alt) and click the button to set the main key.");

                ImGui.Unindent(20f);
            }

            ImGui.Spacing();
        }

        private void DrawClassicConflictResolutionSettings()
{
            ImGui.Spacing();

            // Center the warning box
            var availableWidth = ImGui.GetContentRegionAvail().X;
            var warningBoxWidth = availableWidth * 0.9f; // Use 90% of available width
            var centerOffset = (availableWidth - warningBoxWidth) * 0.5f;

            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + centerOffset);

            // Warning box
            ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(1.0f, 0.6f, 0.0f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 0.8f, 0.0f, 1.0f));
            if (ImGui.BeginChild("ConflictWarning", new Vector2(warningBoxWidth, 80), true, ImGuiWindowFlags.NoScrollbar))
            {
                // Warning icon + text
                ImGui.PushFont(UiBuilder.IconFont);
                ImGui.Text($"{FontAwesomeIcon.ExclamationTriangle.ToIconString()}");
                ImGui.PopFont();
                ImGui.SameLine();
                ImGui.TextWrapped("EXPERIMENTAL FEATURE");
                ImGui.TextWrapped("This feature automatically manages mod conflicts by controlling which mods are enabled per character. Use at your own risk.");
            }
            ImGui.EndChild();
            ImGui.PopStyleColor(2); // Pop both Border and Text colors

            ImGui.Spacing();
            ImGui.Indent();

            // Main checkbox
            var enabled = plugin.Configuration.EnableConflictResolution;
            if (ImGui.Checkbox("Enable Conflict Resolution", ref enabled))
            {
                // Back up Penumbra collection files before enabling CR
                if (enabled && !plugin.Configuration.EnableConflictResolution)
                {
                    plugin.BackupPenumbraCollections();
                    plugin.AchievementTracker?.OnConflictResolutionEnabled();
                }

                plugin.Configuration.EnableConflictResolution = enabled;
                plugin.SaveConfiguration();
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.PushTextWrapPos(300f);
                ImGui.TextUnformatted("When enabled, allows you to select specific mods per character/design that will automatically enable/disable when switching. This prevents mod conflicts without manual Penumbra management.");
                ImGui.PopTextWrapPos();
                ImGui.EndTooltip();
            }

            if (enabled)
            {
                ImGui.Spacing();
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Hold Ctrl+Shift while clicking Add Character/Design");
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Auto-categorizes mods in CS+ only (no Penumbra changes)");
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Right-click to move mods if categorization is wrong");
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Auto-manages Gear/Hair mods per character");
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Other categories managed manually");
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Configure individual mod settings per character");
                ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "- Pin critical mods to keep always active");

                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();

                // Penumbra inheritance toggle
                var respectInheritance = plugin.Configuration.RespectPenumbraInheritance;
                if (ImGui.Checkbox("Respect Penumbra Inheritance", ref respectInheritance))
                {
                    plugin.Configuration.RespectPenumbraInheritance = respectInheritance;
                    plugin.SaveConfiguration();
                }

                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.PushTextWrapPos(300f);
                    ImGui.TextUnformatted("When enabled, the mod manager shows a dropdown (Enable/Disable/Inherit) instead of a checkbox. The 'Inherit' option appears for mods inherited from parent collections and lets Penumbra manage them. Useful if you use Penumbra's collection inheritance feature.");
                    ImGui.PopTextWrapPos();
                    ImGui.EndTooltip();
                }
            }

            ImGui.Unindent();
            ImGui.Spacing();
        }

        private void DrawClassicVisualSettings(float labelWidth, float inputWidth)
{
            DrawFixedSetting("Classic Mode:", labelWidth, inputWidth, () =>
            {
                bool classic = plugin.Configuration.UseClassicLayout || Plugin.FontFallbackThisSession;
                if (ImGui.Checkbox("##UseClassicLayout", ref classic))
                {
                    plugin.Configuration.UseClassicLayout = classic;
                    plugin.SaveConfiguration();
                    plugin.OnLayoutModeChanged();
                    mainWindow.InvalidateLayout();
                }
                DrawTooltip(Plugin.FontFallbackThisSession
                    ? "Reverts most CS+ windows to their pre-redesign look.\nCurrently forced on: fonts failed to load this launch. Turn off to retry."
                    : "Reverts most CS+ windows to their pre-redesign look.");
            });

            DrawFixedSetting("UI Scale:", labelWidth, inputWidth, () =>
            {
                float v = float.IsNaN(_pendingUIScale) ? plugin.Configuration.UIScaleMultiplier : _pendingUIScale;
                if (ImGui.SliderFloat("##UIScaleMultiplier", ref v, 0.7f, 1.5f, "%.2f"))
                    _pendingUIScale = v;
                if (ImGui.IsItemDeactivatedAfterEdit() && !float.IsNaN(_pendingUIScale))
                {
                    plugin.Configuration.UIScaleMultiplier = Math.Clamp(_pendingUIScale, 0.7f, 1.5f);
                    _pendingUIScale = float.NaN;
                    plugin.SaveConfiguration();
                    mainWindow.InvalidateLayout();
                }
                DrawTooltip("Scales the entire CS+ UI up or down. 1.0 is the default. Heads up: text can take a couple of seconds to adjust after changing.");
            });

            // Profile Image Scale
            DrawFixedSetting("Profile Image Scale:", labelWidth, inputWidth, () =>
            {
                float tempScale = plugin.ProfileImageScale;
                if (ImGui.SliderFloat("##ProfileImageScale", ref tempScale, 0.5f, 2.0f, "%.1f"))
                {
                    plugin.ProfileImageScale = tempScale;
                    mainWindow.InvalidateLayout();
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                    plugin.SaveConfiguration();
                DrawTooltip("Adjusts the size of character profile images in the grid.");
            });

            // Profiles Per Row
            DrawFixedSetting("Profiles Per Row:", labelWidth, inputWidth * 0.5f, () =>
            {
                int tempColumns = plugin.ProfileColumns;
                if (ImGui.InputInt("##ProfilesPerRow", ref tempColumns, 1, 1))
                {
                    tempColumns = Math.Clamp(tempColumns, 1, 6);
                    plugin.ProfileColumns = tempColumns;
                    mainWindow.InvalidateLayout();
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                    plugin.SaveConfiguration();
                DrawTooltip("Number of character profiles to display per row.");
            });

            // Profile Spacing
            DrawFixedSetting("Profile Spacing:", labelWidth, inputWidth, () =>
            {
                float tempSpacing = plugin.ProfileSpacing;
                if (ImGui.SliderFloat("##ProfileSpacing", ref tempSpacing, 0.0f, 50.0f, "%.1f"))
                {
                    plugin.ProfileSpacing = tempSpacing;
                    mainWindow.InvalidateLayout();
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                    plugin.SaveConfiguration();
                DrawTooltip("Spacing between character profile cards.");
            });


            // Sort Characters By
            DrawFixedSetting("Sort Characters By:", labelWidth, inputWidth, () =>
            {
                var currentSort = (Plugin.SortType)plugin.Configuration.CurrentSortIndex;
                if (ImGui.BeginCombo("##SortDropdown", currentSort.ToString()))
                {
                    if (ImGui.Selectable("Favourites", currentSort == Plugin.SortType.Favorites))
                    {
                        plugin.Configuration.CurrentSortIndex = (int)Plugin.SortType.Favorites;
                        plugin.Configuration.Save();
                        mainWindow.UpdateSortType();
                    }
                    if (ImGui.Selectable("Alphabetical", currentSort == Plugin.SortType.Alphabetical))
                    {
                        plugin.Configuration.CurrentSortIndex = (int)Plugin.SortType.Alphabetical;
                        plugin.Configuration.Save();
                        mainWindow.UpdateSortType();
                    }
                    if (ImGui.Selectable("Most Recent", currentSort == Plugin.SortType.Recent))
                    {
                        plugin.Configuration.CurrentSortIndex = (int)Plugin.SortType.Recent;
                        plugin.Configuration.Save();
                        mainWindow.UpdateSortType();
                    }
                    if (ImGui.Selectable("Oldest", currentSort == Plugin.SortType.Oldest))
                    {
                        plugin.Configuration.CurrentSortIndex = (int)Plugin.SortType.Oldest;
                        plugin.Configuration.Save();
                        mainWindow.UpdateSortType();
                    }
                    if (ImGui.Selectable("Manual", currentSort == Plugin.SortType.Manual))
                    {
                        plugin.Configuration.CurrentSortIndex = (int)Plugin.SortType.Manual;
                        plugin.Configuration.Save();
                        mainWindow.UpdateSortType();
                    }
                    ImGui.EndCombo();
                }
                DrawTooltip("Choose how characters are sorted in the main grid.");
            });

            // Character Hover Effects
            bool enableHoverEffects = plugin.Configuration.EnableCharacterHoverEffects;
            if (ImGui.Checkbox("Character Hover Effects", ref enableHoverEffects))
            {
                plugin.Configuration.EnableCharacterHoverEffects = enableHoverEffects;
                plugin.SaveConfiguration();
            }
            DrawTooltip("Characters grow slightly when hovered over for visual feedback.");

            bool reduceMotion = plugin.Configuration.ReduceMotion;
            if (ImGui.Checkbox("Reduce Motion", ref reduceMotion))
            {
                plugin.Configuration.ReduceMotion = reduceMotion;
                plugin.SaveConfiguration();
            }
            DrawTooltip("Stops decorative animations: drifting glows, scan lines, dust, card streaks, and hover sheens.");

            bool wardrobeNamesOnly = plugin.Configuration.WardrobeDesignNameOnly;
            if (ImGui.Checkbox("Wardrobe: Design Names Only", ref wardrobeNamesOnly))
            {
                plugin.Configuration.WardrobeDesignNameOnly = wardrobeNamesOnly;
                plugin.SaveConfiguration();
            }
            DrawTooltip("Wardrobe cards show just the design name, without the character name in front.");

            bool rosterName = plugin.Configuration.RosterShowsCharacterName;
            if (ImGui.Checkbox("Roster Shows Character Name", ref rosterName))
            {
                plugin.Configuration.RosterShowsCharacterName = rosterName;
                plugin.SaveConfiguration();
            }
            DrawTooltip("Character cards, the Icon Bar, and the Wardrobe show the Character Name instead of the Alias.\nName Sync and RP profiles keep using the Alias.");

            // Custom layout for Theme
            ImGui.AlignTextToFramePadding();
            ImGui.Text("Theme:");
            ImGui.SameLine(labelWidth);
            ImGui.SetNextItemWidth(inputWidth);

            // Theme dropdown content
            {
                var currentSelection = plugin.Configuration.SelectedTheme;
                var activePresetName = plugin.Configuration.ActivePresetName;
                var presets = plugin.Configuration.ThemePresets;

                // Build display name - show preset name if Custom + preset is active
                string displayName;
                if (currentSelection == ThemeSelection.Custom && !string.IsNullOrEmpty(activePresetName))
                {
                    displayName = $"Custom: {activePresetName}";
                }
                else
                {
                    displayName = SeasonalThemeManager.GetThemeSelectionDisplayName(currentSelection);
                }

                if (ImGui.BeginCombo("##ThemeDropdown", displayName))
                {
                    // Built-in themes
                    foreach (ThemeSelection theme in Enum.GetValues<ThemeSelection>())
                    {
                        var themeDisplayName = SeasonalThemeManager.GetThemeSelectionDisplayName(theme);
                        var description = SeasonalThemeManager.GetThemeSelectionDescription(theme);

                        // For Custom, show as "Custom (New)" if no preset is active
                        if (theme == ThemeSelection.Custom)
                        {
                            themeDisplayName = "Custom (New)";
                        }

                        bool isSelected = currentSelection == theme &&
                            (theme != ThemeSelection.Custom || string.IsNullOrEmpty(activePresetName));

                        if (ImGui.Selectable(themeDisplayName, isSelected))
                        {
                            plugin.Configuration.SelectedTheme = theme;
                            if (theme == ThemeSelection.Custom)
                            {
                                // Reset CustomTheme to clean defaults when selecting "Custom (New)"
                                plugin.Configuration.ActivePresetName = null;
                                var customTheme = plugin.Configuration.CustomTheme;
                                customTheme.ColorOverrides.Clear();
                                customTheme.BackgroundImagePath = null;
                                customTheme.BackgroundImageOpacity = 0.3f;
                                customTheme.BackgroundImageZoom = 1.0f;
                                customTheme.BackgroundImageOffsetX = 0f;
                                customTheme.BackgroundImageOffsetY = 0f;
                                customTheme.FavoriteIconId = 0;
                                customTheme.UseNameplateColorForCardGlow = true;
                            }
                            plugin.Configuration.Save();

                            // Legacy migration: sync with old setting for compatibility
                            plugin.Configuration.UseSeasonalTheme = (theme == ThemeSelection.Current);

                            // Achievement: track distinct seasonal themes used
                            if (theme == ThemeSelection.Halloween || theme == ThemeSelection.Winter
                                || theme == ThemeSelection.Christmas || theme == ThemeSelection.Valentines)
                            {
                                plugin.AchievementTracker?.OnSeasonalThemeSet();
                                plugin.AchievementTracker?.OnSeasonalThemeUsed(theme.ToString());
                            }
                        }

                        // Only show tooltip for Current Season option
                        if (ImGui.IsItemHovered() && theme == ThemeSelection.Current)
                        {
                            ImGui.SetTooltip(description);
                        }
                    }

                    // Separator before presets
                    if (presets.Count > 0)
                    {
                        ImGui.Separator();
                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.7f, 1.0f));
                        ImGui.Text("Saved Presets:");
                        ImGui.PopStyleColor();

                        // Saved presets
                        foreach (var preset in presets)
                        {
                            bool isPresetSelected = currentSelection == ThemeSelection.Custom &&
                                preset.Name == activePresetName;

                            if (ImGui.Selectable($"  {preset.Name}", isPresetSelected))
                            {
                                plugin.Configuration.SelectedTheme = ThemeSelection.Custom;
                                plugin.Configuration.CustomTheme.CopyFrom(preset.Config);
                                plugin.Configuration.ActivePresetName = preset.Name;
                                plugin.Configuration.Save();
                                plugin.AchievementTracker?.OnCustomThemeSet();
                            }

                            if (ImGui.IsItemHovered())
                            {
                                ImGui.SetTooltip($"Load preset: {preset.Name}");
                            }
                        }
                    }
                    ImGui.EndCombo();
                }

                // Only show tooltip for the Theme dropdown if Current Season is selected
                if (currentSelection == ThemeSelection.Current)
                {
                    var currentTheme = SeasonalThemeManager.GetCurrentSeasonalTheme();
                    var seasonDescription = $"Currently auto-applying: {SeasonalThemeManager.GetThemeDisplayNameSafe(currentTheme)}";
                    DrawTooltip(seasonDescription);
                }

            }
            ImGui.Spacing();

            // Show custom theme editor when Custom theme is selected
            if (plugin.Configuration.SelectedTheme == ThemeSelection.Custom)
            {
                ImGui.Spacing();
                DrawClassicCustomThemeEditor();
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.8f, 0.6f, 1.0f));
            ImGui.Text("Fonts");
            ImGui.PopStyleColor();
            ImGui.Spacing();
            DrawClassicFontSettings(GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier));

            ImGui.Spacing();
        }

        private void DrawClassicFontSettings(float totalScale)
        {
            bool rebuilding = Plugin.Instance?.FontsRebuilding == true;
            if (rebuilding)
                ImGui.TextColored(new Vector4(1f, 0.85f, 0.4f, 1f), "Rebuilding fonts...");
            else
                ImGui.TextDisabled("Changes apply on selection. The UI blinks briefly while fonts rebuild.");
            ImGui.Spacing();

            float valueCol = 150f * totalScale;
            for (int i = 0; i < FontRoleLabels.Length; i++)
            {
                ImGui.AlignTextToFramePadding();
                ImGui.Text(FontRoleLabels[i]);
                ImGui.SameLine(valueCol);

                string current = FontRoleDisplayName(i);
                ImGui.SetNextItemWidth(240f * totalScale);
                if (ImGui.BeginCombo($"##classicFontFace{i}", current))
                {
                    ImGui.SetNextItemWidth(220f * totalScale);
                    ImGui.InputTextWithHint($"##classicFontFilter{i}", "Search...", ref _classicFontFilters[i], 128);
                    ImGui.Separator();

                    string filter = _classicFontFilters[i].Trim();
                    var options = FontOptions();
                    for (int o = 0; o < options.Count; o++)
                    {
                        var opt = options[o];
                        // "Default" (index 0) always visible
                        if (o > 0 && filter.Length > 0 && !opt.Contains(filter, StringComparison.OrdinalIgnoreCase))
                            continue;
                        bool isSel = opt.Equals(current, StringComparison.OrdinalIgnoreCase);
                        if (ImGui.Selectable(opt, isSel))
                        {
                            ApplyFontSelection(i, opt);
                            _classicFontFilters[i] = "";
                        }
                        if (isSel) ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }
                else if (_classicFontFilters[i].Length != 0)
                {
                    _classicFontFilters[i] = "";
                }

                ImGui.SameLine();
                if (ImGui.Button($"Reset##classicFont{i}"))
                    ResetFontRole(i);
                DrawTooltip("Reset to the built-in font and 1.00x size.");

                ImGui.SetCursorPosX(valueCol);
                float sizeMult = GetFontRoleScale(i);
                ImGui.SetNextItemWidth(240f * totalScale);
                if (ImGui.SliderFloat($"Size##classicFontScale{i}", ref sizeMult, 0.5f, 2.0f, "%.2fx"))
                {
                    SetFontRoleScale(i, sizeMult);
                    _fontScaleDirty[i] = true;
                }
                CommitFontScaleIfReleased(i);

                ImGui.Spacing();
            }
        }

        private bool _classicColorSavePending = false;

        private void DrawClassicColorOption(CustomThemeDefinitions.ColorOption option, CustomThemeConfig customTheme, float totalScale)
{
            // Get current value (override or default)
            Vector4 currentColor;
            bool hasOverride = customTheme.ColorOverrides.TryGetValue(option.Key, out var packedColor) && packedColor.HasValue;

            if (hasOverride)
            {
                currentColor = CustomThemeDefinitions.UnpackColor(packedColor!.Value);
            }
            else
            {
                currentColor = option.DefaultValue;
            }

            // Label
            ImGui.AlignTextToFramePadding();
            ImGui.Text(option.Label);

            if (!string.IsNullOrEmpty(option.Description))
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1.0f));
                ImGui.Text("(?)");
                ImGui.PopStyleColor();
                if (ImGui.IsItemHovered())
                {
                    Boutique.HoveredTokenKey = option.Key;
                    ImGui.BeginTooltip();
                    ImGui.PushTextWrapPos(300f * totalScale);
                    ImGui.TextUnformatted(option.Description);
                    ImGui.PopTextWrapPos();
                    ImGui.EndTooltip();
                }
            }

            float labelW = ImGui.CalcTextSize(option.Label).X;
            if (!string.IsNullOrEmpty(option.Description))
                labelW += ImGui.GetStyle().ItemSpacing.X + ImGui.CalcTextSize("(?)").X;
            ImGui.SameLine(Math.Max(200f * totalScale, labelW + 10f + 12f * totalScale));

            ImGui.SetNextItemWidth(150f * totalScale);
            if (ImGui.ColorEdit4($"##{option.Key}", ref currentColor, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.AlphaPreviewHalf | ImGuiColorEditFlags.NoInputs))
            {
                customTheme.ColorOverrides[option.Key] = CustomThemeDefinitions.PackColor(currentColor);
                _classicColorSavePending = true;
            }

            // Reset button - always visible, disabled when no override
            ImGui.SameLine();
            if (hasOverride)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.35f, 0.35f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.4f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.5f, 0.5f, 0.9f));
                if (ImGui.SmallButton($"Reset##{option.Key}"))
                {
                    customTheme.ColorOverrides.Remove(option.Key);
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
            }
            else
            {
                // Disabled state
                ImGui.BeginDisabled();
                ImGui.SmallButton($"Reset##{option.Key}");
                ImGui.EndDisabled();
            }
        }

        private void DrawClassicCustomColorOption(CustomThemeDefinitions.CustomColorOption option, CustomThemeConfig customTheme, float totalScale)
{
            // Get current value (override or default)
            Vector4 currentColor;
            bool hasOverride = customTheme.ColorOverrides.TryGetValue(option.Key, out var packedColor) && packedColor.HasValue;

            if (hasOverride)
            {
                currentColor = CustomThemeDefinitions.UnpackColor(packedColor!.Value);
            }
            else
            {
                currentColor = option.DefaultValue;
            }

            bool deadInClassic = CustomThemeDefinitions.IsDeadInClassic(option.Key);
            if (deadInClassic)
                ImGui.BeginDisabled();

            // Label
            ImGui.AlignTextToFramePadding();
            ImGui.Text(option.Label);

            if (!string.IsNullOrEmpty(option.Description))
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1.0f));
                ImGui.Text("(?)");
                ImGui.PopStyleColor();
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                {
                    Boutique.HoveredTokenKey = option.Key;
                    ImGui.BeginTooltip();
                    ImGui.PushTextWrapPos(300f * totalScale);
                    ImGui.TextUnformatted(deadInClassic
                        ? option.Description + "\n\nNot used by Classic Mode. This colour only appears in the redesigned layout."
                        : option.Description);
                    ImGui.PopTextWrapPos();
                    ImGui.EndTooltip();
                }
            }

            float labelW = ImGui.CalcTextSize(option.Label).X;
            if (!string.IsNullOrEmpty(option.Description))
                labelW += ImGui.GetStyle().ItemSpacing.X + ImGui.CalcTextSize("(?)").X;
            ImGui.SameLine(Math.Max(200f * totalScale, labelW + 10f + 12f * totalScale));

            ImGui.SetNextItemWidth(150f * totalScale);
            if (ImGui.ColorEdit4($"##{option.Key}", ref currentColor, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.AlphaPreviewHalf | ImGuiColorEditFlags.NoInputs))
            {
                customTheme.ColorOverrides[option.Key] = CustomThemeDefinitions.PackColor(currentColor);
                _classicColorSavePending = true;
            }

            // Reset button - always visible, disabled when no override
            ImGui.SameLine();
            if (hasOverride)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.35f, 0.35f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.4f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.5f, 0.5f, 0.9f));
                if (ImGui.SmallButton($"Reset##{option.Key}"))
                {
                    customTheme.ColorOverrides.Remove(option.Key);
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
            }
            else
            {
                // Disabled state
                ImGui.BeginDisabled();
                ImGui.SmallButton($"Reset##{option.Key}");
                ImGui.EndDisabled();
            }

            if (deadInClassic)
                ImGui.EndDisabled();
        }

        private void DrawClassicPresetManagement(CustomThemeConfig customTheme, float totalScale)
{
            var presets = plugin.Configuration.ThemePresets;
            var activePreset = plugin.Configuration.ActivePresetName;
            var isEditingPreset = !string.IsNullOrEmpty(activePreset);

            if (isEditingPreset)
            {
                // Editing a saved preset - show preset name and delete button
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.8f, 0.7f, 1.0f));
                ImGui.Text($"Editing: {activePreset}");
                ImGui.PopStyleColor();
                ImGui.SameLine();

                // Delete this preset button
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.3f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.7f, 0.4f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.8f, 0.5f, 0.5f, 1.0f));
                if (ImGui.Button("Delete", new Vector2(60f * totalScale, 0)))
                {
                    _showPresetDeleteConfirm = true;
                }
                ImGui.PopStyleColor(3);
                DrawTooltip($"Delete the '{activePreset}' preset.");

                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1.0f));
                ImGui.Text("Changes are saved automatically.");
                ImGui.PopStyleColor();
            }
            else
            {
                // Custom (New) - show Save As button
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.5f, 0.3f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.6f, 0.4f, 0.9f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.5f, 0.7f, 0.5f, 1.0f));
                if (ImGui.Button("Save As Preset...", new Vector2(120f * totalScale, 0)))
                {
                    _showPresetSavePopup = true;
                    _presetNameBuffer = "My Theme";
                }
                ImGui.PopStyleColor(3);
                DrawTooltip("Save current settings as a new preset. Saved presets appear in the Theme dropdown.");
            }

            ImGui.Spacing();

            // Save preset popup
            if (_showPresetSavePopup)
            {
                ImGui.OpenPopup("Save Theme Preset##SavePresetPopup");
            }

            var savePopupOpen = true;
            if (ImGui.BeginPopupModal("Save Theme Preset##SavePresetPopup", ref savePopupOpen, ImGuiWindowFlags.AlwaysAutoResize))
            {
                ImGui.Text("Enter a name for this preset:");
                ImGui.Spacing();

                ImGui.SetNextItemWidth(250f * totalScale);
                ImGui.InputText("##PresetName", ref _presetNameBuffer, 50);

                ImGui.Spacing();

                // Check if name already exists
                var existingPreset = presets.FirstOrDefault(p => p.Name.Equals(_presetNameBuffer.Trim(), StringComparison.OrdinalIgnoreCase));

                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.5f, 0.3f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.6f, 0.4f, 0.9f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.5f, 0.7f, 0.5f, 1.0f));
                var saveButtonText = existingPreset != null ? "Update" : "Save";
                if (ImGui.Button(saveButtonText, new Vector2(80f * totalScale, 0)))
                {
                    if (!string.IsNullOrWhiteSpace(_presetNameBuffer))
                    {
                        var trimmedName = _presetNameBuffer.Trim();
                        if (existingPreset != null)
                        {
                            // Update existing preset
                            existingPreset.Config = customTheme.Clone();
                        }
                        else
                        {
                            // Create new preset
                            presets.Add(new ThemePreset
                            {
                                Name = trimmedName,
                                Config = customTheme.Clone()
                            });
                        }
                        plugin.Configuration.ActivePresetName = trimmedName;
                        plugin.Configuration.Save();
                        plugin.AchievementTracker?.OnThemePresetSaved();
                        _showPresetSavePopup = false;
                        ImGui.CloseCurrentPopup();
                    }
                }
                ImGui.PopStyleColor(3);

                ImGui.SameLine();

                if (ImGui.Button("Cancel", new Vector2(80f * totalScale, 0)))
                {
                    _showPresetSavePopup = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }

            if (!savePopupOpen)
            {
                _showPresetSavePopup = false;
            }

            // Delete preset confirmation popup
            if (_showPresetDeleteConfirm)
            {
                ImGui.OpenPopup("Delete Preset?##DeletePresetConfirm");
            }

            var deletePopupOpen = true;
            if (ImGui.BeginPopupModal("Delete Preset?##DeletePresetConfirm", ref deletePopupOpen, ImGuiWindowFlags.AlwaysAutoResize))
            {
                ImGui.Text($"Are you sure you want to delete '{activePreset}'?");
                ImGui.Spacing();

                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.3f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.7f, 0.4f, 0.4f, 0.9f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.8f, 0.5f, 0.5f, 1.0f));
                if (ImGui.Button("Delete", new Vector2(80f * totalScale, 0)))
                {
                    var presetToDelete = presets.FirstOrDefault(p => p.Name == activePreset);
                    if (presetToDelete != null)
                    {
                        presets.Remove(presetToDelete);
                    }
                    // Reset to Custom (New) with clean defaults
                    plugin.Configuration.ActivePresetName = null;
                    customTheme.ColorOverrides.Clear();
                    customTheme.BackgroundImagePath = null;
                    customTheme.BackgroundImageOpacity = 0.3f;
                    customTheme.BackgroundImageZoom = 1.0f;
                    customTheme.BackgroundImageOffsetX = 0f;
                    customTheme.BackgroundImageOffsetY = 0f;
                    customTheme.FavoriteIconId = 0;
                    customTheme.UseNameplateColorForCardGlow = true;
                    plugin.Configuration.Save();
                    _showPresetDeleteConfirm = false;
                    ImGui.CloseCurrentPopup();
                }
                ImGui.PopStyleColor(3);

                ImGui.SameLine();

                if (ImGui.Button("Cancel", new Vector2(80f * totalScale, 0)))
                {
                    _showPresetDeleteConfirm = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }

            if (!deletePopupOpen)
            {
                _showPresetDeleteConfirm = false;
            }
        }

        private void DrawClassicCustomColorCategory(string category, CustomThemeConfig customTheme, float totalScale)
{
            // Initialize category expansion state if needed
            if (!_colorCategoryExpanded.ContainsKey(category))
            {
                _colorCategoryExpanded[category] = false;
            }

            var isExpanded = _colorCategoryExpanded[category];

            // Category header
            ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(0.25f, 0.2f, 0.3f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, new Vector4(0.3f, 0.25f, 0.35f, 0.9f));
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, new Vector4(0.35f, 0.3f, 0.4f, 1.0f));

            if (ImGui.CollapsingHeader($"{category}##CustomColorCategory", isExpanded ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None))
            {
                _colorCategoryExpanded[category] = true;

                ImGui.Indent(10f);

                // Reset category button
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.3f, 0.3f, 0.6f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.4f, 0.4f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.5f, 0.5f, 0.8f));
                if (ImGui.SmallButton($"Reset {category}##ResetCustom{category}"))
                {
                    // Remove all custom overrides for this category
                    foreach (var option in CustomThemeDefinitions.GetCustomColorOptionsForCategory(category))
                    {
                        customTheme.ColorOverrides.Remove(option.Key);
                    }
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
                DrawTooltip($"Reset all {category} colors to default.");

                ImGui.Spacing();

                // Character Cards hosts the card glow source toggle
                if (category == "Character Cards")
                {
                    // Card Glow source toggle
                    var useNameplateColor = customTheme.UseNameplateColorForCardGlow;
                    if (ImGui.Checkbox("Use Nameplate Color for Card Glow", ref useNameplateColor))
                    {
                        customTheme.UseNameplateColorForCardGlow = useNameplateColor;
                        plugin.Configuration.Save();
                    }
                    DrawTooltip("When enabled, character cards use each character's individual nameplate color.\nWhen disabled, all cards use the custom color below.");
                    ImGui.Spacing();
                }


                foreach (var option in CustomThemeDefinitions.GetCustomColorOptionsForCategory(category))
                {
                    if ((option.Key == "custom.cardGlow" && customTheme.UseNameplateColorForCardGlow)
                        || (option.Key == "custom.accent.primary" && customTheme.AccentFollowsNameplate))
                    {
                        ImGui.BeginDisabled();
                        DrawClassicCustomColorOption(option, customTheme, totalScale);
                        ImGui.EndDisabled();
                    }
                    else
                    {
                        DrawClassicCustomColorOption(option, customTheme, totalScale);
                    }
                }

                if (category == "Atmosphere")
                {
                    ImGui.Spacing();
                    ImGui.AlignTextToFramePadding();
                    ImGui.Text("Intensity");
                    if (ImGui.IsItemHovered())
                        ImGui.SetTooltip("Strength of all atmosphere layers, including the gold ones. 0 turns them off; 12 matches the hover spotlight.");
                    ImGui.SameLine(Math.Max(200f * totalScale, ImGui.CalcTextSize("Intensity").X + 10f + 12f * totalScale));
                    ImGui.SetNextItemWidth(150f * totalScale);
                    float intensity = customTheme.AtmosphereIntensity;
                    if (ImGui.SliderFloat("##atmoIntensityClassic", ref intensity, 0f, 12f, "%.1fx"))
                        customTheme.AtmosphereIntensity = intensity;
                    if (ImGui.IsItemDeactivatedAfterEdit())
                        plugin.Configuration.Save();
                }

                if (category == "Wardrobe")
                {
                    ImGui.Spacing();
                    ImGui.Separator();
                    ImGui.Spacing();
                    DrawClassicWardrobeBackgroundSettings(customTheme, totalScale);
                }

                ImGui.Unindent(10f);
            }
            else
            {
                _colorCategoryExpanded[category] = false;
            }

            ImGui.PopStyleColor(3);
        }

        private void DrawClassicHonorificSettings()
{
            // Important setup info
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 0.85f, 0.4f, 1.0f));
            ImGui.PushFont(UiBuilder.IconFont);
            ImGui.Text("\uf071"); // Warning icon
            ImGui.PopFont();
            ImGui.SameLine();
            ImGui.Text("Note");
            ImGui.PopStyleColor();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.9f, 0.7f, 1.0f));
            ImGui.TextWrapped("Animated title glows (Wave, Pulse, Static) require the corresponding option to be enabled in Honorific's plugin settings as well.");
            ImGui.PopStyleColor();

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Animated Gradients - supporter acknowledgment
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Animated Gradients");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.8f, 1.0f));
            ImGui.TextWrapped("The animated gradient feature (Wave, Pulse, Static) in Honorific titles was created by Caraxi. If you'd like to use these features, please consider supporting their work.");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Ko-Fi support button
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.98f, 0.38f, 0.38f, 1.0f)); // Ko-Fi red
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(1.0f, 0.5f, 0.5f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.85f, 0.3f, 0.3f, 1.0f));
            if (ImGui.Button("Support Caraxi on Ko-Fi"))
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "https://ko-fi.com/Caraxi",
                        UseShellExecute = true
                    });
                }
                catch { }
            }
            ImGui.PopStyleColor(3);
            DrawTooltip("Opens Caraxi's Ko-Fi page in your browser.");

            ImGui.Spacing();

            // Supporter acknowledgment checkbox
            bool hasAcknowledged = plugin.Configuration.HasAcknowledgedHonorificSupport;
            if (ImGui.Checkbox("I have supported Caraxi (enable animated gradients)", ref hasAcknowledged))
            {
                plugin.Configuration.HasAcknowledgedHonorificSupport = hasAcknowledged;
                plugin.Configuration.Save();
            }
            DrawTooltip("Check this box to enable animated gradient features (Wave, Pulse, Static) in character Honorific titles.\nThis is an honor-based system - please support the developer if you use these features.");

            if (!hasAcknowledged)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.65f, 1.0f));
                ImGui.TextWrapped("Animated gradients are currently disabled. Enable the checkbox above to use Wave, Pulse, and Static title animations.");
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.9f, 0.5f, 1.0f));
                ImGui.Text("Animated gradients enabled. Thank you for supporting Caraxi!");
                ImGui.PopStyleColor();
            }

            ImGui.Spacing();
        }

        private void DrawClassicMainCharacterSettings(float labelWidth, float inputWidth)
{
            bool enableMainCharacterOnly = plugin.Configuration.EnableMainCharacterOnly;
            if (ImGui.Checkbox("Enable Main Character Only Mode", ref enableMainCharacterOnly))
            {
                plugin.Configuration.EnableMainCharacterOnly = enableMainCharacterOnly;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, only your designated main character will auto-apply on login.\nIf no main character is set, the normal auto-apply behavior will be used.");

            bool showCrown = plugin.Configuration.ShowMainCharacterCrown;
            if (ImGui.Checkbox("Show Crown Icon on Main Character", ref showCrown))
            {
                plugin.Configuration.ShowMainCharacterCrown = showCrown;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, the main character will display a crown icon in the top corner of their image.");

            DrawFixedSetting("Select Main Character:", labelWidth, inputWidth, () =>
            {
                string currentMainChar = plugin.Configuration.MainCharacterName ?? "None";

                if (ImGui.BeginCombo("##MainCharacterDropdown", currentMainChar))
                {
                    if (ImGui.Selectable("None", currentMainChar == "None"))
                    {
                        plugin.Configuration.MainCharacterName = null;
                        plugin.Configuration.Save();
                    }

                    foreach (var character in plugin.Characters)
                    {
                        bool isSelected = character.Name == currentMainChar;
                        if (ImGui.Selectable(character.Name, isSelected))
                        {
                            plugin.Configuration.MainCharacterName = character.Name;
                            plugin.Configuration.Save();
                            plugin.AchievementTracker?.OnMainCharacterSet();
                        }

                        if (isSelected)
                            ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }
                DrawTooltip("Select which character should be designated as your main character.\nThe main character will be marked with a crown icon and can be set to auto-apply exclusively on login.");
            });

            // Status display
            if (!string.IsNullOrEmpty(plugin.Configuration.MainCharacterName))
            {
                var mainCharacter = plugin.Characters.FirstOrDefault(c => c.Name == plugin.Configuration.MainCharacterName);
                if (mainCharacter != null)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.9f, 0.7f, 1f));
                    ImGui.Text($"Current Main: {mainCharacter.Name}");
                    ImGui.PopStyleColor();
                }
                else
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.6f, 0.6f, 1f));
                    ImGui.Text("Main character not found");
                    ImGui.PopStyleColor();
                    ImGui.SameLine();
                    if (ImGui.SmallButton("Clear"))
                    {
                        plugin.Configuration.MainCharacterName = null;
                        plugin.Configuration.Save();
                    }
                }
            }

            ImGui.Spacing();
        }

        private void DrawClassicBehaviorSettings()
{
            bool showUpdateNotif = plugin.Configuration.ShowUpdateNotification;
            if (ImGui.Checkbox("Notify of updates in chat", ref showUpdateNotif))
            {
                plugin.Configuration.ShowUpdateNotification = showUpdateNotif;
                plugin.Configuration.Save();
            }
            DrawTooltip("Shows a chat message when a new CS+ version is available on GitHub.\nChecked every 30 minutes, notifies once per session.");

            bool rememberMainWindow = plugin.Configuration.RememberMainWindowState;
            if (ImGui.Checkbox("Remember Main Window state on startup", ref rememberMainWindow))
            {
                plugin.Configuration.RememberMainWindowState = rememberMainWindow;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, the Main Window will automatically open on startup if it was open when you last closed the game or disabled the plugin.");

            bool enableCompactQuickSwitch = plugin.Configuration.QuickSwitchCompact;
            if (ImGui.Checkbox("Compact Quick Switch Bar", ref enableCompactQuickSwitch))
            {
                plugin.Configuration.QuickSwitchCompact = enableCompactQuickSwitch;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, the Quick Switch window will hide its title bar and frame, showing only the dropdowns and apply button.");

            bool iconBarOpen = plugin.IconBarWindow?.IsOpen ?? false;
            if (ImGui.Checkbox("Icon Bar", ref iconBarOpen) && plugin.IconBarWindow != null)
                plugin.IconBarWindow.IsOpen = iconBarOpen;
            DrawTooltip("A separate thin strip of character portraits with its own position.\nLeft click applies the character, right click lists their designs.\nAlso toggled with /selecticons.");

            if (plugin.IconBarWindow?.IsOpen == true)
            {
                ImGui.Indent();

                float iconScale = plugin.Configuration.QuickSwitchIconBarScale;
                ImGui.SetNextItemWidth(140f);
                if (ImGui.SliderFloat("Icon Bar Size", ref iconScale, 0.5f, 3.0f, "%.2fx"))
                    plugin.Configuration.QuickSwitchIconBarScale = iconScale;
                if (ImGui.IsItemDeactivatedAfterEdit())
                    plugin.Configuration.Save();
                DrawTooltip("Scales the icon bar on its own, separate from the other Quick Switch styles.");

                int maxTiles = plugin.Configuration.QuickSwitchIconBarMaxTiles;
                ImGui.SetNextItemWidth(140f);
                if (ImGui.SliderInt("Icon Bar Characters", ref maxTiles, 5, 15))
                    plugin.Configuration.QuickSwitchIconBarMaxTiles = maxTiles;
                if (ImGui.IsItemDeactivatedAfterEdit())
                    plugin.Configuration.Save();
                DrawTooltip("How many character icons the bar shows before it scrolls.");

                bool favFirst = plugin.Configuration.QuickSwitchIconBarFavouritesFirst;
                if (ImGui.Checkbox("Favourites First", ref favFirst))
                {
                    plugin.Configuration.QuickSwitchIconBarFavouritesFirst = favFirst;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Shows favourited characters at the start of the bar.");

                var orientLabels = new[] { "Auto", "Horizontal", "Vertical" };
                int orientIdx = Math.Clamp(plugin.Configuration.QuickSwitchIconBarOrientation, 0, 2);
                ImGui.SetNextItemWidth(140f);
                if (ImGui.Combo("Orientation", ref orientIdx, orientLabels, orientLabels.Length))
                {
                    plugin.Configuration.QuickSwitchIconBarOrientation = orientIdx;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Auto turns the bar vertical when it sits near the left or right screen edge.\nPick Horizontal or Vertical to lock it.");

                ImGui.Unindent();
            }

            bool quickSwitchIgnoreEscape = plugin.Configuration.QuickSwitchIgnoreEscape;
            if (ImGui.Checkbox("Quick Switch ignores Escape key", ref quickSwitchIgnoreEscape))
            {
                plugin.Configuration.QuickSwitchIgnoreEscape = quickSwitchIgnoreEscape;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, pressing Escape won't close the Quick Switch window.\nThis also prevents Quick Switch from stealing focus when opened.");

            bool quickSwitchShowSearch = plugin.Configuration.QuickSwitchShowSearch;
            if (ImGui.Checkbox("Quick Switch dropdown search", ref quickSwitchShowSearch))
            {
                plugin.Configuration.QuickSwitchShowSearch = quickSwitchShowSearch;
                plugin.Configuration.Save();
            }
            DrawTooltip("Shows a search field in the Quick Switch character and design dropdowns.");

            bool enableAutoload = plugin.Configuration.EnableLastUsedCharacterAutoload;
            if (ImGui.Checkbox("Auto-Apply Last Used Character on Login", ref enableAutoload))
            {
                plugin.Configuration.EnableLastUsedCharacterAutoload = enableAutoload;
                plugin.Configuration.Save();
            }
            DrawTooltip("Automatically applies the last character you used when logging into the game.");

            // Design auto-reapplication setting - only show if character auto-reapplication is enabled
            if (enableAutoload)
            {
                ImGui.Indent(20f);
                bool enableDesignAutoload = plugin.Configuration.EnableLastUsedDesignAutoload;
                if (ImGui.Checkbox("Also Apply Last Used Design", ref enableDesignAutoload))
                {
                    plugin.Configuration.EnableLastUsedDesignAutoload = enableDesignAutoload;
                    plugin.Configuration.Save();
                }
                DrawTooltip("When enabled, also automatically applies the last design you used for that character when logging in.\nRequires 'Auto-Apply Last Used Character on Login' to be enabled.");
                ImGui.Unindent(20f);
            }

            bool applyIdle = plugin.Configuration.ApplyIdleOnLogin;
            if (ImGui.Checkbox("Apply idle pose on login", ref applyIdle))
            {
                plugin.Configuration.ApplyIdleOnLogin = applyIdle;
                plugin.Configuration.Save();
            }
            DrawTooltip("Automatically applies your idle pose after logging in. Disable if you're seeing pose bugs.");

            bool reapplyDesign = plugin.Configuration.ReapplyDesignOnJobChange;
            if (ImGui.Checkbox("Reapply last design on job change", ref reapplyDesign))
            {
                plugin.Configuration.ReapplyDesignOnJobChange = reapplyDesign;
                plugin.Configuration.Save();
            }
            DrawTooltip("If checked, Character Select+ will reapply the last used design when you switch jobs.");

            bool randomFavoritesOnly = plugin.Configuration.RandomSelectionFavoritesOnly;
            if (ImGui.Checkbox("Random Selection: Favourites Only", ref randomFavoritesOnly))
            {
                plugin.Configuration.RandomSelectionFavoritesOnly = randomFavoritesOnly;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, random selection will only choose from favourited characters and designs.\nRequires at least one favourited character to work.");

            bool showRandomChatMessages = plugin.Configuration.ShowRandomSelectionChatMessages;
            if (ImGui.Checkbox("Show Random Selection Chat Messages", ref showRandomChatMessages))
            {
                plugin.Configuration.ShowRandomSelectionChatMessages = showRandomChatMessages;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, displays themed chat messages when using random selection.\nMessages become spooky during Halloween season!");

            // File Browser preference
            bool useImGuiFilePicker = plugin.Configuration.UseImGuiFilePicker;
            if (ImGui.Checkbox("Use In-Game File Browser", ref useImGuiFilePicker))
            {
                plugin.Configuration.UseImGuiFilePicker = useImGuiFilePicker;
                plugin.Configuration.Save();
            }
            DrawTooltip("Use an in-game file browser instead of the Windows file dialog.\nRecommended for Linux/Wine users or if you prefer not to leave the game window.");

            bool showInGPose = plugin.Configuration.ShowInGPose;
            if (ImGui.Checkbox("Show CS+ in GPose", ref showInGPose))
            {
                plugin.Configuration.ShowInGPose = showInGPose;
                plugin.Configuration.Save();
                Plugin.PluginInterface.UiBuilder.DisableGposeUiHide = showInGPose;
            }
            DrawTooltip("Keeps CS+ windows on screen while GPose is active, overriding Dalamud's own\n\"hide plugin windows in GPose\" setting.\nHiding the game HUD still hides CS+ along with it.");

            bool snapshotCreatesDesign = plugin.Configuration.SnapshotCreatesGlamourerDesign;
            if (ImGui.Checkbox("Snapshot creates a Glamourer design", ref snapshotCreatesDesign))
            {
                plugin.Configuration.SnapshotCreatesGlamourerDesign = snapshotCreatesDesign;
                plugin.Configuration.Save();
            }
            DrawTooltip("The Design Panel's camera button saves your current look as a new Glamourer design.\nWhen this is off, your look needs to be saved in Glamourer first.");

            bool useCustomizePlus = plugin.Configuration.UseCustomizePlus;
            if (ImGui.Checkbox("I use Customize+", ref useCustomizePlus))
            {
                plugin.Configuration.UseCustomizePlus = useCustomizePlus;
                plugin.Configuration.Save();
            }
            DrawTooltip("Turn this off if you don't use Customize+.\nCS+ hides its fields and stops sending it commands.");

            bool useHonorific = plugin.Configuration.UseHonorific;
            if (ImGui.Checkbox("I use Honorific", ref useHonorific))
            {
                plugin.Configuration.UseHonorific = useHonorific;
                plugin.Configuration.Save();
            }
            DrawTooltip("Turn this off if you don't use Honorific.\nCS+ hides its fields and stops sending it commands.");

            bool useMoodles = plugin.Configuration.UseMoodles;
            if (ImGui.Checkbox("I use Moodles", ref useMoodles))
            {
                plugin.Configuration.UseMoodles = useMoodles;
                plugin.Configuration.Save();
            }
            DrawTooltip("Turn this off if you don't use Moodles.\nCS+ hides its fields and stops sending it commands.");

            // Community & Moderation section (merged)
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            var totalScale = GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier);

            // Context Menu Options
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Context Menu Options");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // View RP Profile toggle
            bool showViewRP = plugin.Configuration.ShowViewRPContextMenu;
            if (ImGui.Checkbox("Show 'View RP Profile' in context menu", ref showViewRP))
            {
                plugin.Configuration.ShowViewRPContextMenu = showViewRP;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, right-clicking players shows a 'View RP Profile' option.\nThis allows you to view other CS+ users' RP profiles.");

            // Block User toggle
            bool showBlock = plugin.Configuration.ShowBlockUserContextMenu;
            if (ImGui.Checkbox("Show 'Block CS+ User' in context menu", ref showBlock))
            {
                plugin.Configuration.ShowBlockUserContextMenu = showBlock;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, right-clicking CS+ users shows a 'Block CS+ User' option.\nBlocked users' CS+ names won't be displayed to you.");

            // Report User toggle
            bool showReport = plugin.Configuration.ShowReportUserContextMenu;
            if (ImGui.Checkbox("Show 'Report CS+ Name' in context menu", ref showReport))
            {
                plugin.Configuration.ShowReportUserContextMenu = showReport;
                plugin.Configuration.Save();
            }
            DrawTooltip("When enabled, right-clicking CS+ users shows a 'Report CS+ Name' option.\nUse this to report offensive CS+ names to moderators.");

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Blocked Users List
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text($"Blocked Users ({plugin.Configuration.BlockedCSUsers.Count})");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            if (plugin.Configuration.BlockedCSUsers.Count > 0)
            {
                var listHeight = Math.Min(150f, plugin.Configuration.BlockedCSUsers.Count * 25f + 10f) * totalScale;
                if (ImGui.BeginChild("##BlockedUsersList", new Vector2(-1, listHeight), true))
                {
                    var blockedList = plugin.Configuration.BlockedCSUsers.ToList();
                    for (int i = 0; i < blockedList.Count; i++)
                    {
                        var blockedUser = blockedList[i];
                        bool selected = selectedBlockedUserIndex == i;

                        if (ImGui.Selectable($"{blockedUser}##blocked_{i}", ref selected))
                        {
                            selectedBlockedUserIndex = selected ? i : -1;
                        }

                        // Double-click to unblock
                        if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(0))
                        {
                            plugin.Configuration.BlockedCSUsers.Remove(blockedUser);
                            plugin.Configuration.Save();
                            selectedBlockedUserIndex = -1;
                        }
                    }
                }
                ImGui.EndChild();

                // Unblock button
                if (selectedBlockedUserIndex >= 0 && selectedBlockedUserIndex < plugin.Configuration.BlockedCSUsers.Count)
                {
                    var blockedList = plugin.Configuration.BlockedCSUsers.ToList();
                    if (ImGui.Button("Unblock Selected", new Vector2(150f * totalScale, 0)))
                    {
                        plugin.Configuration.BlockedCSUsers.Remove(blockedList[selectedBlockedUserIndex]);
                        plugin.Configuration.Save();
                        selectedBlockedUserIndex = -1;
                    }
                    DrawTooltip("Remove the selected user from your block list.\nYou can also double-click a user to unblock them.");
                }
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.7f, 1f));
                ImGui.Text("No blocked users");
                ImGui.PopStyleColor();
            }

            ImGui.Spacing();
        }

        private void DrawClassicDialogueSettings()
{
            // Warning
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.8f, 0.4f, 1f));
            ImGui.TextWrapped("Uses your CS+ Character's name and pronouns in NPC dialogue");
            ImGui.PopStyleColor();

            // Requirements
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 0.85f, 0.4f, 1f));
            ImGui.TextWrapped("RP Profile required: Each character needs Pronouns set in their RP Profile for this to apply. Characters without pronouns are skipped and the game's default text is shown unchanged.");
            ImGui.PopStyleColor();

            ImGui.Spacing();

            bool enableDialogue = plugin.Configuration.EnableDialogueIntegration;
            if (ImGui.Checkbox("Enable Immersive Dialogue", ref enableDialogue))
            {
                plugin.Configuration.EnableDialogueIntegration = enableDialogue;

                // Reset all dialogue sub-settings when disabled
                if (!enableDialogue)
                {
                    plugin.Configuration.ReplaceNameInDialogue = false;
                    plugin.Configuration.ReplacePronounsInDialogue = false;
                    plugin.Configuration.ReplaceGenderedTerms = false;
                }
                else
                {
                    // Set good defaults when enabling
                    plugin.Configuration.ReplaceNameInDialogue = true;
                    plugin.Configuration.ReplacePronounsInDialogue = true;
                    plugin.Configuration.ReplaceGenderedTerms = true;

                    // Initialize the processor on-demand (deferred from startup for performance)
                    plugin.EnsureDialogueProcessorInitialized();
                }

                plugin.Configuration.Save();
                if (enableDialogue) plugin.AchievementTracker?.OnImmersiveDialogueEnabled();
            }
            DrawTooltip("Replaces NPC dialogue text to use your CS+ Character's name and pronouns instead of your game character.\nRequires an active CS+ character with RP Profile data.");

            if (plugin.Configuration.EnableDialogueIntegration)
            {
                ImGui.Indent();

                // Simplified user-facing options
                bool replaceName = plugin.Configuration.ReplaceNameInDialogue;
                if (ImGui.Checkbox("Use CS+ Character Name", ref replaceName))
                {
                    plugin.Configuration.ReplaceNameInDialogue = replaceName;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Replace your real character name with your CS+ character name in dialogue.");

                bool replacePronouns = plugin.Configuration.ReplacePronounsInDialogue;
                if (ImGui.Checkbox("Use CS+ Character Pronouns", ref replacePronouns))
                {
                    plugin.Configuration.ReplacePronounsInDialogue = replacePronouns;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Replace pronouns in dialogue with your character's pronouns from their RP Profile.");

                bool replaceGenderedTerms = plugin.Configuration.ReplaceGenderedTerms;
                if (ImGui.Checkbox("Use Gender-Neutral Terms", ref replaceGenderedTerms))
                {
                    plugin.Configuration.ReplaceGenderedTerms = replaceGenderedTerms;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Replace gendered terms like 'sir/lady', 'man/woman' with appropriate alternatives based on your character's pronouns.");


                // They/Them settings section
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();

                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
                ImGui.Text("They/Them Pronoun Settings");
                ImGui.PopStyleColor();
                ImGui.Spacing();

                // Use proper fixed layout like other settings
                var contentWidth = ImGui.GetContentRegionAvail().X;
                var labelWidth = 140f;
                var inputWidth = contentWidth - labelWidth - 20f;

                DrawFixedSetting("Neutral Title Style:", labelWidth, inputWidth, () =>
                {
                    var currentStyle = (int)plugin.Configuration.TheyThemStyle;
                    string[] styleOptions = { "Friend", "Mx.", "Traveler", "Adventurer", "Custom" };

                    if (ImGui.Combo("##TheyThemStyle", ref currentStyle, styleOptions, styleOptions.Length))
                    {
                        plugin.Configuration.TheyThemStyle = (Configuration.GenderNeutralStyle)currentStyle;
                        plugin.Configuration.Save();
                    }
                    DrawTooltip("Friend: \"honored sir\" → \"honored friend\"\nMx.: \"honored sir\" → \"honored Mx.\"\nTraveler: \"honored sir\" → \"honored traveler\"\nAdventurer: \"honored sir\" → \"honored adventurer\"");
                });

                if (plugin.Configuration.TheyThemStyle == Configuration.GenderNeutralStyle.Custom)
                {
                    DrawFixedSetting("Custom Title:", labelWidth, inputWidth, () =>
                    {
                        var customTitle = plugin.Configuration.CustomGenderNeutralTitle;
                        if (ImGui.InputText("##CustomGenderNeutral", ref customTitle, 50))
                        {
                            plugin.Configuration.CustomGenderNeutralTitle = customTitle;
                            plugin.Configuration.Save();
                        }
                        DrawTooltip("Enter your preferred gender-neutral title (e.g., \"Warrior\", \"Champion\", \"Canadian\")");
                    });
                }

#if DEV_BUILD
                bool debugLog = plugin.Configuration.EnableDialogueDebugLog;
                if (ImGui.Checkbox("Log rewrites to /xllog", ref debugLog))
                {
                    plugin.Configuration.EnableDialogueDebugLog = debugLog;
                    plugin.Configuration.Save();
                }
                DrawTooltip("Writes every dialogue line the plugin changes, before and after, to the Dalamud log.");
#endif

                // Preview with proper styling
                ImGui.Spacing();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.7f, 0.7f, 1.0f));
                var characterName = plugin.Characters.FirstOrDefault()?.Name ?? "Warrior of Light";
                ImGui.Text($"Preview: \"Sir {characterName}\" -> \"{plugin.Configuration.GetGenderNeutralFormalTitle()} {characterName}\"");
                ImGui.PopStyleColor();

                ImGui.Unindent();
            }

            ImGui.Spacing();
        }

        private void DrawClassicColorCategory(string category, CustomThemeConfig customTheme, float totalScale)
{
            // Initialize category expansion state if needed
            if (!_colorCategoryExpanded.ContainsKey(category))
            {
                _colorCategoryExpanded[category] = false;
            }

            var isExpanded = _colorCategoryExpanded[category];

            // Category header
            ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(0.2f, 0.2f, 0.25f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, new Vector4(0.25f, 0.25f, 0.3f, 0.9f));
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, new Vector4(0.3f, 0.3f, 0.35f, 1.0f));

            if (ImGui.CollapsingHeader($"{category}##ColorCategory", isExpanded ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None))
            {
                _colorCategoryExpanded[category] = true;

                ImGui.Indent(10f);

                // Reset category button
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.3f, 0.3f, 0.6f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.4f, 0.4f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.5f, 0.5f, 0.8f));
                if (ImGui.SmallButton($"Reset {category}##Reset{category}"))
                {
                    // Remove all overrides for this category (both ImGui and custom colours)
                    foreach (var option in CustomThemeDefinitions.GetColorOptionsForCategory(category))
                    {
                        customTheme.ColorOverrides.Remove(option.Key);
                    }
                    foreach (var option in CustomThemeDefinitions.GetCustomColorOptionsForCategory(category))
                    {
                        customTheme.ColorOverrides.Remove(option.Key);
                    }
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
                DrawTooltip($"Reset all {category} colors to default.");

                ImGui.Spacing();

                foreach (var option in CustomThemeDefinitions.GetColorOptionsForCategory(category))
                {
                    DrawClassicColorOption(option, customTheme, totalScale);
                }

                foreach (var option in CustomThemeDefinitions.GetCustomColorOptionsForCategory(category))
                {
                    DrawClassicCustomColorOption(option, customTheme, totalScale);
                }

                ImGui.Unindent(10f);
            }
            else
            {
                _colorCategoryExpanded[category] = false;
            }

            ImGui.PopStyleColor(3);
        }

        private void DrawClassicWardrobeBackgroundSettings(CustomThemeConfig customTheme, float totalScale)
{
            // Check for pending file
            if (_pendingWardrobeBackgroundImagePath != null)
            {
                string path;
                lock (this) { path = _pendingWardrobeBackgroundImagePath; _pendingWardrobeBackgroundImagePath = null; }
                if (File.Exists(path))
                {
                    customTheme.WardrobeBackgroundImagePath = path;
                    plugin.Configuration.Save();
                }
            }

            ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(0.83f * 0.15f, 0.69f * 0.15f, 0.22f * 0.15f, 0.80f));
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, new Vector4(0.83f * 0.20f, 0.69f * 0.20f, 0.22f * 0.20f, 0.90f));
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, new Vector4(0.83f * 0.25f, 0.69f * 0.25f, 0.22f * 0.25f, 1.00f));
            bool open = ImGui.CollapsingHeader("Wardrobe Background Image");
            ImGui.PopStyleColor(3);

            if (!open) return;

            ImGui.Indent(10 * totalScale);

            var currentPath = customTheme.WardrobeBackgroundImagePath ?? "None";
            if (currentPath.Length > 40) currentPath = "..." + currentPath.Substring(currentPath.Length - 37);
            ImGui.Text($"Current: {currentPath}");

            if (ImGui.Button("Browse...##wardBg", new Vector2(100f * totalScale, 0)))
            {
                plugin.OpenFilePicker(
                    "Select Wardrobe Background Image",
                    "Image files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
                    (selectedPath) => { lock (this) { _pendingWardrobeBackgroundImagePath = selectedPath; } },
                    null);
            }
            DrawTooltip("Select an image file to use as the Wardrobe window background.");

            ImGui.SameLine();
            if (!string.IsNullOrEmpty(customTheme.WardrobeBackgroundImagePath))
            {
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.3f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.7f, 0.4f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.8f, 0.5f, 0.5f, 1.0f));
                if (ImGui.Button("Clear##wardBgClear", new Vector2(60f * totalScale, 0)))
                {
                    customTheme.WardrobeBackgroundImagePath = null;
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
            }

            if (!string.IsNullOrEmpty(customTheme.WardrobeBackgroundImagePath))
            {
                ImGui.Spacing();
                var opacity = customTheme.WardrobeBackgroundImageOpacity;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Opacity##wardBg", ref opacity, 0.0f, 1.0f, "%.2f"))
                    customTheme.WardrobeBackgroundImageOpacity = opacity;
                if (ImGui.IsItemDeactivatedAfterEdit()) plugin.Configuration.Save();

                ImGui.Spacing();
                var zoom = customTheme.WardrobeBackgroundImageZoom;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Zoom##wardBg", ref zoom, 0.5f, 3.0f, "%.2fx"))
                    customTheme.WardrobeBackgroundImageZoom = zoom;
                if (ImGui.IsItemDeactivatedAfterEdit()) plugin.Configuration.Save();

                ImGui.Spacing();
                var posX = customTheme.WardrobeBackgroundImageOffsetX;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Position X##wardBg", ref posX, -1.0f, 1.0f, "%.2f"))
                    customTheme.WardrobeBackgroundImageOffsetX = posX;
                if (ImGui.IsItemDeactivatedAfterEdit()) plugin.Configuration.Save();

                ImGui.Spacing();
                var posY = customTheme.WardrobeBackgroundImageOffsetY;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Position Y##wardBg", ref posY, -1.0f, 1.0f, "%.2f"))
                    customTheme.WardrobeBackgroundImageOffsetY = posY;
                if (ImGui.IsItemDeactivatedAfterEdit()) plugin.Configuration.Save();

                ImGui.Spacing();
                if (ImGui.Button("Reset Position & Zoom##wardBg", new Vector2(150f * totalScale, 0)))
                {
                    customTheme.WardrobeBackgroundImageZoom = 1.0f;
                    customTheme.WardrobeBackgroundImageOffsetX = 0f;
                    customTheme.WardrobeBackgroundImageOffsetY = 0f;
                    plugin.Configuration.Save();
                }
            }

            ImGui.Unindent(10 * totalScale);
        }

        private void DrawClassicRandomGroupsSettings()
{
            var totalScale = GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier);

            ImGui.TextWrapped("Create custom groups of characters for random selection. Use /select random <groupname> to pick randomly from a group.");
            ImGui.Spacing();

            // Create new group row
            ImGui.SetNextItemWidth(180 * totalScale);
            ImGui.InputTextWithHint("##NewGroupName", "Group name...", ref newRandomGroupName, 50);
            ImGui.SameLine();

            bool canCreate = !string.IsNullOrWhiteSpace(newRandomGroupName) &&
                !plugin.Configuration.RandomGroups.Any(g => g.Name.Equals(newRandomGroupName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!canCreate) ImGui.BeginDisabled();
            if (ImGui.Button("Create Group"))
            {
                plugin.AchievementTracker?.OnRandomGroupCreated();
                plugin.Configuration.RandomGroups.Add(new Configuration.RandomGroup
                {
                    Name = newRandomGroupName.Trim()
                });
                plugin.Configuration.Save();
                newRandomGroupName = "";
            }
            if (!canCreate) ImGui.EndDisabled();

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (plugin.Configuration.RandomGroups.Count == 0)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1f));
                ImGui.TextWrapped("No groups yet. Create one above to get started.");
                ImGui.PopStyleColor();
            }
            else
            {
                // List existing groups
                int groupToDelete = -1;

                for (int i = 0; i < plugin.Configuration.RandomGroups.Count; i++)
                {
                    var group = plugin.Configuration.RandomGroups[i];
                    ImGui.PushID($"RandomGroup_{i}");

                    bool isExpanded = expandedRandomGroups.Contains(i);
                    var characterCount = group.CharacterNames.Count;

                    // Header row with expand icon, name, count, and delete button
                    var icon = isExpanded ? FontAwesomeIcon.ChevronDown.ToIconString() : FontAwesomeIcon.ChevronRight.ToIconString();
                    ImGui.PushID($"Expand_{i}");
                    ImGui.PushFont(UiBuilder.IconFont);
                    if (ImGui.Button(icon, new Vector2(24 * totalScale, 0)))
                    {
                        if (isExpanded)
                            expandedRandomGroups.Remove(i);
                        else
                            expandedRandomGroups.Add(i);
                    }
                    ImGui.PopFont();
                    ImGui.PopID();

                    ImGui.SameLine();
                    ImGui.Text(group.Name);

                    ImGui.SameLine();
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.6f, 1f));
                    ImGui.Text($"({characterCount})");
                    ImGui.PopStyleColor();

                    // Delete button on right
                    ImGui.SameLine(ImGui.GetContentRegionAvail().X - 35 * totalScale);
                    ImGui.PushID($"Delete_{i}");
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.7f, 0.3f, 0.3f, 1f));
                    ImGui.PushFont(UiBuilder.IconFont);
                    if (ImGui.Button(FontAwesomeIcon.Times.ToIconString(), new Vector2(24 * totalScale, 0)))
                    {
                        groupToDelete = i;
                    }
                    ImGui.PopFont();
                    ImGui.PopStyleColor();
                    ImGui.PopID();
                    DrawTooltip("Delete group");

                    // Expanded content
                    if (isExpanded)
                    {
                        ImGui.Indent(24 * totalScale);

                        // Command hint
                        var cmdName = group.Name.ToLower().Replace(" ", "");
                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.4f, 0.65f, 0.4f, 1f));
                        ImGui.Text($"/select random {cmdName}");
                        ImGui.PopStyleColor();

                        ImGui.Spacing();

                        // Character checkboxes
                        var characters = plugin.Configuration.Characters;
                        if (characters.Count == 0)
                        {
                            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1f));
                            ImGui.Text("No characters created yet.");
                            ImGui.PopStyleColor();
                        }
                        else
                        {
                            // Calculate column width for 2 columns
                            var availWidth = ImGui.GetContentRegionAvail().X;
                            var colWidth = availWidth / 2 - 5;

                            for (int c = 0; c < characters.Count; c++)
                            {
                                var character = characters[c];
                                bool isInGroup = group.CharacterNames.Contains(character.Name);

                                // Start new row for even indices
                                if (c % 2 == 1)
                                {
                                    ImGui.SameLine(24 * totalScale + colWidth + 10);
                                }

                                ImGui.PushID($"Char_{c}");
                                ImGui.SetNextItemWidth(colWidth);
                                if (ImGui.Checkbox(character.Name.Length > 20 ? character.Name.Substring(0, 17) + "..." : character.Name, ref isInGroup))
                                {
                                    if (isInGroup && !group.CharacterNames.Contains(character.Name))
                                        group.CharacterNames.Add(character.Name);
                                    else if (!isInGroup)
                                        group.CharacterNames.Remove(character.Name);
                                    plugin.Configuration.Save();
                                }
                                if (character.Name.Length > 20)
                                    DrawTooltip(character.Name);
                                ImGui.PopID();
                            }
                        }

                        ImGui.Unindent(24 * totalScale);
                        ImGui.Spacing();
                    }

                    ImGui.PopID();
                }

                // Handle deletion outside the loop
                if (groupToDelete >= 0)
                {
                    plugin.Configuration.RandomGroups.RemoveAt(groupToDelete);
                    plugin.Configuration.Save();
                    expandedRandomGroups.Remove(groupToDelete);
                    // Adjust expanded indices for groups after the deleted one
                    var newExpanded = new HashSet<int>();
                    foreach (var idx in expandedRandomGroups)
                    {
                        if (idx > groupToDelete)
                            newExpanded.Add(idx - 1);
                        else
                            newExpanded.Add(idx);
                    }
                    expandedRandomGroups = newExpanded;
                }
            }
        }

        private void DrawClassicCompactQuickSwitchSettings(CustomThemeConfig customTheme, float totalScale)
{
            // Use the same expansion tracking as colour categories
            var categoryKey = "Quick Switch";
            if (!_colorCategoryExpanded.ContainsKey(categoryKey))
            {
                _colorCategoryExpanded[categoryKey] = false;
            }

            var isExpanded = _colorCategoryExpanded[categoryKey];

            // Category header - same styling as colour categories
            ImGui.PushStyleColor(ImGuiCol.Header, new Vector4(0.2f, 0.2f, 0.25f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, new Vector4(0.25f, 0.25f, 0.3f, 0.9f));
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, new Vector4(0.3f, 0.3f, 0.35f, 1.0f));

            if (ImGui.CollapsingHeader($"{categoryKey}##CompactQSCategory", isExpanded ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None))
            {
                _colorCategoryExpanded[categoryKey] = true;

                ImGui.Indent(10f);

                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.6f, 0.6f, 0.6f, 1f));
                ImGui.TextWrapped("Only affects the compact Quick Switch bar.");
                ImGui.PopStyleColor();
                ImGui.Spacing();

                // Button Opacity slider
                var buttonOpacity = customTheme.CompactQuickSwitchButtonOpacity;
                ImGui.Text("Button Opacity");
                ImGui.SameLine(180f * totalScale);
                ImGui.SetNextItemWidth(150 * totalScale);
                if (ImGui.SliderFloat("##CompactButtonOpacity", ref buttonOpacity, 0.0f, 1.0f, "%.2f"))
                {
                    customTheme.CompactQuickSwitchButtonOpacity = buttonOpacity;
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                {
                    plugin.Configuration.Save();
                }
                DrawTooltip("Adjusts the transparency of buttons in the compact Quick Switch bar.\n0 = fully transparent, 1 = fully opaque.");

                // Reset button if not default
                if (Math.Abs(customTheme.CompactQuickSwitchButtonOpacity - 1.0f) > 0.01f)
                {
                    ImGui.SameLine();
                    ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.35f, 0.35f, 0.7f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.4f, 0.4f, 0.8f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.5f, 0.5f, 0.9f));
                    if (ImGui.SmallButton("Reset##CompactOpacity"))
                    {
                        customTheme.CompactQuickSwitchButtonOpacity = 1.0f;
                        plugin.Configuration.Save();
                    }
                    ImGui.PopStyleColor(3);
                }

                ImGui.Unindent(10f);
            }
            else
            {
                _colorCategoryExpanded[categoryKey] = false;
            }

            ImGui.PopStyleColor(3);
        }

        private void DrawClassicAchievementSettings()
{
            // Master toggle
            bool enableAchievements = plugin.Configuration.EnableAchievementSystem;
            if (ImGui.Checkbox("Enable Achievement system", ref enableAchievements))
            {
                plugin.Configuration.EnableAchievementSystem = enableAchievements;
                plugin.Configuration.Save();
            }
            DrawTooltip("Master toggle for the entire achievement system. When off, the trophy button, notifications, and chat messages are hidden.\nYour progress is preserved, so re-enabling restores everything as it was.\nFor users who'd rather have CS+ feel like a relaxed sandbox without unlock prompts.");

            // Sub-options greyed out when the master is off
            bool achGated = !enableAchievements;
            if (achGated) ImGui.BeginDisabled();

            ImGui.Indent(20f);

            // Toast notification toggle
            bool showAchNotif = plugin.Configuration.ShowAchievementNotifications;
            if (ImGui.Checkbox("Show achievement toast notifications", ref showAchNotif))
            {
                plugin.Configuration.ShowAchievementNotifications = showAchNotif;
                plugin.Configuration.Save();
            }
            DrawTooltip("Shows a CS+ slide-in toast when you unlock an achievement.\nClick a toast to dismiss it early; up to 3 stack at once.");

            // Position dropdown + Test button (indented under the toast toggle so they associate)
            ImGui.Indent(20f);

            bool toastGated = achGated || !showAchNotif;
            if (!achGated && toastGated) ImGui.BeginDisabled();

            ImGui.AlignTextToFramePadding();
            ImGui.Text("Position:");
            ImGui.SameLine();

            int positionIndex = (int)plugin.Configuration.AchievementToastPosition;
            ImGui.SetNextItemWidth(140f * ImGuiHelpers.GlobalScale);
            if (ImGui.Combo("##achToastPos", ref positionIndex, ToastPositionLabels, ToastPositionLabels.Length))
            {
                plugin.Configuration.AchievementToastPosition = (Configuration.ToastPosition)positionIndex;
                plugin.Configuration.Save();
            }
            DrawTooltip("Where the achievement toast appears on screen.\nPick whichever corner doesn't conflict with your in-game UI layout.");

            ImGui.SameLine();
            if (ImGui.Button("Test##achToastTest"))
            {
                plugin.RunAchievementToastTest();
            }
            DrawTooltip("Queues a few sample toasts so you can preview the chosen position.");

            if (!achGated && toastGated) ImGui.EndDisabled();

            ImGui.Unindent(20f);

            // Chat toggle
            bool showAchChat = plugin.Configuration.ShowAchievementChatMessages;
            if (ImGui.Checkbox("Show achievement messages in chat", ref showAchChat))
            {
                plugin.Configuration.ShowAchievementChatMessages = showAchChat;
                plugin.Configuration.Save();
            }
            DrawTooltip("Prints a chat line when you unlock an achievement.");

            ImGui.Unindent(20f);

            if (achGated) ImGui.EndDisabled();

            ImGui.Spacing();
        }

        private void DrawClassicFavoriteIconPicker(CustomThemeConfig customTheme, float totalScale)
{
            // Check if icon picker window has confirmed a selection or was closed
            if (_iconPickerWindow != null)
            {
                if (_iconPickerWindow.Confirmed || !_iconPickerWindow.IsOpen)
                {
                    // Window was confirmed or closed - cleanup
                    // (Icon is already saved in real-time via OnIconChanged callback)
                    plugin.WindowSystem.RemoveWindow(_iconPickerWindow);
                    _iconPickerWindow = null;
                }
            }

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Favorite Icon");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Show current icon
            var currentIconId = customTheme.FavoriteIconId;
            var currentIcon = currentIconId == 0 ? FontAwesomeIcon.Star : (FontAwesomeIcon)currentIconId;

            // Get custom favourite icon colour if set
            Vector4 favoriteIconColor = new Vector4(1.0f, 0.85f, 0.0f, 1.0f); // Default gold
            if (customTheme.ColorOverrides.TryGetValue("custom.favoriteIcon", out var packedFavColor) && packedFavColor.HasValue)
            {
                favoriteIconColor = CustomThemeDefinitions.UnpackColor(packedFavColor.Value);
            }

            ImGui.Text("Current Icon: ");
            ImGui.SameLine();
            ImGui.PushFont(UiBuilder.IconFont);
            ImGui.PushStyleColor(ImGuiCol.Text, favoriteIconColor);
            ImGui.Text(currentIcon.ToIconString());
            ImGui.PopStyleColor();
            ImGui.PopFont();

            ImGui.SameLine();

            // Open icon picker window button
            if (ImGui.Button("Choose Icon...", new Vector2(100f * totalScale, 0)))
            {
                _iconPickerWindow = new FontAwesomeIconPickerWindow(currentIcon, plugin.Configuration);

                // Set up real-time preview callback
                _iconPickerWindow.OnIconChanged = (newIcon) =>
                {
                    customTheme.FavoriteIconId = newIcon == FontAwesomeIcon.Star ? 0 : (int)newIcon;
                    plugin.Configuration.Save();
                    if (newIcon != FontAwesomeIcon.Star)
                        plugin.AchievementTracker?.OnCustomIconSet();
                };

                plugin.WindowSystem.AddWindow(_iconPickerWindow);
                _iconPickerWindow.IsOpen = true;
            }

            // Reset to default button
            if (currentIconId != 0)
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.5f, 0.35f, 0.35f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.6f, 0.4f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.5f, 0.5f, 0.9f));
                if (ImGui.SmallButton("Reset##FavoriteIcon"))
                {
                    customTheme.FavoriteIconId = 0;
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
            }
        }

        private void DrawClassicCustomThemeEditor()
{
            var totalScale = GetSafeScale(ImGuiHelpers.GlobalScale * plugin.Configuration.UIScaleMultiplier);
            var customTheme = plugin.Configuration.CustomTheme;

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.9f, 0.8f, 0.6f, 1.0f));
            ImGui.Text("Custom Theme Settings");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Preset Management Section
            DrawClassicPresetManagement(customTheme, totalScale);

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Background Image Section
            DrawClassicBackgroundImagePicker(customTheme, totalScale);

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            // Favourite Icon Section
            DrawClassicFavoriteIconPicker(customTheme, totalScale);

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Color Customization");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Global Reset Button
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.3f, 0.7f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.7f, 0.4f, 0.4f, 0.8f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.8f, 0.5f, 0.5f, 1.0f));
            if (ImGui.Button("Reset All Colors to Default", new Vector2(200f * totalScale, 0)))
            {
                customTheme.ColorOverrides.Clear();
                plugin.Configuration.Save();
            }
            ImGui.PopStyleColor(3);
            DrawTooltip("Reset all color customizations back to default values.");

            ImGui.Spacing();

            Boutique.HoveredTokenKey = null;

            var followNameplate = customTheme.AccentFollowsNameplate;
            if (ImGui.Checkbox("Match active character's colours", ref followNameplate))
            {
                customTheme.AccentFollowsNameplate = followNameplate;
                plugin.Configuration.Save();
            }
            DrawTooltip("The interface follows whoever is currently applied: the accent and everything derived from it, the wardrobe accent, card glows, and the compact Quick Switch all take the active character's nameplate colour.");
            ImGui.Spacing();

            // Accent first
            DrawClassicCustomColorCategory("Accent", customTheme, totalScale);

            foreach (var category in CustomThemeDefinitions.GetColorCategories())
            {
                DrawClassicColorCategory(category, customTheme, totalScale);
            }

            // Custom-only categories not already drawn above
            var imguiCategories = CustomThemeDefinitions.GetColorCategories().ToHashSet();
            foreach (var category in CustomThemeDefinitions.GetCustomColorCategories())
            {
                if (category != "Accent" && !imguiCategories.Contains(category))
                {
                    DrawClassicCustomColorCategory(category, customTheme, totalScale);
                }
            }

            // Draw Compact Quick Switch settings (as collapsible category)
            DrawClassicCompactQuickSwitchSettings(customTheme, totalScale);

            // Deferred colour save, flushed on mouse release
            if (_classicColorSavePending && !ImGui.IsAnyMouseDown())
            {
                plugin.Configuration.Save();
                _classicColorSavePending = false;
            }
        }

        private void DrawClassicAutomationSettings()
{
            // Warning
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.7f, 0.3f, 1f));
            ImGui.TextWrapped("Warning: Requires 'None' automation in Glamourer");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            bool automationToggle = plugin.Configuration.EnableAutomations;
            if (ImGui.Checkbox("Enable Automations", ref automationToggle))
            {
                plugin.Configuration.EnableAutomations = automationToggle;
                UpdateAutomationSettings(automationToggle);
            }
            DrawTooltip("Enable support for Glamourer Automations in Characters & Designs.\n\nWhen enabled, you'll be able to assign an Automation to each character & design.\nCharacters & Designs without automations will require a fallback Automation in Glamourer named: \"None\"\nYou also must enter your in-game character name in Glamourer next to \"Any World\" and Set to Character.");

            ImGui.Spacing();
        }

        private void DrawClassicBackgroundImagePicker(CustomThemeConfig customTheme, float totalScale)
{
            // Check for pending file from file browser
            if (_pendingBackgroundImagePath != null)
            {
                string path;
                lock (this)
                {
                    path = _pendingBackgroundImagePath;
                    _pendingBackgroundImagePath = null;
                }

                if (File.Exists(path))
                {
                    customTheme.BackgroundImagePath = path;
                    plugin.Configuration.Save();
                    plugin.AchievementTracker?.OnCustomBgImageSet();
                }
            }

            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.8f, 0.8f, 0.9f, 1.0f));
            ImGui.Text("Background Image");
            ImGui.PopStyleColor();
            ImGui.Spacing();

            // Current image path display
            var currentPath = customTheme.BackgroundImagePath ?? "None";
            if (currentPath.Length > 40)
            {
                currentPath = "..." + currentPath.Substring(currentPath.Length - 37);
            }

            ImGui.Text($"Current: {currentPath}");

            // Browse button
            if (ImGui.Button("Browse...", new Vector2(100f * totalScale, 0)))
            {
                OpenBackgroundImageBrowser();
            }
            DrawTooltip("Select an image file to use as the main window background.");

            ImGui.SameLine();

            // Clear button
            if (!string.IsNullOrEmpty(customTheme.BackgroundImagePath))
            {
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.6f, 0.3f, 0.3f, 0.7f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.7f, 0.4f, 0.4f, 0.8f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.8f, 0.5f, 0.5f, 1.0f));
                if (ImGui.Button("Clear", new Vector2(60f * totalScale, 0)))
                {
                    customTheme.BackgroundImagePath = null;
                    plugin.Configuration.Save();
                }
                ImGui.PopStyleColor(3);
            }

            // Opacity slider (only show if image is set)
            if (!string.IsNullOrEmpty(customTheme.BackgroundImagePath))
            {
                ImGui.Spacing();
                var opacity = customTheme.BackgroundImageOpacity;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Opacity", ref opacity, 0.0f, 1.0f, "%.2f"))
                {
                    customTheme.BackgroundImageOpacity = opacity;
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                {
                    plugin.Configuration.Save();
                }
                DrawTooltip("Adjust the opacity of the background image (0 = invisible, 1 = fully visible).");

                // Zoom slider
                ImGui.Spacing();
                var zoom = customTheme.BackgroundImageZoom;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Zoom", ref zoom, 0.5f, 3.0f, "%.2fx"))
                {
                    customTheme.BackgroundImageZoom = zoom;
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                {
                    plugin.Configuration.Save();
                }
                DrawTooltip("Zoom level for the background image (1.0 = fit to window, larger = zoomed in).");

                // Position X slider
                ImGui.Spacing();
                var posX = customTheme.BackgroundImageOffsetX;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Position X", ref posX, -1.0f, 1.0f, "%.2f"))
                {
                    customTheme.BackgroundImageOffsetX = posX;
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                {
                    plugin.Configuration.Save();
                }
                DrawTooltip("Horizontal position offset (-1 = left, 0 = center, 1 = right). Only affects zoomed-in images.");

                // Position Y slider
                ImGui.Spacing();
                var posY = customTheme.BackgroundImageOffsetY;
                ImGui.SetNextItemWidth(200f * totalScale);
                if (ImGui.SliderFloat("Position Y", ref posY, -1.0f, 1.0f, "%.2f"))
                {
                    customTheme.BackgroundImageOffsetY = posY;
                }
                if (ImGui.IsItemDeactivatedAfterEdit())
                {
                    plugin.Configuration.Save();
                }
                DrawTooltip("Vertical position offset (-1 = top, 0 = center, 1 = bottom). Only affects zoomed-in images.");

                // Reset button for position/zoom
                ImGui.Spacing();
                if (ImGui.Button("Reset Position & Zoom", new Vector2(150f * totalScale, 0)))
                {
                    customTheme.BackgroundImageZoom = 1.0f;
                    customTheme.BackgroundImageOffsetX = 0f;
                    customTheme.BackgroundImageOffsetY = 0f;
                    plugin.Configuration.Save();
                }
            }
        }

    }
}
