ALTER TABLE collected_games
	ADD COLUMN last_refreshed_at timestamptz NULL,
	ADD COLUMN last_changed_at timestamptz NULL;

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);
