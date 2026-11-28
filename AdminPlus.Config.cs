using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;

namespace AdminPlus;

public partial class AdminPlus
{
    public const string MenuConfigFileName = "adminplus_menu_config.json";
    public const string PluginConfigFileName = "adminplus_config.json";

    private static AdminPlusMenuConfigFile _menuConfigFile = AdminPlusMenuConfigFile.CreateDefault();
    private static AdminPlusConfigFile _pluginConfigFile = AdminPlusConfigFile.CreateDefault();
    private bool _pluginConfigDirty;

    internal static void LogWarn(string message)
        => Console.WriteLine($"[AdminPlus] {message}");

    internal static void LogError(string message)
        => Console.WriteLine($"[AdminPlus] ERROR: {message}");

    private void LoadMenuConfigFile()
    {
        try
        {
            Directory.CreateDirectory(ModuleDirectory);
            var path = Path.Combine(ModuleDirectory, MenuConfigFileName);

            if (!File.Exists(path))
            {
                _menuConfigFile = AdminPlusMenuConfigFile.CreateDefault();
                File.WriteAllText(path, JsonSerializer.Serialize(_menuConfigFile, MenuConfigJsonOptions));
                ApplyMenuConfig(_menuConfigFile);
                LogWarn($"Created {MenuConfigFileName}");
                return;
            }

            _menuConfigFile = JsonSerializer.Deserialize<AdminPlusMenuConfigFile>(File.ReadAllText(path), MenuConfigJsonOptions)
                ?? AdminPlusMenuConfigFile.CreateDefault();
            ApplyMenuConfig(_menuConfigFile);
        }
        catch (Exception ex)
        {
            LogError($"Menu config load failed: {ex.Message}");
            _menuConfigFile = AdminPlusMenuConfigFile.CreateDefault();
            ApplyMenuConfig(_menuConfigFile);
        }
    }

    private void LoadPluginConfigFile()
    {
        try
        {
            Directory.CreateDirectory(ModuleDirectory);
            var path = Path.Combine(ModuleDirectory, PluginConfigFileName);
            if (File.Exists(path))
            {
                _pluginConfigFile = JsonSerializer.Deserialize<AdminPlusConfigFile>(File.ReadAllText(path), PluginConfigJsonOptions)
                    ?? AdminPlusConfigFile.CreateDefault();
            }
            else
            {
                _pluginConfigFile = AdminPlusConfigFile.CreateDefault();
                _pluginConfigDirty = true;
            }

            _pluginConfigFile.Features = new Dictionary<string, bool>(_pluginConfigFile.Features ?? new(), StringComparer.OrdinalIgnoreCase);
            ApplyDefaultLanguage();
        }
        catch (Exception ex)
        {
            LogError($"Plugin config load failed: {ex.Message}");
            _pluginConfigFile = AdminPlusConfigFile.CreateDefault();
            _pluginConfigDirty = true;
            ApplyDefaultLanguage();
        }
    }

    private void ApplyDefaultLanguage()
    {
        try
        {
            var language = string.IsNullOrWhiteSpace(_pluginConfigFile.DefaultLanguage)
                ? "zh-CN"
                : _pluginConfigFile.DefaultLanguage;
            var culture = CultureInfo.GetCultureInfo(language);
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }
        catch (CultureNotFoundException ex)
        {
            LogWarn($"Unsupported default language '{_pluginConfigFile.DefaultLanguage}', using zh-CN: {ex.Message}");
            _pluginConfigFile.DefaultLanguage = "zh-CN";
            var culture = CultureInfo.GetCultureInfo("zh-CN");
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            _pluginConfigDirty = true;
        }
    }

    internal void AddConfiguredCommand(
        string name,
        string usage,
        Action<CCSPlayerController?, CommandInfo> handler,
        string? featureKey = null)
    {
        var key = featureKey ?? GetFeatureKey(handler.Method.Name);
        EnsureFeatureConfigEntry(key);

        AddCommand(name, usage, (caller, info) =>
        {
            if (IsFeatureEnabled(key))
                handler(caller, info);
        });
    }

    internal static bool IsFeatureEnabled(string featureKey)
        => _pluginConfigFile.Features.TryGetValue(featureKey, out var enabled) ? enabled : true;

    internal void EnsureFeatureConfigEntry(string featureKey)
    {
        if (_pluginConfigFile.Features.TryAdd(featureKey, true))
            _pluginConfigDirty = true;
    }

    internal static bool AnyFeatureEnabled(params string[] featureKeys)
        => featureKeys.Any(IsFeatureEnabled);

    private static string GetFeatureKey(string handlerName)
    {
        var featureOverride = handlerName switch
        {
            "CmdChangeMapClientOnly" => "changeMap",
            "CmdChangeWorkshopMap" => "changeWorkshopMap",
            "CmdWeapon" => "give",
            "CmdSlay" => "slay",
            "CmdSetTeamHp" => "setTeamHealth",
            "CmdRestartRound" => "restartRound",
            "CmdClean" => "cleanGroundWeapons",
            "CmdASay" => "adminSay",
            "CmdCSay" => "centerSay",
            "CmdHSay" => "hudSay",
            "CmdPSay" => "privateSay",
            _ => null
        };
        if (featureOverride != null)
            return featureOverride;

        if (handlerName.StartsWith("Cmd", StringComparison.Ordinal) && handlerName.Length > 3)
            handlerName = handlerName[3..];

        return handlerName.Length == 0
            ? "unknown"
            : char.ToLowerInvariant(handlerName[0]) + handlerName[1..];
    }

    private void SavePluginConfigFile()
    {
        if (!_pluginConfigDirty)
            return;

        try
        {
            Directory.CreateDirectory(ModuleDirectory);
            var path = Path.Combine(ModuleDirectory, PluginConfigFileName);
            File.WriteAllText(path, JsonSerializer.Serialize(_pluginConfigFile, PluginConfigJsonOptions) + Environment.NewLine);
            _pluginConfigDirty = false;
        }
        catch (Exception ex)
        {
            LogError($"Plugin config save failed: {ex.Message}");
        }
    }

    private static readonly JsonSerializerOptions MenuConfigJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly JsonSerializerOptions PluginConfigJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
}

internal sealed class AdminPlusConfigFile
{
    [JsonPropertyName("defaultLanguage")]
    public string DefaultLanguage { get; set; } = "zh-CN";

    [JsonPropertyName("operatorPermission")]
    public string OperatorPermission { get; set; } = "@css/generic";

    [JsonPropertyName("features")]
    public Dictionary<string, bool> Features { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static AdminPlusConfigFile CreateDefault() => new();
}

/// <summary>Menu key bindings. Values: W, S, E, A, D, R, Tab.</summary>
internal sealed class AdminPlusMenuConfigFile
{
    [JsonPropertyName("moveUp")]
    public string MoveUp { get; set; } = "W";

    [JsonPropertyName("moveDown")]
    public string MoveDown { get; set; } = "S";

    [JsonPropertyName("select")]
    public string Select { get; set; } = "E";

    [JsonPropertyName("back")]
    public string Back { get; set; } = "A";

    [JsonPropertyName("exit")]
    public string Exit { get; set; } = "R";

    [JsonPropertyName("sliderLeft")]
    public string SliderLeft { get; set; } = "A";

    [JsonPropertyName("sliderRight")]
    public string SliderRight { get; set; } = "D";

    public static AdminPlusMenuConfigFile CreateDefault() => new();
}
