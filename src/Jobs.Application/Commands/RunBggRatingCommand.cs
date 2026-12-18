using Jobs.Application.Models;
using MediatR;

namespace Jobs.Application.Commands;

public record RunBggRatingCommand(Guid RequestId, int RetryCount) : IRequest<BggJobRun>;
