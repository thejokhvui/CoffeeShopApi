const statuses = { New: 'Нове', InProgress: 'Готується', Completed: 'Готове', Canceled: 'Скасоване' };
let token = sessionStorage.getItem('token');

const auth = (path, options = {}) =>
    api(path, { ...options, headers: { Authorization: 'Bearer ' + token } }).catch(error => {
        if (error.status === 401) logout();
        throw error;
    });

// Показує помилку, якщо дія не вдалась
async function run(action, done) {
    try { await action(); if (done) toast(done); }
    catch (error) { toast(error.status === 401 ? 'Увійдіть ще раз' : error.message, true); }
}

function logout() {
    token = null;
    sessionStorage.removeItem('token');
    show();
}

function show() {
    $('login-form').hidden = !!token;
    $('panel').hidden = $('logout').hidden = !token;
    if (token) run(load);
}

async function load() {
    const [orders, products] = await Promise.all([auth('/orders'), auth('/products/all')]);
    drawOrders(orders);
    drawProducts(products);
}

const head = (...names) => el('thead', {}, el('tr', {}, ...names.map(n => el('th', { textContent: n }))));
const row = (...cells) => el('tr', {}, ...cells.map(c => el('td', {}, c)));
const table = (header, rows) => el('div', { className: 'table' }, el('table', {}, header, el('tbody', {}, ...rows)));

function drawOrders(orders) {
    if (!orders.length) return $('orders').replaceChildren(el('p', { className: 'muted', textContent: 'Замовлень ще немає.' }));
    $('orders').replaceChildren(table(head('№', "Ім'я", 'Склад', 'Сума', 'Статус'), orders.map(o => {
        const select = el('select', {}, ...Object.entries(statuses).map(([value, text]) => new Option(text, value, false, value === o.status)));
        select.setAttribute('aria-label', `Статус замовлення ${o.id}`);
        select.onchange = () => run(() => auth(`/orders/${o.id}/status`, { method: 'PATCH', body: JSON.stringify(select.value) }), 'Статус змінено');
        return row(String(o.id), o.customerName, o.orderItems.map(i => `${i.product.name} x${i.quantity}`).join(', '), money(o.totalAmount), select);
    })));
}

function drawProducts(products) {
    $('products').replaceChildren(table(head('Назва', 'Ціна, грн', 'У меню', ''), products.map(p => {
        const name = el('input', { value: p.name, maxLength: 60 });
        const price = el('input', { type: 'number', step: '0.01', min: '0.01', value: p.price });
        const available = el('input', { type: 'checkbox', checked: p.isAvailable });
        name.setAttribute('aria-label', 'Назва'); price.setAttribute('aria-label', `Ціна: ${p.name}`); available.setAttribute('aria-label', `У меню: ${p.name}`);
        const save = el('button', { textContent: 'Зберегти' });
        save.onclick = () => run(() => auth(`/products/${p.id}`, {
            method: 'PUT',
            body: JSON.stringify({ name: name.value, price: Number(price.value), description: p.description, isAvailable: available.checked })
        }), 'Товар збережено');
        return row(name, price, available, save);
    })));
}

$('login-form').onsubmit = async event => {
    event.preventDefault();
    $('login-error').textContent = '';
    try {
        const body = JSON.stringify({ username: $('username').value, password: $('password').value });
        token = (await api('/auth/login', { method: 'POST', body })).token;
        sessionStorage.setItem('token', token);
        $('password').value = '';
        show();
    } catch (error) {
        $('login-error').textContent = error.status === 429 ? 'Забагато спроб. Зачекайте хвилину.' : error.message;
    }
};

$('new-product').onsubmit = event => {
    event.preventDefault();
    const form = event.target;
    run(async () => {
        await auth('/products', {
            method: 'POST',
            body: JSON.stringify({ name: form.elements.name.value, price: Number(form.elements.price.value), description: form.elements.description.value })
        });
        form.reset();
        await load();
    }, 'Товар додано');
};

$('logout').onclick = logout;
$('refresh').onclick = () => run(load, 'Оновлено');
show();
