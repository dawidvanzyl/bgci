ALTER TABLE collected_games
	ADD COLUMN rating_send_state text NULL CHECK (rating_send_state IN ('pending', 'waiting', 'failed')),
	ADD COLUMN rating_known_on_bgg numeric NULL CHECK (rating_known_on_bgg BETWEEN 1 AND 10);

UPDATE collected_games
SET rating_send_state = 'pending',
	rating_known_on_bgg = imported_owner_rating
WHERE pending_rating_request_id IS NOT NULL;

ALTER TABLE collected_games
	ADD CONSTRAINT collected_games_rating_send_state_matches_request
	CHECK ((rating_send_state IS NULL) = (pending_rating_request_id IS NULL));

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);

DROP FUNCTION IF EXISTS get_collected_games_by_ids(uuid[]);

DROP FUNCTION IF EXISTS update_collected_game_owner_values(uuid, numeric, integer, text[], integer, numeric, integer, text[], integer, timestamptz, uuid);
