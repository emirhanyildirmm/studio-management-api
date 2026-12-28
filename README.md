# Ray Pilates Yönetim Paneli API

Ray Pilates yönetim panelinin backend projesi. React arayüzü veriye yalnızca bu API üzerinden ulaşır; API de verileri Supabase PostgreSQL veritabanında saklar.

- **Hazırlayan:** Emirhan Yıldırım
- **Dersler:** BPR219 Yazılım Mimarisi, BPR215 İnternet Programcılığı I
- **Teknolojiler:** .NET 10, ASP.NET Core Web API, Npgsql, Supabase PostgreSQL, Swagger
- **UI reposu:** [emirhanyildirmm/studio-management-ui](https://github.com/emirhanyildirmm/studio-management-ui)
- **Başlangıç reposu:** [goncakoprulu/studio-management-api](https://github.com/goncakoprulu/studio-management-api) (kendi açıklaması: [docs/BASLANGIC_README.md](docs/BASLANGIC_README.md))

## Mimari

```text
React → Controller → Service → IStudioRepository → PostgresStudioRepository → Supabase
```

| Katman | Görevi | Örnek |
|---|---|---|
| Controller | HTTP isteğini alır, servisi çağırır, durum kodunu döner | `RoomsController.Delete` |
| Service | İş kuralını uygular | `RoomService.Delete`: bağlı oturum varsa `ConflictException` |
| Repository | SQL çalıştırır, karar vermez | `PostgresStudioRepository.DeleteRoom` |

`ApiExceptionFilter` hataları HTTP yanıtına çevirir: geçersiz giriş 400, bulunamayan kayıt 404, mevcut kayıtlarla çakışma 409, veritabanı erişim hatası 503. Başarılı silme 204 döner.

## Supabase kurulumu

1. Supabase'de yeni bir proje açın. **SQL Editor** içinde sırayla çalıştırın: `database/01_schema.sql`, `database/02_seed.sql`, `database/03_proje_eklentileri.sql`.
2. Aynı yerde backend kullanıcısına parola verin (parolayı hiçbir dosyaya yazmayın):

```sql
ALTER ROLE studio_backend PASSWORD 'kendi-parolaniz';
```

3. Proje klasöründe bağlantıyı kaydedin. Betik, Supabase'in **Connect → Session pooler** ekranındaki bilgileri sorar:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/supabase-baglan.ps1
```

Bağlantı bilgisi `dotnet user-secrets` içinde, bu bilgisayarda kalır; GitHub'a gitmez. Betikte CA sertifikası verilirse sunucunun kimliği de doğrulanır, verilmezse bağlantı yalnızca şifrelenir.

## Çalıştırma

Ön koşul: .NET 10 SDK.

```sh
dotnet run --launch-profile supabase
```

Swagger: http://localhost:5050/swagger. Veritabanı olmadan, geçici bellek verisiyle denemek için `--launch-profile http` kullanın.

İş kuralı testleri (API açıkken): `node scripts/test-proje.mjs`. Test, oluşturduğu kayıtları geri siler.

## Hazır gelenler ve eklediklerim

Başlangıçta üye ve oturum ekleme/düzenleme, eğitmen ücreti, ders türü seçimi ve tek dönem aidat kaydı vardı. Silme işlemi, salon/eğitmen/ders türü yönetimi ve rapor yoktu. Eklediklerim:

| Özellik | Endpoint | Servis |
|---|---|---|
| Üye silme | `DELETE /api/members/deleteMember/{id}` | `MemberService.Delete` |
| Salon, eğitmen, ders türü yönetimi | `create…`, `update…`, `delete…`, `get…ById` | `RoomService`, `TrainerService`, `LessonTypeService` |
| Oturum silme | `DELETE /api/sessions/deleteSession/{id}` | `SessionService.Delete` |
| Haftalık program | `GET /api/sessions/getWeekSessions` | `SessionService.GetWeek` |
| Oturuma üye kaydı ve bekleme listesi | `getSessionMembers`, `addSessionMember`, `removeSessionMember` | `SessionRegistrationService` |
| Aidat listesi ve silme | `getMemberDues/{period}`, `deleteMemberDue/{id}/{period}` | `MembershipFeeService` |
| Tahsilat raporu | `GET /api/reports/getFinanceReport?range=week` | `ReportService` |

Geliştirmede yapay zekâ desteği (Claude) kullanıldı.

## İş kuralları ve kararlar

- **Bağlı kayıt koruması:** Oturumu olan salon, eğitmen veya ders türü silinmez. Servis anlaşılır mesaj verir; veritabanındaki yabancı anahtar son güvencedir.
- **Üye silme:** Kimlikle yapılır. Ödenmiş aidatı olan üye silinmez, çünkü geçmiş tahsilat raporu değişirdi.
- **Çakışma:** Aynı salonda veya aynı eğitmende 60 dakikadan yakın iki oturum planlanamaz.
- **Bekleme listesi:** Durum saklanmaz; kayıt sırası kontenjandan büyükse üye beklemededir. Biri çıkınca sıradaki kendiliğinden kesin kayda geçer.
- **Rapor:** Tahsilat ödeme gününden (`paid_on`), bekleyen tutar ödenmemiş kayıtlardan hesaplanır. `SUM` ve `COUNT` veritabanında çalışır, API'ye tek tek aidat satırı taşınmaz.

## Veritabanı

`studio` şemasında sekiz tablo vardır: `rooms`, `trainers`, `lesson_types`, `sessions`, `members`, `enrollments`, `membership_dues` ve eklenen `session_registrations`. `03_proje_eklentileri.sql` ayrıca `sessions.capacity` ve `membership_dues.paid_on` sütunlarını, gerekli silme yetkilerini ve rapor dizinlerini ekler.
