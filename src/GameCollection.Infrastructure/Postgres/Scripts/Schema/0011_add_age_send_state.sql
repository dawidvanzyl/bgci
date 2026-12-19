ALTER TABLE collected_games
	ADD COLUMN pending_age_request_id uuid NULL,
	ADD COLUMN age_send_state text NULL CHECK (age_send_state IN ('pending', 'waiting', 'failed')),
	ADD COLUMN age_known_on_bgg smallint NULL CHECK (age_known_on_bgg IN (2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21));

ALTER TABLE collected_games
	ADD CONSTRAINT collected_games_age_send_state_matches_request
	CHECK ((age_send_state IS NULL) = (pending_age_request_id IS NULL));

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);

DROP FUNCTION IF EXISTS get_collected_games_by_ids(uuid[]);

DROP FUNCTION IF EXISTS update_collected_game_owner_values(uuid, numeric, integer, text[], integer, numeric, integer, text[], integer, timestamptz, uuid, text, numeric, uuid, text, integer);
