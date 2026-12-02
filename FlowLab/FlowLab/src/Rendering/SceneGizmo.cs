// FlowLab - SceneGizmo.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Core.Scenes;
using FlowLab.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoKit.Game.Camera;

namespace FlowLab.Rendering;

/// <summary>
///     Transform gizmo for the selected blueprint, driven by the editor's mode.
///     Camera-facing ribbons instead of lines (GPU line width not portable); drawn without depth test.
/// </summary>
public sealed class SceneGizmo : IDisposable
{
    private const float ArrowLengthFactor = 0.18f;
    private const float HoverThresholdPixels = 16f; // constant pick radius on screen
    private const float RingRadiusFactor = 0.8f;
    private const float HeadLengthFactor = 0.45f;
    private const float HeadRadiusFactor = 0.06f;
    private const float CubeSizeFactor = 0.2f;
    private const float ScaleDragDamping = 0.15f; // near-center sensitivity floor
    private const float CenterPickMultiplier = 1.6f;
    private const float MinScaleFactor = 0.05f;
    private const float ShaftThicknessPx = 3f;
    private const float ActiveThicknessMultiplier = 1.7f;
    private const int ConeSides = 6;
    private const int RingSegments = 48;
    private const float SnapStep = MathF.PI / 12f; // 15 degrees

    // Positive ring sweep matches System.Numerics' Euler components (verified empirically).

    // Max over modes; the rings dominate.
    private const int VertexCapacity = 3 * (6 + ConeSides * 3) + 3 * RingSegments * 6 + 12 * 6;

    // --------------------------------------------------------------------- gpu

    private readonly BasicEffect _effect;
    private readonly GraphicsDevice _graphics;

    // ------------------------------------------------------------------ config

    private readonly float _snapSize;
    private readonly DynamicVertexBuffer _vertexBuffer;
    private readonly VertexPositionColor[] _vertices = new VertexPositionColor[VertexCapacity];
    private float _accumulatedAngle;

    // ------------------------------------------------------------ frame state

    private Handle _active = Handle.None;
    private float _appliedAngle;
    private float _arrowLength;
    private float _cameraDistance;
    private Vector3 _center;
    private SceneEditor _editor;
    private float _focalPixels = 1;

    // -------------------------------------------------------------- drag state

    // Drag anchors freeze in world space at grab time; no feedback through the moving center.
    private float _grabAxisT;
    private Vector3 _grabCenter;
    private float _grabRadialDistance;
    private System.Numerics.Vector3 _grabScale;
    private System.Numerics.Vector3 _grabTranslation;
    private bool _hasTarget;
    private Handle _hover = Handle.None;
    private float _lastRingAngle;
    private SceneEditor.TransformationMode _mode;
    private float _ringRadius;
    private Vector3 _scalePlaneNormal;
    private SceneObject _sceneObject;
    private bool _wasLeftDown;

    public SceneGizmo(GraphicsDevice graphics, float snapSize)
    {
        _graphics = graphics;
        _snapSize = snapSize;
        _vertexBuffer = new DynamicVertexBuffer(
            graphics,
            typeof(VertexPositionColor),
            VertexCapacity,
            BufferUsage.WriteOnly
        );
        _effect = new BasicEffect(graphics) { LightingEnabled = false, VertexColorEnabled = true };
    }

    public void Dispose()
    {
        _vertexBuffer.Dispose();
        _effect.Dispose();
    }

    public void Update(Camera3D camera, SceneEditor editor)
    {
        _editor = editor;
        _hasTarget = editor.TryGetSelected(out _sceneObject);

        if (!_hasTarget)
        {
            _hover = Handle.None;
            _active = Handle.None;
            _wasLeftDown = false;
            return;
        }

        if (_active == Handle.None)
            _mode = _editor.Mode;

        _center = ToXna(_sceneObject.Translation);
        _cameraDistance = Vector3.Distance(camera.Position, _center);
        _arrowLength = ArrowLengthFactor * _cameraDistance;
        _ringRadius = RingRadiusFactor * _arrowLength;
        _focalPixels = 0.5f * _graphics.Viewport.Height / MathF.Tan(camera.Fov * 0.5f);

        var mouse = Mouse.GetState();
        var leftDown = mouse.LeftButton == ButtonState.Pressed;
        var ray = MouseRay.From(camera, _graphics);

        if (_active == Handle.None)
        {
            _hover = PickHandle(ray);
            if (leftDown && !_wasLeftDown && _hover != Handle.None)
            {
                _active = _hover;
                BeginDrag(ray, camera);
            }
        }
        else if (!leftDown)
        {
            _active = Handle.None;
        }
        else
        {
            UpdateDrag(ray, camera);
        }

        _wasLeftDown = leftDown;
    }

    public void Draw(Camera3D camera)
    {
        if (!_hasTarget)
            return;

        var count = BuildVertices(camera);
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
            _graphics.DrawPrimitives(PrimitiveType.TriangleList, 0, count / 3);
        }

        _graphics.DepthStencilState = previousDepth;
        _graphics.RasterizerState = previousRasterizer;
    }

    // ---------------------------------------------------------------- picking

    private Handle PickHandle(Ray ray)
    {
        var threshold = HoverThresholdPixels * _cameraDistance / _focalPixels;

        var best = Handle.None;
        var bestDistance = threshold;

        if (_mode == SceneEditor.TransformationMode.Translation)
        {
            best = TryAxisHandle(ray, Handle.ArrowX, Vector3.UnitX, best, ref bestDistance);
            best = TryAxisHandle(ray, Handle.ArrowY, Vector3.UnitY, best, ref bestDistance);
            best = TryAxisHandle(ray, Handle.ArrowZ, Vector3.UnitZ, best, ref bestDistance);
        }
        else if (_mode == SceneEditor.TransformationMode.Rotation)
        {
            best = TryRing(ray, Handle.RingX, best, ref bestDistance);
            best = TryRing(ray, Handle.RingY, best, ref bestDistance);
            best = TryRing(ray, Handle.RingZ, best, ref bestDistance);
        }
        else if (_mode == SceneEditor.TransformationMode.Scale)
        {
            var centerDistance = RayPointDistance(ray, _center);
            if (centerDistance < threshold * CenterPickMultiplier)
                return Handle.CenterScale;

            best = TryAxisHandle(ray, Handle.ScaleX, Vector3.UnitX, best, ref bestDistance);
            best = TryAxisHandle(ray, Handle.ScaleY, Vector3.UnitY, best, ref bestDistance);
            best = TryAxisHandle(ray, Handle.ScaleZ, Vector3.UnitZ, best, ref bestDistance);
        }

        return best;
    }

    private Handle TryRing(Ray ray, Handle handle, Handle currentBest, ref float bestDistance)
    {
        var axis = AxisVector(HandleAxis(handle));
        var (base1, base2) = RingBasis(axis);
        for (var i = 0; i < RingSegments; i++)
        {
            var angle = 2 * MathF.PI * i / RingSegments;
            var point =
                _center + _ringRadius * (MathF.Cos(angle) * base1 + MathF.Sin(angle) * base2);
            var sampleDistance = RayPointDistance(ray, point);
            if (sampleDistance >= bestDistance)
                continue;

            bestDistance = sampleDistance;
            currentBest = handle;
        }

        return currentBest;
    }

    private float DistanceToAxisSegment(Ray ray, Vector3 axis)
    {
        if (!ClosestRayLine(ray, _center, axis, out var lineT))
            lineT = 0;

        lineT = Math.Clamp(lineT, 0, _arrowLength);
        return RayPointDistance(ray, _center + axis * lineT);
    }

    private Handle TryAxisHandle(
        Ray ray,
        Handle handle,
        Vector3 axis,
        Handle currentBest,
        ref float bestDistance
    )
    {
        var distance = DistanceToAxisSegment(ray, axis);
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

    /// <summary>Cursor angle around the ring; null when unstable. Positive = right-hand rule around the axis.</summary>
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

    private static (Vector3 Base1, Vector3 Base2) RingBasis(Vector3 axis)
    {
        var helper = MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var base1 = Vector3.Normalize(Vector3.Cross(axis, helper));
        var base2 = Vector3.Cross(axis, base1);
        return (base1, base2);
    }

    // ------------------------------------------------------------------- drag

    private void BeginDrag(Ray ray, Camera3D camera)
    {
        if (IsRing(_active))
        {
            _accumulatedAngle = 0;
            _appliedAngle = 0;
            _lastRingAngle = RingAngle(ray, AxisVector(HandleAxis(_active))) ?? 0;
            return;
        }

        if (_active == Handle.CenterScale)
        {
            _grabCenter = _center;
            _grabScale = _sceneObject.Scale;
            _scalePlaneNormal = Vector3.Normalize(_center - camera.Position);
            var grabPoint = RayPlaneHit(ray, _grabCenter, _scalePlaneNormal) ?? _center;
            _grabRadialDistance = Vector3.Distance(grabPoint, _grabCenter);
            return;
        }

        _grabCenter = _center;
        if (IsScaleAxis(_active))
        {
            _grabScale = _sceneObject.Scale;
            if (ClosestRayLine(ray, _grabCenter, AxisVector(HandleAxis(_active)), out var axisT))
                _grabAxisT = axisT;
            return;
        }

        _grabTranslation = _sceneObject.Translation;
        if (ClosestRayLine(ray, _grabCenter, AxisVector(HandleAxis(_active)), out var lineT))
            _grabAxisT = lineT;
    }

    private float ScaleFactor(float dragDistance, float grabDistance)
    {
        return MathF.Max(
            dragDistance / MathF.Max(grabDistance, ScaleDragDamping * _arrowLength),
            MinScaleFactor
        );
    }

    private void UpdateDrag(Ray ray, Camera3D camera)
    {
        if (IsRing(_active))
        {
            if (RingAngle(ray, AxisVector(HandleAxis(_active))) is { } angle)
            {
                _accumulatedAngle += NormalizeAngle(angle - _lastRingAngle);
                _lastRingAngle = angle;

                // Feed only the newly snapped increment: the editor composes world-axis rotations.
                var target = Snap(_accumulatedAngle);
                var frameDelta = target - _appliedAngle;
                _appliedAngle = target;
                _editor.Rotate(HandleAxis(_active), frameDelta);
            }

            return;
        }

        if (_active == Handle.CenterScale)
        {
            if (RayPlaneHit(ray, _grabCenter, _scalePlaneNormal) is { } point)
            {
                var radial = Vector3.Distance(point, _grabCenter);
                _editor.SetScale(
                    SnapScale(ToSystem(_grabScale) * ScaleFactor(radial, _grabRadialDistance))
                );
            }

            return;
        }

        if (IsScaleAxis(_active))
        {
            var axis = AxisVector(HandleAxis(_active));
            if (ClosestRayLine(ray, _grabCenter, axis, out var axisT))
            {
                var factor = ScaleFactor(MathF.Abs(axisT), MathF.Abs(_grabAxisT));

                var grab = ToXna(_grabScale);
                var mask = HandleAxis(_active) switch
                {
                    SceneEditor.Axis.X => Vector3.UnitX,
                    SceneEditor.Axis.Y => Vector3.UnitY,
                    _ => Vector3.UnitZ,
                };
                _editor.SetScale(
                    SnapScale(ToSystem(grab * mask * factor + grab * (Vector3.One - mask)))
                );
            }

            return;
        }

        var axisDirection = AxisVector(HandleAxis(_active));
        if (ClosestRayLine(ray, _grabCenter, axisDirection, out var lineT))
        {
            var translation = _grabTranslation + ToSystem((lineT - _grabAxisT) * axisDirection);
            _editor.SetTranslation(SnapToParticleGrid(translation));
        }
    }

    private System.Numerics.Vector3 SnapToParticleGrid(System.Numerics.Vector3 translation)
    {
        if (_snapSize <= 0)
            return translation;

        return new System.Numerics.Vector3(
            MathF.Round(translation.X / _snapSize) * _snapSize,
            MathF.Round(translation.Y / _snapSize) * _snapSize,
            MathF.Round(translation.Z / _snapSize) * _snapSize
        );
    }

    private System.Numerics.Vector3 SnapScale(System.Numerics.Vector3 scale)
    {
        var snapped = SnapToParticleGrid(scale);
        if (_snapSize <= 0)
            return snapped;

        if (MathF.Abs(snapped.X) < _snapSize)
            snapped.X = snapped.X < 0 ? -_snapSize : _snapSize;
        if (MathF.Abs(snapped.Y) < _snapSize)
            snapped.Y = snapped.Y < 0 ? -_snapSize : _snapSize;
        if (MathF.Abs(snapped.Z) < _snapSize)
            snapped.Z = snapped.Z < 0 ? -_snapSize : _snapSize;
        return snapped;
    }

    private static Vector3? RayPlaneHit(Ray ray, Vector3 planePoint, Vector3 planeNormal)
    {
        var denominator = Vector3.Dot(ray.Direction, planeNormal);
        if (MathF.Abs(denominator) < 1e-6f)
            return null;

        var t = Vector3.Dot(planePoint - ray.Position, planeNormal) / denominator;
        return t > 0 ? ray.Position + t * ray.Direction : null;
    }

    // ----------------------------------------------------------------- visual

    private int BuildVertices(Camera3D camera)
    {
        var cursor = 0;
        switch (_mode)
        {
            case SceneEditor.TransformationMode.Translation:
                cursor = AddArrow(cursor, Handle.ArrowX, Vector3.UnitX, camera);
                cursor = AddArrow(cursor, Handle.ArrowY, Vector3.UnitY, camera);
                cursor = AddArrow(cursor, Handle.ArrowZ, Vector3.UnitZ, camera);
                break;

            case SceneEditor.TransformationMode.Rotation:
                cursor = AddRing(cursor, Handle.RingX, Vector3.UnitX, camera);
                cursor = AddRing(cursor, Handle.RingY, Vector3.UnitY, camera);
                cursor = AddRing(cursor, Handle.RingZ, Vector3.UnitZ, camera);
                break;

            case SceneEditor.TransformationMode.Scale:
                cursor = AddScaleArm(cursor, Handle.ScaleX, Vector3.UnitX, camera);
                cursor = AddScaleArm(cursor, Handle.ScaleY, Vector3.UnitY, camera);
                cursor = AddScaleArm(cursor, Handle.ScaleZ, Vector3.UnitZ, camera);
                cursor = AddScaleCube(cursor, camera);
                break;
        }

        return cursor;
    }

    private int AddScaleArm(int cursor, Handle handle, Vector3 axis, Camera3D camera)
    {
        var color = HandleColor(handle);
        var thicknessPx = HandleThickness(handle);
        var tip = _center + axis * _arrowLength;

        cursor = AddRibbon(cursor, _center, tip, camera, color, thicknessPx);

        var reference = MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var perp1 = Vector3.Normalize(Vector3.Cross(axis, reference));
        var perp2 = Vector3.Cross(axis, perp1);
        var s = CubeSizeFactor * _arrowLength * 0.5f;

        var corner0 = tip + (perp1 + perp2) * s;
        var corner1 = tip + (perp1 - perp2) * s;
        var corner2 = tip + (-perp1 - perp2) * s;
        var corner3 = tip + (-perp1 + perp2) * s;
        cursor = AddRibbon(cursor, corner0, corner1, camera, color, thicknessPx);
        cursor = AddRibbon(cursor, corner1, corner2, camera, color, thicknessPx);
        cursor = AddRibbon(cursor, corner2, corner3, camera, color, thicknessPx);
        cursor = AddRibbon(cursor, corner3, corner0, camera, color, thicknessPx);
        return cursor;
    }

    private int AddScaleCube(int cursor, Camera3D camera)
    {
        var color = HandleColor(Handle.CenterScale);
        var thicknessPx = HandleThickness(Handle.CenterScale);
        var s = CubeSizeFactor * _arrowLength;

        var corners = new Vector3[8];
        for (var i = 0; i < 8; i++)
            corners[i] =
                _center
                + new Vector3((i & 1) == 0 ? -s : s, (i & 2) == 0 ? -s : s, (i & 4) == 0 ? -s : s);

        // j > i visits each of the 12 edges exactly once.
        for (var i = 0; i < 8; i++)
        for (var bit = 1; bit <= 4; bit <<= 1)
        {
            var j = i ^ bit;
            if (j > i)
                cursor = AddRibbon(cursor, corners[i], corners[j], camera, color, thicknessPx);
        }

        return cursor;
    }

    private int AddArrow(int cursor, Handle handle, Vector3 axis, Camera3D camera)
    {
        var color = HandleColor(handle);
        var thicknessPx = HandleThickness(handle);

        var headLength = HeadLengthFactor * _arrowLength;
        var headRadius = HeadRadiusFactor * _arrowLength;
        var tip = _center + axis * _arrowLength;
        var headBase = tip - axis * headLength;

        var reference = MathF.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        var perp1 = Vector3.Normalize(Vector3.Cross(axis, reference));
        var perp2 = Vector3.Cross(axis, perp1);

        for (var i = 0; i < ConeSides; i++)
        {
            var a0 = 2 * MathF.PI * i / ConeSides;
            var a1 = 2 * MathF.PI * (i + 1) / ConeSides;
            var base0 = headBase + headRadius * (MathF.Cos(a0) * perp1 + MathF.Sin(a0) * perp2);
            var base1 = headBase + headRadius * (MathF.Cos(a1) * perp1 + MathF.Sin(a1) * perp2);
            cursor = AddTriangle(cursor, tip, base0, base1, color);
        }

        cursor = AddRibbon(cursor, _center, headBase, camera, color, thicknessPx);
        return cursor;
    }

    private int AddRing(int cursor, Handle handle, Vector3 axis, Camera3D camera)
    {
        var color = HandleColor(handle);
        var thicknessPx = HandleThickness(handle);
        var (base1, base2) = RingBasis(axis);

        for (var i = 0; i < RingSegments; i++)
        {
            var a0 = 2 * MathF.PI * i / RingSegments;
            var a1 = 2 * MathF.PI * (i + 1) / RingSegments;
            var p0 = _center + _ringRadius * (MathF.Cos(a0) * base1 + MathF.Sin(a0) * base2);
            var p1 = _center + _ringRadius * (MathF.Cos(a1) * base1 + MathF.Sin(a1) * base2);
            cursor = AddRibbon(cursor, p0, p1, camera, color, thicknessPx, true);
        }

        return cursor;
    }

    /// <summary>Camera-facing quad around the segment; extendBoth seams joined segments.</summary>
    private int AddRibbon(
        int cursor,
        Vector3 from,
        Vector3 to,
        Camera3D camera,
        Color color,
        float thicknessPx,
        bool extendBoth = false
    )
    {
        var direction = to - from;
        var length = direction.Length();
        if (length < 1e-6f)
            return cursor;

        direction /= length;
        var mid = (from + to) * 0.5f;
        var midDistance = Vector3.Distance(camera.Position, mid);
        var halfWidth = 0.5f * midDistance * thicknessPx / _focalPixels;

        var side = Vector3.Cross(direction, mid - camera.Position);
        var sideLength = side.Length();
        side = sideLength > 1e-6f ? side / sideLength : Perpendicular(direction);
        side *= halfWidth;

        if (extendBoth)
        {
            from -= direction * halfWidth;
            to += direction * halfWidth;
        }

        cursor = AddTriangle(cursor, from - side, from + side, to + side, color);
        cursor = AddTriangle(cursor, from - side, to + side, to - side, color);
        return cursor;
    }

    private int AddTriangle(int cursor, Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        _vertices[cursor++] = new VertexPositionColor(a, color);
        _vertices[cursor++] = new VertexPositionColor(b, color);
        _vertices[cursor++] = new VertexPositionColor(c, color);
        return cursor;
    }

    private static Vector3 Perpendicular(Vector3 direction)
    {
        var reference = MathF.Abs(direction.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        return Vector3.Normalize(Vector3.Cross(direction, reference));
    }

    private Color HandleColor(Handle handle)
    {
        var baseColor = handle switch
        {
            Handle.ArrowX or Handle.RingX or Handle.ScaleX => new Color(230, 75, 75),
            Handle.ArrowY or Handle.RingY or Handle.ScaleY => new Color(95, 200, 95),
            Handle.ArrowZ or Handle.RingZ or Handle.ScaleZ => new Color(85, 135, 240),
            Handle.CenterScale => new Color(215, 215, 225),
            _ => Color.White,
        };

        if (handle == _active)
            return Color.White;
        if (handle == _hover)
            return Color.Lerp(baseColor, Color.White, 0.4f);
        return baseColor;
    }

    private float HandleThickness(Handle handle)
    {
        return handle == _active ? ShaftThicknessPx * ActiveThicknessMultiplier : ShaftThicknessPx;
    }

    // ------------------------------------------------------------------ utils

    private static bool IsRing(Handle handle)
    {
        return handle is Handle.RingX or Handle.RingY or Handle.RingZ;
    }

    private static bool IsScaleAxis(Handle handle)
    {
        return handle is Handle.ScaleX or Handle.ScaleY or Handle.ScaleZ;
    }

    private static SceneEditor.Axis HandleAxis(Handle handle)
    {
        return handle switch
        {
            Handle.ArrowX => SceneEditor.Axis.X,
            Handle.ArrowY => SceneEditor.Axis.Y,
            Handle.ScaleX => SceneEditor.Axis.X,
            Handle.ScaleY => SceneEditor.Axis.Y,
            Handle.RingX => SceneEditor.Axis.Y, // red and green rings swapped per user testing
            Handle.RingY => SceneEditor.Axis.X,
            _ => SceneEditor.Axis.Z,
        };
    }

    private static Vector3 AxisVector(SceneEditor.Axis axis)
    {
        return axis switch
        {
            SceneEditor.Axis.X => Vector3.UnitX,
            SceneEditor.Axis.Y => Vector3.UnitY,
            _ => Vector3.UnitZ,
        };
    }

    private static float Snap(float angle)
    {
        return MathF.Round(angle / SnapStep) * SnapStep;
    }

    private static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI)
            angle -= 2 * MathF.PI;
        while (angle < -MathF.PI)
            angle += 2 * MathF.PI;
        return angle;
    }

    private static Vector3 ToXna(System.Numerics.Vector3 vector)
    {
        return new Vector3(vector.X, vector.Y, vector.Z);
    }

    private static System.Numerics.Vector3 ToSystem(Vector3 vector)
    {
        return new System.Numerics.Vector3(vector.X, vector.Y, vector.Z);
    }

    private enum Handle : byte
    {
        None,
        ArrowX,
        ArrowY,
        ArrowZ,
        RingX,
        RingY,
        RingZ,
        ScaleX,
        ScaleY,
        ScaleZ,
        CenterScale,
    }
}
