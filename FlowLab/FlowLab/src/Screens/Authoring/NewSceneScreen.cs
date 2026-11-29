// FlowLab - NewSceneScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using FlowLab.Authoring;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Authoring;

public class NewSceneScreen(GameServiceContainer appServices) : UiScreen(appServices, false, true)
{
    private readonly GameServiceContainer _appServices = appServices;
    private readonly ContentProvider _contentProvider = appServices.GetService<ContentProvider>();
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();

    public override void Initialize()
    {
        // Dim the menu behind the dialog.
        Root.BackgroundColor = new Color(0, 0, 0, 120);

        var font = _contentProvider.Get<SpriteFont>("defaultFont");

        var dialog = new UiContainer
        {
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Width = 520,
            Height = 300,
            BackgroundColor = new Color(50, 50, 75),
        };
        Root.Add(dialog);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = 1,
            RelHeight = 1,
            Gap = .05f,
        };
        dialog.Add(content);

        content.Add(
            new UiText(font, "New Scene")
            {
                LayoutWeight = .22f,
                AlignH = UiAlign.Center,
                AlignV = UiAlign.Center,
                Scale = .3f,
                Color = Color.White,
            }
        );

        var nameEntry = new UiTextEntry(font)
        {
            LayoutWeight = .22f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
            Scale = .15f,
            TextColor = Color.WhiteSmoke,
            Placeholder = "Scene name...",
            Padding = 8,
        };
        content.Add(nameEntry);

        content.Add(new UiContainer { LayoutWeight = 1f }); // spacer pushes the buttons to the bottom

        var buttons = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .24f, Gap = .05f };
        content.Add(buttons);

        var cancelButton = new UiButton(null, font, "Cancel")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        cancelButton.Clicked += _ => _screenManager.PopScreen();
        buttons.Add(cancelButton);

        var startButton = new UiButton(null, font, "Start")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        startButton.Clicked += _ =>
        {
            var name = string.IsNullOrWhiteSpace(nameEntry.Text)
                ? "Untitled Scene"
                : nameEntry.Text.Trim();
            _screenManager.PopScreen();
            _screenManager.AddScreen(new SceneScreen(_appServices, new SceneData(name)));
        };
        buttons.Add(startButton);
    }
}
