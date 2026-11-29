// Клієнт Ticketing System: звертається до API на іншому домені (потрібен CORS)
const API = (window.API_BASE || 'http://localhost:5080').replace(/\/$/, '');
const $ = (s) => document.querySelector(s);
document.getElementById('api').textContent = API;

function show(text, ok = true) {
  const m = $('#message');
  m.textContent = text;
  m.className = ok ? 'ok' : 'err';
}

async function call(path, options = {}) {
  const res = await fetch(API + path, {
    ...options,
    headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
  });
  const text = await res.text();
  const body = text ? JSON.parse(text) : null;
  if (!res.ok) {
    const details = body?.errors ? Object.values(body.errors).flat().join(' ') : (body?.detail || '');
    throw new Error(`${res.status} ${body?.title || res.statusText}. ${details}`.trim());
  }
  return body;
}

const fmt = (d) => new Date(d).toLocaleString('uk-UA', { dateStyle: 'medium', timeStyle: 'short' });

async function loadHealth() {
  try {
    const h = await call('/health');
    $('#health').textContent = h.status;
    $('#health').className = 'badge ' + (h.status === 'Healthy' ? 'good' : 'bad');
  } catch (e) {
    $('#health').textContent = 'недоступний';
    $('#health').className = 'badge bad';
  }
}

async function loadVenues() {
  const venues = await call('/api/Venues');
  $('#venues tbody').innerHTML = venues.map(v =>
    `<tr><td>${v.venue_id}</td><td>${v.name}</td><td>${v.city}</td><td>${v.seats}</td>` +
    `<td>${v.events_count}</td><td>${v.tickets_sold}</td></tr>`).join('');
  $('#venue-select').innerHTML = venues.map(v =>
    `<option value="${v.venue_id}">${v.name}, ${v.city} (${v.seats} місць)</option>`).join('');
}

async function loadEvents() {
  const events = await call('/api/Events');
  $('#events tbody').innerHTML = events.map(e =>
    `<tr><td>${e.display_name}</td><td>${e.venue}</td><td>${fmt(e.starts_at)}</td>` +
    `<td>${e.status}</td><td>${e.tickets_sold} / ${e.tickets_left}</td>` +
    `<td><button class="del" data-id="${e.event_id}" title="Видалити">✕</button></td></tr>`).join('');
}

async function reload() {
  await Promise.all([loadHealth(), loadVenues(), loadEvents()]);
}

$('#venue-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const f = new FormData(ev.target);
  try {
    const v = await call('/api/Venues', { method: 'POST', body: JSON.stringify({
      name: f.get('name'), city: f.get('city'), seats: Number(f.get('seats')) }) });
    show(`Майданчик «${v.name}» створено (Id ${v.venue_id}).`);
    ev.target.reset();
    await reload();
  } catch (e) { show(e.message, false); }
});

$('#event-form').addEventListener('submit', async (ev) => {
  ev.preventDefault();
  const f = new FormData(ev.target);
  try {
    const e = await call('/api/Events', { method: 'POST', body: JSON.stringify({
      title: f.get('title'), venueId: Number(f.get('venueId')), category: f.get('category'),
      startsAt: f.get('startsAt'), capacity: Number(f.get('capacity')), basePrice: Number(f.get('basePrice')) }) });
    show(`Захід «${e.display_name}» створено, статус ${e.status}.`);
    ev.target.reset();
    await reload();
  } catch (e) { show(e.message, false); }
});

$('#events').addEventListener('click', async (ev) => {
  const btn = ev.target.closest('button.del');
  if (!btn) return;
  try {
    await call('/api/Events/' + btn.dataset.id, { method: 'DELETE', headers: { 'X-Api-Key': $('#admin-key').value } });
    show('Захід видалено.');
    await reload();
  } catch (e) { show(e.message, false); }
});

reload().catch(e => show('Не вдалося завантажити дані: ' + e.message, false));
