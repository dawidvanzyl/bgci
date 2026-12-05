namespace GameCollection.Infrastructure.Models;

internal class MetricSnapshotRow
{
	public DateTime TakenAt { get; set; }
	public decimal? BggRating { get; set; }
	public decimal? BggWeight { get; set; }
	public int? BggRatingCount { get; set; }
	public int? BggRank { get; set; }
}