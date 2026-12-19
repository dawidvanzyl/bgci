CREATE OR REPLACE FUNCTION create_bgg_write_request(
	p_id uuid,
	p_kind text,
	p_bgg_id integer,
	p_game_id uuid,
	p_name text,
	p_collection_item_id bigint,
	p_account text,
	p_idempotency_key text,
	p_created_at timestamptz,
	p_rating numeric,
	p_weight_vote integer,
	p_age_vote integer
)
RETURNS boolean
LANGUAGE plpgsql
AS $body$
DECLARE
	inserted_id uuid;
BEGIN
	INSERT INTO bgg_write_requests (
		id, kind, bgg_id, game_id, name, collection_item_id, account, idempotency_key, status, attempts, created_at, updated_at, rating, weight_vote, age_vote
	)
	VALUES (
		p_id, p_kind, p_bgg_id, p_game_id, p_name, p_collection_item_id, p_account, p_idempotency_key, 'queued', 0, p_created_at, p_created_at, p_rating, p_weight_vote, p_age_vote
	)
	ON CONFLICT (idempotency_key) DO NOTHING
	RETURNING id INTO inserted_id;

	IF inserted_id IS NULL THEN
		RETURN false;
	END IF;

	IF p_kind = 'age' AND p_game_id IS NOT NULL THEN
		PERFORM carry_bgg_kept_maximum_age(p_id);
	END IF;

	RETURN true;
END;
$body$;
