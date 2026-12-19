CREATE OR REPLACE FUNCTION reopen_bgg_write_request(
	p_id uuid,
	p_account text,
	p_job_type text,
	p_at timestamptz
)
RETURNS text
LANGUAGE plpgsql
AS $body$
DECLARE
	reopened bgg_write_requests%ROWTYPE;
BEGIN
	UPDATE bgg_write_requests
	SET status = 'queued',
		updated_at = p_at
	WHERE id = p_id
		AND account = p_account
		AND status IN ('queued', 'failed')
	RETURNING * INTO reopened;

	IF NOT FOUND THEN
		RETURN NULL;
	END IF;

	INSERT INTO bgg_job_log (request_id, job_type, account, payload, result, error, attempts, started_at, ended_at)
	VALUES (
		reopened.id,
		p_job_type,
		reopened.account,
		jsonb_build_object(
			'requestId', reopened.id,
			'kind', reopened.kind,
			'bggId', reopened.bgg_id,
			'gameId', reopened.game_id,
			'name', reopened.name,
			'collectionItemId', reopened.collection_item_id,
			'account', reopened.account,
			'rating', reopened.rating,
			'weightVote', reopened.weight_vote,
			'ageVote', reopened.age_vote,
			'keptMaximumAge', reopened.kept_maximum_age
		),
		'retried by the owner',
		NULL,
		reopened.attempts,
		p_at,
		p_at
	);

	RETURN reopened.job_id;
END;
$body$;
