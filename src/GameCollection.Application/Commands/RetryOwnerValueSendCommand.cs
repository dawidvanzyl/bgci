using GameCollection.Application.Abstractions;
using MediatR;

namespace GameCollection.Application.Commands;

public record RetryOwnerValueSendCommand(Guid GameId, OwnerValueSendKind Kind) : IRequest;
