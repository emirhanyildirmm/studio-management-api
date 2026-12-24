// Eklenen özelliklerin iş kurallarını çalışan API üzerinde sınar ve oluşturduğu kayıtları geri siler.
// Çalıştırma: API açıkken  node scripts/test-proje.mjs
const base = process.argv[2] || 'http://localhost:5050';
let passed = 0;
const cleanup = [];

function check(condition, message) {
  if (!condition) throw new Error(`HATA: ${message}`);
  passed++;
  console.log(`  tamam  ${message}`);
}
async function send(method, path, body, expected = 200) {
  const response = await fetch(base + path, {
    method,
    headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  if (response.status !== expected) throw new Error(`HATA: ${method} ${path} için ${expected} beklendi, ${response.status} geldi: ${text}`);
  passed++;
  return text ? JSON.parse(text) : null;
}
const get = (path, expected) => send('GET', path, undefined, expected);
const remove = (path, expected = 204) => send('DELETE', path, undefined, expected);

try {
  console.log('Üyeler');
  const first = await send('POST', '/api/members/createMember', { name: 'Test Aynı Ad' }, 201);
  cleanup.push(`/api/members/deleteMember/${first.id}`);
  const second = await send('POST', '/api/members/createMember', { name: 'Test Aynı Ad' }, 201);
  await remove(`/api/members/deleteMember/${second.id}`);
  const rest = await get('/api/members/getMembers');
  check(rest.some((x) => x.id === first.id) && !rest.some((x) => x.id === second.id), 'Aynı adlı iki üyeden yalnızca seçilen silindi');
  await remove(`/api/members/deleteMember/${second.id}`, 404);
  await send('POST', '/api/members/createMember', { name: '   ' }, 400);

  console.log('Salon, eğitmen, ders türü');
  const room = await send('POST', '/api/rooms/createRoom', { name: 'Test Salonu' }, 201);
  cleanup.unshift(`/api/rooms/deleteRoom/${room.id}`);
  const room2 = await send('POST', '/api/rooms/createRoom', { name: 'Test Salonu 2' }, 201);
  cleanup.unshift(`/api/rooms/deleteRoom/${room2.id}`);
  await send('POST', '/api/rooms/createRoom', { name: ' test salonu ' }, 409);
  await send('POST', '/api/rooms/createRoom', { name: '' }, 400);
  check((await send('PUT', `/api/rooms/updateRoom/${room.id}`, { name: 'Test Salonu 1' })).name === 'Test Salonu 1', 'Salon adı güncellendi');
  await get('/api/rooms/getRoomById/999999', 404);
  const trainer = await send('POST', '/api/trainers/createTrainer', { name: 'Test Eğitmen', hourlyFee: 700 }, 201);
  cleanup.unshift(`/api/trainers/deleteTrainer/${trainer.id}`);
  await send('PUT', `/api/trainers/updateTrainer/${trainer.id}`, { name: 'Test Eğitmen Yeni' });
  check((await get(`/api/trainers/getTrainerFee/${trainer.id}`)).hourlyFee === 700, 'Ad değişince ücret korundu');
  await send('POST', '/api/trainers/createTrainer', { name: 'Ücretsiz' }, 400);
  const lesson = await send('POST', '/api/lesson-types/createLessonType', { name: 'Test Dersi' }, 201);
  cleanup.unshift(`/api/lesson-types/deleteLessonType/${lesson.id}`);
  await send('PUT', `/api/lesson-types/updateLessonType/${lesson.id}`, { name: 'Test Dersi 2' });

  console.log('Oturumlar');
  const body = { date: '2031-03-05', time: '10.00', lessonTypeId: lesson.id, roomId: room.id, trainerId: trainer.id, capacity: 1 };
  const session = await send('POST', '/api/sessions/createSession', body, 201);
  cleanup.unshift(`/api/sessions/deleteSession/${session.id}`);
  await send('POST', '/api/sessions/createSession', { ...body, time: '10.30' }, 409);
  await send('POST', '/api/sessions/createSession', { ...body, time: '10.30', roomId: room2.id }, 409);
  const next = await send('POST', '/api/sessions/createSession', { ...body, time: '11.00' }, 201);
  await remove(`/api/sessions/deleteSession/${next.id}`);
  await send('PUT', `/api/sessions/updateSession/${session.id}`, body);
  check(true, 'Çakışan oturum engellendi, art arda oturuma ve kendi saatini korumaya izin verildi');
  await send('POST', '/api/sessions/createSession', { ...body, time: '15.00', capacity: 0 }, 400);
  const week = await get('/api/sessions/getWeekSessions?date=2031-03-09');
  check(week.length === 1 && week[0].id === session.id, 'Pazar günü seçilince aynı hafta geldi');

  const conflict = await remove(`/api/rooms/deleteRoom/${room.id}`, 409);
  check(conflict.detail.includes('1 oturum'), 'Oturumu olan salon silinemedi ve nedeni bildirildi');
  await remove(`/api/trainers/deleteTrainer/${trainer.id}`, 409);
  await remove(`/api/lesson-types/deleteLessonType/${lesson.id}`, 409);
  await send('PUT', `/api/sessions/updateSession/${session.id}`, { ...body, roomId: room2.id });
  await remove(`/api/rooms/deleteRoom/${room.id}`);
  check(true, 'Oturum başka salona taşınınca eski salon silinebildi');

  console.log('Oturum kaydı ve bekleme listesi');
  const third = await send('POST', '/api/members/createMember', { name: 'Test Bekleyen' }, 201);
  cleanup.push(`/api/members/deleteMember/${third.id}`);
  const registrations = `/api/sessions/getSessionMembers/${session.id}`;
  await send('POST', `/api/sessions/addSessionMember/${session.id}`, { memberId: first.id }, 201);
  await send('POST', `/api/sessions/addSessionMember/${session.id}`, { memberId: first.id }, 409);
  let list = await send('POST', `/api/sessions/addSessionMember/${session.id}`, { memberId: third.id }, 201);
  check(!list[0].isWaiting && list[1].isWaiting, 'Kontenjan dolunca ikinci üye bekleme listesine girdi');
  await remove(`/api/sessions/removeSessionMember/${session.id}/${first.id}`);
  list = await get(registrations);
  check(list.length === 1 && list[0].memberId === third.id && !list[0].isWaiting, 'Yer açılınca bekleyen üye kesin kayda geçti');
  check((await get(`/api/members/getMemberById/${first.id}`)).id === first.id, 'Kayıt kaldırıldı, üye ve oturum korundu');
  await remove(`/api/sessions/removeSessionMember/${session.id}/${first.id}`, 404);

  console.log('Aidat ve rapor');
  const report = () => get('/api/reports/getFinanceReport?range=month');
  const before = await report();
  const period = before.startDate.slice(0, 7);
  await send('PUT', `/api/members/updateMemberDue/${first.id}/${period}`, { amount: 1000, isPaid: true });
  await send('PUT', `/api/members/updateMemberDue/${third.id}/${period}`, { amount: 1000, isPaid: false });
  let after = await report();
  check(after.collectedTotal - before.collectedTotal === 1000 && after.pendingTotal - before.pendingTotal === 1000,
    'Biri ödenmiş, biri bekleyen iki 1.000 TL: tahsilat 1.000, bekleyen 1.000 arttı');
  const weekly = await get('/api/reports/getFinanceReport?range=week');
  check(weekly.days.length === 7 && weekly.collectedTotal >= 1000, 'Haftalık rapor yedi günü ve bugünkü ödemeyi içeriyor');
  await remove(`/api/members/deleteMember/${first.id}`, 409);
  check((await get(`/api/members/getMemberDues/${period}`)).filter((x) => [first.id, third.id].includes(x.memberId)).length === 2, 'Aidat listesi iki kaydı da gösterdi');
  await send('PUT', `/api/members/updateMemberDue/${first.id}/${period}`, { amount: 1000, isPaid: false });
  check((await get(`/api/members/getMemberDue/${first.id}/${period}`)).paidOn === null, 'Bekliyor durumuna dönünce ödeme tarihi silindi');
  for (const id of [first.id, third.id]) await remove(`/api/members/deleteMemberDue/${id}/${period}`);
  await remove(`/api/members/deleteMemberDue/${first.id}/${period}`, 404);
  after = await report();
  check(after.collectedTotal === before.collectedTotal && after.pendingTotal === before.pendingTotal, 'Hatalı aidatlar silinince toplamlar eski haline döndü');
  await get('/api/reports/getFinanceReport?range=year', 400);
  await get('/api/reports/getFinanceReport?range=week&date=9999-12-31', 400);

  console.log(`\nBAŞARILI: ${passed} kontrol geçti.`);
} catch (error) {
  console.error(`\n${error.message}`);
  process.exitCode = 1;
} finally {
  // Oturum, salon ve eğitmenden önce silinir. Daha önce silinmiş kayıt 404 döner, sorun değildir.
  for (const path of cleanup) await fetch(base + path, { method: 'DELETE' }).catch(() => {});
}
