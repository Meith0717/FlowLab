// FlowLab - ScreenConfig.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using Microsoft.Xna.Framework;

namespace FlowLab.Configs;

public static class ScreenConfig
{
    // Layered surfaces, darkest to lightest. Layers stack with depth:
    // 1 = screen backgrounds and chrome, 2 = panels, 3 = cards within panels,
    // 4 = dialogs and other elevated surfaces.
    public static readonly Color PanelLayer1 = new(24, 26, 30);
    public static readonly Color PanelLayer2 = new(36, 39, 44);
    public static readonly Color PanelLayer3 = new(50, 54, 60);
    public static readonly Color PanelLayer4 = new(66, 71, 78);

    // Virtual resolution the UI layout targets; the UI scale divides it.
    public const float UiBaseWidth = 1920f;
    public const float UiBaseHeight = 1080f;

    public const int TopBarHeight = 30;
    public static readonly Color TopBarColor = new(14, 16, 20);
    public static readonly Color TopMenuItemColor = PanelLayer1;
    public static readonly Color TopMenuItemHoverColor = PanelLayer3;
    public static readonly Color TopMenuColor = PanelLayer2;
    public static readonly Color TopMenuEntryColor = PanelLayer3;
    public static readonly Color TopMenuEntryHoverColor = PanelLayer4;
}
