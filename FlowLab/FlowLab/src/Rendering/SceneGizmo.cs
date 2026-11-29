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
///     mode: three translation arrows (with 3D cone heads) in Translation mode,
///     three rotation rings in Rotation mode; Scale mode has no handles yet.
///     All handles are drawn as camera-facing ribbons: thin quads expanded in
///     world space to a constant screen thickness, since GPU line width is
///     not portable in MonoGame. Drawn on top of the scene (depth test off).
///     Interaction reads the mouse directly, like MonoKit's UI elements; camera
///     orbit stays on the right mouse button and key input stays available as
///     the precision tier. Rings drag the matching rotation with angle snapping.
/// </summary>
public sealed class SceneGizmo : IDisposable
{
    private const float ArrowLengthFactor = 0.18f; // fraction of camera distance
    private const float HoverThresholdPixels = 16f; // constant pick radius on screen
    private const float RingRadiusFactor = 0.8f; // relative to arrow length
    private const float HeadLengthFactor = 0.45f; // relative to arrow length
    private const float HeadRadiusFactor = 0.06f; // relative to arrow length
    private const float CubeSizeFactor = 0.2f; // relative to arrow length
    private const float ScaleDragDamping = 0.15f; // fraction of arrow length; smooths

    // center-grabs in the scale factor
    private const float ShaftThicknessPx = 3f;
    private const float ActiveThicknessMultiplier = 1.7f;
    private const int ConeSides = 6;
    private const int RingSegments = 48;
    private const float SnapStep = MathF.PI / 12f; // 15 degrees

    // No per-axis sign needed: the ring basis
    // is right-handed and a positive measured
    // sweep matches System.Numerics' Euler
    // components (verified empirically).

    private const int VertexCapacity = 3 * (6 + ConeSides * 3) + 3 * RingSegments * 6 + 12 * 6; // arrows, rings, cube
    private readonly BasicEffect _effect;

    private readonly GraphicsDevice _graphics;
    private readonly float _snapSize;
    private readonly DynamicVertexBuffer _vertexBuffer;
    private readonly VertexPositionColor[] _vertices = new VertexPositionColor[VertexCapacity];
    private float _accumulatedAngle;
    private Handle _active = Handle.None;
    private float _appliedAngle;
    private float _arrowLength;
    private float _cameraDistance;
    private Vector3 _center;

    private SceneEditor _editor;
    private float _focalPixels = 1;
    private float _grabAxisT;

    // Drag state; the dragged axis line / ring plane is frozen in world space
    // at grab time, which keeps drags stable (no feedback through the moving
    // object center).
    private Vector3 _grabCenter;
    private float _grabRadialDistance;
    private System.Numerics.Vector3 _grabScale;
    private System.Numerics.Vector3 _grabTranslation;
    private bool _hasTarget;
    private Handle _hover = Handle.None;
    private float _lastRingAngle;
    private MeshRecipe _meshRecipe;
    private SceneEditor.TransformationMode _mode;
    private float _ringRadius;
    private Vector3 _scalePlaneNormal;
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
        _hasTarget = editor.TryGetSelected(out _meshRecipe);

        if (!_hasTarget)
        {
            _hover = Handle.None;
            _active = Handle.None;
            _wasLeftDown = false;
            return;
        }

        if (_active == Handle.None)
            _mode = _editor.Mode;

        _center = ToXna(_meshRecipe.Translation);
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
        // Constant screen-space target: convert a pixel radius to world units
        // at the gizmo's depth, so handles stay equally clickable at any zoom.
        var threshold = HoverThresholdPixels * _cameraDistance / _focalPixels;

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
        else if (_mode == SceneEditor.TransformationMode.Scale)
        {
            var centerDistance = RayPointDistance(ray, _center);
            if (centerDistance < threshold)
            {
                bestDistance = centerDistance;
                best = Handle.CenterScale;
            }
        }

        return best;
    }

    /// <summary>
    ///     Ring picking: distance from the cursor ray to sampled points on the
    ///     circle, stable independent of the view angle (unlike a plane radial
    ///     test).
    /// </summary>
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
            _grabScale = _meshRecipe.Scale;
            _scalePlaneNormal = Vector3.Normalize(_center - camera.Position);
            var grabPoint = RayPlaneHit(ray, _grabCenter, _scalePlaneNormal) ?? _center;
            _grabRadialDistance = Vector3.Distance(grabPoint, _grabCenter);
            return;
        }

        _grabCenter = _center;
        _grabTranslation = _meshRecipe.Translation;
        if (ClosestRayLine(ray, _grabCenter, AxisVector(HandleAxis(_active)), out var lineT))
            _grabAxisT = lineT;
    }

    private void UpdateDrag(Ray ray, Camera3D camera)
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

        if (_active == Handle.CenterScale)
        {
            if (RayPlaneHit(ray, _grabCenter, _scalePlaneNormal) is { } point)
            {
                // Damped radial factor avoids the divide-by-zero when grabbing
                // the cube dead-center; damping stays constant during a drag.
                var radial = Vector3.Distance(point, _grabCenter);
                var damping = Math.Max(_grabRadialDistance, ScaleDragDamping * _arrowLength);
                var factor = (radial + damping) / (_grabRadialDistance + damping);
                _editor.SetScale(ToSystem(_grabScale) * factor);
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

    /// <summary>Rounds a translation onto the particle-size lattice.</summary>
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

    /// <summary>Cursor-ray intersection with a plane, or null: behind the camera or parallel.</summary>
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
                cursor = AddScaleCube(cursor, camera);
                break;
        }

        return cursor;
    }

    /// <summary>Axis-aligned cube outline at the center: grab it to scale uniformly.</summary>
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

        // 12 edges: for each corner, connect to the corner flipped in one axis
        // bit; j > i keeps each edge exactly once.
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

        // Cone head: base circle faces the arrow, tip at the arrow's end.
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

        // Shaft from center to the cone's base.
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

    /// <summary>
    ///     Screen-space thick line: a camera-facing quad around the segment.
    ///     <paramref name="extendBoth" /> pads both ends by the half width so
    ///     joined segments form seamless rings.
    /// </summary>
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

        // Side vector: perpendicular to the segment, projected toward the camera.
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

    /// <summary>Any unit vector perpendicular to <paramref name="direction" /> (degenerate-case fallback).</summary>
    private static Vector3 Perpendicular(Vector3 direction)
    {
        var reference = MathF.Abs(direction.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
        return Vector3.Normalize(Vector3.Cross(direction, reference));
    }

    private Color HandleColor(Handle handle)
    {
        var baseColor = handle switch
        {
            Handle.ArrowX or Handle.RingX => new Color(230, 75, 75),
            Handle.ArrowY or Handle.RingY => new Color(95, 200, 95),
            Handle.ArrowZ or Handle.RingZ => new Color(85, 135, 240),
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

    private static SceneEditor.Axis HandleAxis(Handle handle)
    {
        return handle switch
        {
            Handle.ArrowX => SceneEditor.Axis.X,
            Handle.ArrowY => SceneEditor.Axis.Y,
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
        CenterScale,
    }
}
