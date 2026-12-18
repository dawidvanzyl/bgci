using MediatR;

namespace GameCollection.Application.Commands;

public record CancelOwnerRatingSendCommand(Guid GameId) : IRequest;
