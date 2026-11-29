// FlowLab - MeshManager.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

// ReSharper disable MemberCanBePrivate.Global

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using MonoKit.App.Core.IO;

namespace FlowLab.Geometry.Meshes;

public sealed class MeshManager(string modelDirectoryPath)
{
    private readonly Dictionary<string, Mesh> _meshes = [];

    public ImmutableArray<string> LoadedMeshes => [.. _meshes.Keys];

    public MeshManager LoadContent()
    {
        _meshes.Clear();
        _meshes.Add("cube", Shapes.Shapes.Cube());
        _meshes.Add("box", Shapes.Shapes.OpenTopCube());
        _meshes.Add("sphere", Shapes.Shapes.Sphere());
        _meshes.Add("cylinder", Shapes.Shapes.OpenTopCylinder());

        var files = FileUtils.GetAllFilesInDirectory(
            modelDirectoryPath,
            SearchOption.TopDirectoryOnly
        );

        foreach (var file in files)
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var extension = Path.GetExtension(file);
            if (string.Equals(extension, ".obj", StringComparison.OrdinalIgnoreCase))
                Import(id, file);
        }

        return this;
    }

    public MeshManager Import(string id, string objFilePath)
    {
        return Add(id, MeshLoader.LoadObj(objFilePath));
    }

    public MeshManager Add(string id, Mesh mesh)
    {
        return !_meshes.TryAdd(id, mesh)
            ? throw new ArgumentException($"Mesh with id:{id} already exists")
            : this;
    }

    public Mesh Get(string id)
    {
        return _meshes.TryGetValue(id, out var mesh)
            ? mesh
            : throw new ArgumentException($"Mesh with id:{id} does not exist");
    }

    public bool TryGet(string id, out Mesh mesh)
    {
        mesh = _meshes.TryGetValue(id, out var value) ? value : null!;
        return mesh != null;
    }
}
