using MediatR;

namespace GameCollection.Application.Commands;

public record MarkOwnerRatingSentCommand(Guid GameId, Guid RequestId) : IRequest<bool>;
