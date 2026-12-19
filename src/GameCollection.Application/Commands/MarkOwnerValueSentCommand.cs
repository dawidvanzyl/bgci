using GameCollection.Application.Abstractions;
using MediatR;

namespace GameCollection.Application.Commands;

public record MarkOwnerValueSentCommand(Guid GameId, Guid RequestId, OwnerValueSendKind Kind) : IRequest<bool>;