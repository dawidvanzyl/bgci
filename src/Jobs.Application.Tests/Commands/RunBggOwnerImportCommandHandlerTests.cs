using GameCollection.Application.Commands;
using GameCollection.Application.DTOs;
using GameCollection.Application.Queries;
using Jobs.Application.Commands;
using Jobs.Testing;
using Jobs.Testing.Factories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace Jobs.Application.Tests.Commands;

public sealed class RunBggOwnerImportCommandHandlerTests : IClassFixture<JobsTestFixture>
{
	private static readonly OwnerImportCandidateDto _first = new(Guid.NewGuid(), 13, 555);
	private static readonly OwnerImportCandidateDto _second = new(Guid.NewGuid(), 14, 556);

	private readonly JobsTestContext _context;
	private readonly RunBggOwnerImportCommandHandler _handler;

	public RunBggOwnerImportCommandHandlerTests(JobsTestFixture fixture)
	{
		_context = fixture.CreateContext();
		_handler = _context.ServiceProvider.GetRequiredService<RunBggOwnerImportCommandHandler>();
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public async Task Handle_CandidateRead_SendsTheReadValuesToBeStored()
	{
		var values = OwnerValuesDtoFactory.Create();
		_context.Services.ImportCandidatesAre(_first);
		_context.Services.BggOwnerValuesReaderMock
			.Setup(r => r.ReadAsync(13, 555, It.IsAny<CancellationToken>()))
			.ReturnsAsync(values);

		var result = await _handler.Handle(new RunBggOwnerImportCommand(), CancellationToken.None);

		result.ShouldBe(new BggOwnerImportResult(1, 0));
		_context.Services.MediatorMock.Verify(
			m => m.Send(
				It.Is<ImportOwnerValuesCommand>(c => c.GameId == _first.GameId
					&& c.Values == values
					&& c.ImportedAt == _context.Time.GetUtcNow().UtcDateTime),
				It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "191UC8")]
	public async Task Handle_OneGameId_AsksForThatGameOnly()
	{
		_context.Services.ImportCandidatesAre();

		await _handler.Handle(new RunBggOwnerImportCommand(_first.GameId), CancellationToken.None);

		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<GetOwnerImportCandidatesQuery>(q => q.GameId == _first.GameId), It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	[Trait("AC", "191UC10")]
	public async Task Handle_NoCandidates_NeverCallsTheReader()
	{
		_context.Services.ImportCandidatesAre();

		var result = await _handler.Handle(new RunBggOwnerImportCommand(), CancellationToken.None);

		result.ShouldBe(new BggOwnerImportResult(0, 0));
		_context.Services.BggOwnerValuesReaderMock.VerifyNoOtherCalls();
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task Handle_WholeReadFails_StoresNothingAndEndsWithoutAnException()
	{
		_context.Services.ImportCandidatesAre(_first, _second);
		_context.Services.BggOwnerValuesReaderMock
			.Setup(r => r.ReadAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("login rejected"));

		var result = await _handler.Handle(new RunBggOwnerImportCommand(), CancellationToken.None);

		result.ShouldBe(new BggOwnerImportResult(0, 0));
		_context.Services.BggOwnerValuesReaderMock.Verify(
			r => r.ReadAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.IsAny<ImportOwnerValuesCommand>(), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task Handle_OneGameUnreadable_SkipsItAndImportsTheNextGame()
	{
		_context.Services.ImportCandidatesAre(_first, _second);
		_context.Services.BggOwnerValuesReaderMock
			.Setup(r => r.ReadAsync(13, 555, It.IsAny<CancellationToken>()))
			.ThrowsAsync(new BggOwnerValuesUnreadableException("no item", new InvalidOperationException()));
		_context.Services.BggOwnerValuesReaderMock
			.Setup(r => r.ReadAsync(14, 556, It.IsAny<CancellationToken>()))
			.ReturnsAsync(OwnerValuesDtoFactory.Create());

		var run = _handler.Handle(new RunBggOwnerImportCommand(), CancellationToken.None);
		await Task.Yield();
		_context.Time.Advance(RunBggOwnerImportCommandHandler.PauseBetweenGames);
		var result = await run;

		result.ShouldBe(new BggOwnerImportResult(1, 1));
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<ImportOwnerValuesCommand>(c => c.GameId == _second.GameId), It.IsAny<CancellationToken>()),
			Times.Once);
		_context.Services.MediatorMock.Verify(
			m => m.Send(It.Is<ImportOwnerValuesCommand>(c => c.GameId == _first.GameId), It.IsAny<CancellationToken>()),
			Times.Never);
	}

	[Fact]
	[Trait("AC", "191UC11")]
	public async Task Handle_CancelledRead_PropagatesTheCancellation()
	{
		_context.Services.ImportCandidatesAre(_first);
		using var source = new CancellationTokenSource();
		await source.CancelAsync();
		_context.Services.BggOwnerValuesReaderMock
			.Setup(r => r.ReadAsync(It.IsAny<int>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new OperationCanceledException(source.Token));

		await Should.ThrowAsync<OperationCanceledException>(() => _handler.Handle(new RunBggOwnerImportCommand(), source.Token));
	}
}
