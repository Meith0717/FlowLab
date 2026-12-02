// FlowLab - SceneHost.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Core.Configs;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Scenes;
using FlowLab.Rendering;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.Game.ArchetypeEcs;
using MonoKit.Game.Camera;

namespace FlowLab.Scenes;

public class SceneHost(
    GraphicsDevice graphics,
    World world,
    SimConfig config,
    MeshManager meshManager,
    SceneData data
) : IDisposable
{
    public readonly SimConfig Config = config;
    public readonly SceneData Data = data;
    public readonly SceneBaker SceneBaker = new(meshManager);
    public readonly SceneEditor SceneEditor = new(data);
    private readonly GridRenderer _gridRenderer = new(graphics);
    private readonly SceneGizmo _sceneGizmo = new(graphics, config.MaxParticleSize);
    private readonly SceneRenderer _sceneRenderer = new(graphics, meshManager);

    public void Dispose()
    {
        _gridRenderer.Dispose();
        _sceneRenderer.Dispose();
        _sceneGizmo.Dispose();
        GC.SuppressFinalize(this);
    }

    public int Bake()
    {
        return SceneBaker.Bake(world, Data, Config.MaxParticleSize);
    }

    public void ClearBake()
    {
        SceneBaker.Clear(world);
    }

    public void Update(Camera3D camera)
    {
        _sceneRenderer.Update(Data);
        _sceneGizmo.Update(camera, SceneEditor);
    }

    public void Draw(Camera3D camera)
    {
        _gridRenderer.Draw(camera);
        _sceneGizmo.Draw(camera);
        _sceneRenderer.Draw(camera, Data, SceneEditor);
    }
}
