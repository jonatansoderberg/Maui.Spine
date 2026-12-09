namespace MyApp.Services;

public sealed record Note(Guid Id, string Title, string Text, bool IsPinned, DateTimeOffset Changed);
