using MediatR;

namespace GameCollection.Application.Commands;

public record SetOwnerWeightVoteCommand(Guid GameId, decimal? WeightVote) : IRequest;
