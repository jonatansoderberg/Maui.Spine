namespace MyApp.Services;

/// <summary>The app's data. Kept in memory here; a real app reads a file, a database or a server.</summary>
public sealed class NoteStore
{
    private readonly List<Note> _notes =
    [
        new(Guid.NewGuid(), "Welcome", "This list is loaded by the page's view model. Tap a note to open it, or the plus to write one.", true, DateTimeOffset.Now),
        new(Guid.NewGuid(), "Shopping", "Coffee, bread, something green.", false, DateTimeOffset.Now.AddHours(-3)),
        new(Guid.NewGuid(), "Ideas", "A widget that shows the pinned note.", false, DateTimeOffset.Now.AddDays(-2)),
    ];

    public async Task<IReadOnlyList<Note>> GetAllAsync(CancellationToken cancellationToken)
    {
        // Stands in for the wait a real source has, so the loading state shows.
        await Task.Delay(400, cancellationToken);
        return [.. _notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.Changed)];
    }

    public Task SaveAsync(Note note)
    {
        _notes.RemoveAll(n => n.Id == note.Id);
        _notes.Add(note);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _notes.RemoveAll(n => n.Id == id);
        return Task.CompletedTask;
    }
}
