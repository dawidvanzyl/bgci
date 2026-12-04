CREATE OR REPLACE FUNCTION add_metric_snapshots(
	p_game_ids uuid[],
	p_taken_at timestamptz[],
	p_bgg_ratings numeric[],
	p_bgg_weights numeric[],
	p_bgg_rating_counts integer[],
	p_bgg_ranks integer[]
)
RETURNS void
LANGUAGE sql
AS $body$
	INSERT INTO metric_snapshots (game_id, taken_at, bgg_rating, bgg_weight, bgg_rating_count, bgg_rank)
	SELECT * FROM unnest(p_game_ids, p_taken_at, p_bgg_ratings, p_bgg_weights, p_bgg_rating_counts, p_bgg_ranks);
$body$;
