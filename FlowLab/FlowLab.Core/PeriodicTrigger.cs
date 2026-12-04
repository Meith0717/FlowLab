// FlowLab.Core - PeriodicTrigger.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

namespace FlowLab.Core;

public class PeriodicTrigger(double interval, Action? action)
{
    private double _elapsed;
    private int _nextTrigger = 1;

    public void Update(double delta)
    {
        _elapsed += delta;
        while (_elapsed >= interval * _nextTrigger)
        {
            _nextTrigger++;
            action?.Invoke();
        }
    }
}
