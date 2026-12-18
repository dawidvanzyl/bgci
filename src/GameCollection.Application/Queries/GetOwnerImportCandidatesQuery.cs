using GameCollection.Application.DTOs;
using MediatR;

namespace GameCollection.Application.Queries;

public record GetOwnerImportCandidatesQuery(DateTime Now, Guid? GameId = null) : IRequest<IReadOnlyList<OwnerImportCandidateDto>>;
