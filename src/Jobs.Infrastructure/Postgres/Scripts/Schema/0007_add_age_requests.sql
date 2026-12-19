ALTER TABLE bgg_write_requests DROP CONSTRAINT bgg_write_requests_kind_check;

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_kind_check CHECK (kind IN ('add', 'remove', 'rating', 'weight', 'age'));

ALTER TABLE bgg_write_requests
	ADD COLUMN age_vote smallint NULL,
	ADD COLUMN kept_maximum_age smallint NULL,
	ADD COLUMN maximum_age_read_at timestamptz NULL;

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_age_vote_check CHECK (
		(kind = 'age' OR age_vote IS NULL)
		AND (age_vote IS NULL OR age_vote IN (2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21))
	);

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_kept_maximum_age_check CHECK (
		(kind = 'age' OR (kept_maximum_age IS NULL AND maximum_age_read_at IS NULL))
		AND (kept_maximum_age IS NULL OR maximum_age_read_at IS NOT NULL)
		AND (kept_maximum_age IS NULL OR kept_maximum_age IN (2, 3, 4, 5, 6, 8, 10, 12, 14, 16, 18, 21))
	);

DROP FUNCTION IF EXISTS create_bgg_write_request(uuid, text, integer, uuid, text, bigint, text, text, timestamptz, numeric, integer);

DROP FUNCTION IF EXISTS get_bgg_write_request(uuid);
