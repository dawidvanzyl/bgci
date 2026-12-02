using Jobs.Application.Models;
using Shouldly;

namespace Jobs.Application.Tests.Commands;

internal static class BggWriteFailureAssertions
{
	public static void ShouldNameTheAttempt<TInner>(this BggWriteAttemptException exception, BggWriteRequest request, int attempt, string error)
		where TInner : Exception
	{
		exception.Message.ShouldStartWith($"Write request {request.Id} (", Case.Sensitive);
		exception.Message.ShouldContain($"failed on attempt {attempt}: {error}", Case.Sensitive);
		exception.InnerException.ShouldBeOfType<TInner>().Message.ShouldBe(error);
	}
}