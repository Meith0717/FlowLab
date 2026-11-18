// FlowLab - SceneGizmo.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Authoring;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoKit.Game.Camera;

namespace FlowLab.Rendering;

/// <summary>
///     Transform gizmo for the selected blueprint, following the editor's active
///     mode: three translation arrows in Translation mode, three rotation rings
///     (one per world axis) in Rotation mode; Scale mode has no handles yet.
///     Drawn as line segments on top of the scene (depth test off). Interaction
///     reads the mouse directly, like MonoKit's UI elements; camera orbit stays
///     on the right mouse button and key input stays available as the precision
///     tier. Rings drag the matching Euler component with angle snapping.
/// </summary>
public sealed class SceneGizmo : IDisposable
{
    private enum Handle : byte
    {
        None,
        ArrowX,
        ArrowY,
        ArrowZ,
        RingX,
        RingY,
        RingZ,
    }

    private const float ArrowLengthFactor = 0.18f;   // fraction of camera distance
    private const float HoverThresholdPixels = 16f;  // constant pick radius on screen
    private const float RingRadiusFactor = 0.8f;     // relative to arrow length
    private const float HeadLengthFactor = 0.22f;    // relative to arrow length
    private const float SnapStep = MathF.PI / 12f;   // 15 degrees
                                                     // No per-axis sign needed: the ring basis
                                                     // is right-handed and a positive measured
                                                     // sweep matches System.Numerics' Euler
                                                     // components (verified empirically).

    private const int VertexCapacity = 3 * 6 + 3 * 32 * 2; // 3 arrows, 3 rings

    private readonly GraphicsDevice _graphics;
    private readonly DynamicVertexBuffer _vertexBuffer;
    private readonly BasicEffect _effect;
    private readonly VertexPositionColor[] _vertices = new VertexPositionColor[VertexCapacity];

    private SceneEditor _editor;
    private Blueprint _blueprint;
    private bool _hasTarget;
    private SceneEditor.TransformationMode _mode;
    private Handle _hover = Handle.None;
    private Handle _active = Handle.None;
    private bool _wasLeftDown;
    private float _arrowLength;
    private float _ringRadius;
    private Vector3 _center;

    // Drag state; the dragged axis line / ring plane is frozen in world space
    // at grab time, which keeps drags stable (no feedback through the moving
    // object center).
    private Vector3 _grabCenter;
    private System.Numerics.Vector3 _grabTranslation;
    private float _grabAxisT;
    private float _lastRingAngle;
    private float _accumulatedAngle;
    private float _appliedAngle;

    public SceneGizmo(GraphicsDevice graphics)
    {
        _graphics = graphics;
        _vertexBuffer = new DynamicVertexBuffer(
            graphics,
            typeof(VertexPositionColor),
            VertexCapacity,
            BufferUsage.WriteOnly
        );
        _effect = new BasicEffect(graphics)
        {
            LightingEnabled = false,
            VertexColorEnabled = true,
        };
    }

    public void Dispose()
    {
        _vertexBuffer.Dispose();
        _effect.Dispose();
    }

    public void Update(Camera3D camera, SceneEditor editor)
    {
        _editor = editor;
        _hasTarget = editor.TryGetSelected(out _blueprint);

        if (!_hasTarget)
        {
            _hover = Handle.None;
            _active = Handle.None;
            _wasLeftDown = false;
            return;
        }

        if (_active == Handle.None)
            _mode = _editor.Mode;

        _center = ToXna(_blueprint.Translation);
        _arrowLength = ArrowLengthFactor * Vector3.Distance(camera.Position, _center);
        _ringRadius = RingRadiusFactor * _arrowLength;

        var mouse = Mouse.GetState();
        var leftDown = mouse.LeftButton == ButtonState.Pressed;
        var ray = MouseRay.From(camera, _graphics);

        if (_active == Handle.None)
        {
            _hover = PickHandle(ray, camera);
            if (leftDown && !_wasLeftDown && _hover != Handle.None)
            {
                _active = _hover;
                BeginDrag(ray);
            }
        }
        else if (!leftDown)
        {
            _active = Handle.None;
        }
        else
        {
            UpdateDrag(ray);
        }

        _wasLeftDown = leftDown;
    }

    public void Draw(Camera3D camera)
    {
        if (!_hasTarget)
            return;

        var count = BuildVertices();
        if (count == 0)
            return;
        _vertexBuffer.SetData(_vertices, 0, count);

        _effect.World = Matrix.Identity;
        _effect.View = camera.View;
        _effect.Projection = camera.Projection;

        var previousDepth = _graphics.DepthStencilState;
        var previousRasterizer = _graphics.RasterizerState;
        _graphics.DepthStencilState = DepthStencilState.None;
        _graphics.RasterizerState = RasterizerState.CullNone;
        _graphics.SetVertexBuffer(_vertexBuffer);
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphics.DrawPrimitives(PrimitiveType.LineList, 0, count / 2);
        }
        _graphics.DepthStencilState = previousDepth;
        _graphics.RasterizerState = previousRasterizer;
    }

    // ---------------------------------------------------------------- picking

    private Handle PickHandle(Ray ray, Camera3D camera)
    {
        // Constant screen-space target: convert a pixel radius to world units
        // at the gizmo's depth, so handles stay equally clickable at any zoom.
        var distance = Vector3.Distance(camera.Position, _center);
        var focalPixels = 0.5f * _graphics.Viewport.Height / MathF.Tan(camera.Fov * 0.5f);
        var threshold = HoverThresholdPixels * distance / focalPixels;

        var best = Handle.None;
        var bestDistance = threshold;

        if (_mode == SceneEditor.TransformationMode.Translation)
        {
            best = TryArrow(ray, Handle.ArrowX, Vector3.UnitX, best, ref bestDistance);
            best = TryArrow(ray, Handle.ArrowY, Vector3.UnitY, best, ref bestDistance);
            best = TryArrow(ray, Handle.ArrowZ, Vector3.UnitZ, best, ref bestDistance);
        }
        else if (_mode == SceneEditor.TransformationMode.Rotation)
        {
            best = TryRing(ray, Handle.RingX, best, ref bestDistance);
            best = TryRing(ray, Handle.RingY, best, ref bestDistance);
            best = TryRing(ray, Handle.RingZ, best, ref bestDistance);
        }

        return best;
    }

    /// <summary>
    ///     Ring picking: distance from the cursor ray to sampled points on the
    ///     circle, stable independent of the view angle (unlike a plane radial
    ///     test).
    /// </summary>
    private Handle TryRing(
        Ray ray,
        Handle handle,
        Handle currentBest,
        ref float bestDistance
    )
    {
        var axis = AxisVector(HandleAxis(handle));
        var (base1, base2) = RingBasis(axis);
        const int samples = 32;
        for (var i = 0; i < samples; i++)
        {
            var angle = 2 * MathF.PI * i / samples;
            var point = _center + _ringRadius * (MathF.Cos(angle) * base1 + MathF.Sin(angle) * base2);
            var sampleDistance = RayPointDistance(ray, point);
            if (sampleDistance >= bestDistance)
                continue;

            bestDistance = sampleDistance;
            currentBest = handle;
        }
        return currentBest;
    }

    /// <summary>
    ///     Perpendicular distance from the cursor ray to the closest point on
    ///     the arrow's segment [center, center + length * axis]. The closest-point
    ///     parameter is clamped to the segment, and a near-parallel view (looking
    ///     straight down the arrow) falls back to the segment origin, where the
    ///     orthogonal-views math degenerates.
    /// </summary>
    private float DistanceToArrow(Ray ray, Vector3 axis)
    {
        if (!ClosestRayLine(ray, _center, axis, out var lineT))
            lineT = 0;

        lineT = Math.Clamp(lineT, 0, _arrowLength);
        return RayPointDistance(ray, _center + axis * lineT);
    }

    private Handle TryArrow(
        Ray ray,
        Handle handle,
        Vector3 axis,
        Handle currentBest,
        ref float bestDistance
    )
    {
        var distance = DistanceToArrow(ray, axis);
        if (distance >= bestDistance)
            return currentBest;

        bestDistance = distance;
        return handle;
    }

    /// <summary>Distance from the ray to a point; points behind the ray origin use euclidean distance.</summary>
    private static float RayPointDistance(Ray ray, Vector3 point)
    {
        var offset = point - ray.Position;
        var along = Vector3.Dot(offset, ray.Direction);
        return along > 0
            ? Vector3.Distance(offset - along * ray.Direction, Vector3.Zero)
            : offset.Length();
    }

    /// <summary>
    ///     Closest-point parameter of the (infinite) handle axis relative to the
    ///     cursor ray; false when the two are nearly parallel (degenerate math).
    /// </summary>
    private static bool ClosestRayLine(
        Ray ray,
        Vector3 lineOrigin,
        Vector3 lineDirection,
        out float lineT
    )
    {
        var w0 = lineOrigin - ray.Position;
        var b = Vector3.Dot(ray.Direction, lineDirection);
        var denominator = 1f - b * b;
        if (MathF.Abs(denominator) < 1e-4f)
        {
            lineT = 0;
            return false;
        }

        var d = Vector3.Dot(ray.Direction, w0);
        var e = Vector3.Dot(lineDirection, w0);
        lineT = (b * d - e) / denominator;
        return true;
    }

    /// <summary>
    ///     Angle of the cursor around the ring plane through the center, whose
    ///     normal is <paramref name="axis" />; null when the ray misses the plane
    ///     or points too close to the center for a stable angle. Basis vectors
    ///     form a right-handed frame, so a positive angle is a right-hand-rule
    ///     rotation around the axis.
    /// </summary>
    private float? RingAngle(Ray ray, Vector3 axis)
    {
        var denominator = Vector3.Dot(ray.Direction, axis);
        if (MathF.Abs(denominator) < 1e-6f)
            return null;

        var t = Vector3.Dot(_center - ray.Position, axis) / denominator;
        if (t <= 0)
            return null;

        var offset = ray.Position + t * ray.Direction - _center;
        if (offset.Length() < _ringRadius * 0.25f)
            return null;

        var (base1, base2) = RingBasis(axis);
        return MathF.Atan2(Vector3.Dot(offset, base2), Vector3.Dot(offset, base1));
    }

    /// <summary>
    ///     Right-handed in-plane basis of the circle with the given normal, so
    ///     sweeping from base1 to base2 rotates positively around the axis.
    /// </summary>
    private static (Vector3 Base1, Vector3 Base2) RingBasis(Vector3 axis)
    {
        var helper = MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var base1 = Vector3.Normalize(Vector3.Cross(axis, helper));
        var base2 = Vector3.Cross(axis, base1);
        return (base1, base2);
    }

    // ------------------------------------------------------------------- drag

    private void BeginDrag(Ray ray)
    {
        if (IsRing(_active))
        {
            _accumulatedAngle = 0;
            _appliedAngle = 0;
            _lastRingAngle = RingAngle(ray, AxisVector(HandleAxis(_active))) ?? 0;
            return;
        }

        _grabCenter = _center;
        _grabTranslation = _blueprint.Translation;
        if (ClosestRayLine(ray, _grabCenter, AxisVector(HandleAxis(_active)), out var lineT))
            _grabAxisT = lineT;
    }

    private void UpdateDrag(Ray ray)
    {
        if (IsRing(_active))
        {
            if (RingAngle(ray, AxisVector(HandleAxis(_active))) is { } angle)
            {
                _accumulatedAngle += NormalizeAngle(angle - _lastRingAngle);
                _lastRingAngle = angle;

                // Snap the accumulated angle and feed only the newly snapped
                // increment to the editor (world-axis rotation composition).
                var target = Snap(_accumulatedAngle);
                var frameDelta = target - _appliedAngle;
                _appliedAngle = target;
                _editor.Rotate(HandleAxis(_active), frameDelta);
            }
            return;
        }

        var axisDirection = AxisVector(HandleAxis(_active));
        if (ClosestRayLine(ray, _grabCenter, axisDirection, out var lineT))
            _editor.SetTranslation(
                _grabTranslation + ToSystem((lineT - _grabAxisT) * axisDirection)
            );
    }

    // ----------------------------------------------------------------- visual

    private int BuildVertices()
    {
        var cursor = 0;
        switch (_mode)
        {
            case SceneEditor.TransformationMode.Translation:
                cursor = AddArrow(cursor, Handle.ArrowX, Vector3.UnitX);
                cursor = AddArrow(cursor, Handle.ArrowY, Vector3.UnitY);
                cursor = AddArrow(cursor, Handle.ArrowZ, Vector3.UnitZ);
                break;

            case SceneEditor.TransformationMode.Rotation:
                cursor = AddRing(cursor, Handle.RingX, Vector3.UnitX);
                cursor = AddRing(cursor, Handle.RingY, Vector3.UnitY);
                cursor = AddRing(cursor, Handle.RingZ, Vector3.UnitZ);
                break;
        }
        return cursor;
    }

    private int AddArrow(int cursor, Handle handle, Vector3 axis)
    {
        var color = HandleColor(handle);
        var tip = _center + axis * _arrowLength;
        cursor = AddLine(cursor, _center, tip, color);

        var headLength = HeadLengthFactor * _arrowLength;
        var reference = MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var side = Vector3.Normalize(Vector3.Cross(axis, reference));
        var headBase = _center + axis * (_arrowLength - headLength);
        cursor = AddLine(cursor, tip, headBase + side * headLength, color);
        cursor = AddLine(cursor, tip, headBase - side * headLength, color);
        return cursor;
    }

    private int AddRing(int cursor, Handle handle, Vector3 axis)
    {
        var color = HandleColor(handle);
        var (base1, base2) = RingBasis(axis);
        const int segments = 32;
        for (var i = 0; i < segments; i++)
        {
            var a0 = 2 * MathF.PI * i / segments;
            var a1 = 2 * MathF.PI * (i + 1) / segments;
            cursor = AddLine(
                cursor,
                _center + _ringRadius * (MathF.Cos(a0) * base1 + MathF.Sin(a0) * base2),
                _center + _ringRadius * (MathF.Cos(a1) * base1 + MathF.Sin(a1) * base2),
                color
            );
        }
        return cursor;
    }

    private int AddLine(int cursor, Vector3 from, Vector3 to, Color color)
    {
        _vertices[cursor++] = new VertexPositionColor(from, color);
        _vertices[cursor++] = new VertexPositionColor(to, color);
        return cursor;
    }

    private Color HandleColor(Handle handle)
    {
        var baseColor = handle switch
        {
            Handle.ArrowX or Handle.RingX => new Color(235, 80, 80),
            Handle.ArrowY or Handle.RingY => new Color(100, 210, 100),
            Handle.ArrowZ or Handle.RingZ => new Color(90, 140, 240),
            _ => Color.White,
        };

        if (handle == _active)
            return Color.White;
        if (handle == _hover)
            return Color.Lerp(baseColor, Color.White, 0.5f);
        return baseColor;
    }

    // ------------------------------------------------------------------ utils

    private static bool IsRing(Handle handle) =>
        handle is Handle.RingX or Handle.RingY or Handle.RingZ;

    private static SceneEditor.Axis HandleAxis(Handle handle) =>
        handle switch
        {
            Handle.ArrowX => SceneEditor.Axis.X,
            Handle.ArrowY => SceneEditor.Axis.Y,
            Handle.RingX => SceneEditor.Axis.Y, // red and green rings swapped per user testing
            Handle.RingY => SceneEditor.Axis.X,
            _ => SceneEditor.Axis.Z,
        };

    private static Vector3 AxisVector(SceneEditor.Axis axis) =>
        axis switch
        {
            SceneEditor.Axis.X => Vector3.UnitX,
            SceneEditor.Axis.Y => Vector3.UnitY,
            _ => Vector3.UnitZ,
        };

    private static float Snap(float angle) => MathF.Round(angle / SnapStep) * SnapStep;

    private static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI)
            angle -= 2 * MathF.PI;
        while (angle < -MathF.PI)
            angle += 2 * MathF.PI;
        return angle;
    }

    private static Vector3 ToXna(System.Numerics.Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static System.Numerics.Vector3 ToSystem(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
