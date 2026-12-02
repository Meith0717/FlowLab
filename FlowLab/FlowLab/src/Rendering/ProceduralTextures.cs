// FlowLab - ProceduralTextures.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FlowLab.Rendering;

/// <summary>Generates textures on the CPU at load time, e.g. anti-aliased rounded panels.</summary>
public static class ProceduralTextures
{
    // White and premultiplied by coverage: tint at draw time via BackgroundColor.
    public static Texture2D RoundedRect(GraphicsDevice graphics, int width, int height, int radius)
    {
        if (radius <= 0 || radius * 2 > Math.Min(width, height))
            throw new ArgumentOutOfRangeException(nameof(radius));

        var pixels = new Color[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var px = x + 0.5f - width * 0.5f;
                var py = y + 0.5f - height * 0.5f;
                var qx = MathF.Abs(px) - width * 0.5f + radius;
                var qy = MathF.Abs(py) - height * 0.5f + radius;
                var outsideX = MathF.Max(qx, 0);
                var outsideY = MathF.Max(qy, 0);
                var distance =
                    MathF.Min(MathF.Max(qx, qy), 0)
                    + MathF.Sqrt(outsideX * outsideX + outsideY * outsideY)
                    - radius;
                var coverage = Math.Clamp(0.5f - distance, 0f, 1f);
                pixels[y * width + x] = Color.White * coverage;
            }
        }

        var texture = new Texture2D(graphics, width, height);
        texture.SetData(pixels);
        return texture;
    }
}
