CREATE OR REPLACE FUNCTION update_collected_game_refresh(
	p_id uuid,
	p_description text,
	p_play_time_minutes integer,
	p_min_play_time integer,
	p_max_play_time integer,
	p_bgg_rating numeric,
	p_bgg_weight numeric,
	p_min_age integer,
	p_best_player_count_min integer,
	p_best_player_count_max integer,
	p_categories text[],
	p_mechanics text[],
	p_updated_at timestamptz,
	p_last_changed_at timestamptz,
	p_last_refreshed_at timestamptz,
	p_bgg_rating_count integer,
	p_bgg_rank integer,
	p_bgg_best_player_counts text[],
	p_bgg_community_age integer
)
RETURNS void
LANGUAGE sql
AS $body$
	UPDATE collected_games SET
		description = p_description,
		play_time_minutes = p_play_time_minutes,
		min_play_time = p_min_play_time,
		max_play_time = p_max_play_time,
		bgg_rating = p_bgg_rating,
		bgg_weight = p_bgg_weight,
		min_age = p_min_age,
		best_player_count_min = p_best_player_count_min,
		best_player_count_max = p_best_player_count_max,
		categories = p_categories,
		mechanics = p_mechanics,
		updated_at = p_updated_at,
		last_changed_at = p_last_changed_at,
		last_refreshed_at = p_last_refreshed_at,
		bgg_rating_count = p_bgg_rating_count,
		bgg_rank = p_bgg_rank,
		bgg_best_player_counts = p_bgg_best_player_counts,
		bgg_community_age = p_bgg_community_age
	WHERE id = p_id;
$body$;
