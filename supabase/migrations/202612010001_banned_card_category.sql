alter table public.banned_cards
    add column category text not null default 'added'
    check (category in ('added', 'released', 'banned'));
