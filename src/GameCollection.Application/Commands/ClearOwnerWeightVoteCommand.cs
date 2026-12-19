using MediatR;

namespace GameCollection.Application.Commands;

public record ClearOwnerWeightVoteCommand(Guid GameId) : IRequest;
