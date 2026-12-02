// FlowLab.Core - SampledSceneReader.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using MonoKit.Game.ArchetypeEcs;
using MonoKit.Game.ArchetypeEcs.Entities;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Core.Scenes;

public class SampledSceneReader(World world)
{
    private readonly List<Entity> _spawned = [];

    public IReadOnlyList<Entity> Spawned => _spawned;

    /// <summary>Destroys every particle spawned by the last read.</summary>
    public void Clear()
    {
        foreach (var entity in _spawned)
            world.DestroyEntity(entity);
        _spawned.Clear();
    }

    /// <summary>Spawns every particle of the scene; returns the total particle count.</summary>
    public int Read(
        SampledScene scene,
        float particleSize,
        Action<List<object>>? configureComponents = null
    )
    {
        Clear();

        var factory = new ParticleFactory(world);
        foreach (var (restDensity, positions) in scene.Fluids)
        foreach (var position in positions)
            Spawn(
                factory,
                position,
                ParticleType.Fluid,
                particleSize,
                restDensity,
                configureComponents
            );

        foreach (var position in scene.StaticBoundaryParticles)
            Spawn(
                factory,
                position,
                ParticleType.StaticBoundary,
                particleSize,
                configureComponents: configureComponents
            );

        return _spawned.Count;
    }

    private void Spawn(
        ParticleFactory factory,
        Vector3 position,
        ParticleType type,
        float particleSize,
        float restDensity = 0,
        Action<List<object>>? configureComponents = null
    )
    {
        var components = factory.GetComponents(type, position, particleSize, restDensity);
        configureComponents?.Invoke(components);
        _spawned.Add(factory.SpawnFromComponents(components));
    }
}
