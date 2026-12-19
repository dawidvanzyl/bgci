CREATE OR REPLACE FUNCTION carry_bgg_kept_maximum_age(p_request_id uuid)
RETURNS TABLE (maximum_age_read boolean, kept_maximum_age integer)
LANGUAGE sql
AS $body$
	UPDATE bgg_write_requests r
	SET kept_maximum_age = source.kept_maximum_age,
		maximum_age_read_at = source.maximum_age_read_at
	FROM (
		SELECT o.kept_maximum_age, o.maximum_age_read_at
		FROM bgg_write_requests t
		JOIN bgg_write_requests o
			ON o.kind = 'age'
			AND o.game_id = t.game_id
			AND o.account = t.account
			AND o.seq < t.seq
		WHERE t.id = p_request_id
			AND t.kind = 'age'
			AND t.maximum_age_read_at IS NULL
			AND o.maximum_age_read_at IS NOT NULL
			AND o.status <> 'sent'
			AND o.seq > COALESCE((
				SELECT max(s.seq)
				FROM bgg_write_requests s
				WHERE s.kind = 'age' AND s.game_id = t.game_id AND s.account = t.account AND s.status = 'sent'
			), 0)
		ORDER BY o.seq DESC
		LIMIT 1
	) source
	WHERE r.id = p_request_id;

	SELECT r.maximum_age_read_at IS NOT NULL, r.kept_maximum_age::integer
	FROM bgg_write_requests r
	WHERE r.id = p_request_id;
$body$;
