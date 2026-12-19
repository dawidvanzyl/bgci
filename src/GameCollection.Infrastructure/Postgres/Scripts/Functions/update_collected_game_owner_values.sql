CREATE OR REPLACE FUNCTION update_collected_game_owner_values(
	p_id uuid,
	p_owner_rating numeric,
	p_owner_weight_vote integer,
	p_owner_best_player_counts text[],
	p_owner_age_vote integer,
	p_imported_owner_rating numeric,
	p_imported_owner_weight_vote integer,
	p_imported_owner_best_player_counts text[],
	p_imported_owner_age_vote integer,
	p_owner_values_imported_at timestamptz,
	p_pending_rating_request_id uuid,
	p_rating_send_state text,
	p_rating_known_on_bgg numeric,
	p_pending_weight_request_id uuid,
	p_weight_send_state text,
	p_weight_known_on_bgg integer,
	p_pending_age_request_id uuid,
	p_age_send_state text,
	p_age_known_on_bgg integer
)
RETURNS void
LANGUAGE sql
AS $body$
	UPDATE collected_games SET
		owner_rating = p_owner_rating,
		owner_weight_vote = p_owner_weight_vote,
		owner_best_player_counts = p_owner_best_player_counts,
		owner_age_vote = p_owner_age_vote,
		imported_owner_rating = p_imported_owner_rating,
		imported_owner_weight_vote = p_imported_owner_weight_vote,
		imported_owner_best_player_counts = p_imported_owner_best_player_counts,
		imported_owner_age_vote = p_imported_owner_age_vote,
		owner_values_imported_at = p_owner_values_imported_at,
		pending_rating_request_id = p_pending_rating_request_id,
		rating_send_state = p_rating_send_state,
		rating_known_on_bgg = p_rating_known_on_bgg,
		pending_weight_request_id = p_pending_weight_request_id,
		weight_send_state = p_weight_send_state,
		weight_known_on_bgg = p_weight_known_on_bgg,
		pending_age_request_id = p_pending_age_request_id,
		age_send_state = p_age_send_state,
		age_known_on_bgg = p_age_known_on_bgg
	WHERE id = p_id;
$body$;
