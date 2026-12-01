// FlowLab - SceneEditor.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

#nullable enable
using System;
using System.Numerics;
using FlowLab.Core;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Authoring;

public class SceneEditor(SceneData data)
{
    public enum Axis : byte
    {
        X,
        Y,
        Z,
    }

    public enum TransformationMode : byte
    {
        Translation,
        Rotation,
        Scale,
    }

    private const float MinScale = 0.01f;


    public TransformationMode Mode { get; private set; } = TransformationMode.Translation;
    public int SelectedIndex { get; private set; }

    public MeshRecipe AddBlueprint(string meshId, ParticleType type)
    {
        var meshRecipe = new MeshRecipe(meshId) { ParticleType = type };
        data.AddRecipe(meshRecipe);
        SelectedIndex = data.RecipesCount - 1;
        return meshRecipe;
    }

    public bool TryGetSelected(out MeshRecipe meshRecipe)
    {
        meshRecipe = null;
        if (SelectedIndex < 0 || SelectedIndex >= data.RecipesCount)
            return false;

        meshRecipe = data.Recipes[SelectedIndex];
        return true;
    }

    public void RemoveSelected()
    {
        if (SelectedIndex < 0 || SelectedIndex >= data.RecipesCount)
            return;

        var meshRecipe = data.Recipes[SelectedIndex];
        data.RemoveRecipe(meshRecipe);
        SelectedIndex = Math.Min(SelectedIndex, data.RecipesCount - 1);
    }

    public void NextSelection()
    {
        SelectedIndex++;
        if (SelectedIndex >= data.RecipesCount)
            SelectedIndex = -1;
    }

    public void PrevSelection()
    {
        SelectedIndex--;
        if (SelectedIndex < -1)
            SelectedIndex = data.RecipesCount - 1;
    }

    public void SetMode(TransformationMode mode)
    {
        Mode = mode;
    }

    public void SetTranslation(Vector3 translation)
    {
        if (TryGetSelected(out var blueprint))
            blueprint.Translation = translation;
    }

    public void SetScale(Vector3 scale)
    {
        if (!TryGetSelected(out var blueprint))
            return;
        blueprint.Scale = Vector3.Max(scale, new Vector3(MinScale));
    }

    public void Rotate(Axis axis, float radiansDelta)
    {
        if (radiansDelta == 0 || !TryGetSelected(out var blueprint))
            return;

        var current = ToQuaternion(blueprint.Rotation);
        var deltaAxis = axis switch
        {
            Axis.X => new Vector3(1f, 0f, 0f),
            Axis.Y => new Vector3(0f, 1f, 0f),
            _ => new Vector3(0f, 0f, 1f),
        };
        var composed = Quaternion.CreateFromAxisAngle(deltaAxis, radiansDelta) * current;
        blueprint.Rotation = ToEuler(composed);
    }

    private static Quaternion ToQuaternion(Vector3 rotation)
    {
        return Quaternion.CreateFromYawPitchRoll(rotation.Y, rotation.X, rotation.Z);
    }

    private static Vector3 ToEuler(Quaternion quaternion)
    {
        var pitch = MathF.Asin(
            Math.Clamp(2f * (quaternion.X * quaternion.W - quaternion.Y * quaternion.Z), -1f, 1f)
        );
        var yaw = MathF.Atan2(
            2f * (quaternion.X * quaternion.Z + quaternion.Y * quaternion.W),
            1f - 2f * (quaternion.X * quaternion.X + quaternion.Y * quaternion.Y)
        );
        var roll = MathF.Atan2(
            2f * (quaternion.X * quaternion.Y + quaternion.Z * quaternion.W),
            1f - 2f * (quaternion.X * quaternion.X + quaternion.Z * quaternion.Z)
        );
        return new Vector3(pitch, yaw, roll);
    }

    public void CycleSelectedParticleType()
    {
        if (!TryGetSelected(out var blueprint))
            return;

        var types = Enum.GetValues<ParticleType>();
        blueprint.ParticleType = types[((int)blueprint.ParticleType + 1) % types.Length];
    }

}
