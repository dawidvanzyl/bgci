using GameCollection.Application.DTOs;
using MediatR;

namespace GameCollection.Application.Commands;

public record ImportOwnerValuesCommand(Guid GameId, OwnerValuesDto Values, DateTime ImportedAt) : IRequest;
