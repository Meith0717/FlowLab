// FlowLab.Core - SimConfig.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

namespace FlowLab.Core.Configs;

[Serializable]
public class SimConfig(float maxParticleSize)
{
    public float MaxParticleSize { get; } = maxParticleSize;
    public float ScaledParticleDiameter2 { get; } = 0.01f * (maxParticleSize * maxParticleSize);
    public float SpatialHashQueryRadius { get; } = maxParticleSize * 2f;

    public float DeltaT { get; set; } = .005f;
    public float Gravity { get; set; } = 9.81f;
    public Viscosity Viscosity { get; set; } = new();
    public PressureSolver PressureSolver { get; set; } = new();
}

public struct Viscosity()
{
    public float Fluid { get; set; } = 5;
    public float Boundary { get; set; } = 1;
}

public struct PressureSolver()
{
    public float Stiffness { get; set; } = 100000f;
    public int MaxIterations { get; set; } = 100;
    public int MinIterations { get; set; } = 2;
    public double MinDensityError { get; set; } = 0.1f;
}
