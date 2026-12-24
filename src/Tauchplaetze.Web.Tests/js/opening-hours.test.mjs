import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { test } from 'node:test';

const { openState, swissTime } = createRequire(import.meta.url)('../../Tauchplaetze.Web/wwwroot/js/opening-hours.js');

const text = { textOpen: 'offen', textUntil: 'offen bis {0}', textToday: 'öffnet heute {0}', textDay: 'öffnet {0} {1}', textClosed: 'geschlossen' };
const allDay = [[0, 1440]];

// Acht Tage ab Donnerstag, 24.12.2026. Tage ohne Eintrag sind geschlossen.
const days = (windows) => Array.from({ length: 8 }, (_, i) => ({ date: new Date(Date.UTC(2026, 11, 24 + i)).toISOString().slice(0, 10), windows: windows[i] ?? [] }));
const at = (day, hour, minute = 0) => ({ date: `2026-12-${day}`, minutes: hour * 60 + minute });
const show = (windows, now) => openState(days(windows), now, text, 'de');

test('Beginn zählt als offen, Ende als geschlossen', () => {
  const shop = { 0: [[540, 720], [810, 1110]] };
  assert.deepEqual(show(shop, at(24, 9)), { open: true, text: 'offen bis 12:00' });
  assert.deepEqual(show(shop, at(24, 12)), { open: false, text: 'öffnet heute 13:30' });
  assert.deepEqual(show(shop, at(24, 18, 30)), { open: false, text: 'geschlossen' });
});

test('Ein Ende um Mitternacht heisst 24:00, eine Öffnung um Mitternacht 00:00', () => {
  assert.equal(show({ 0: [[540, 1440]] }, at(24, 23, 59)).text, 'offen bis 24:00');
  assert.equal(show({ 1: allDay }, at(24, 20)).text, 'öffnet Freitag 00:00');
});

test('Zeiten über Mitternacht hinweg sind eine Spanne', () => {
  assert.equal(show({ 0: [[1080, 1440]], 1: [[0, 120]] }, at(24, 23)).text, 'offen bis 02:00');
});

test('Rund um die Uhr hat kein Ende, ausser am Tag vor einer Ausnahme', () => {
  const always = Object.fromEntries(Array.from({ length: 8 }, (_, i) => [i, allDay]));
  assert.equal(show(always, at(24, 12)).text, 'offen');
  assert.equal(show({ ...always, 1: [] }, at(24, 12)).text, 'offen bis 24:00');
  assert.equal(show(always, at(31, 12)).text, 'offen');
});

test('Der nächste Termin in genau einer Woche nennt das Datum', () => {
  const thursdays = { 0: [[540, 720]], 7: [[540, 720]] };
  assert.equal(show(thursdays, at(24, 20)).text, 'öffnet Donnerstag, 31.12. 09:00');
  assert.equal(show(thursdays, at(25, 20)).text, 'öffnet Donnerstag 09:00');
});

test('Ein lange offener Tab behauptet nichts, was die Tage nicht hergeben', () => {
  const thursdays = { 0: [[540, 720]], 7: [[540, 720]] };
  assert.equal(show(thursdays, at(31, 20)), null);
  assert.equal(openState(days(thursdays), { date: '2027-01-01', minutes: 0 }, text, 'de'), null);
});

test('Es gilt die Schweizer Zeit, im Winter und im Sommer', () => {
  assert.deepEqual(swissTime(new Date('2026-12-24T23:30:00Z')), { date: '2026-12-25', minutes: 30 });
  assert.deepEqual(swissTime(new Date('2026-07-01T22:30:00Z')), { date: '2026-07-02', minutes: 30 });
});
