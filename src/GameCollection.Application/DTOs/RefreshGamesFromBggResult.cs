namespace GameCollection.Application.DTOs;

public sealed record RefreshGamesFromBggResult(int Refreshed, int Changed, IReadOnlyList<Guid> FailedGameIds);