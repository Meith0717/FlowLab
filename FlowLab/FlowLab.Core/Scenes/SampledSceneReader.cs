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

    public void Clear()
    {
        foreach (var entity in _spawned)
            world.DestroyEntity(entity);
        _spawned.Clear();
    }

    public int Read(
        SampledScene scene,
        float particleSize,
        Action<List<object>>? configureComponents = null
    )
    {
        Clear();

        var factory = new ParticleFactory(world);
        foreach (var position in scene.StaticBoundaryParticles)
            Spawn(
                factory,
                position,
                ParticleType.StaticBoundary,
                particleSize,
                configureComponents: configureComponents
            );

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

        AssertOrder();
        return _spawned.Count;
    }

    private void AssertOrder()
    {
        if (world.EntityCount != _spawned.Count)
            throw new InvalidOperationException(
                $"World holds {world.EntityCount} entities but {_spawned.Count} were spawned here."
            );

        var boundaryColumn = world.GetComponentColumn<Tags.BoundaryTag>();
        var fluidSeen = false;
        foreach (var entity in _spawned)
        {
            var isBoundary = boundaryColumn.Has(entity);
            if (isBoundary && fluidSeen)
                throw new InvalidOperationException(
                    "Spawn order violated: boundary particle after fluid particles."
                );
            fluidSeen |= !isBoundary;
        }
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
