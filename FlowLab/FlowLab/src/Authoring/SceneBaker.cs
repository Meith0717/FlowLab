// FlowLab - SceneBaker.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Collections.Generic;
using FlowLab.Components;
using FlowLab.Core;
using FlowLab.Core.Configs;
using FlowLab.Geometry.Sampling;
using MonoKit.Game.ArchetypeEcs;
using MonoKit.Game.ArchetypeEcs.Entities;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Authoring;

/// <summary>
///     Turns the edited blueprints into simulation entities: samples each
///     blueprint's mesh in world space (boundary and fluid particles) and
///     spawns them via the ParticleFactory. Baking again replaces the previous
///     bake, so the scene can be edited and re-sampled freely.
/// </summary>
public class SceneBaker(World world, SimConfig config)
{
    private readonly List<Entity> _bakedEntities = [];

    public int Bake(IReadOnlyList<Blueprint> blueprints)
    {
        DestroyPreviousBake();

        var factory = new ParticleFactory(world);
        var count = 0;

        foreach (var blueprint in blueprints)
        {
            var positions = SampleBlueprint(blueprint, out var particleSize);
            foreach (var position in positions)
            {
                var entity = factory.Spawn(
                    blueprint.ParticleType,
                    position,
                    particleSize,
                    blueprint.RestDensity
                );
                world.AddComponent(entity, new ParticleShaderData(particleSize, 0));
                _bakedEntities.Add(entity);
                count++;
            }
        }

        return count;
    }

    private Vector3[] SampleBlueprint(Blueprint blueprint, out float particleSize)
    {
        particleSize = config.MaxParticleSize;
        var sampler = new MeshSampler(config).SetModelAndInitializeSampler(
            blueprint.Mesh,
            particleSize,
            blueprint.ComposeMatrix()
        );

        return blueprint.ParticleType switch
        {
            ParticleType.Fluid => sampler.SampleVolume(),
            ParticleType.StaticBoundary => sampler.SampleSurface(),
            ParticleType.DynamicBoundary => sampler.SampleSurface(true),
            _ => throw new System.ArgumentOutOfRangeException(
                nameof(blueprint.ParticleType),
                blueprint.ParticleType,
                null
            ),
        };
    }

    private void DestroyPreviousBake()
    {
        foreach (var entity in _bakedEntities)
            world.DestroyEntity(entity);
        _bakedEntities.Clear();
    }
}
