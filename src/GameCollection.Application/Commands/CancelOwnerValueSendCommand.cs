using GameCollection.Application.Abstractions;
using MediatR;

namespace GameCollection.Application.Commands;

public record CancelOwnerValueSendCommand(Guid GameId, OwnerValueSendKind Kind) : IRequest;
