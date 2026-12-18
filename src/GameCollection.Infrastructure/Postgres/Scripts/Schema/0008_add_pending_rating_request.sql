ALTER TABLE collected_games
	ADD COLUMN pending_rating_request_id uuid NULL;

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);

DROP FUNCTION IF EXISTS get_collected_games_by_ids(uuid[]);

DROP FUNCTION IF EXISTS update_collected_game_owner_values(uuid, numeric, integer, text[], integer, numeric, integer, text[], integer, timestamptz);
