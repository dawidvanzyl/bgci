using MediatR;

namespace BggIntegration.Application.Commands;

public record RequestBggSyncCommand : IRequest<RequestBggSyncResult>;