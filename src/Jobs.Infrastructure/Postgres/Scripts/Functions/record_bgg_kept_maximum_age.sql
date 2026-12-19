CREATE OR REPLACE FUNCTION record_bgg_kept_maximum_age(
	p_request_id uuid,
	p_maximum_age integer,
	p_at timestamptz
)
RETURNS integer
LANGUAGE sql
AS $body$
	UPDATE bgg_write_requests
	SET kept_maximum_age = p_maximum_age,
		maximum_age_read_at = p_at
	WHERE id = p_request_id
		AND maximum_age_read_at IS NULL;

	SELECT r.kept_maximum_age::integer
	FROM bgg_write_requests r
	WHERE r.id = p_request_id;
$body$;
