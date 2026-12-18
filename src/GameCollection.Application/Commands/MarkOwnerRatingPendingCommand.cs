using MediatR;

namespace GameCollection.Application.Commands;

public record MarkOwnerRatingPendingCommand(Guid GameId, Guid RequestId) : IRequest<bool>;
