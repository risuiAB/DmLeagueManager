begin;

alter table public.banned_cards
    drop constraint banned_cards_category_check,
    add constraint banned_cards_category_check
        check (category in ('added', 'released', 'banned', 'ban_released'));

do $migration$
begin
    update public.banned_cards
       set category = 'ban_released'
     where id = 22
       and season_id = 15
       and card_name = 'アクアパトロール'
       and category = 'released';

    if not found then
        raise exception 'The expected Aqua Patrol card was not found in the release category.';
    end if;
end;
$migration$;

commit;
