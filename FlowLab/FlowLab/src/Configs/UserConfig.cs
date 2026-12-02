// FlowLab - UserConfig.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using MonoKit.App.Display;

namespace FlowLab.Configs;

public class UserConfig
{
    public const int FormatVersion = 1;

    public int Version { get; set; } = FormatVersion;
    public WindowMode WindowMode { get; set; } = WindowMode.Windowed;
    public int FpsCap { get; set; } = 60;
    public float UiScale { get; set; } = 1f;
}
