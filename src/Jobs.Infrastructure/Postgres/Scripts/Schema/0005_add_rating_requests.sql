ALTER TABLE bgg_write_requests DROP CONSTRAINT bgg_write_requests_kind_check;

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_kind_check CHECK (kind IN ('add', 'remove', 'rating'));

ALTER TABLE bgg_write_requests ADD COLUMN rating numeric NULL;

ALTER TABLE bgg_write_requests
	ADD CONSTRAINT bgg_write_requests_rating_check CHECK (
		(kind = 'rating' OR rating IS NULL)
		AND (rating IS NULL OR (rating BETWEEN 1 AND 10 AND rating * 2 = trunc(rating * 2)))
	);

DROP FUNCTION IF EXISTS create_bgg_write_request(uuid, text, integer, uuid, text, bigint, text, text, timestamptz);

DROP FUNCTION IF EXISTS get_bgg_write_request(uuid);
