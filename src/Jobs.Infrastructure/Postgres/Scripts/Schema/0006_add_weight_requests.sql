ALTER TABLE bgg_write_requests DROP CONSTRAINT bgg_write_requests_kind_check;

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_kind_check CHECK (kind IN ('add', 'remove', 'rating', 'weight'));

ALTER TABLE bgg_write_requests ADD COLUMN weight_vote smallint NULL;

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_weight_vote_check CHECK (
		(kind = 'weight' OR weight_vote IS NULL)
		AND (weight_vote IS NULL OR weight_vote BETWEEN 1 AND 5)
	);

DROP FUNCTION IF EXISTS create_bgg_write_request(uuid, text, integer, uuid, text, bigint, text, text, timestamptz, numeric);

DROP FUNCTION IF EXISTS get_bgg_write_request(uuid);

DROP FUNCTION IF EXISTS cancel_unsent_bgg_rating(uuid, text, timestamptz);
