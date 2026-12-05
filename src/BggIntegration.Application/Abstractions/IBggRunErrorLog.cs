using BggIntegration.Application.Models;

namespace BggIntegration.Application.Abstractions;

public interface IBggRunErrorLog
{
	/// <summary>Every sync and refresh run that did not go well, newest first.</summary>
	Task<IReadOnlyList<BggRunErrorRecord>> GetErrorsAsync(CancellationToken cancellationToken = default);
}