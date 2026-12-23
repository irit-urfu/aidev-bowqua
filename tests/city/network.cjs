'use strict';

// Из корня проекта: $env:CITY_PORT=18013; node acceptance_tests/network.cjs
const { createServer } = require('node:http');
const { createReadStream } = require('node:fs');
const { randomUUID } = require('node:crypto');

function setup() {
  let requests = 0;
  window.fetch = async (url, options) => {
    const op = options.body.get('op');
    if (op === 'new') return Response.json({});
    if (op !== 'list') throw Error('Неожиданная операция ' + op);
    if (++requests === 2) throw new TypeError('Failed to fetch');
    return Response.json({ items: [{
      id: '80000000-0000-4000-8000-000000000001', name: 'Выходные',
      city: 'spb', count: 1, categories: ['museum']
    }] });
  };
  return () => requests;
}

async function test() {
  const visible = selector => [...document.querySelectorAll(selector)].filter(el =>
    el.getClientRects().length && getComputedStyle(el).visibility !== 'hidden');
  const tick = () => new Promise(done => setTimeout(done, 50));
  const list = () => visible('nav [data-op="list"]')[0];
  const cards = () => visible('#workspace article');
  const filters = () => visible('#workspace select');
  const button = text => visible('button').find(b => b.innerText.trim() === text);
  function check(ok, message) { if (!ok) throw Error(message); }
  function loaded(count) {
    check(requests() === count && cards().length === 1 && filters().length === 1,
      count === 1 ? 'Исходный список с фильтром не загрузился' : 'Повтор не вернул список с фильтром');
  }
  await tick();
  list().click();
  await tick();
  loaded(1);
  list().click();
  await tick();
  check(requests() === 2, 'Повторный переход не вызвал загрузку');
  check(document.body.innerText.includes('Не удалось загрузить маршруты'), 'Нет сообщения об обрыве связи');
  check(!cards().length && !filters().length && !button('Сбросить'), 'После обрыва остались карточки или фильтр');
  const retry = button('Повторить');
  check(retry && !retry.disabled, 'Недоступна кнопка Повторить');
  retry.click();
  await tick();
  loaded(3);
}

const port = Number(process.env.CITY_PORT || 18013);
const host = '127.0.0.1:' + port;
const result = '/result?key=' + randomUUID();
const page = `<!doctype html><meta charset="utf-8"><body>
  <input type="hidden" name="__RequestVerificationToken" value="test">
  <nav><button data-op="new">Создать</button><button data-op="list">Маршруты</button></nav>
  <p id="notice"></p><section id="workspace"></section>
  <script>
    const cities = {spb:'Санкт-Петербург, Россия',ekb:'Екатеринбург, Россия'},
      labels = {museum:'Музеи'}, roads = {};
    const requests = (${setup})();
  </script>
  <script src="/plan.js"></script>
  <script>
    const reportNetwork = message => navigator.sendBeacon('${result}', message);
    (${test})().then(() => reportNetwork('OK'), error => reportNetwork(error.message));
  </script>`;

const server = createServer((req, res) => {
  res.setHeader('Cache-Control', 'no-store');
  if (req.headers.host !== host) return res.writeHead(403).end();
  if (req.method === 'GET' && req.url === '/') {
    return res.writeHead(200, {'Content-Type':'text/html; charset=utf-8'}).end(page);
  }
  if (req.method === 'GET' && req.url === '/plan.js') {
    res.setHeader('Content-Type', 'text/javascript; charset=utf-8');
    return createReadStream('src/TravelItineraryPlanner.Web/wwwroot/plan.js')
      .on('error', () => finish('Не удалось открыть plan.js')).pipe(res);
  }
  if (req.method !== 'POST' || req.url !== result) return res.writeHead(404).end();
  let message = '';
  req.setEncoding('utf8');
  req.on('data', chunk => { message = (message + chunk).slice(0, 4096); });
  req.on('end', () => res.writeHead(204).end(() => finish(message)));
});
function finish(message) {
  clearTimeout(timer);
  server.close();
  server.closeAllConnections();
  if (message === 'OK') console.log('OK T-010. Восстановление списка после обрыва связи');
  else {
    console.error('T-010. ' + message);
    process.exitCode = 1;
  }
}
const timer = setTimeout(() => finish('Нет результата за 180 секунд'), 180000);
server.listen(port, '127.0.0.1', () => console.log('http://' + host + '/'));
