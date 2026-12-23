// Запустить после test() и preview-return.js на локальной странице tests/browser.html.
async function checkCities() {
    for(let n=0;n<8;n++){
        await click('[data-op=new]');
        await wait('#city');
        fill('#city','Екатеринбург');
        await click('#options button');
        fill('#days','1');
        for (const id of ['museum','arch','walk']) await click('input[value='+id+']');
        await click('#generate');
        await click('[data-op=save]');
        await wait('[data-op=edit]:only-child');
    }
    const times=[];
    for(let i=0;i<20;i++){
        await click('[data-op=new]');
        await wait('#city');
        const start=performance.now();
        await click('[data-op=list]');
        await wait('article:nth-of-type(10)');
        times.push(Math.round(performance.now()-start));
    }
    const p95=[...times].sort((a,b)=>a-b)[18];
    log('10 маршрутов, мс '+times.join(' ')+' p95='+p95);
    check(p95<=2000,'НФТ-4');
    await widths('Выбор города','#route-city');
    await widths('Сброс','.city-filter button');
    await click('article:last-of-type [data-op=preview]');
    await wait('[aria-expanded=true]');
    const select=find('#route-city');
    check(select.options.length===3,'Варианты городов');
    const cards=()=>[...doc().querySelectorAll('article')].filter(a=>a.getClientRects().length);
    const requests=()=>frame.contentWindow.performance.getEntriesByType('resource').length;
    const before=requests();
    select.selectedIndex=1;
    select.dispatchEvent(new Event('change'));
    check(cards().length===9 && cards().every(a=>a.innerText.includes('Екатеринбург')),'Отбор');
    await click('.city-filter button');
    await new Promise(requestAnimationFrame);
    check(cards().length===10 && find('article:last-of-type [aria-expanded=true]'),'Сброс');
    check(requests()===before,'Лишний запрос');
    log('9 из 10, сброс, превью и отсутствие запросов OK');
}

// Вызвать после второй поездки в preview-return.js перед переходом из редактора.
async function checkOfflineList() {
    const win=frame.contentWindow;
    const original=win.fetch;
    win.fetch=async()=>{throw new TypeError('offline')};
    try {
        await click('[data-op=list]');
        await wait('#workspace [data-op=list]');
        check(!find('#route-city') && find('#notice').innerText.includes('Не удалось загрузить маршруты'),'Ошибка списка');
        await click('[data-op=back]');
        await wait('article:first-child #place-e2');
        log('Возврат к несохранённому порядку при обрыве OK');
    } finally {
        win.fetch=original;
    }
}
