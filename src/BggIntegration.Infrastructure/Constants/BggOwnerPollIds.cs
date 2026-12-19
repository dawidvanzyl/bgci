namespace BggIntegration.Infrastructure.Constants;

internal static class BggOwnerPollIds
{
	internal const string WeightPoll = "boardgameweight";
	internal const string AgePoll = "playerage";
	internal const string PlayerCountPoll = "numplayers";

	internal const long WeightQuestion = 90859;
	internal const long WeightRow = 844150;
	internal const long MinimumAgeQuestion = 6930;
	internal const long MaximumAgeQuestion = 6931;
	internal const long MinimumAgeRow = 68233;
	internal const long MaximumAgeRow = 68246;
	internal const long BestColumn = 24621;
	internal const long RecommendedColumn = 24622;
	internal const long NotRecommendedColumn = 24623;

	internal static readonly IReadOnlyDictionary<long, int> WeightColumns = new Dictionary<long, int>
	{
		[844145] = 1,
		[844146] = 2,
		[844147] = 3,
		[844148] = 4,
		[844149] = 5,
	};

	internal static readonly IReadOnlyDictionary<int, long> WeightLevelColumns = WeightColumns.ToDictionary(c => c.Value, c => c.Key);

	internal static readonly IReadOnlyDictionary<long, int> MinimumAgeColumns = new Dictionary<long, int>
	{
		[68221] = 2,
		[68222] = 3,
		[68223] = 4,
		[68224] = 5,
		[68225] = 6,
		[68226] = 8,
		[68227] = 10,
		[68228] = 12,
		[68229] = 14,
		[68230] = 16,
		[68231] = 18,
		[68232] = 21,
	};

	internal static readonly IReadOnlyDictionary<int, long> MinimumAgeLevelColumns = MinimumAgeColumns.ToDictionary(c => c.Value, c => c.Key);

	internal static readonly IReadOnlyDictionary<long, int> MaximumAgeColumns = new Dictionary<long, int>
	{
		[68234] = 2,
		[68235] = 3,
		[68236] = 4,
		[68237] = 5,
		[68238] = 6,
		[68239] = 8,
		[68240] = 10,
		[68241] = 12,
		[68242] = 14,
		[68243] = 16,
		[68244] = 18,
		[68245] = 21,
	};

	internal static readonly IReadOnlyDictionary<int, long> MaximumAgeLevelColumns = MaximumAgeColumns.ToDictionary(c => c.Value, c => c.Key);
}