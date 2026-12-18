using MediatR;

namespace GameCollection.Application.Commands;

public record MarkOwnerRatingFailedCommand(Guid GameId, Guid RequestId) : IRequest<bool>;
