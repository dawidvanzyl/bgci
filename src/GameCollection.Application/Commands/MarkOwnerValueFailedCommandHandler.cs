using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class MarkOwnerValueFailedCommandHandler : IRequestHandler<MarkOwnerValueFailedCommand, bool>
{
	private readonly ICollectedGameRepository _repository;

	public MarkOwnerValueFailedCommandHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<bool> Handle(MarkOwnerValueFailedCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken);
		if (game is null)
			return false;

		if (!game.MarkOwnerValueFailed(request.Kind.ToDomain(), request.RequestId))
			return false;

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);
		return true;
	}
}