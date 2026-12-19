using GameCollection.Application.Abstractions;
using MediatR;

namespace GameCollection.Application.Commands;

public record MarkOwnerValuePendingCommand(Guid GameId, Guid RequestId, OwnerValueSendKind Kind) : IRequest<bool>;