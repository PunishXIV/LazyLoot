using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using ECommons;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System;
using System.Numerics;

namespace LazyLoot;

/// <summary>Need All / Greed All / Pass All buttons pinned to the game's loot window.</summary>
public unsafe class LootButtonsUi : Window, IDisposable
{
    private const string LootAddonName = "NeedGreed";

    private static readonly Vector4 ButtonColor = new(0.05f, 0.05f, 0.07f, 0.94f);
    private static readonly Vector4 ButtonHoveredColor = new(0.20f, 0.20f, 0.24f, 0.97f);
    private static readonly Vector4 ButtonActiveColor = new(0.32f, 0.32f, 0.38f, 1.00f);

    private readonly WindowSystem _windowSystem = new("LazyLootButtons");

    private Vector2 _position;
    private Vector2 _size;

    public LootButtonsUi() : base("###LazyLootLootButtons",
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
        ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse |
        ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
        ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking |
        ImGuiWindowFlags.NoBackground)
    {
        IsOpen = true;
        RespectCloseHotkey = false;
        DisableWindowSounds = true;

        _windowSystem.AddWindow(this);
        Svc.PluginInterface.UiBuilder.Draw += _windowSystem.Draw;
    }

    public void Dispose()
    {
        Svc.PluginInterface.UiBuilder.Draw -= _windowSystem.Draw;
        GC.SuppressFinalize(this);
    }

    public override bool DrawConditions()
    {
        if (!LazyLoot.Config.ShowLootButtons) return false;
        if (!GenericHelpers.TryGetAddonByName<AtkUnitBase>(LootAddonName, out var addon)) return false;
        if (!GenericHelpers.IsAddonReady(addon)) return false;

        // Scaled size, so the HUD layout scale is accounted for.
        var width = addon->GetScaledWidth(true);
        var height = addon->GetScaledHeight(true);
        if (width <= 0 || height <= 0) return false;

        var barHeight = ImGui.GetFrameHeight();
        var viewport = ImGuiHelpers.MainViewport;

        // Addon X/Y are viewport relative.
        var x = viewport.Pos.X + addon->X;
        var y = viewport.Pos.Y + addon->Y + height;

        // Flip above the loot window when there is no room below it.
        if (y + barHeight > viewport.Pos.Y + viewport.Size.Y)
            y = viewport.Pos.Y + addon->Y - barHeight;

        _position = new Vector2(x, y);
        _size = new Vector2(width, barHeight);
        return true;
    }

    public override void PreDraw()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.SetNextWindowPos(_position, ImGuiCond.Always);
        ImGui.SetNextWindowSize(_size, ImGuiCond.Always);
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(2);
    }

    public override void Draw()
    {
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var buttonSize = new Vector2((_size.X - spacing * 2) / 3f, _size.Y);

        ImGui.PushStyleColor(ImGuiCol.Button, ButtonColor);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, ButtonHoveredColor);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, ButtonActiveColor);

        DrawRollButton("Need All", RollResult.Needed, buttonSize, "Same as /lazy need.");
        ImGui.SameLine();
        DrawRollButton("Greed All", RollResult.Greeded, buttonSize, "Same as /lazy greed.");
        ImGui.SameLine();
        DrawRollButton("Pass All", RollResult.Passed, buttonSize, "Same as /lazy pass.");

        ImGui.PopStyleColor(3);
    }

    private static void DrawRollButton(string label, RollResult result, Vector2 size, string tooltip)
    {
        if (ImGui.Button(label, size))
            LazyLoot.SetRollOption(result);

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);
    }
}
