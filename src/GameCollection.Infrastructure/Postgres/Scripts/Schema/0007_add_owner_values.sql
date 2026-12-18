ALTER TABLE collected_games
	ADD COLUMN owner_rating numeric NULL CHECK (owner_rating BETWEEN 1 AND 10),
	ADD COLUMN owner_weight_vote integer NULL CHECK (owner_weight_vote BETWEEN 1 AND 5),
	ADD COLUMN owner_best_player_counts text[] NOT NULL DEFAULT '{}',
	ADD COLUMN owner_age_vote integer NULL CHECK (owner_age_vote IN (2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21)),
	ADD COLUMN imported_owner_rating numeric NULL CHECK (imported_owner_rating BETWEEN 1 AND 10),
	ADD COLUMN imported_owner_weight_vote integer NULL CHECK (imported_owner_weight_vote BETWEEN 1 AND 5),
	ADD COLUMN imported_owner_best_player_counts text[] NOT NULL DEFAULT '{}',
	ADD COLUMN imported_owner_age_vote integer NULL CHECK (imported_owner_age_vote IN (2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21)),
	ADD COLUMN owner_values_imported_at timestamptz NULL;

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);

DROP FUNCTION IF EXISTS get_collected_games_by_ids(uuid[]);
