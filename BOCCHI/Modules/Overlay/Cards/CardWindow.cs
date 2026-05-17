using System;
using System.Numerics;
using BOCCHI.Data;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Modules.Overlay.Cards;

public abstract class CardWindow : OcelotWindow
{
    protected new Plugin Plugin => (Plugin)base.Plugin;

    protected new Config PluginConfig => (Config)base.PluginConfig;

    protected OverlayConfig OverlayConfig => PluginConfig.OverlayConfig;

    protected CardWindow(Ocelot.OcelotPlugin plugin, IOcelotConfig config) : base(plugin, config)
    {
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        ForceMainWindow = false;
        ShowCloseButton = false;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(60, 20),
            MaximumSize = new Vector2(1000, 400),
        };
    }

    public abstract string CardId { get; }

    public abstract bool IsCardEnabled();

    public abstract void HideCard();

    public override void PreOpenCheck()
    {
        var shouldShow = OverlayConfig.Enabled && IsCardEnabled() && ZoneData.IsInOccultCrescent();
        IsOpen = shouldShow;

        var flags = ImGuiWindowFlags.NoTitleBar
                    | ImGuiWindowFlags.NoScrollbar
                    | ImGuiWindowFlags.NoCollapse
                    | ImGuiWindowFlags.AlwaysAutoResize;

        if (OverlayConfig.Locked)
        {
            flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav;
        }

        if (OverlayConfig.TransparentBackground)
        {
            flags |= ImGuiWindowFlags.NoBackground;
        }

        Flags = flags;
    }

    protected override void Render(RenderContext context)
    {
        try
        {
            DrawCard();
        }
        catch (Exception ex)
        {
            ImGui.TextUnformatted($"err: {ex.Message}");
        }

        var popupId = $"##overlay_card_ctx_{CardId}";
        if (ImGui.BeginPopupContextWindow(popupId, ImGuiPopupFlags.MouseButtonRight))
        {
            if (ImGui.MenuItem(I18N.T(OverlayConfig.Locked ? "modules.overlay.context.unlock" : "modules.overlay.context.lock")))
            {
                OverlayConfig.Locked = !OverlayConfig.Locked;
                PluginConfig.Save();
            }

            if (ImGui.MenuItem(I18N.T("modules.overlay.context.hide_card")))
            {
                HideCard();
                PluginConfig.Save();
            }

            ImGui.EndPopup();
        }
    }

    protected abstract void DrawCard();

    protected override string GetWindowName()
    {
        return $"BOCCHI Overlay {CardId}##overlay_{CardId}";
    }
}
