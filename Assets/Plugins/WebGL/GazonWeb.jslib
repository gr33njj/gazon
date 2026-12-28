// Браузерная часть игры: потолок кадров, журнал для разбора вылетов, сообщение при потере видеокарты.
// Вызывается из Assets/Scripts/Core/WebRuntime.cs. Журнал лежит только в браузере игрока, наружу не уходит; скачать — F8.
mergeInto(LibraryManager.library, {
  GazonWebStart: function (infoPtr) {
    if (window.gazonWeb) return;
    var KEEP = 20000, PERIOD = 5000; // строк в журнале (больше суток игры) и мс между записями
    var g = window.gazonWeb = { fps: 0, status: '', frames: 0, worst: 0, last: 0, due: 0, lost: false, queue: [], db: null };

    // ---------- Журнал: IndexedDB с durability strict просит браузер дождаться записи на диск, иначе последние секунды пропали бы при перезагрузке
    function flush() {
      if (!g.db || !g.queue.length) return;
      var rows = g.queue; g.queue = [];
      try {
        var store = g.db.transaction('log', 'readwrite', { durability: 'strict' }).objectStore('log');
        rows.forEach(function (r) { store.add(r).onsuccess = function (e) {
          if (e.target.result % 500 === 0) store.delete(IDBKeyRange.upperBound(e.target.result - KEEP));
        }; });
      } catch (e) { console.warn('Журнал не записан: ' + e); }
    }
    g.log = function (kind, text) {
      var d = new Date(), at = new Date(d - d.getTimezoneOffset() * 60000).toISOString().slice(0, 23).replace('T', ' ');
      g.queue.push(at + ' | ' + kind + ' | ' + text);
      if (g.queue.length > 200) g.queue.shift();
      flush();
    };
    try {
      var open = indexedDB.open('gazon-log', 1);
      open.onupgradeneeded = function () { open.result.createObjectStore('log', { autoIncrement: true }); };
      open.onsuccess = function () { g.db = open.result; flush(); };
      open.onerror = function () { console.warn('Журнал недоступен: ' + open.error); };
    } catch (e) { console.warn('Журнал недоступен: ' + e); }

    g.download = function () {
      if (!g.db) return;
      g.db.transaction('log').objectStore('log').getAll().onsuccess = function (e) {
        var a = document.createElement('a');
        a.href = URL.createObjectURL(new Blob([e.target.result.join('\r\n')], { type: 'text/plain;charset=utf-8' }));
        a.download = 'gazon-log.txt';
        a.click();
        setTimeout(function () { URL.revokeObjectURL(a.href); }, 10000);
      };
    };
    window.addEventListener('keydown', function (e) { if (e.code === 'F8') { e.preventDefault(); g.download(); } }, true);

    // ---------- Потолок кадров. Application.targetFrameRate здесь не годится: Unity считает любой монитор 60-герцовым,
    // и на 144 Гц «60» превратились бы в 144. Скрытую вкладку браузер останавливает сам, это здесь сохраняется.
    // Кадр выдаём сразу всем, кто его просил: рядом с игрой Unity крутит ещё замер частоты монитора, и по одному они отбирали бы кадры друг у друга.
    var raf = window.requestAnimationFrame.bind(window), waiting = [], asked = false, lastId = 0, tick = 0, period = 0;
    function step(t) {
      if (g.lost) return; // рисовать некуда, крутить игру вхолостую незачем
      var gap = g.fps > 0 ? 1000 / g.fps : 0, passed = t - tick;
      if (tick && passed > 1 && (!period || passed < period * 1.5)) period = period ? period * 0.95 + passed * 0.05 : passed;
      tick = t;
      if (gap && t < g.due - 1) { raf(step); return; }
      // На 60, 120 и 240 Гц в кадр укладывается целое число обновлений монитора: ждём ровно столько от этого кадра.
      // Иначе за опоздавшим кадром следующий шёл бы раньше срока, и движение дёргалось бы дважды.
      var ticks = period ? gap / period : 0, even = Math.round(ticks);
      g.due = even && Math.abs(ticks - even) < 0.05 * even ? t + gap - period / 2
        : t - g.due > gap ? t + gap : g.due + gap;
      if (g.last) g.worst = Math.max(g.worst, t - g.last);
      g.last = t;
      g.frames++;
      var now = waiting;
      waiting = []; asked = false;
      now.forEach(function (w) {
        try { w.callback(t); } catch (e) { setTimeout(function () { throw e; }); } // ошибка одного не должна останавливать остальных
      });
    }
    window.requestAnimationFrame = function (callback) {
      waiting.push({ id: ++lastId, callback: callback });
      if (!asked) { asked = true; raf(step); }
      return lastId;
    };
    window.cancelAnimationFrame = function (id) { waiting = waiting.filter(function (w) { return w.id !== id; }); };

    // ---------- Что пишем
    var canvas = Module.canvas || document.querySelector('canvas'), since = performance.now();
    var info = UTF8ToString(infoPtr), id = String(Date.now());
    try {
      if (localStorage.getItem('gazon-open')) g.log('ВНИМАНИЕ', 'прошлый запуск не закрыт штатно: вылет, перезагрузка или вторая вкладка');
      localStorage.setItem('gazon-open', id);
    } catch (e) { /* хранилище запрещено настройками браузера */ }
    g.log('старт', info + ' | ' + navigator.userAgent + ' | экран ' + screen.width + 'x' + screen.height + ' dpr ' + devicePixelRatio);

    setInterval(function () {
      var now = performance.now(), js = performance.memory ? Math.round(performance.memory.usedJSHeapSize / 1048576) : '?';
      g.log('игра', 'fps ' + (g.frames * 1000 / (now - since)).toFixed(1) + ' потолок ' + g.fps + ' худший кадр ' + Math.round(g.worst) + ' мс | холст '
        + canvas.width + 'x' + canvas.height + ' | память игры ' + Math.round(HEAPU8.length / 1048576) + ' МБ, страницы ' + js + ' МБ | ' + g.status
        + (document.hidden ? ' | вкладка скрыта' : ''));
      since = now; g.frames = 0; g.worst = 0;
    }, PERIOD);

    document.addEventListener('visibilitychange', function () { g.last = 0; g.log('вкладка', document.hidden ? 'скрыта' : 'видна'); });
    window.addEventListener('error', function (e) { g.log('ошибка', e.message + ' ' + (e.filename || '') + ':' + e.lineno); });
    window.addEventListener('unhandledrejection', function (e) { g.log('ошибка', String(e.reason)); });
    window.addEventListener('pagehide', function () {
      g.log('конец', 'страница закрыта');
      try { if (localStorage.getItem('gazon-open') === id) localStorage.removeItem('gazon-open'); } catch (e) { /* см. выше */ }
    });

    // ---------- Видеокарта сбросилась. Unity после этого рисовать не умеет, поэтому честно просим обновить страницу.
    canvas.addEventListener('webglcontextlost', function (e) {
      g.lost = true;
      g.log('WEBGL', 'контекст потерян: ' + (e.statusMessage || 'причину браузер не назвал') + ' | ' + g.status);
      if (document.pointerLockElement) document.exitPointerLock();
      var box = document.createElement('div');
      box.id = 'gazon-lost';
      box.style.cssText = 'position:fixed;inset:0;z-index:9999;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;'
        + 'padding:24px;text-align:center;background:#14161c;color:#fff;font:18px/1.5 sans-serif';
      ['Видеокарта ушла на перекур и не вернулась. Обнови страницу (F5): день начнётся заново, прошлые дни сохранены.',
        'The graphics card went for a smoke and never came back. Reload the page (F5): the day restarts, previous days are saved.',
        'F8 — скачать журнал для разработчиков / download the log for the developers'].forEach(function (line) {
        var p = document.createElement('div'); p.textContent = line; box.appendChild(p);
      });
      (document.fullscreenElement || document.body).appendChild(box);
    });
  },

  GazonWebFrameLimit: function (fps) { if (window.gazonWeb) window.gazonWeb.fps = fps; },
  GazonWebStatus: function (textPtr) { if (window.gazonWeb) window.gazonWeb.status = UTF8ToString(textPtr); },
  GazonWebLog: function (textPtr) { if (window.gazonWeb) window.gazonWeb.log('ошибка игры', UTF8ToString(textPtr)); }
});
