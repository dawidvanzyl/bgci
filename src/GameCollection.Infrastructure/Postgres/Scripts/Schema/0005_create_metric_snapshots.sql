CREATE TABLE metric_snapshots (
	id                bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
	game_id           uuid        NOT NULL REFERENCES collected_games (id) ON DELETE CASCADE,
	taken_at          timestamptz NOT NULL,
	bgg_rating        numeric     NULL,
	bgg_weight        numeric     NULL,
	bgg_rating_count  integer     NULL CHECK (bgg_rating_count >= 0),
	bgg_rank          integer     NULL CHECK (bgg_rank >= 1)
);
CREATE INDEX ix_metric_snapshots_game_id_taken_at ON metric_snapshots (game_id, taken_at DESC, id DESC);
