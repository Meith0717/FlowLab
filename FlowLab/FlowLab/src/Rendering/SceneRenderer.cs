// FlowLab - SceneRenderer.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Scenes;
using FlowLab.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.Game.Camera;

namespace FlowLab.Rendering;

public class SceneRenderer(GraphicsDevice graphics, MeshManager meshManager) : IDisposable
{
    private readonly BasicEffect _effect = new(graphics);
    private readonly Dictionary<string, GpuMesh> _meshes = [];

    public void Dispose()
    {
        foreach (var drawableMesh in _meshes.Values)
            drawableMesh.Dispose();
        _meshes.Clear();
        _effect.Dispose();
        GC.SuppressFinalize(this);
    }

    public void Update(SceneData data)
    {
        for (var i = 0; i < data.RecipesCount; i++)
        {
            var recipe = data.Recipes[i];
            if (_meshes.ContainsKey(recipe.MeshId))
                continue;
            if (!meshManager.TryGet(recipe.MeshId, out var mesh))
                continue; // mesh no longer resolvable; skip gracefully

            _meshes.Add(recipe.MeshId, new GpuMesh(graphics, mesh));
        }
    }

    public void Draw(Camera3D camera, SceneData data, SceneEditor editor)
    {
        for (var i = 0; i < data.RecipesCount; i++)
        {
            var recipe = data.Recipes[i];
            if (!_meshes.TryGetValue(recipe.MeshId, out var gpuMesh))
                continue;

            _effect.World = recipe.ComposeMatrix();
            _effect.View = camera.View;
            _effect.Projection = camera.Projection;
            _effect.DiffuseColor =
                i == editor.SelectedIndex
                    ? Color.Red.ToVector3()
                    : ParticleStyles.ColorOf(recipe.ParticleType).ToVector3();

            gpuMesh.Draw(graphics, _effect);
        }
    }
}

internal sealed class GpuMesh : IDisposable
{
    private readonly IndexBuffer _indexBuffer;
    private readonly int _lineCount;
    private readonly VertexBuffer _vertexBuffer;

    public GpuMesh(GraphicsDevice graphics, Mesh mesh)
    {
        var lineIndices = CreateLineIndices(mesh);
        _lineCount = lineIndices.Length / 2;
        _vertexBuffer = CreateVertexBuffer(graphics, mesh);
        _indexBuffer = CreateIndexBuffer(graphics, lineIndices);
    }

    public void Dispose()
    {
        _vertexBuffer.Dispose();
        _indexBuffer.Dispose();
    }

    public void Draw(GraphicsDevice graphics, BasicEffect effect)
    {
        graphics.SetVertexBuffer(_vertexBuffer);
        graphics.Indices = _indexBuffer;
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            graphics.DrawIndexedPrimitives(PrimitiveType.LineList, 0, 0, _lineCount);
        }
    }

    private static int[] CreateLineIndices(Mesh mesh)
    {
        var indices = mesh.Indices;
        var seen = new HashSet<(int, int)>(indices.Length * 2);
        var edges = new List<int>(indices.Length * 2);

        for (var i = 0; i < indices.Length; i += 3)
        {
            AddEdge(indices[i], indices[i + 1]);
            AddEdge(indices[i + 1], indices[i + 2]);
            AddEdge(indices[i + 2], indices[i]);
        }

        return [.. edges];

        void AddEdge(int a, int b)
        {
            if (a == b || !seen.Add(a < b ? (a, b) : (b, a)))
                return;

            edges.Add(a);
            edges.Add(b);
        }
    }

    private static VertexBuffer CreateVertexBuffer(GraphicsDevice graphics, Mesh mesh)
    {
        var positions = mesh.VertexPositions;
        var vertices = new VertexPosition[mesh.VertexCount];

        for (var i = 0; i < vertices.Length; i++)
            vertices[i] = new VertexPosition(
                new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2])
            );

        var buffer = new VertexBuffer(
            graphics,
            typeof(VertexPosition),
            vertices.Length,
            BufferUsage.WriteOnly
        );
        buffer.SetData(vertices);
        return buffer;
    }

    private static IndexBuffer CreateIndexBuffer(GraphicsDevice graphics, int[] indices)
    {
        var buffer = new IndexBuffer(
            graphics,
            IndexElementSize.ThirtyTwoBits,
            indices.Length,
            BufferUsage.WriteOnly
        );
        buffer.SetData(indices);
        return buffer;
    }
}
