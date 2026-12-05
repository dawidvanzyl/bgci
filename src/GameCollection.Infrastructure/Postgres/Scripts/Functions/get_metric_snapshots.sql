CREATE OR REPLACE FUNCTION get_metric_snapshots(p_game_id uuid)
RETURNS TABLE (
	taken_at timestamptz,
	bgg_rating numeric,
	bgg_weight numeric,
	bgg_rating_count integer,
	bgg_rank integer
)
LANGUAGE sql STABLE
AS $body$
	SELECT s.taken_at, s.bgg_rating, s.bgg_weight, s.bgg_rating_count, s.bgg_rank
	FROM metric_snapshots s
	WHERE s.game_id = p_game_id
	ORDER BY s.taken_at DESC, s.id DESC;
$body$;
