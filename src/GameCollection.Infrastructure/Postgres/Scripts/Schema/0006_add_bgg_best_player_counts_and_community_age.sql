ALTER TABLE collected_games
	ADD COLUMN bgg_best_player_counts text[] NOT NULL DEFAULT '{}',
	ADD COLUMN bgg_community_age integer NULL CHECK (bgg_community_age >= 1);

DROP FUNCTION IF EXISTS create_collected_game(
	uuid, text, integer, text, integer, integer, integer, integer, integer, numeric, numeric, integer,
	integer, integer, text, text[], text[], text[], text[], text[], text[], integer, bigint, uuid, text,
	timestamptz, timestamptz, integer, integer
);

DROP FUNCTION IF EXISTS update_collected_game_refresh(
	uuid, text, integer, integer, integer, numeric, numeric, integer, integer, integer, text[], text[],
	timestamptz, timestamptz, timestamptz, integer, integer
);

DROP FUNCTION IF EXISTS get_collected_games();

DROP FUNCTION IF EXISTS get_collected_game_by_id(uuid);

DROP FUNCTION IF EXISTS get_collected_games_by_ids(uuid[]);
