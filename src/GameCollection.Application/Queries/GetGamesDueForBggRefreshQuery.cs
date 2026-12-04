using GameCollection.Application.DTOs;
using MediatR;

namespace GameCollection.Application.Queries;

public record GetGamesDueForBggRefreshQuery(DateTime Now) : IRequest<IReadOnlyList<BggRefreshCandidateDto>>;