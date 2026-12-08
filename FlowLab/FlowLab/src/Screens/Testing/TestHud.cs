// FlowLab - TestHud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Screens.Widgets;
using Microsoft.Xna.Framework;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Testing;

public class TestHud(GameServiceContainer appServices, TestScreen testScreen)
    : UiScreen(appServices, true, true)
{
    private readonly GameServiceContainer _appServices = appServices;
    private TopBarWidget _topBar;

    public override void Initialize()
    {
        _topBar = new TopBarWidget(_appServices, out var bar);
        Root.Add(bar);

        _topBar.AddButton(
            "Close",
            () => _appServices.GetService<ScreenManager>().PopScreenAndAbove(testScreen)
        );
        _topBar.AddButton("Reset", testScreen.Reset);
        _topBar.AddSpacer(20);
    }

    public override void Dispose()
    {
        _topBar.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }
}
