// FlowLab.Core - SceneData.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System.Collections;

namespace FlowLab.Core.Scenes;

public class SceneData(string name) : IEnumerable<SceneObject>
{
    private readonly List<SceneObject> _sceneObjects = [];

    public string Name { get; } = name;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; private set; } = DateTime.UtcNow;

    public int ObjectsCount => _sceneObjects.Count;

    public IReadOnlyList<SceneObject> Objects => _sceneObjects;

    public IEnumerator<SceneObject> GetEnumerator()
    {
        return _sceneObjects.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void Touch()
    {
        ModifiedAt = DateTime.UtcNow;
    }

    public void RestoreTimestamps(DateTime createdAt, DateTime modifiedAt)
    {
        CreatedAt = createdAt;
        ModifiedAt = modifiedAt;
    }

    public void AddObject(SceneObject sceneObject)
    {
        _sceneObjects.Add(sceneObject);
        Touch();
    }

    public bool RemoveObject(SceneObject sceneObject)
    {
        var removed = _sceneObjects.Remove(sceneObject);
        if (removed)
            Touch();
        return removed;
    }
}
