#!/usr/bin/env node
'use strict';
/*
 * Сервер встреч для мультиплеера (Docs/Coop.md, шаг 6). Игроки в разных сетях не могут подключиться друг к другу сами,
 * поэтому оба стучатся сюда, а сервер соединяет их по коду. Содержимое пакетов он не читает и не хранит. Зависимостей нет.
 *
 *   GET /play/host            создать смену: придёт «CODE 123456», потом «GUEST <пропуск>» на каждого гостя
 *   GET /play/join/123456     гость; ответ 101 придёт, когда хост его впустит, 404 — такой смены нет
 *   GET /play/accept/<пропуск> хост открывает отдельное соединение для этого гостя
 *
 * Все запросы — с «Connection: Upgrade, Upgrade: gazon»; после ответа 101 идут просто байты. Запускать за nginx (README.md).
 */
const http = require('http');
const crypto = require('crypto');

const PORT = Number(process.env.PORT || 7780);
const HOST = process.env.HOST || '127.0.0.1';
const LIMITS = {
  rooms: 200,
  roomsPerAddress: 4,
  guestsPerRoom: 6,               // играют трое; запас на тех, кто переподключается
  triesPerMinute: 30,             // чтобы код нельзя было перебрать
  waitMs: 10000,                  // сколько гость ждёт хоста
  pingMs: 20000,
  silenceMs: 90000,
  bytesPerWindow: 4 * 1024 * 1024, // за windowMs в одну сторону; игре хватает сотой доли
  windowMs: 10000,
  requestMs: 5000,
};

const rooms = new Map();   // код → { socket, address, guests: Set }
const waiting = new Map(); // пропуск → { socket, head, code, timer }
const tries = new Map();   // адрес → сколько попыток в эту минуту

setInterval(() => tries.clear(), 60000).unref();

const log = (...parts) => console.log(new Date().toISOString(), ...parts);

function refuse(socket, status, text) {
  if (socket.destroyed) return;
  socket.end(`HTTP/1.1 ${status} ${text}\r\nConnection: close\r\nContent-Length: 0\r\n\r\n`);
}

const welcome = (socket) => socket.write('HTTP/1.1 101 Switching Protocols\r\nConnection: Upgrade\r\nUpgrade: gazon\r\n\r\n');

// Сервер слушает только nginx, поэтому адресу из заголовка можно верить.
const addressOf = (request) => String(request.headers['x-real-ip'] || request.socket.remoteAddress);

function tooMany(address) {
  const count = (tries.get(address) || 0) + 1;
  tries.set(address, count);
  return count > LIMITS.triesPerMinute;
}

function openRoom(socket, address) {
  let mine = 0;
  for (const room of rooms.values()) if (room.address === address) mine++;
  if (rooms.size >= LIMITS.rooms || mine >= LIMITS.roomsPerAddress) return refuse(socket, 503, 'Full');

  let code;
  do code = String(crypto.randomInt(100000, 1000000)); while (rooms.has(code));
  const room = { socket, address, guests: new Set() };
  rooms.set(code, room);
  welcome(socket);
  socket.write(`CODE ${code}\n`);
  const ping = setInterval(() => socket.write('PING\n'), LIMITS.pingMs);
  socket.resume(); // хосту сказать нечего, но конец соединения надо услышать
  socket.on('close', () => {
    clearInterval(ping);
    rooms.delete(code);
    // Те, кто уже играет, соединены отдельно и доиграют.
    log('смена закрыта, всего', rooms.size);
  });
  log('смена открыта, всего', rooms.size);
}

function join(socket, head, code) {
  const room = rooms.get(code);
  if (!room) return refuse(socket, 404, 'No such room');
  if (room.guests.size >= LIMITS.guestsPerRoom) return refuse(socket, 503, 'Full');

  room.guests.add(socket);
  const pass = crypto.randomBytes(16).toString('hex');
  const timer = setTimeout(() => {
    waiting.delete(pass);
    refuse(socket, 504, 'Host is silent');
  }, LIMITS.waitMs);
  waiting.set(pass, { socket, head, timer });
  socket.on('close', () => {
    room.guests.delete(socket);
    clearTimeout(timer);
    waiting.delete(pass);
  });
  room.socket.write(`GUEST ${pass}\n`);
}

function accept(socket, head, pass) {
  const guest = waiting.get(pass);
  if (!guest) return refuse(socket, 404, 'No such guest');
  waiting.delete(pass);
  clearTimeout(guest.timer);
  welcome(socket);
  welcome(guest.socket);
  if (guest.head.length) socket.write(guest.head);
  if (head.length) guest.socket.write(head);
  connect(socket, guest.socket);
  connect(guest.socket, socket);
}

/** Всё, что пришло от from, уходит в to; закрылся один — закрывается и другой. */
function connect(from, to) {
  let bytes = 0;
  const window = setInterval(() => { bytes = 0; }, LIMITS.windowMs);
  from.setTimeout(LIMITS.silenceMs, () => from.destroy());
  from.on('data', (chunk) => {
    bytes += chunk.length;
    if (bytes > LIMITS.bytesPerWindow) from.destroy();
  });
  from.on('close', () => {
    clearInterval(window);
    to.destroySoon();
  });
  from.pipe(to); // дочитает всё и закроет to сам
}

const server = http.createServer((request, response) => {
  // Обычным браузером — просто проверить, что жив.
  const alive = request.url === '/play/' || request.url === '/play/health';
  response.writeHead(alive ? 200 : 404, { 'Content-Type': 'text/plain; charset=utf-8', Connection: 'close' });
  response.end(alive ? `ok ${rooms.size}\n` : '');
});
server.headersTimeout = LIMITS.requestMs;
server.requestTimeout = LIMITS.requestMs;

server.on('upgrade', (request, socket, head) => {
  socket.on('error', () => socket.destroy()); // обрыв — обычное дело
  socket.on('end', () => socket.destroySoon()); // Node оставил бы вторую половину соединения открытой, и смена бы висела
  socket.setNoDelay(true);
  socket.setKeepAlive(true, 30000);
  const address = addressOf(request);
  const [, prefix, action, key = ''] = request.url.split('/');
  if (prefix !== 'play' || request.method !== 'GET' || String(request.headers.upgrade).toLowerCase() !== 'gazon') return refuse(socket, 400, 'Bad request');
  if (action === 'accept') return accept(socket, head, key); // пропуск не угадать, попыток не считаем
  if (tooMany(address)) return refuse(socket, 429, 'Slow down');
  if (action === 'host') return openRoom(socket, address);
  if (action === 'join' && /^\d{6}$/.test(key)) return join(socket, head, key);
  return refuse(socket, 404, 'Not found');
});

server.listen(PORT, HOST, () => log(`сервер встреч: ${HOST}:${PORT}`));
