using BggIntegration.Application.Models;
using System.Collections.Concurrent;

namespace BggIntegration.Application.Services;

/// <summary>
/// Keeps the search details of each game read from BGG for a day. The owner types a name in steps, and each step searches
/// again, so most results were read a moment before. A game's image and base games rarely change.
/// Register it as a singleton: the details live in memory and are gone after a restart.
/// </summary>
public sealed class BggSearchDetailsCache
{
	private static readonly TimeSpan _lifetime = TimeSpan.FromDays(1);

	private readonly ConcurrentDictionary<int, (BggSearchDetails Details, DateTimeOffset Expires)> _entries = new();
	private readonly TimeProvider _time;

	public BggSearchDetailsCache(TimeProvider time)
	{
		_time = time;
	}

	public bool TryGet(int bggId, out BggSearchDetails details)
	{
		if (_entries.TryGetValue(bggId, out var entry) && entry.Expires > _time.GetUtcNow())
		{
			details = entry.Details;
			return true;
		}

		_entries.TryRemove(bggId, out _);
		details = null!;
		return false;
	}

	public void Set(int bggId, BggSearchDetails details)
	{
		_entries[bggId] = (details, _time.GetUtcNow() + _lifetime);
	}
}
