// FlowLab - SceneBaker.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using FlowLab.Components;
using FlowLab.Core;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Geometry.Sampling;
using FlowLab.Core.Scenes;
using MonoKit.Game.ArchetypeEcs;
using MonoKit.Game.ArchetypeEcs.Entities;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Scenes;

public class SceneBaker(MeshManager meshManager)
{
    private readonly List<Entity> _bakedEntities = [];

    public void Clear(World world)
    {
        foreach (var entity in _bakedEntities)
            world.DestroyEntity(entity);
        _bakedEntities.Clear();
    }

    public int Bake(World world, SceneData data, float particleSize)
    {
        Clear(world);

        var factory = new ParticleFactory(world);
        var count = 0;

        foreach (var recipe in data.Objects)
        {
            var positions = SampleBlueprint(recipe, particleSize, meshManager);
            foreach (var position in positions)
            {
                var components = factory.GetComponents(
                    recipe.ParticleType,
                    position,
                    particleSize,
                    recipe.RestDensity
                );
                components.Add(new ParticleShaderData(particleSize, 0));
                var entity = factory.SpawnFromComponents(components);
                _bakedEntities.Add(entity);
                count++;
            }
        }

        return count;
    }

    private static Vector3[] SampleBlueprint(
        SceneObject sceneObject,
        float particleSize,
        MeshManager meshManager
    )
    {
        if (!meshManager.TryGet(sceneObject.MeshId, out var mesh))
            return []; // mesh no longer resolvable; nothing to sample

        var sampler = new MeshSampler(particleSize).SetModelAndInitializeSampler(
            mesh,
            particleSize,
            sceneObject.ComposeMatrix()
        );

        return sceneObject.ParticleType switch
        {
            ParticleType.Fluid => sampler.SampleVolume(),
            ParticleType.StaticBoundary => sampler.SampleSurface(),
            ParticleType.DynamicBoundary => sampler.SampleSurface(true),
            _ => throw new ArgumentOutOfRangeException(
                nameof(sceneObject.ParticleType),
                sceneObject.ParticleType,
                null
            ),
        };
    }
}
