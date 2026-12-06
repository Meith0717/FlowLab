// FlowLab.Core - TimedUpdater.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

namespace FlowLab.Core;

public class TimedUpdater
{
    private double _elapsed;
    private int _nextTrigger = 1;

    public Action? TimedAction { get; set; }

    public double Interval { get; set; }

    public void Update(double delta)
    {
        if (Interval <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(Interval),
                "Interval must be greater than zero."
            );

        _elapsed += delta;
        while (_elapsed >= Interval * _nextTrigger)
        {
            _nextTrigger++;
            TimedAction?.Invoke();
        }
    }

    public void Dispose()
    {
        TimedAction = null;
        _elapsed = Interval = 0;
        _nextTrigger = 1;
    }
}
