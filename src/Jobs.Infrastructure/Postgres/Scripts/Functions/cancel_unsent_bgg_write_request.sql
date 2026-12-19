CREATE OR REPLACE FUNCTION cancel_unsent_bgg_write_request(
	p_id uuid,
	p_account text,
	p_job_type text,
	p_at timestamptz
)
RETURNS text
LANGUAGE plpgsql
AS $body$
DECLARE
	cancelled bgg_write_requests%ROWTYPE;
BEGIN
	UPDATE bgg_write_requests
	SET status = 'cancelled',
		updated_at = p_at
	WHERE id = p_id
		AND account = p_account
		AND status IN ('queued', 'failed')
		AND NOT (kind = 'age' AND maximum_age_read_at IS NOT NULL)
	RETURNING * INTO cancelled;

	IF NOT FOUND THEN
		RETURN NULL;
	END IF;

	INSERT INTO bgg_job_log (request_id, job_type, account, payload, result, error, attempts, started_at, ended_at)
	VALUES (
		cancelled.id,
		p_job_type,
		cancelled.account,
		jsonb_build_object(
			'requestId', cancelled.id,
			'kind', cancelled.kind,
			'bggId', cancelled.bgg_id,
			'gameId', cancelled.game_id,
			'name', cancelled.name,
			'collectionItemId', cancelled.collection_item_id,
			'account', cancelled.account,
			'rating', cancelled.rating,
			'weightVote', cancelled.weight_vote,
			'ageVote', cancelled.age_vote,
			'keptMaximumAge', cancelled.kept_maximum_age
		),
		'cancelled by the owner',
		NULL,
		cancelled.attempts,
		p_at,
		p_at
	);

	RETURN cancelled.job_id;
END;
$body$;
