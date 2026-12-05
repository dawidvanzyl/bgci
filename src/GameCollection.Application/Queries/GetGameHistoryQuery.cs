using GameCollection.Application.DTOs;
using MediatR;

namespace GameCollection.Application.Queries;

public record GetGameHistoryQuery(Guid GameId) : IRequest<IReadOnlyList<MetricSnapshotDto>>;