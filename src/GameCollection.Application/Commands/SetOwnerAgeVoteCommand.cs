using MediatR;

namespace GameCollection.Application.Commands;

public record SetOwnerAgeVoteCommand(Guid GameId, decimal? AgeVote) : IRequest;
