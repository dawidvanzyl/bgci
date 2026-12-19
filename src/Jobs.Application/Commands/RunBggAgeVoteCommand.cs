using Jobs.Application.Models;
using MediatR;

namespace Jobs.Application.Commands;

public record RunBggAgeVoteCommand(Guid RequestId, int RetryCount) : IRequest<BggJobRun>;