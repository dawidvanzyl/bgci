CREATE OR REPLACE FUNCTION cancel_older_unsent_bgg_owner_value(
	p_request_id uuid,
	p_job_type text,
	p_at timestamptz
)
RETURNS integer
LANGUAGE sql
AS $body$
	WITH newer AS (
		SELECT game_id, account, seq, kind
		FROM bgg_write_requests
		WHERE id = p_request_id
	),
	cancelled AS (
		UPDATE bgg_write_requests r
		SET status = 'cancelled',
			updated_at = p_at
		FROM newer
		WHERE r.kind = newer.kind
			AND r.game_id = newer.game_id
			AND r.account = newer.account
			AND r.seq < newer.seq
			AND r.status IN ('queued', 'failed')
		RETURNING r.id, r.kind, r.bgg_id, r.game_id, r.name, r.collection_item_id, r.account, r.attempts, r.rating, r.weight_vote, r.age_vote, r.kept_maximum_age
	),
	logged AS (
		INSERT INTO bgg_job_log (request_id, job_type, account, payload, result, error, attempts, started_at, ended_at)
		SELECT
			c.id,
			p_job_type,
			c.account,
			jsonb_build_object(
				'requestId', c.id,
				'kind', c.kind,
				'bggId', c.bgg_id,
				'gameId', c.game_id,
				'name', c.name,
				'collectionItemId', c.collection_item_id,
				'account', c.account,
				'rating', c.rating,
				'weightVote', c.weight_vote,
				'ageVote', c.age_vote,
				'keptMaximumAge', c.kept_maximum_age
			),
			CASE c.kind WHEN 'weight' THEN 'replaced by a newer weight vote' WHEN 'age' THEN 'replaced by a newer age vote' ELSE 'replaced by a newer rating' END,
			NULL,
			c.attempts,
			p_at,
			p_at
		FROM cancelled c
		RETURNING 1
	)
	SELECT count(*)::integer FROM cancelled;
$body$;
