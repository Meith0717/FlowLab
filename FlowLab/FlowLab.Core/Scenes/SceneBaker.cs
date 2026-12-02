// FlowLab.Core - SceneBaker.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Geometry.Sampling;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Core.Scenes;

public class SceneBaker(MeshManager meshManager)
{
    public SampledScene Bake(SceneData data, float particleSize)
    {
        var fluids = new Dictionary<float, List<Vector3>>();
        var staticBoundary = new List<Vector3>();

        foreach (var sceneObject in data.Objects)
        {
            if (!meshManager.TryGet(sceneObject.MeshId, out var mesh))
                continue;

            var sampled = SampleObject(sceneObject, mesh, particleSize);
            switch (sceneObject.ParticleType)
            {
                case ParticleType.Fluid:
                    if (!fluids.TryGetValue(sceneObject.RestDensity, out var bucket))
                        fluids[sceneObject.RestDensity] = bucket = [];
                    bucket.AddRange(sampled);
                    break;
                case ParticleType.StaticBoundary:
                    staticBoundary.AddRange(sampled);
                    break;
                case ParticleType.DynamicBoundary:
                    break;
                default:
                    throw new NotImplementedException();
            }
        }

        return new SampledScene(
            fluids.ToDictionary(bucket => bucket.Key, bucket => bucket.Value.ToArray()),
            [.. staticBoundary]
        );
    }

    private static Vector3[] SampleObject(SceneObject sceneObject, Mesh mesh, float particleSize)
    {
        var sampler = new MeshSampler(particleSize).SetModelAndInitializeSampler(
            mesh,
            particleSize,
            sceneObject.ComposeMatrix()
        );

        return sceneObject.ParticleType switch
        {
            ParticleType.Fluid => sampler.SampleVolume(),
            ParticleType.StaticBoundary => sampler.SampleSurface(),
            ParticleType.DynamicBoundary => [],
            _ => throw new NotSupportedException(
                $"Particle type '{sceneObject.ParticleType}' is not supported yet"
            ),
        };
    }
}
