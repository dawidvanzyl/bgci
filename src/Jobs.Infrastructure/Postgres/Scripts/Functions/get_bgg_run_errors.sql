CREATE OR REPLACE FUNCTION get_bgg_run_errors(p_sync_job_type text, p_refresh_job_type text)
RETURNS TABLE (
	job_type text,
	payload text,
	result text,
	error text,
	started_at timestamptz,
	ended_at timestamptz
)
LANGUAGE sql
STABLE
AS $body$
	SELECT l.job_type, l.payload::text, l.result, l.error, l.started_at, l.ended_at
	FROM bgg_job_log l
	WHERE (l.job_type = p_sync_job_type AND l.result IN ('failed', 'stopped'))
		OR (l.job_type = p_refresh_job_type
			AND (l.result IN ('failed', 'stopped') OR jsonb_array_length(l.payload->'failedBggIds') > 0))
	ORDER BY l.ended_at DESC, l.id DESC;
$body$;
