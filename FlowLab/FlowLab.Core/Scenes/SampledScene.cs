// FlowLab.Core - SampledScene.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Collections.Generic;
using System.Numerics;

namespace FlowLab.Core.Scenes;

/// <summary>
///     Result of baking a scene: particle positions ready to initialize a simulation.
///     Fluid particles are grouped by their rest density.
/// </summary>
public class SampledScene
{
    public SampledScene(Dictionary<float, Vector3[]> fluids, Vector3[] staticBoundaryParticles)
    {
        Fluids = fluids;
        StaticBoundaryParticles = staticBoundaryParticles;
    }

    public readonly Dictionary<float, Vector3[]> Fluids;

    public readonly Vector3[] StaticBoundaryParticles;
}
