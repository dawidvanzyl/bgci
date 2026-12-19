using Jobs.Application.Models;
using MediatR;

namespace Jobs.Application.Commands;

public record RunBggWeightVoteCommand(Guid RequestId, int RetryCount) : IRequest<BggJobRun>;
