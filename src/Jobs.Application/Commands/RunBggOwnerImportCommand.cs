using MediatR;

namespace Jobs.Application.Commands;

public record RunBggOwnerImportCommand(Guid? GameId = null) : IRequest<BggOwnerImportResult>;

public record BggOwnerImportResult(int Imported, int Failed);
