begin;

create or replace function public.copy_season_card_rules(
    p_source_season_id integer, p_target_season_id integer
) returns integer
language plpgsql
set search_path = ''
as $$
declare
    inserted integer;
begin
    perform pg_advisory_xact_lock(140301, p_target_season_id);

    if p_source_season_id = p_target_season_id or not exists (
        select 1 from public.seasons src
        cross join public.seasons dst
        where src.id = p_source_season_id and src.status = 'finished'
          and dst.id = p_target_season_id and dst.status = 'active'
    ) then
        raise exception 'The source must be a finished season and the destination must be active.';
    end if;

    insert into public.banned_cards (season_id, card_name, category)
    select distinct p_target_season_id, src.card_name, src.category
    from public.banned_cards src
    where src.season_id = p_source_season_id
      and not exists (
          select 1 from public.banned_cards dst
          where dst.season_id = p_target_season_id
            and dst.card_name = src.card_name and dst.category = src.category
      );

    get diagnostics inserted = row_count;
    return inserted;
end;
$$;

create or replace function public.create_tournament_from_previous(
    p_season_id integer, p_name text, p_source_tournament_id integer
) returns integer
language plpgsql
set search_path = ''
as $$
declare
    source_deck_count integer;
    new_tournament_id integer;
begin
    perform pg_advisory_xact_lock(140302, p_season_id);
    if coalesce(btrim(p_name), '') = '' or not exists (
        select 1 from public.seasons where id = p_season_id and status = 'active'
    ) then
        raise exception 'An active season and a tournament name are required.';
    end if;

    if exists (
        select 1 from public.tournaments where season_id = p_season_id and status = 'active'
    ) then
        raise exception 'This season already has an active tournament.';
    end if;

    select deck_count into source_deck_count
    from public.tournaments
    where id = p_source_tournament_id and season_id = p_season_id and status = 'finished';
    if not found then
        raise exception 'The source must be a finished tournament in this season.';
    end if;

    insert into public.tournaments (season_id, name, deck_count, status)
    values (p_season_id, btrim(p_name), source_deck_count, 'active')
    returning id into new_tournament_id;

    insert into public.season_players (
        season_id, tournament_id, player_id, remaining_decks,
        win_count, lose_count, rank, total_points, initial_points
    )
    select p_season_id, new_tournament_id, sp.player_id, source_deck_count,
           0, 0, null, coalesce(sp.initial_points, 0), coalesce(sp.initial_points, 0)
    from public.season_players sp
    where sp.tournament_id = p_source_tournament_id;

    return new_tournament_id;
end;
$$;

commit;
