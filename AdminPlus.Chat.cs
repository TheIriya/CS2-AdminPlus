using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Core.Translations;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Memory;
using CounterStrikeSharp.API.Modules.Utils;
using System;
using System.Globalization;
using System.Linq;

namespace AdminPlus;

public partial class AdminPlus
{
    private const string ChatPerm = "@css/chat";

    public void CleanupChat()
    {
        try
        {
            RemoveCommandListener("say", OnChatSayListener, HookMode.Pre);
            RemoveCommandListener("say_team", OnChatSayListener, HookMode.Pre);
            
        }
        catch (Exception ex)
        {
            LogError($"during chat cleanup: {ex.Message}");
        }
    }

    public void RegisterChatCommands()
    {
        EnsureFeatureConfigEntry("adminChat");
        AddCommandListener("say", OnChatSayListener, HookMode.Pre);
        AddCommandListener("say_team", OnChatSayListener, HookMode.Pre);

        AddConfiguredCommand("asay", Localizer["Asay.Usage"], CmdASay);
        AddConfiguredCommand("csay", Localizer["Csay.Usage"], CmdCSay);
        AddConfiguredCommand("hsay", Localizer["Hsay.Usage"], CmdHSay);
        AddConfiguredCommand("psay", Localizer["Psay.Usage"], CmdPSay);

        AddConfiguredCommand("css_asay", "Admin say (console)", CmdASay);
        AddConfiguredCommand("css_csay", "Center say (console)", CmdCSay);
        AddConfiguredCommand("css_hsay", "HUD say (console)", CmdHSay);
        AddConfiguredCommand("css_psay", "Private say (console)", CmdPSay);
        AddConfiguredCommand("css_say", "Say to all (console)", CmdSayAll);
    }

    private static bool HasChatPermission(CCSPlayerController? p)
        => p != null && p.IsValid && AdminManager.PlayerHasPermissions(p, ChatPerm);

    private HookResult OnChatSayListener(CCSPlayerController? caller, CommandInfo info)
    {
        try
        {
            if (caller == null || !caller.IsValid || caller.IsBot)
                return HookResult.Continue;

            string cmd = info.GetArg(0) ?? string.Empty;
            string text = info.ArgCount >= 2 ? (info.GetArg(1) ?? string.Empty).Trim() : string.Empty;
            if (string.IsNullOrEmpty(text)) return HookResult.Continue;

            if (cmd.Equals("say_team", StringComparison.OrdinalIgnoreCase) && text.StartsWith("@"))
            {
                if (!HasChatPermission(caller))
                    return HookResult.Continue;

                if (!IsFeatureEnabled("adminChat"))
                    return HookResult.Handled;

                var msg = text.Length >= 2 && text[1] == ' ' ? text[2..] : text[1..];
                if (!string.IsNullOrWhiteSpace(msg))
                {
                    var adminChatMessage = string.Format(CultureInfo.InvariantCulture, Localizer["css_adminchat"], caller.PlayerName ?? caller.SteamID.ToString(), msg);
                    PlayerExtensions.PrintToOperators(adminChatMessage);
                }
                return HookResult.Handled;
            }

            if (cmd.Equals("say", StringComparison.OrdinalIgnoreCase) && text.StartsWith("@") && HasChatPermission(caller))
            {
                if (!IsFeatureEnabled("adminSay"))
                    return HookResult.Handled;

                var msg = text.Length >= 2 && text[1] == ' ' ? text[2..] : text[1..];
                if (!string.IsNullOrWhiteSpace(msg))
                {
                    var adminMessage = string.Format(CultureInfo.InvariantCulture, Localizer["css_asay"], caller.PlayerName ?? caller.SteamID.ToString(), msg);
                    PlayerExtensions.PrintToOperators(adminMessage);
                }
                return HookResult.Handled;
            }

            if (text.StartsWith("!asay ", StringComparison.OrdinalIgnoreCase))
            { if (IsFeatureEnabled("adminSay") && HasChatPermission(caller)) SendASay(caller, text[6..]); return HookResult.Handled; }

            if (text.StartsWith("!csay ", StringComparison.OrdinalIgnoreCase))
            { if (IsFeatureEnabled("centerSay") && HasChatPermission(caller)) SendCSay(caller, text[6..]); return HookResult.Handled; }

            if (text.StartsWith("!hsay ", StringComparison.OrdinalIgnoreCase))
            { if (IsFeatureEnabled("hudSay") && HasChatPermission(caller)) SendHSay(caller, text[6..]); return HookResult.Handled; }

            if (text.StartsWith("!psay ", StringComparison.OrdinalIgnoreCase))
            {
                if (!IsFeatureEnabled("privateSay"))
                    return HookResult.Handled;
                if (!HasChatPermission(caller)) return HookResult.Handled;
                var raw = text[6..];
                var parts = raw.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                {
                    caller.Print(Localizer["Psay.Usage"]);
                    return HookResult.Handled;
                }
                var token = parts[0];
                var msg = parts[1];
                var target = FindPlayerByNameOrId(token, caller);
                if (target == null || !target.IsValid)
                {
                    caller.Print(Localizer["NoMatchingClient"]);
                    return HookResult.Handled;
                }
                SendPSay(caller, target, msg);
                return HookResult.Handled;
            }

            if (text.StartsWith("!say ", StringComparison.OrdinalIgnoreCase))
            { if (IsFeatureEnabled("sayAll") && HasChatPermission(caller)) SendSayAll(caller, text[5..]); return HookResult.Handled; }

            return HookResult.Continue;
        }
        catch
        {
            return HookResult.Continue;
        }
    }

    private void SendSayAll(CCSPlayerController from, string message)
    {
        var line = string.Format(CultureInfo.InvariantCulture, Localizer["css_say"], from.PlayerName ?? from.SteamID.ToString(), message);
        PlayerExtensions.PrintToEveryone(line);
    }

    private void SendASay(CCSPlayerController from, string message)
    {
        var line = string.Format(CultureInfo.InvariantCulture, Localizer["css_asay"], from.PlayerName ?? from.SteamID.ToString(), message);
        
        Server.NextFrame(() =>
        {
            if (from != null && from.IsValid)
            {
                from.PrintToChat(line);
            }
            
            foreach (var a in Utilities.GetPlayers()!.Where(p => p.IsValid && !p.IsBot && AdminManager.PlayerHasPermissions(p, ChatPerm)))
            {
                if (a != null && a.IsValid && a != from)
                {
                    a.PrintToChat(line);
                }
            }
        });
    }

    private void SendCSay(CCSPlayerController from, string message)
    {
        var text = string.Format(CultureInfo.InvariantCulture, Localizer["css_csay"], from.PlayerName ?? from.SteamID.ToString(), message);
        Server.NextFrame(() =>
        {
            foreach (var pl in Utilities.GetPlayers()!.Where(p => p.IsValid && !p.IsBot))
                pl.PrintToCenter(text);
        });
    }

    private void SendHSay(CCSPlayerController from, string message)
    {
        var text = string.Format(CultureInfo.InvariantCulture, Localizer["css_hsay"], from.PlayerName ?? from.SteamID.ToString(), message);
        Server.NextFrame(() => VirtualFunctions.ClientPrintAll(HudDestination.Alert, text, 0, 0, 0, 0, 0));
    }

    private void SendPSay(CCSPlayerController from, CCSPlayerController to, string message)
    {
        var line = string.Format(CultureInfo.InvariantCulture, Localizer["css_psay"], from.PlayerName ?? from.SteamID.ToString(), to.PlayerName ?? to.SteamID.ToString(), message);
        from.PrintToChat(line);
        if (to != from) to.PrintToChat(line);
    }

    private void CmdASay(CCSPlayerController? caller, CommandInfo info)
    {
        if (caller != null && (!caller.IsValid || !HasChatPermission(caller))) return;
        if (info.ArgCount < 2) { if (caller != null) caller.Print(Localizer["Asay.Usage"]); else Console.WriteLine(Localizer["Asay.UsageConsole"]); return; }
        var msg = info.ArgString?.Trim() ?? "";
        if (caller == null)
        {
            var line = string.Format(CultureInfo.InvariantCulture, Localizer["css_asay"], Localizer["Console"], msg).ReplaceColorTags();
            foreach (var a in Utilities.GetPlayers()!.Where(p => p.IsValid && !p.IsBot && AdminManager.PlayerHasPermissions(p, ChatPerm)))
                a.Print(line);
            return;
        }
        SendASay(caller, msg);
    }

    private void CmdCSay(CCSPlayerController? caller, CommandInfo info)
    {
        if (caller != null && (!caller.IsValid || !HasChatPermission(caller))) return;
        if (info.ArgCount < 2) { if (caller != null) caller.Print(Localizer["Csay.Usage"]); else Console.WriteLine(Localizer["Csay.UsageConsole"]); return; }
        var msg = info.ArgString?.Trim() ?? "";
        if (caller == null) { Console.WriteLine("[AdminPlus] csay: " + msg); return; }
        SendCSay(caller, msg);
    }

    private void CmdHSay(CCSPlayerController? caller, CommandInfo info)
    {
        if (caller != null && (!caller.IsValid || !HasChatPermission(caller))) return;
        if (info.ArgCount < 2) { if (caller != null) caller.Print(Localizer["Hsay.Usage"]); else Console.WriteLine(Localizer["Hsay.UsageConsole"]); return; }
        var msg = info.ArgString?.Trim() ?? "";
        if (caller == null) { Console.WriteLine("[AdminPlus] hsay: " + msg); return; }
        SendHSay(caller, msg);
    }

    private void CmdPSay(CCSPlayerController? caller, CommandInfo info)
    {
        if (caller != null && (!caller.IsValid || !HasChatPermission(caller))) return;
        if (info.ArgCount < 3)
        {
            if (caller != null) caller.Print(Localizer["Psay.Usage"]);
            else Console.WriteLine(Localizer["Psay.UsageConsole"]);
            return;
        }
        var token = info.GetArg(1);
        var msg = string.Join(' ', Enumerable.Range(2, info.ArgCount - 2).Select(i => info.GetArg(i)));
        var target = FindPlayerByNameOrId(token, caller);
        if (target == null || !target.IsValid)
        { if (caller != null) caller.Print(Localizer["NoMatchingClient"]); else Console.WriteLine(Localizer["NoMatchingClient"]); return; }
        if (caller == null) { Console.WriteLine($"[AdminPlus] psay to {target.PlayerName}: {msg}"); target.Print(msg); return; }
        SendPSay(caller, target, msg);
    }

    private void CmdSayAll(CCSPlayerController? caller, CommandInfo info)
    {
        if (caller != null && (!caller.IsValid || !HasChatPermission(caller))) return;
        if (info.ArgCount < 2) { if (caller != null) caller.Print(Localizer["Say.Usage"]); else Console.WriteLine(Localizer["Say.UsageConsole"]); return; }
        var msg = info.ArgString?.Trim() ?? "";
        if (caller == null)
        {
            var line = string.Format(CultureInfo.InvariantCulture, Localizer["css_say"], Localizer["Console"], msg).ReplaceColorTags();
            PlayerExtensions.PrintToEveryone(line);
            return;
        }
        SendSayAll(caller, msg);
    }
}

