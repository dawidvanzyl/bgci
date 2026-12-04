CREATE OR REPLACE FUNCTION get_latest_bgg_sync_run(p_job_type text)
RETURNS TABLE (
	payload text,
	result text,
	error text,
	started_at timestamptz,
	ended_at timestamptz
)
LANGUAGE sql
STABLE
AS $body$
	SELECT l.payload::text, l.result, l.error, l.started_at, l.ended_at
	FROM bgg_job_log l
	WHERE l.job_type = p_job_type
	ORDER BY l.id DESC
	LIMIT 1;
$body$;
