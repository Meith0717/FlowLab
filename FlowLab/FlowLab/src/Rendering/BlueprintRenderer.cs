// FlowLab - BlueprintRenderer.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using FlowLab.Authoring;
using FlowLab.Core;
using FlowLab.Geometry.Meshes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.Game.Camera;

namespace FlowLab.Rendering;

/// <summary>
///     Draws the scene under construction: one line-list skeleton per distinct
///     mesh, transformed by its blueprint. The selected blueprint is highlighted.
/// </summary>
public class BlueprintRenderer(GraphicsDevice graphicsDevice) : IDisposable
{
    private readonly Dictionary<Mesh, DrawableMesh> _meshes = [];

    public void AddMesh(Mesh mesh)
    {
        if (_meshes.ContainsKey(mesh))
            return;

        _meshes.Add(mesh, new DrawableMesh(graphicsDevice, mesh));
    }

    public void Draw(SceneEditor editor, Camera3D camera)
    {
        for (var i = 0; i < editor.Blueprints.Count; i++)
        {
            var blueprint = editor.Blueprints[i];
            if (!_meshes.TryGetValue(blueprint.Mesh, out var drawableMesh))
                continue;

            var color = i == editor.SelectedIndex
                ? Color.Red
                : ParticleStyles.ColorOf(blueprint.ParticleType);
            drawableMesh.Draw(camera, blueprint.ComposeMatrix(), color);
        }
    }

    public void Dispose()
    {
        foreach (var drawableMesh in _meshes.Values)
            drawableMesh.Dispose();
        GC.SuppressFinalize(this);
    }
}
