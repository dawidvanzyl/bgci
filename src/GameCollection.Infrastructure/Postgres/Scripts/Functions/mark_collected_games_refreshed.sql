CREATE OR REPLACE FUNCTION mark_collected_games_refreshed(
	p_ids uuid[],
	p_refreshed_at timestamptz
)
RETURNS void
LANGUAGE sql
AS $body$
	UPDATE collected_games
	SET last_refreshed_at = p_refreshed_at
	WHERE id = ANY(p_ids);
$body$;
