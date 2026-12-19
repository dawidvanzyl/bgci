using GameCollection.Application.Abstractions;
using GameCollection.Domain.Repositories;
using GameCollection.Domain.ValueObjects;
using MediatR;

namespace GameCollection.Application.Commands;

public class MarkOwnerValuePendingCommandHandler : IRequestHandler<MarkOwnerValuePendingCommand, bool>
{
	private readonly ICollectedGameRepository _repository;

	public MarkOwnerValuePendingCommandHandler(ICollectedGameRepository repository)
	{
		_repository = repository;
	}

	public async Task<bool> Handle(MarkOwnerValuePendingCommand request, CancellationToken cancellationToken)
	{
		var game = await _repository.GetByIdAsync(GameId.From(request.GameId), cancellationToken);
		if (game is null)
			return false;

		if (!game.MarkOwnerValuePending(request.Kind.ToDomain(), request.RequestId))
			return false;

		await _repository.UpdateOwnerValuesAsync(game, cancellationToken);
		return true;
	}
}