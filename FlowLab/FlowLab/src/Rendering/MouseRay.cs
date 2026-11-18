// FlowLab - MouseRay.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoKit.Game.Camera;

namespace FlowLab.Rendering;

/// <summary>Builds a world-space picking ray under the current cursor position.</summary>
public static class MouseRay
{
    public static Ray From(Camera3D camera, GraphicsDevice graphics)
    {
        var screen = Mouse.GetState().Position.ToVector2();
        var viewport = graphics.Viewport;
        var near = viewport.Unproject(
            new Vector3(screen, 0f),
            camera.Projection,
            camera.View,
            Matrix.Identity
        );
        var far = viewport.Unproject(
            new Vector3(screen, 1f),
            camera.Projection,
            camera.View,
            Matrix.Identity
        );
        return new Ray(near, Vector3.Normalize(far - near));
    }
}
