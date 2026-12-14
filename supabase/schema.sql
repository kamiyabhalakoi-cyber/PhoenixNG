-- اسکیمای اولیه generic - بعد از اینکه گفتی برنامه چی کار کنه، این را دقیق می‌کنم
-- در Supabase > SQL Editor اجرا کن

create table if not exists public.profiles (
  id uuid primary key references auth.users(id) on delete cascade,
  full_name text,
  created_at timestamptz default now()
);

create table if not exists public.items (
  id bigint generated always as identity primary key,
  user_id uuid references public.profiles(id) on delete cascade,
  title text not null,
  description text,
  created_at timestamptz default now()
);

alter table public.profiles enable row level security;
alter table public.items enable row level security;

-- پالیسی حداقلی: هر کاربر فقط ردیف‌های خودش را ببیند
drop policy if exists "own_profile" on public.profiles;
create policy "own_profile" on public.profiles
  for all using (auth.uid() = id) with check (auth.uid() = id);

drop policy if exists "own_items" on public.items;
create policy "own_items" on public.items
  for all using (auth.uid() = user_id) with check (auth.uid() = user_id);
