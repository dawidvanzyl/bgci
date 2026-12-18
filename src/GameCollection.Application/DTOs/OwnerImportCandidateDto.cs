namespace GameCollection.Application.DTOs;

public sealed record OwnerImportCandidateDto(Guid GameId, int BggId, long BggCollId);
