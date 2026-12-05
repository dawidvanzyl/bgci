using BggIntegration.Application.Models;
using MediatR;

namespace BggIntegration.Application.Commands;

public record RunBggSyncCommand(BggSyncTrigger Trigger) : IRequest;