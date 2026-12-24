-- Projeye eklenen özelliklerin veritabanı değişiklikleri.
-- 01_schema.sql ve 02_seed.sql sonrasında, Supabase SQL Editor'da (postgres rolü) bir kez çalıştırın.
BEGIN;

-- Üye silme: backend rolü başlangıçta yalnızca ekleyip güncelleyebiliyordu.
GRANT DELETE ON studio.members, studio.membership_dues TO studio_backend;

-- Salon, eğitmen ve ders türü yönetimi.
GRANT INSERT, UPDATE (name), DELETE ON studio.rooms, studio.trainers, studio.lesson_types TO studio_backend;
GRANT USAGE, SELECT ON SEQUENCE studio.rooms_id_seq, studio.trainers_id_seq, studio.lesson_types_id_seq TO studio_backend;

-- Oturum silme.
GRANT DELETE ON studio.sessions TO studio_backend;

COMMIT;
