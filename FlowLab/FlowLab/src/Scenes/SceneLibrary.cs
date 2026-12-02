// FlowLab - SceneLibrary.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Scenes;

namespace FlowLab.Scenes;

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

    public Action OnRefresh { get; set; }

    public IReadOnlyList<Entry> Entries => _entries;

    public string PathFor(string sceneName)
    {
        return Path.Combine(_directoryPath, FileNameFor(sceneName));
    }

    /// <summary>True when a saved scene file with this name already exists.</summary>
    public bool Exists(string sceneName)
    {
        return File.Exists(PathFor(sceneName));
    }

    public void Save(SceneData sceneData)
    {
        Directory.CreateDirectory(_directoryPath);
        SceneStore.Save(sceneData, PathFor(sceneData.Name));
        Refresh();
    }

    /// <summary>Deletes a scene file from disk; no-op when it is not on disk (unsaved scene).</summary>
    public void Delete(SceneData sceneData)
    {
        var filePath = PathFor(sceneData.Name);
        if (File.Exists(filePath))
            File.Delete(filePath);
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

        OnRefresh?.Invoke();
    }

    private List<string> FindMissingMeshIds(SceneData sceneData)
    {
        var missing = new List<string>();
        foreach (var recipe in sceneData.Objects)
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
