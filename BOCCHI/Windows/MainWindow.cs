using System.Numerics;
using BOCCHI.Data;
using BOCCHI.Modules.Automator;
using BOCCHI.Modules.Overlay;
using BOCCHI.Ui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using Ocelot;
using Ocelot.Windows;

namespace BOCCHI.Windows;

[OcelotMainWindow]
public class MainWindow(Plugin primaryPlugin, Config config) : OcelotMainWindow(primaryPlugin, config)
{
    private const string HiddenSectionsPopupId = "##BOCCHI_HiddenSections";

    private bool requestOpenHiddenSections;

    private TitleBarButton? overlayLockButton;

    private OverlayModule? cachedOverlay;

    public override void PostInitialize()
    {
        base.PostInitialize();

        TitleBarButtons.Add(new TitleBarButton
        {
            Click = (m) =>
            {
                if (m != ImGuiMouseButton.Left)
                {
                    return;
                }

                requestOpenHiddenSections = true;
            },
            Icon = FontAwesomeIcon.Eye,
            IconOffset = new Vector2(2, 2),
            ShowTooltip = () => ImGui.SetTooltip(I18N.T("windows.main.buttons.toggle_sections")),
        });

        TitleBarButtons.Add(new TitleBarButton
        {
            Click = (m) =>
            {
                if (m != ImGuiMouseButton.Left)
                {
                    return;
                }

                if (Plugin.Windows.TryGetWindow<TrackerWindow>(out var tracker) && tracker != null)
                {
                    tracker.Toggle();
                }
            },
            Icon = FontAwesomeIcon.History,
            IconOffset = new Vector2(2, 2),
            ShowTooltip = () => ImGui.SetTooltip(I18N.T("windows.main.buttons.toggle_tracker")),
        });

        overlayLockButton = new TitleBarButton
        {
            Click = (m) =>
            {
                if (m != ImGuiMouseButton.Left)
                {
                    return;
                }

                var overlay = ResolveOverlayModule();
                if (overlay != null)
                {
                    overlay.ToggleLock();
                }
            },
            Icon = FontAwesomeIcon.Unlock,
            IconOffset = new Vector2(2, 2),
            ShowTooltip = () =>
            {
                var overlay = ResolveOverlayModule();
                var locked = overlay != null && overlay.Config.Locked;
                ImGui.SetTooltip(I18N.T(locked ? "windows.main.buttons.overlay_unlock" : "windows.main.buttons.overlay_lock"));
            },
        };
        TitleBarButtons.Add(overlayLockButton);

        TitleBarButtons.Add(new TitleBarButton
        {
            Click = (m) =>
            {
                if (m != ImGuiMouseButton.Left)
                {
                    return;
                }

                Plugin.Modules.GetModule<AutomatorModule>().DisableIllegalMode();
            },
            Icon = FontAwesomeIcon.Stop,
            IconOffset = new Vector2(2, 2),
            ShowTooltip = () => ImGui.SetTooltip(I18N.T("windows.main.buttons.emergency_stop")),
        });

        TitleBarButtons.Add(new TitleBarButton
        {
            Click = (m) =>
            {
                if (m != ImGuiMouseButton.Left)
                {
                    return;
                }

                AutomatorModule.ToggleIllegalMode(Plugin);
            },
            Icon = FontAwesomeIcon.Skull,
            IconOffset = new Vector2(2, 2),
            ShowTooltip = () => ImGui.SetTooltip(I18N.T("windows.main.buttons.toggle_illegal_mode")),
        });
    }

    protected override void Render(RenderContext context)
    {
        SyncOverlayLockIcon();

        if (!ZoneData.IsInOccultCrescent())
        {
            ImGui.TextUnformatted(I18N.T("generic.label.not_in_zone"));
            return;
        }

        if (requestOpenHiddenSections)
        {
            ImGui.OpenPopup(HiddenSectionsPopupId);
            requestOpenHiddenSections = false;
        }

        DrawSectionsPopup();

        using (ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(4, 2)))
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(3, 1)))
        using (ImRaii.PushStyle(ImGuiStyleVar.CellPadding, new Vector2(3, 1)))
        {
            Plugin.Modules.RenderMainUi(context);
        }
    }

    private void SyncOverlayLockIcon()
    {
        if (overlayLockButton == null)
        {
            return;
        }

        var overlay = ResolveOverlayModule();
        var locked = overlay != null && overlay.Config.Locked;
        overlayLockButton.Icon = locked ? FontAwesomeIcon.Lock : FontAwesomeIcon.Unlock;
    }

    private OverlayModule? ResolveOverlayModule()
    {
        if (cachedOverlay != null)
        {
            return cachedOverlay;
        }

        if (Plugin.Modules.TryGetModule<OverlayModule>(out var overlay) && overlay != null)
        {
            cachedOverlay = overlay;
        }

        return cachedOverlay;
    }

    private void DrawSectionsPopup()
    {
        if (!ImGui.BeginPopup(HiddenSectionsPopupId))
        {
            return;
        }

        var sections = MainWindowSections.Collect((Plugin)Plugin);

        ImGui.TextDisabled(I18N.T("windows.main.sections.title"));
        ImGui.Separator();

        if (sections.Count == 0)
        {
            ImGui.TextDisabled(I18N.T("windows.main.sections.empty"));
        }
        else
        {
            foreach (var entry in sections)
            {
                var v = entry.Get();
                if (ImGui.Checkbox($"{entry.DisplayName}##sec_{entry.Module.GetType().Name}", ref v))
                {
                    entry.Set(v);
                }
            }

            ImGui.Separator();
            if (ImGui.Button(I18N.T("windows.main.sections.show_all")))
            {
                foreach (var entry in sections)
                {
                    entry.Set(true);
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(I18N.T("windows.main.sections.hide_all")))
            {
                foreach (var entry in sections)
                {
                    entry.Set(false);
                }
            }
        }

        ImGui.EndPopup();
    }
}
