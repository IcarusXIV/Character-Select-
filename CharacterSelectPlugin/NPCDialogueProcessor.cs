using System;
using System.Collections.Generic;
using Dalamud.Hooking;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using Dalamud.Plugin.Services;
using System.Runtime.InteropServices;
using System.Linq;
using CharacterSelectPlugin.Dialogue;
using Lumina.Text.ReadOnly;

namespace CharacterSelectPlugin
{
    [StructLayout(LayoutKind.Explicit, Size = 0x20)]
    public struct TextDecoderParam
    {
        [FieldOffset(0x00)] public ulong Value;
        [FieldOffset(0x08)] public nuint Self;
        [FieldOffset(0x16)] public sbyte Status;
    }

    public unsafe class NPCDialogueProcessor : IDisposable
    {
        private readonly Plugin plugin;
        private readonly ISigScanner sigScanner;
        private readonly IGameInteropProvider gameInteropProvider;
        private readonly IChatGui chatGui;
        private readonly IClientState clientState;
        private readonly IPluginLog log;
        private readonly ICondition condition;
        private readonly IDataManager dataManager;
        private volatile VoicedLineTable? voicedLines;
        private bool voicedLinesRequested;

        private delegate int GetStringPrototype(RaptureTextModule* textModule, byte* text, void* decoder, Utf8String* stringStruct);
        private Hook<GetStringPrototype>? getStringHook;

        private delegate byte GetLuaVarPrototype(nint poolBase, nint a2, nint a3);
        private Hook<GetLuaVarPrototype>? getLuaVarHook;

        private delegate int GetCutVoGenderPrototype(nint a1, nint a2);
        private Hook<GetCutVoGenderPrototype>? getCutVoGenderHook;

        private Character? _cachedPronounCharacter;
        private string? _cachedPronounSource;
        private PronounSet _cachedPronounSet = new();
        private readonly HashSet<string> reportedUnknownPairs = new();
        private readonly List<RewriteNote> rewriteNotes = new();
        private bool _hooksInstalled = false;

        public NPCDialogueProcessor(Plugin plugin, ISigScanner sigScanner, IGameInteropProvider gameInteropProvider,
            IChatGui chatGui, IClientState clientState, IPluginLog log, ICondition condition, IDataManager dataManager)
        {
            this.plugin = plugin;
            this.sigScanner = sigScanner;
            this.gameInteropProvider = gameInteropProvider;
            this.chatGui = chatGui;
            this.clientState = clientState;
            this.log = log;
            this.condition = condition;
            this.dataManager = dataManager;

            ApplyConfigurationState();
        }

        private void RequestVoicedLines()
        {
            if (voicedLinesRequested) return;
            voicedLinesRequested = true;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var table = VoicedLineTable.Build(dataManager.Excel);
                    voicedLines = table;
                    log.Info($"[Dialogue] Voiced line table: {table.Count} lines in {sw.ElapsedMilliseconds} ms");
                }
                catch (Exception ex)
                {
                    log.Warning($"[Dialogue] Voiced line table failed: {ex.Message}");
                }
            });
        }

        private PronounSet GetActivePronounSet(Character character)
        {
            var pronouns = character?.RPProfile?.Pronouns ?? "";
            if (!ReferenceEquals(_cachedPronounCharacter, character) || _cachedPronounSource != pronouns)
            {
                _cachedPronounCharacter = character;
                _cachedPronounSource = pronouns;
                _cachedPronounSet = PronounParser.Parse(pronouns);
            }
            return _cachedPronounSet;
        }

        // Reconciles hook install state with the EnableDialogueIntegration setting. Safe to call per-frame.
        public void ApplyConfigurationState()
        {
            bool shouldEnable = plugin.Configuration.EnableDialogueIntegration;

            if (shouldEnable && !_hooksInstalled)
            {
                try
                {
                    InitializeHooks();
                    _hooksInstalled = true;
                    RequestVoicedLines();
                    log.Info("[Dialogue] Multi-pronoun dialogue processor initialized.");
                }
                catch (Exception ex)
                {
                    log.Error($"[Dialogue] Failed to initialize processor: {ex.Message}");
                    DisposeHooks();
                }
            }
            else if (!shouldEnable && _hooksInstalled)
            {
                DisposeHooks();
                _hooksInstalled = false;
                log.Info("[Dialogue] Hooks disabled.");
            }
        }

        private void DisposeHooks()
        {
            getStringHook?.Disable();
            getStringHook?.Dispose();
            getStringHook = null;
            getLuaVarHook?.Disable();
            getLuaVarHook?.Dispose();
            getLuaVarHook = null;
            getCutVoGenderHook?.Disable();
            getCutVoGenderHook?.Dispose();
            getCutVoGenderHook = null;
        }

        private void InitializeHooks()
        {
            // Main text processing hook (PrefPro my beloved)
            var getStringSignature = "48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 83 B9 ?? ?? ?? ?? ?? 49 8B F9 49 8B F0 48 8B EA 48 8B D9 75 09 48 8B 01 FF 90";
            var getStringPtr = sigScanner.ScanText(getStringSignature);
            getStringHook = gameInteropProvider.HookFromAddress<GetStringPrototype>(getStringPtr, GetStringDetour);
            getStringHook.Enable();

            // Lua-side sex variable, drives script-chosen lines
            try
            {
                var getLuaVar = "E8 ?? ?? ?? ?? 48 85 DB 74 1B 48 8D 8F";
                var getLuaVarPtr = IntPtr.Zero;
                try
                {
                    getLuaVarPtr = sigScanner.ScanText(getLuaVar);
                    log.Info($"[Dialogue] Found Lua signature at: {getLuaVarPtr:X}");
                }
                catch (Exception ex)
                {
                    log.Error($"[Dialogue] Failed to find Lua signature: {ex.Message}");
                    try
                    {
                        getLuaVar = "48 89 5C 24 ?? 48 89 74 24 ?? 57 48 83 EC ?? 8B F2 48 8B F9 8B DA";
                        getLuaVarPtr = sigScanner.ScanText(getLuaVar);
                        log.Info($"[Dialogue] Found alternative Lua signature at: {getLuaVarPtr:X}");
                    }
                    catch
                    {
                        log.Error("[Dialogue] Could not find any Lua signature");
                    }
                }

                if (getLuaVarPtr != IntPtr.Zero)
                {
                    getLuaVarHook = gameInteropProvider.HookFromAddress<GetLuaVarPrototype>(getLuaVarPtr, GetLuaVarDetour);
                    getLuaVarHook.Enable();
                    log.Info("[Dialogue] Lua gender override hook enabled.");
                }
                else
                {
                    log.Error("[Dialogue] Lua hook not installed - signature not found");
                }
            }
            catch (Exception ex)
            {
                log.Warning($"[Dialogue] Failed to initialize Lua hooks: {ex.Message}");
            }

            // Cutscene voice gender
            try
            {
                var audioSignature = "E8 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 8B D8 48 8B 89 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 63 4F 24";
                var audioPtr = sigScanner.ScanText(audioSignature);
                getCutVoGenderHook = gameInteropProvider.HookFromAddress<GetCutVoGenderPrototype>(audioPtr, GetCutVoGenderDetour);
                getCutVoGenderHook.Enable();
                log.Info("[Dialogue] Audio voice gender hook enabled.");
            }
            catch (Exception ex)
            {
                log.Warning($"[Dialogue] Failed to initialize audio hook: {ex.Message}");
            }
        }

        private DialogueRewriteOptions BuildOptions(Character character)
        {
            var cfg = plugin.Configuration;
            return new DialogueRewriteOptions
            {
                Pronouns = GetActivePronounSet(character),
                NeutralTitle = cfg.GetGenderNeutralTitle(),
                NeutralTerms = cfg.ReplaceGenderedTerms,
            };
        }

        // LocalPlayer.Name can run GetString, never read it in here
        private Character? LookUpActiveCharacter()
        {
            if (condition[ConditionFlag.RolePlaying] && !InCutscene()) return null;

            var player = Plugin.LocalPlayerState;
            if (!player.IsLoaded || !player.HomeWorld.IsValid) return null;
            return plugin.GetActiveCharacter($"{player.CharacterName}@{player.HomeWorld.Value.Name}");
        }

        private int GetStringDetour(RaptureTextModule* textModule, byte* text, void* decoder, Utf8String* stringStruct)
        {
            byte* nameBuffer = null;
            byte* pronounBuffer = null;
            try
            {
                if (!plugin.Configuration.EnableDialogueIntegration)
                    return getStringHook!.Original(textModule, text, decoder, stringStruct);

                var activeCharacter = LookUpActiveCharacter();
                if (string.IsNullOrWhiteSpace(activeCharacter?.RPProfile?.Pronouns))
                    return getStringHook!.Original(textModule, text, decoder, stringStruct);

                var inputSpan = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text);
                bool plain = !inputSpan.Contains((byte)0x02);

                if (plain)
                {
                    // whole known voiced lines only, and only during a cutscene
                    var table = voicedLines;
                    if (table == null || !plugin.Configuration.ReplacePronounsInDialogue || !InCutscene() || !table.TryGet(inputSpan, out var synthetic))
                        return getStringHook!.Original(textModule, text, decoder, stringStruct);
                    rewriteNotes.Clear();
                    var voiced = PlayerSexConditional.Rewrite(synthetic, BuildOptions(activeCharacter), rewriteNotes);
                    if (voiced == null)
                        return getStringHook!.Original(textModule, text, decoder, stringStruct);
                    pronounBuffer = CopyToNative(voiced);
                    LogRewrite(inputSpan, voiced);
                    return getStringHook!.Original(textModule, pronounBuffer, decoder, stringStruct);
                }

                if (plugin.Configuration.ReplaceNameInDialogue
                    && !(string.IsNullOrWhiteSpace(activeCharacter.Alias) && string.IsNullOrEmpty(activeCharacter.Name)))
                {
                    nameBuffer = ProcessNameReplacementSeString(ref text, activeCharacter);
                }

                if (plugin.Configuration.ReplacePronounsInDialogue)
                {
                    var current = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text);
                    if (PlayerSexConditional.ContainsSexConditional(current))
                    {
                        rewriteNotes.Clear();
                        var rewritten = PlayerSexConditional.Rewrite(current, BuildOptions(activeCharacter), rewriteNotes);
                        if (rewritten != null)
                        {
                            pronounBuffer = CopyToNative(rewritten);
                            LogRewrite(current, rewritten);
                            text = pronounBuffer;
                        }
                    }
                }

                return getStringHook!.Original(textModule, text, decoder, stringStruct);
            }
            catch (Exception ex)
            {
                log.Error($"[Dialogue] Error in GetStringDetour: {ex.Message}");
                return getStringHook!.Original(textModule, text, decoder, stringStruct);
            }
            finally
            {
                if (nameBuffer != null) Marshal.FreeHGlobal((nint)nameBuffer);
                if (pronounBuffer != null) Marshal.FreeHGlobal((nint)pronounBuffer);
            }
        }

        private bool InCutscene() =>
            condition[ConditionFlag.WatchingCutscene]
            || condition[ConditionFlag.WatchingCutscene78]
            || condition[ConditionFlag.OccupiedInCutSceneEvent];

        private static byte* CopyToNative(byte[] bytes)
        {
            var buffer = (byte*)Marshal.AllocHGlobal(bytes.Length + 1);
            bytes.CopyTo(new Span<byte>(buffer, bytes.Length));
            buffer[bytes.Length] = 0;
            return buffer;
        }

        private void LogRewrite(ReadOnlySpan<byte> before, byte[] after)
        {
            foreach (var note in rewriteNotes)
            {
                if (note.Kind != "unknown") continue;
                var key = note.Female + "|" + note.Male;
                if (reportedUnknownPairs.Add(key))
                    log.Info($"[Dialogue] No neutral form for '{note.Female}' / '{note.Male}', left to the game");
            }

            if (!plugin.Configuration.EnableDialogueDebugLog) return;
            try
            {
                var from = new ReadOnlySeString(before.ToArray()).ExtractText();
                var to = new ReadOnlySeString(after).ExtractText();
                log.Info($"[Dialogue] '{from}' -> '{to}'");
            }
            catch
            {
            }
        }

        private byte GetLuaVarDetour(nint poolBase, IntPtr a2, IntPtr a3)
        {
            try
            {
                var activeCharacter = LookUpActiveCharacter();
                if (!string.IsNullOrWhiteSpace(activeCharacter?.RPProfile?.Pronouns) && plugin.Configuration.EnableDialogueIntegration)
                {
                    var pronounSet = GetActivePronounSet(activeCharacter);
                    var oldGender = GetLuaVarGender(poolBase);
                    int newGender = oldGender;

                    if (pronounSet.Subject.Equals("she", StringComparison.OrdinalIgnoreCase))
                        newGender = 1;
                    else if (pronounSet.Subject.Equals("he", StringComparison.OrdinalIgnoreCase))
                        newGender = 0;

                    if (newGender != oldGender)
                    {
                        SetLuaVarGender(poolBase, newGender);
                        var returnValue = getLuaVarHook!.Original(poolBase, a2, a3);
                        SetLuaVarGender(poolBase, oldGender);
                        return returnValue;
                    }
                }

                return getLuaVarHook!.Original(poolBase, a2, a3);
            }
            catch (Exception ex)
            {
                log.Error($"[Dialogue] Error in GetLuaVarDetour: {ex.Message}");
                return getLuaVarHook!.Original(poolBase, a2, a3);
            }
        }

        private int GetCutVoGenderDetour(nint a1, nint a2)
        {
            try
            {
                var originalRet = getCutVoGenderHook!.Original(a1, a2);

                if (!plugin.Configuration.ReplacePronounsInDialogue)
                    return originalRet;

                var character = LookUpActiveCharacter();
                if (string.IsNullOrWhiteSpace(character?.RPProfile?.Pronouns))
                    return originalRet;

                var pronounSet = GetActivePronounSet(character);

                // Only modify audio for he/him and she/her
                if (pronounSet.Subject.Equals("she", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        uint lang = 1;
                        try
                        {
                            var frameworkLang = Framework.Instance()->EnvironmentManager->CutsceneMovieVoice;
                            if (frameworkLang >= 0 && frameworkLang < 10)
                                lang = (uint)frameworkLang;
                        }
                        catch
                        {
                            lang = 1;
                        }

                        // Voice file existence check
                        unsafe
                        {
                            if (a2 != nint.Zero)
                            {
                                var offset = *(int*)(a2 + 0x1C);
                                var voiceCheck = *(int*)(a2 + offset + (12 * lang));
                                return voiceCheck != 1 ? 1 : 0;
                            }
                        }
                    }
                    catch
                    {
                        return originalRet;
                    }
                }
                else if (pronounSet.Subject.Equals("he", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        uint lang = 0;

                        unsafe
                        {
                            if (a2 != nint.Zero)
                            {
                                var offset = *(int*)(a2 + 0x1C);
                                var voiceCheck = *(int*)(a2 + offset + (12 * lang));
                                return voiceCheck != 1 ? 0 : originalRet;
                            }
                        }
                    }
                    catch
                    {
                        return originalRet;
                    }
                }

                // Preserve original for they/them and others
                return originalRet;
            }
            catch (Exception ex)
            {
                log.Error($"[Dialogue] Error in GetCutVoGenderDetour: {ex.Message}");
                return getCutVoGenderHook!.Original(a1, a2);
            }
        }

        // Lua gender helpers
        private int GetLuaVarGender(nint poolBase) => *(int*)(poolBase + 4 * 0x1B);
        private void SetLuaVarGender(nint poolBase, int gender) => *(int*)(poolBase + 4 * 0x1B) = gender;

        // returns the buffer it allocated, if any
        private byte* ProcessNameReplacementSeString(ref byte* text, Character activeCharacter)
        {
            try
            {
                var csCharacterName = !string.IsNullOrWhiteSpace(activeCharacter.Alias) ? activeCharacter.Alias : activeCharacter.Name;
                var nameParts = csCharacterName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string csFirstName = nameParts.Length > 0 ? nameParts[0] : "";
                string csLastName = nameParts.Length > 1 ? string.Join(" ", nameParts.Skip(1)) : csFirstName;

                var rewritten = PlayerNameMacros.Rewrite(
                    MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text), csCharacterName, csFirstName, csLastName);
                if (rewritten == null) return null;

                text = CopyToNative(rewritten);
                return text;
            }
            catch (Exception ex)
            {
                log.Warning($"[Dialogue] Name replacement failed: {ex.Message}");
                return null;
            }
        }

        public void Dispose()
        {
            DisposeHooks();
            _hooksInstalled = false;
        }
    }
}
