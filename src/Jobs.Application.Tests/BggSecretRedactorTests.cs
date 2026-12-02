using Shouldly;
using Xunit;

namespace Jobs.Application.Tests;

public sealed class BggSecretRedactorTests
{
	[Theory]
	[InlineData("pass word ")]
	[InlineData("pass word")]
	[Trait("AC", "136UC11")]
	public void Redact_SecretAsConfiguredOrTrimmed_MasksIt(string echoed)
	{
		var redactor = new BggSecretRedactor(["pass word "], []);

		redactor.Redact($"[{echoed}]").ShouldBe("[***]");
	}

	[Theory]
	[InlineData(" Meeple ")]
	[InlineData("Meeple")]
	[InlineData("MEEPLE")]
	[Trait("AC", "136UC11")]
	public void Redact_UsernameInAnyCaseOrTrimmed_MasksIt(string echoed)
	{
		var redactor = new BggSecretRedactor([], [" Meeple "]);

		redactor.Redact($"[{echoed}]").ShouldBe("[***]");
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public void Redact_SecretInAnotherCase_LeavesIt()
	{
		var redactor = new BggSecretRedactor(["Token"], []);

		redactor.Redact("token").ShouldBe("token");
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public void Redact_OneValueInsideAnother_MasksTheLongerOneWhole()
	{
		var redactor = new BggSecretRedactor(["abc-secret"], ["abc"]);

		redactor.Redact("abc-secret abc").ShouldBe("*** ***");
	}

	[Fact]
	[Trait("AC", "136UC11")]
	public void Redact_EmptyValues_LeavesTheText()
	{
		var redactor = new BggSecretRedactor([string.Empty], [string.Empty]);

		redactor.Redact("BGG down").ShouldBe("BGG down");
	}
}