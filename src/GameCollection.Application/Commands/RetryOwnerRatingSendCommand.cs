using MediatR;

namespace GameCollection.Application.Commands;

public record RetryOwnerRatingSendCommand(Guid GameId) : IRequest;
