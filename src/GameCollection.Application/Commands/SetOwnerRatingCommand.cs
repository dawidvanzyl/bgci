using MediatR;

namespace GameCollection.Application.Commands;

public record SetOwnerRatingCommand(Guid GameId, decimal? Rating) : IRequest;
