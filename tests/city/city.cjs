'use strict';

// Из корня проекта: node acceptance_tests/city.cjs
const { spawnSync } = require('node:child_process');
const { mkdtempSync, writeFileSync, rmSync } = require('node:fs');
const { tmpdir } = require('node:os');
const { join, resolve } = require('node:path');
const { pathToFileURL } = require('node:url');

function mockApi() {
  const calls = [];
  window.fixture = { calls, items: [], error: false };
  window.fetch = async (url, options) => {
    const op = options?.body?.get?.('op');
    calls.push(op || String(url));
    if (url !== '/plan?handler=Trip') throw Error('Неожиданный адрес ' + url);
    if (op === 'new') return Response.json({});
    if (op === 'list') {
      if (fixture.error) return Response.json({ error: 'Не удалось загрузить маршруты' });
      return Response.json({ items: fixture.items });
    }
    if (op === 'preview') return Response.json({
      preview: { mode: 'walk', days: [{ start: '10:00', minutes: 12, places: ['Музей'] }] }
    });
    throw Error('Неожиданная операция ' + op);
  };
}

async function acceptance() {
  const area = document.querySelector('#workspace');
  const all = selector => [...area.querySelectorAll(selector)];
  const visible = node => Boolean(node?.getClientRects().length) &&
    getComputedStyle(node).visibility !== 'hidden';
  const clean = text => text.trim().replace(/\s+/g, ' ');
  const tick = () => new Promise(done => setTimeout(done, 30));
  function check(ok, message) {
    if (!ok) throw Error(message);
  }
  async function click(button, message) {
    check(visible(button) && !button.disabled, message);
    button.click();
    await tick();
  }
  const nav = op => click(document.querySelector('nav [data-op="' + op + '"]'),
    'Недоступна кнопка ' + op);
  const cards = () => all('article').filter(visible);
  const opening = card => card.querySelector('[data-op="open"]')?.dataset.id;
  const reset = () => all('button').find(b => visible(b) && clean(b.innerText) === 'Сбросить');
  const label = select => {
    const ids = select.getAttribute('aria-labelledby');
    if (ids) return ids.split(/\s+/).map(id => document.getElementById(id)?.innerText).join(' ');
    if (select.hasAttribute('aria-label')) return select.getAttribute('aria-label');
    return [...select.labels].map(el => {
      const copy = el.cloneNode(true);
      copy.querySelectorAll('select').forEach(node => node.remove());
      return copy.textContent;
    }).join(' ');
  };
  const filters = () => all('select').filter(s => visible(s) && /^Город:?$/.test(clean(label(s))));
  const everything = 'Все города';
  function filter() {
    const matches = filters();
    check(matches.length === 1 && !matches[0].disabled, 'Нужен один доступный список Город');
    return matches[0];
  }
  function expectCards(rows) {
    const shown = cards();
    check(shown.length === rows.length && rows.every((row, i) => opening(shown[i]) === row.id),
      'Неверный состав или порядок карточек. Ожидались ' + rows.map(r => r.name).join(', '));
  }
  function expectList(rows) {
    expectCards(rows);
    const select = filter();
    const expected = [everything, ...new Set(rows.map(r => cities[r.city]))];
    const names = [...select.options].map(o => clean(o.label));
    check(names.length === expected.length && expected.every(name => names.includes(name)),
      'Неверные варианты городов ' + names.join(', '));
    check(clean(select.selectedOptions[0]?.label ?? '') === everything, 'Ожидался выбор Все города');
    check(reset(), 'Нет кнопки Сбросить');
    for (const control of [select, reset()]) {
      check(control.getBoundingClientRect().top < cards()[0].getBoundingClientRect().top,
        'Фильтр должен быть над карточками');
    }
  }
  function expectNoFilter() {
    check(!all('select').some(visible) && !reset(), 'При отсутствии списка виден фильтр');
    expectCards([]);
  }
  async function choose(name, rows) {
    const select = filter();
    const option = [...select.options].find(o => clean(o.label) === name);
    check(option && !option.disabled, 'Нельзя выбрать ' + name);
    select.selectedIndex = option.index;
    for (const event of ['input', 'change']) select.dispatchEvent(new Event(event, { bubbles: true }));
    await tick();
    check(clean(filter().selectedOptions[0]?.label ?? '') === name, 'Выбор потерян ' + name);
    expectCards(rows);
  }
  const row = (n, city, name) => ({
    id: '80000000-0000-4000-8000-' + String(n).padStart(12, '0'),
    name, city, count: 1, categories: ['museum']
  });
  const a = row(1, 'spb', 'Выходные');
  const b = row(2, 'ekb', 'Выходные');
  const c = row(3, 'spb', 'Екатеринбург в живописи');
  const rows = [a, b, c];
  const preview = card => card.querySelector('[data-op="preview"]');
  function expectExpanded() {
    const card = cards().find(el => opening(el) === b.id);
    const panel = card?.querySelector('.preview');
    check(visible(panel) && panel.innerText.includes('Музей') &&
      preview(card)?.getAttribute('aria-expanded') === 'true', 'Потерян предпросмотр маршрута');
  }

  await tick();
  fixture.items = rows;
  await nav('list');
  expectList(rows);
  await click(preview(cards()[1]), 'Недоступен предпросмотр');
  expectExpanded();
  const before = fixture.calls.length;
  await choose(cities.spb, [a, c]);
  await choose(everything, rows);
  expectExpanded();
  await choose(cities.ekb, [b]);
  await click(reset(), 'Не работает Сбросить');
  expectList(rows);
  expectExpanded();
  await choose(cities.spb, [a, c]);
  check(fixture.calls.length === before, 'Фильтрация или сброс вызвали сетевой запрос');
  await nav('new');
  await nav('list');
  expectList(rows);

  await nav('new');
  fixture.items = [a, c];
  await nav('list');
  expectList([a, c]);
  await choose(cities.spb, [a, c]);
  fixture.error = true;
  await nav('list');
  check(document.body.innerText.includes('Не удалось загрузить маршруты'), 'Нет сообщения об ошибке');
  expectNoFilter();
  fixture.error = false;
  fixture.items = [b];
  await click([...document.querySelectorAll('button')].find(el => clean(el.innerText) === 'Повторить'),
    'Нет кнопки Повторить');
  expectList([b]);
  await nav('new');
  fixture.items = [];
  await nav('list');
  check(document.body.innerText.includes('У вас пока нет маршрутов'), 'Нет сообщения о пустом списке');
  expectNoFilter();
}

const chrome = String.raw`C:\Program Files\Google\Chrome\Application\chrome.exe`;
const source = pathToFileURL(resolve('src/TravelItineraryPlanner.Web/wwwroot/plan.js'));
function html(scriptUrl, resultUrl = '') {
  return `<!doctype html><meta charset="utf-8"><body>
    <input type="hidden" name="__RequestVerificationToken" value="test">
    <nav><button data-op="new">Создать</button><button data-op="list">Маршруты</button></nav>
    <p id="notice"></p><section id="workspace"></section>
    <script>
      const cities = {spb:'Санкт-Петербург, Россия',ekb:'Екатеринбург, Россия'},
        labels = {museum:'Музеи'}, roads = {};
      (${mockApi})();
    </script>
    <script src="${scriptUrl}"></script>
    <script>
      function report(message) {
        document.body.dataset.result = encodeURIComponent(message);
        const target = ${JSON.stringify(resultUrl)};
        if (target) navigator.sendBeacon(target, message);
      }
      (${acceptance})().then(() => report('OK'), error => report(error.message));
    </script>`;
}

function headless(temp) {
  const page = join(temp, 'index.html');
  writeFileSync(page, html(source.href));
  const run = spawnSync(chrome, [
    '--headless', '--disable-background-networking', '--no-first-run', '--no-default-browser-check',
    '--user-data-dir=' + join(temp, 'profile'), '--dump-dom', '--virtual-time-budget=5000',
    pathToFileURL(page).href
  ], { encoding: 'utf8', timeout: 30000, windowsHide: true });
  if (run.error) throw run.error;
  if (run.status !== 0) throw Error('Chrome завершился с кодом ' + run.status);
  const result = run.stdout.match(/<body[^>]* data-result="([^"]*)"/);
  if (!result) throw Error('Chrome не вернул результат тестов');
  return decodeURIComponent(result[1]);
}

// CITY_PORT=18012 для ручного открытия страницы в браузере.
function manual(port) {
  const { createServer } = require('node:http');
  const { createReadStream } = require('node:fs');
  const resultUrl = '/result?key=' + require('node:crypto').randomUUID();
  const address = '127.0.0.1:' + port;
  return new Promise((resolveResult, reject) => {
    const server = createServer((req, res) => {
      res.setHeader('Cache-Control', 'no-store');
      if (req.headers.host !== address) return res.writeHead(403).end();
      if (req.method === 'GET' && req.url === '/') {
        res.setHeader('Content-Type', 'text/html; charset=utf-8');
        return res.end(html('/plan.js', resultUrl));
      }
      if (req.method === 'GET' && req.url === '/plan.js') {
        res.setHeader('Content-Type', 'text/javascript; charset=utf-8');
        return createReadStream(source).on('error', () => {
          res.writeHead(404).end();
          finish(new Error('Не удалось открыть plan.js'));
        }).pipe(res);
      }
      if (req.method !== 'POST' || req.url !== resultUrl) return res.writeHead(404).end();
      let message = '';
      req.setEncoding('utf8');
      req.on('data', chunk => { message = (message + chunk).slice(0, 4096); });
      req.on('end', () => {
        res.writeHead(204).end(() => finish(null, message));
      });
    });
    function finish(error, message) {
      clearTimeout(timer);
      server.close();
      server.closeAllConnections();
      if (error) reject(error);
      else resolveResult(message);
    }
    const timer = setTimeout(() => finish(new Error('Нет результата за 180 секунд')), 180000);
    server.once('error', finish);
    server.listen(port, '127.0.0.1', () => console.log('http://' + address + '/'));
  });
}

async function runTests() {
  if (process.env.CITY_PORT) return manual(Number(process.env.CITY_PORT));
  const temp = mkdtempSync(join(tmpdir(), 'city-test-'));
  try {
    return headless(temp);
  } finally {
    rmSync(temp, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
  }
}

runTests().then(message => {
  if (message !== 'OK') throw Error(message);
  console.log('OK T-010. Фильтр по городу, предпросмотр, пустой список и повтор загрузки');
}).catch(error => {
  console.error('T-010. ' + error.message);
  process.exitCode = 1;
});
