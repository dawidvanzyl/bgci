using MediatR;

namespace GameCollection.Application.Commands;

public record ClearOwnerRatingCommand(Guid GameId) : IRequest;
