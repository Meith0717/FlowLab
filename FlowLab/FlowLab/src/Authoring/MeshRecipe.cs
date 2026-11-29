// FlowLab - MeshRecipe.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Numerics;
using FlowLab.Core;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Authoring;

public class MeshRecipe(string meshId)
{
    public readonly string MeshId = meshId;

    // Properties
    public ParticleType ParticleType;
    public float RestDensity = 1;

    // Positioning
    public Vector3 Rotation = Vector3.Zero;
    public Vector3 Scale = Vector3.One;
    public Vector3 Translation = Vector3.Zero;

    public Matrix4x4 ComposeMatrix()
    {
        return Matrix4x4.CreateScale(Scale)
            * Matrix4x4.CreateFromYawPitchRoll(Rotation.X, Rotation.Y, Rotation.Z)
            * Matrix4x4.CreateTranslation(Translation);
    }
}
