// FlowLab - SceneEditor.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using System.Numerics;
using FlowLab.Core;
using FlowLab.Geometry.Meshes;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Authoring;

/// <summary>
///     Editing state of the scene under construction: the placed blueprints,
///     the current selection, and the active transformation mode. Pure
///     controller logic - no rendering, no UI, no ECS access. Input layers map
///     their keys and buttons onto the commands exposed here.
/// </summary>
public class SceneEditor
{
    public enum TransformationMode : byte
    {
        Translation,
        Rotation,
        Scale,
    }

    public enum Axis : byte
    {
        X,
        Y,
        Z,
    }

    private static readonly TransformationMode[] Modes = Enum.GetValues<TransformationMode>();

    private const float TranslationStep = 1f;
    private const float RotationStep = 0.1f;
    private const float ScaleStep = 1f;
    private const float MinScale = 0.01f;

    private readonly List<Blueprint> _blueprints = [];
    private int _selectedIndex;
    private TransformationMode _mode = TransformationMode.Translation;

    public TransformationMode Mode => _mode;
    public IReadOnlyList<Blueprint> Blueprints => _blueprints;
    public int SelectedIndex => _selectedIndex;

    /// <summary>Raised after a blueprint was added; lets views register its mesh.</summary>
    public event Action<Blueprint>? BlueprintAdded;

    public Blueprint AddBlueprint(string meshId, Mesh mesh, ParticleType type)
    {
        var blueprint = new Blueprint(meshId, mesh) { ParticleType = type };
        _blueprints.Add(blueprint);
        _selectedIndex = _blueprints.Count - 1;
        BlueprintAdded?.Invoke(blueprint);
        return blueprint;
    }

    public bool TryGetSelected(out Blueprint blueprint)
    {
        blueprint = null;
        if (_selectedIndex < 0 || _selectedIndex >= _blueprints.Count)
            return false;

        blueprint = _blueprints[_selectedIndex];
        return true;
    }

    public void RemoveSelected()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _blueprints.Count)
            return;

        _blueprints.RemoveAt(_selectedIndex);
        _selectedIndex = Math.Min(_selectedIndex, _blueprints.Count - 1);
    }

    public void NextSelection()
    {
        _selectedIndex++;
        if (_selectedIndex >= _blueprints.Count)
            _selectedIndex = -1;
    }

    public void PrevSelection()
    {
        _selectedIndex--;
        if (_selectedIndex < -1)
            _selectedIndex = _blueprints.Count - 1;
    }

    public void SetMode(TransformationMode mode) => _mode = mode;

    /// <summary>Absolute setters for pointer-driven manipulation (gizmo drags).</summary>
    public void SetTranslation(Vector3 translation)
    {
        if (TryGetSelected(out var blueprint))
            blueprint.Translation = translation;
    }

    /// <summary>Sets the uniform scale, clamped to the minimum.</summary>
    public void SetScale(Vector3 scale)
    {
        if (!TryGetSelected(out var blueprint))
            return;
        blueprint.Scale = Vector3.Max(scale, new Vector3(MinScale));
    }

    /// <summary>
    ///     Rotates the selected blueprint around a world axis (right-hand rule),
    ///     composing the delta onto the current orientation via quaternions.
    ///     This keeps gizmo/keyboard rotations correct regardless of the Euler
    ///     angles already present; <see cref="Blueprint.Rotation" /> stays Euler
    ///     (YXZ: yaw, pitch, roll).
    /// </summary>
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

    private static Quaternion ToQuaternion(Vector3 rotation) =>
        Quaternion.CreateFromYawPitchRoll(rotation.Y, rotation.X, rotation.Z);

    private static Vector3 ToEuler(Quaternion quaternion)
    {
        const float half = 0.5f;
        var pitch = MathF.Asin(Math.Clamp(
            2f * (quaternion.X * quaternion.W - quaternion.Y * quaternion.Z),
            -1f,
            1f
        ));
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

    public void CycleTransformationMode()
    {
        _mode = Modes[((int)_mode + 1) % Modes.Length];
    }

    /// <summary>Cycles the ParticleType of the selected blueprint.</summary>
    public void CycleSelectedParticleType()
    {
        if (!TryGetSelected(out var blueprint))
            return;

        var types = Enum.GetValues<ParticleType>();
        blueprint.ParticleType = types[((int)blueprint.ParticleType + 1) % types.Length];
    }

    /// <summary>Applies a signed step on one axis in the active transformation mode.</summary>
    public void Move(Axis axis, int direction)
    {
        if (direction == 0 || !TryGetSelected(out var blueprint))
            return;

        var delta = _mode switch
        {
            TransformationMode.Translation => TranslationStep * direction,
            TransformationMode.Rotation => RotationStep * direction,
            TransformationMode.Scale => ScaleStep * direction,
            _ => 0f,
        };

        switch (_mode)
        {
            case TransformationMode.Translation:
                Select(ref blueprint.Translation, axis) += delta;
                break;
            case TransformationMode.Rotation:
                Rotate(axis, delta);
                break;
            case TransformationMode.Scale:
                Select(ref blueprint.Scale, axis) += delta;
                ClampScale(blueprint);
                break;
        }
    }

    /// <summary>Scales the selected blueprint uniformly on all axes.</summary>
    public void ScaleUniform(int direction)
    {
        if (direction == 0 || !TryGetSelected(out var blueprint))
            return;

        var delta = ScaleStep * direction;
        blueprint.Scale = Vector3.Max(blueprint.Scale + new Vector3(delta), new Vector3(MinScale));
    }

    private static void ClampScale(Blueprint blueprint)
    {
        blueprint.Scale = Vector3.Max(blueprint.Scale, new Vector3(MinScale));
    }

    private static ref float Select(ref Vector3 vector, Axis axis)
    {
        switch (axis)
        {
            case Axis.X:
                return ref vector.X;
            case Axis.Y:
                return ref vector.Y;
            default:
                return ref vector.Z;
        }
    }
}
