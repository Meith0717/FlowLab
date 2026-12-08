// FlowLab.Core - RecordingLibrary.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development with Mistral Vibe Code; all output
// reviewed and adapted by the author.

namespace FlowLab.Core.Recordings;

public sealed class RecordingLibrary
{
    private readonly string _directoryPath;
    private readonly List<Entry> _entries = [];

    public RecordingLibrary(string directoryPath)
    {
        _directoryPath = directoryPath;
        Refresh();
    }

    public Action? OnRefresh { get; set; }

    public IReadOnlyList<Entry> Entries => _entries;

    public void Refresh()
    {
        _entries.Clear();
        Directory.CreateDirectory(_directoryPath);

        foreach (var filePath in Directory.EnumerateFiles(_directoryPath, "*.flrec"))
            try
            {
                _entries.Add(new Entry(filePath, RecordingParser.ReadHeader(filePath)));
            }
            catch
            {
                // Corrupt or truncated recording: skip it rather than kill the listing.
            }

        OnRefresh?.Invoke();
    }

    public void Delete(Entry entry)
    {
        if (File.Exists(entry.FilePath))
            File.Delete(entry.FilePath);
        Refresh();
    }

    public sealed record Entry(string FilePath, RecordingHeader Header)
    {
        public Recording Open()
        {
            return new Recording(FilePath);
        }
    }
}
