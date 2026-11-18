// FlowLab - Blueprint.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Numerics;
using FlowLab.Core;
using FlowLab.Geometry.Meshes;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Authoring;

public class Blueprint(string meshId, Mesh mesh)
{
    public readonly string MeshId = meshId;
    public readonly Mesh Mesh = mesh;
    public Vector3 Rotation = Vector3.Zero;
    public Vector3 Scale = Vector3.One;
    public Vector3 Translation = Vector3.Zero;
    public ParticleType ParticleType;
    public float RestDensity = 1;

    /// <summary>
    ///     Scale → rotation → translation, shared by rendering and baking.
    ///     System.Numerics uses the row-vector convention (the matrix nearest
    ///     the vector applies first), so scale must be the leftmost factor and
    ///     translation the rightmost for the mesh to rotate and scale in place.
    /// </summary>
    public Matrix4x4 ComposeMatrix() =>
        Matrix4x4.CreateScale(Scale)
        * Matrix4x4.CreateFromYawPitchRoll(Rotation.X, Rotation.Y, Rotation.Z)
        * Matrix4x4.CreateTranslation(Translation);
}
