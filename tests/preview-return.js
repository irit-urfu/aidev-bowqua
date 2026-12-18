// Запуск в консоли tests/browser.html после успешной проверки С-1–С-4.
// В текущем аккаунте уже есть маршрут по Петербургу. Создаём второй.
(async () => {
    await click('[data-op=new]');
    await wait('#city');
    fill('#city','Екатеринбург');
    await click('#options button');
    fill('#days','1');
    for (const id of ['museum','arch','walk']) await click('input[value='+id+']');
    await click('#generate');
    await click('[data-op=save]');
    await wait('[data-op=edit]:only-child');
    await click('[data-op=edit]');
    await click('[data-op=down][data-place=e1]');
    await wait('article:first-child #place-e2');
    await click('[data-op=list]');
    await click('article:nth-of-type(2) [data-op=preview]');
    await wait('[data-op=preview][aria-expanded=true]');
    check(find('#workspace').innerText.includes('Эрмитаж'),'Ожидался другой маршрут');
    check(find('[data-op=back]'),'Нет возврата к правкам после предпросмотра');
    await click('[data-op=back]');
    await wait('article:first-child #place-e2');
    await click('[data-op=remove][data-place=e1]');
    await wait('[data-op=remove]:only-child');
    await click('[data-op=cancel]');
    await wait('article:first-child #place-e1');
    await wait('article:nth-child(2) #place-e2');
    log('Предпросмотр другого маршрута, продолжение правок и отмена OK');
})();
