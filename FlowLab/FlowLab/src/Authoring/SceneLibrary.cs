// FlowLab - SceneLibrary.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using FlowLab.Geometry.Meshes;

namespace FlowLab.Authoring;

public sealed class SceneLibrary
{
    private readonly string _directoryPath;
    private readonly List<Entry> _entries = [];
    private readonly MeshManager _meshManager;

    public SceneLibrary(string directoryPath, MeshManager meshManager)
    {
        _directoryPath = directoryPath;
        _meshManager = meshManager;
        Refresh();
    }

    public IReadOnlyList<Entry> Entries => _entries;

    public string PathFor(string sceneName)
    {
        return Path.Combine(_directoryPath, FileNameFor(sceneName));
    }

    public void Save(SceneData sceneData)
    {
        Directory.CreateDirectory(_directoryPath);
        SceneStore.Save(sceneData, PathFor(sceneData.Name));
        Refresh();
    }

    public void Refresh()
    {
        _entries.Clear();
        Directory.CreateDirectory(_directoryPath);

        foreach (var filePath in Directory.EnumerateFiles(_directoryPath, "*.json"))
            try
            {
                var sceneData = SceneStore.Load(filePath);
                if (sceneData is null)
                    continue; // unsupported version: skipped, never half-loaded
                _entries.Add(new Entry(sceneData, filePath, FindMissingMeshIds(sceneData)));
            }
            catch
            {
                // Corrupt or hand-mangled file: skip it rather than kill the menu.
            }
    }

    private List<string> FindMissingMeshIds(SceneData sceneData)
    {
        var missing = new List<string>();
        foreach (var recipe in sceneData.Recipes)
            if (!_meshManager.TryGet(recipe.MeshId, out _))
                missing.Add(recipe.MeshId);
        return missing;
    }

    private static string FileNameFor(string sceneName)
    {
        var clean = new string(
            sceneName.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray()
        ).Trim();
        return $"{(clean.Length > 0 ? clean : "untitled")}.json";
    }

    public sealed record Entry(
        SceneData Data,
        string FilePath,
        IReadOnlyList<string> MissingMeshIds
    )
    {
        public bool AllMeshesResolved => MissingMeshIds.Count == 0;
    }
}
