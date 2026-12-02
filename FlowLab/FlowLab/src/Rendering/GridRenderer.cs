// FlowLab - GridRenderer.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.Game.Camera;

namespace FlowLab.Rendering;

/// <summary>Renders a reference grid on the XZ plane at y = 0.</summary>
public class GridRenderer : IDisposable
{
    private const float Extent = 200f;
    private const float Spacing = 5f;
    private static readonly Color LineColor = Color.Gray;
    private readonly BasicEffect _effect;

    private readonly GraphicsDevice _graphics;
    private readonly int _lineCount;
    private readonly VertexBuffer _vertexBuffer;

    public GridRenderer(GraphicsDevice graphics)
    {
        _graphics = graphics;

        var vertices = BuildVertices();
        _vertexBuffer = new VertexBuffer(
            graphics,
            typeof(VertexPositionColor),
            vertices.Length,
            BufferUsage.WriteOnly
        );
        _vertexBuffer.SetData(vertices);
        _lineCount = vertices.Length / 2;

        _effect = new BasicEffect(graphics)
        {
            VertexColorEnabled = true,
            LightingEnabled = false,
            FogEnabled = false,
        };
    }

    public void Dispose()
    {
        _vertexBuffer.Dispose();
        _effect.Dispose();
        GC.SuppressFinalize(this);
    }

    private static VertexPositionColor[] BuildVertices()
    {
        var lines = new List<VertexPositionColor>();
        for (var c = -Extent; c <= Extent + Spacing * 0.5f; c += Spacing)
        {
            lines.Add(new VertexPositionColor(new Vector3(-Extent, 0, c), LineColor));
            lines.Add(new VertexPositionColor(new Vector3(Extent, 0, c), LineColor));
            lines.Add(new VertexPositionColor(new Vector3(c, 0, -Extent), LineColor));
            lines.Add(new VertexPositionColor(new Vector3(c, 0, Extent), LineColor));
        }

        return [.. lines];
    }

    public void Draw(Camera3D camera)
    {
        // Recenter the grid under the camera, snapped to the lattice so the
        // lines stay at fixed world positions - the grid appears infinite.
        var snappedX = MathF.Round(camera.Position.X / Spacing) * Spacing;
        var snappedZ = MathF.Round(camera.Position.Z / Spacing) * Spacing;
        _effect.World = Matrix.CreateTranslation(snappedX, 0, snappedZ);
        _effect.View = camera.View;
        _effect.Projection = camera.Projection;

        _graphics.SetVertexBuffer(_vertexBuffer);
        _graphics.RasterizerState = RasterizerState.CullNone;
        _graphics.DepthStencilState = DepthStencilState.Default;
        _graphics.BlendState = BlendState.Opaque;

        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphics.DrawPrimitives(PrimitiveType.LineList, 0, _lineCount);
        }
    }
}
