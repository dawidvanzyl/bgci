ALTER TABLE collected_games
	ADD COLUMN pending_weight_request_id uuid NULL,
	ADD COLUMN weight_send_state text NULL CHECK (weight_send_state IN ('pending', 'waiting', 'failed')),
	ADD COLUMN weight_known_on_bgg smallint NULL CHECK (weight_known_on_bgg BETWEEN 1 AND 5);

ALTER TABLE collected_games
	ADD CONSTRAINT collected_games_weight_send_state_matches_request
	CHECK ((weight_send_state IS NULL) = (pending_weight_request_id IS NULL));

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);

DROP FUNCTION IF EXISTS get_collected_games_by_ids(uuid[]);

DROP FUNCTION IF EXISTS update_collected_game_owner_values(uuid, numeric, integer, text[], integer, numeric, integer, text[], integer, timestamptz, uuid, text, numeric);
