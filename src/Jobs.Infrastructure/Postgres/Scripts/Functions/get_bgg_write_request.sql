CREATE OR REPLACE FUNCTION get_bgg_write_request(p_id uuid)
RETURNS TABLE (
	id uuid,
	kind text,
	bgg_id integer,
	game_id uuid,
	name text,
	collection_item_id bigint,
	account text,
	status text,
	attempts integer,
	rating numeric,
	weight_vote integer,
	age_vote integer,
	kept_maximum_age integer,
	maximum_age_read_at timestamptz
)
LANGUAGE sql
STABLE
AS $body$
	SELECT r.id, r.kind, r.bgg_id, r.game_id, r.name, r.collection_item_id, r.account, r.status, r.attempts, r.rating, r.weight_vote::integer,
		r.age_vote::integer, r.kept_maximum_age::integer, r.maximum_age_read_at
	FROM bgg_write_requests r
	WHERE r.id = p_id
$body$;
