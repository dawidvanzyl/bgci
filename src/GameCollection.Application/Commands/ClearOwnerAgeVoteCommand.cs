using MediatR;

namespace GameCollection.Application.Commands;

public record ClearOwnerAgeVoteCommand(Guid GameId) : IRequest;
