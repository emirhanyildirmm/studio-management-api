-- Projeye eklenen özelliklerin veritabanı değişiklikleri.
-- 01_schema.sql ve 02_seed.sql sonrasında, Supabase SQL Editor'da (postgres rolü) bir kez çalıştırın.
BEGIN;

-- Üye silme: backend rolü başlangıçta yalnızca ekleyip güncelleyebiliyordu.
GRANT DELETE ON studio.members, studio.membership_dues TO studio_backend;

COMMIT;
