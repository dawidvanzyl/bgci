using MediatR;

namespace GameCollection.Application.Commands;

public record MarkOwnerRatingWaitingCommand(Guid GameId, Guid RequestId) : IRequest<bool>;
