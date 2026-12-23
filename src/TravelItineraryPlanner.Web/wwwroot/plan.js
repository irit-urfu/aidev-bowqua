const $ = selector => document.querySelector(selector);
const root = $('#workspace');
const statusLine = $('#notice');
const tab = crypto.randomUUID();
const token = $('input[name=__RequestVerificationToken]').value;
let trip, editing, day = 0, busy = false;

function button(op, title, data = '') {
    return `<button type="button" data-op="${op}" ${data}>${title}</button>`;
}

async function request(op, args = {}) {
    const response = await fetch('/plan?handler=Trip', {
        method: 'POST',
        body: new URLSearchParams({op, tab, ...args, __RequestVerificationToken: token})
    });
    if (response.redirected || response.status === 400) location.assign('/login');
    if (!response.ok) throw new Error();
    return response.json();
}

function settings(previous) {
    root.innerHTML = `<h1>Создать маршрут</h1>
    <form id="settings" novalidate>
        <label for="city">Город</label>
        <input id="city" autocomplete="off" placeholder="Начните вводить название">
        <div id="options"></div><small id="city-error"></small>
        <label for="days">Количество дней</label>
        <input id="days" inputmode="numeric" placeholder="От 1 до 14"><small id="days-error"></small>
        <fieldset><legend>Интересы</legend>${Object.entries(labels).map(([id,name]) =>
            `<label><input type="checkbox" name="interest" value="${id}"> ${name}</label>`).join('')}</fieldset>
        <small id="categories-error"></small>
        <fieldset><legend>Способ передвижения</legend>
        <label><input type="radio" name="mode" value="walk"> Пешком</label>
        <label><input type="radio" name="mode" value="car"> Автомобиль</label></fieldset>
        <small id="mode-error"></small>
        <div class="times"></div><small id="times-error"></small>
        <button id="generate">Сгенерировать маршрут</button>
        ${previous ? button('back','Вернуться к маршруту') : ''}
    </form>`;
    const city = $('#city');
    city.oninput = () => {
        city.dataset.id = '';
        const q = city.value.trim().toLowerCase();
        $('#options').innerHTML = q ? Object.entries(cities)
            .filter(([,name]) => name.toLowerCase().startsWith(q))
            .map(([id,name]) => button('city',name,`data-id="${id}"`)).join('') : '';
    };
    const days = $('#days');
    days.oninput = () => {
        const times = $('.times');
        const n = Number(days.value);
        const count = Number.isInteger(n) && n >= 1 && n <= 14 ? n : 0;
        while (times.children.length > count) times.lastChild.remove();
        while (times.children.length < count)
            times.insertAdjacentHTML('beforeend',`<label>Начало · день ${times.children.length+1}
                <input type="time" value="09:00"></label>`);
    };
    if (previous) {
        city.dataset.id = previous.city;
        city.value = cities[previous.city];
        days.value = previous.days.length;
        days.oninput();
        document.querySelectorAll('.times input').forEach((el,i) => el.value = previous.days[i].start);
        for (const id of [...previous.categories,previous.mode]) $(`input[value="${id}"]`).checked = true;
    }
    $('#settings').onsubmit = event => {
        event.preventDefault();
        document.querySelectorAll('small').forEach(el => el.textContent = '');
        run('generate',{
            city: city.dataset.id || '', days: days.value,
            categories: [...document.querySelectorAll('[name=interest]:checked')].map(e => e.value).join(','),
            mode: $('[name=mode]:checked')?.value || '',
            times: [...document.querySelectorAll('.times input')].map(e => e.value).join(',')
        });
    };
}

function map(d) {
    if (!d.places.length) return '';
    const streets = roads[trip.city];
    const nodes = d.places.length > 1 ? [...d.places,...(d.paths||[]).flatMap(p=>p.points)] : streets.flat();
    const left = Math.min(...nodes.map(p=>p.lon)), top = Math.max(...nodes.map(p=>p.lat));
    const scale = Math.min(440/Math.max(.0001,Math.max(...nodes.map(p=>p.lon))-left),
        310/Math.max(.0001,(top-Math.min(...nodes.map(p=>p.lat)))*2));
    const xy = p => [30+(p.lon-left)*scale,30+(top-p.lat)*scale*2];
    const line = points => `<polyline points="${points.map(xy).join(' ')}"/>`;
    return `<aside><h3>Карта дня</h3><div class="canvas">
    <svg viewBox="0 0 500 380" aria-label="Схема пути по городу">
        <g fill="none" stroke="#fff" stroke-width="13">${streets.map(line).join('')}</g>
        <g fill="none" stroke="#138a78" stroke-width="6" stroke-linejoin="round">${(d.paths||[]).map(p=>line(p.points)).join('')}</g>
        ${d.places.map((p,i)=>`<g role="button" tabindex="0" aria-label="${p.name}" data-op="pin" data-id="${p.id}"
            transform="translate(${xy(p)})"><circle r="19" fill="#172d2b" stroke="white" stroke-width="3"/>
            <text text-anchor="middle" y="7" font-size="21" fill="white">${i+1}</text></g>`).join('')}
    </svg></div>
    ${button('zoom','Изменить масштаб')}<p>Учебная схема. Нажмите на номер, чтобы открыть карточку.</p></aside>`;
}

function render() {
    const d = trip.days[day];
    const controls = (p,i) => {
        const action = (op,title) => button(op,title,`data-place="${p.id}"`);
        return `<div class="actions">${i ? action('up','Выше') : ''}
        ${i+1<d.places.length ? action('down','Ниже') : ''}${action('remove','Удалить')}</div>`;
    };
    root.innerHTML = `<h1>${editing?'Редактирование':trip.id?'Сохранённый маршрут':'Ваш маршрут'}</h1>
        <h2>${trip.name}</h2><p>Дней: ${trip.days.length} · Мест: ${trip.days.flatMap(t=>t.places).length}
        · ${trip.mode==='walk'?'Пешком':'На автомобиле'}</p>
        <div class="actions">${trip.days.map((_,i)=>button('day','День '+(i+1),
            `data-index="${i}" aria-pressed="${day===i}"`)).join('')}</div>
        <p>Начало в ${d.start} · ${d.minutes===null?'Путь не рассчитан':'Время перемещения: '+d.minutes+' мин'}</p>
        <div class="split"><div>${d.places.map((p,i)=>`<article>
            <details id="place-${p.id}"><summary>${i+1}. ${p.name}</summary>
            <p>${p.address}</p>${p.categories.map(c=>labels[c]).join(', ')}
            <p>${p.description||'Описание отсутствует'}</p>
            ${p.photo?`<img src="${p.photo}" alt="${p.name}">`:'<div class="photo">Фото отсутствует</div>'}</details>
            ${editing?controls(p,i):''}</article>`).join('')||'Для этого дня достопримечательности не найдены'}
        ${editing?'<label for="search">Добавить место</label><input id="search" placeholder="Минимум две буквы"><div id="matches"></div>':''}
        </div>${map(d)}</div>
        <div class="actions bottom">
        ${!trip.complete?button('retry','Повторить расчёт'):''}
        ${editing?button('cancel','Отменить изменения'):button('edit','Редактировать маршрут')}
        ${!trip.id&&!editing?button('settings','Изменить параметры'):''}
        ${(editing||!trip.id)&&trip.complete&&trip.days.some(x=>x.places.length)?
            button('save',editing?'Сохранить изменения':'Сохранить маршрут'):''}</div>`;
    if (editing) $('#search').oninput = async event => {
        const input = event.target, q = input.value.trim();
        $('#matches').replaceChildren();
        if (q.length < 2) return;
        try {
            const {items} = await request('search',{q});
            if (input.isConnected && q === input.value.trim())
                $('#matches').innerHTML = items.map(p=>button('add',p.name,`data-place="${p.id}"`)).join('') || 'Ничего не найдено';
        } catch { statusLine.textContent = 'Не удалось выполнить поиск'; }
    };
}

function savedRoute(item) {
    const data = `data-id="${item.id}"`;
    const panel = 'preview-'+item.id;
    return `<article>
        <div class="route-heading">
            ${button('open',item.name,data)}
            ${button('preview','Кратко',`${data} aria-expanded="false" aria-controls="${panel}"`)}
        </div>
        <p>${cities[item.city]} · Дней: ${item.count} · ${item.categories.map(c=>labels[c]).join(', ')}</p>
        <div class="preview" id="${panel}" hidden></div>
    </article>`;
}

function cityFilter(items) {
    const cards = root.querySelectorAll('article');
    cards[0].insertAdjacentHTML('beforebegin', `<div class="actions city-filter">
        <label for="route-city">Город</label>
        <select id="route-city"><option value="">Все города</option></select>
        <button type="button">Сбросить</button>
    </div>`);
    const select = $('#route-city');
    for (const city of new Set(items.map(item => item.city)))
        select.add(new Option(cities[city], city));

    function apply() {
        cards.forEach((card, i) => {
            card.hidden = select.value !== '' && items[i].city !== select.value;
        });
    }
    select.onchange = apply;
    $('.city-filter button').onclick = () => {
        select.value = '';
        apply();
    };
}

function showPreview(control, preview) {
    const panel = document.getElementById(control.getAttribute('aria-controls'));
    panel.replaceChildren();
    if (preview) {
        const mode = document.createElement('strong');
        mode.textContent = preview.mode==='walk'?'Пешком':'На автомобиле';
        panel.append(mode);
        preview.days.forEach((d,i) => {
            const row = document.createElement('div');
            const heading = document.createElement('strong');
            heading.textContent = `День ${i+1} · ${d.start} · ${d.minutes} мин в пути`;
            row.append(heading, d.places.join(' → ') || 'Нет достопримечательностей');
            panel.append(row);
        });
    }
    panel.hidden = !preview;
    control.textContent = preview?'Свернуть':'Кратко';
    control.setAttribute('aria-expanded',String(!!preview));
}

async function run(op,args={},control) {
    if (busy) return;
    busy = true;
    statusLine.textContent = op==='generate'?'Генерируем маршрут…':'Загрузка…';
    document.querySelectorAll('button').forEach(b=>b.disabled=true);
    try {
        if (op==='list') root.innerHTML = '<h1>Мои маршруты</h1>';
        const res = await request(op,args).catch(error => {
            if (op==='list') return {error:'Не удалось загрузить маршруты'};
            throw error;
        });
        statusLine.textContent = res.error || (op==='save'?'Маршрут сохранён':'');
        if (op==='preview') {
            if (res.preview) showPreview(control,res.preview);
            else control.textContent='Повторить';
            return;
        }
        if (res.fields) {
            for (const [field,message] of Object.entries(res.fields)) $('#'+field+'-error').textContent = message;
            return;
        }
        if (op==='new') { trip=null; settings(); return; }
        if (op==='list') {
            const resume = trip && editing ? button('back','Вернуться к редактированию') : '';
            const list = res.error ? button('list','Повторить') :
                res.items.map(savedRoute).join('')||'<p>У вас пока нет маршрутов</p>'+button('new','Создать маршрут');
            root.innerHTML = '<h1>Мои маршруты</h1>'+resume+list;
            if (!res.error && res.items.length) cityFilter(res.items);
            return;
        }
        if (op==='generate'&&!res.trip) {
            $('#generate').textContent = res.error.startsWith('По выбранным')?'Сгенерировать маршрут':'Повторить';
            if (res.error.startsWith('По выбранным')) {
                trip=null;
                $('[data-op=back]')?.remove();
                statusLine.insertAdjacentHTML('beforeend',button('focus','Изменить параметры'));
            }
            return;
        }
        if (!res.trip) return;
        trip=res.trip;
        editing=res.editing;
        if (op==='generate'||op==='open') day=0;
        render();
        if (res.error && op==='save' && $('[data-op=save]')) $('[data-op=save]').textContent='Повторить сохранение';
    } catch {
        statusLine.textContent='Не удалось получить ответ. Проверьте соединение и повторите действие.';
    }
    finally {
        busy=false;
        document.querySelectorAll('button').forEach(b=>b.disabled=false);
        if (op==='preview') control.focus({preventScroll:true});
    }
}

document.addEventListener('keydown',e=>{
    if (e.target.matches('g[data-op]') && e.key==='Enter') e.target.dispatchEvent(new MouseEvent('click',{bubbles:true}));
});
document.addEventListener('click',e=>{
    const action=e.target.closest('[data-op]');
    if (!action || busy) return;
    const {op,id,index,place}=action.dataset;
    if (op==='city') {
        $('#city').value=cities[id];
        $('#city').dataset.id=id;
        $('#options').replaceChildren();
    } else if (op==='preview') {
        if (action.getAttribute('aria-expanded')==='true') showPreview(action,null);
        else run(op,{id},action);
    } else if (op==='day') { day=Number(index); render(); }
    else if (op==='settings') settings(trip);
    else if (op==='focus') $('#city').focus();
    else if (op==='back') { statusLine.textContent=''; render(); }
    else if (op==='zoom') $('svg').classList.toggle('zoom');
    else if (op==='pin') {
        const card=$('#place-'+id);
        card.open=true;
        card.scrollIntoView({block:'nearest'});
    } else run(op,{id:id||'',place:place||'',day:day+1});
});
run('new');
