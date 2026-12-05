using BggIntegration.Application.DTOs;
using MediatR;

namespace BggIntegration.Application.Queries;

public record GetSyncStatusQuery : IRequest<SyncStatusDto>;