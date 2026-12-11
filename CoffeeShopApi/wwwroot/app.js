let cart = []; // { id, name, price, quantity }
const statuses = { New: 'прийнято', InProgress: 'готується', Completed: 'готове', Canceled: 'скасовано' };

async function loadMenu() {
    const box = $('products');
    try {
        const products = await api('/products');
        box.replaceChildren(...products.map(p => {
            const button = el('button', { textContent: 'Додати', className: 'primary' });
            button.setAttribute('aria-label', `Додати в кошик: ${p.name}`);
            button.onclick = () => add(p);
            return el('article', { className: 'product' },
                el('h2', { textContent: p.name }),
                el('p', { className: 'muted', textContent: p.description }),
                el('div', { className: 'price', textContent: money(p.price) }),
                button);
        }));
        if (!products.length) box.append(el('p', { textContent: 'Меню поки порожнє.' }));
    } catch {
        const retry = el('button', { textContent: 'Спробувати ще раз', onclick: loadMenu });
        box.replaceChildren(el('p', { className: 'error', textContent: 'Не вдалося завантажити меню.' }), retry);
    }
    box.removeAttribute('aria-busy');
}

function add(product) {
    const item = cart.find(i => i.id === product.id);
    if (item) change(item, 1);
    else { cart.push({ id: product.id, name: product.name, price: product.price, quantity: 1 }); drawCart(); }
    toast(`${product.name} додано в кошик`);
}

function change(item, step) {
    item.quantity = Math.min(100, item.quantity + step);
    if (item.quantity < 1) cart = cart.filter(i => i !== item);
    drawCart();
}

function drawCart() {
    const list = $('cart-items');
    const qtyButton = (text, label, onclick, className = '') => {
        const b = el('button', { type: 'button', textContent: text, onclick, className });
        b.setAttribute('aria-label', label);
        return b;
    };
    list.replaceChildren(...cart.map(i => el('li', {},
        el('div', { className: 'row' }, el('span', { textContent: i.name }), el('span', { textContent: money(i.price * i.quantity) })),
        el('div', { className: 'qty' },
            qtyButton('−', `Менше: ${i.name}`, () => change(i, -1)),
            el('span', { textContent: i.quantity }),
            qtyButton('+', `Більше: ${i.name}`, () => change(i, 1)),
            qtyButton('Прибрати', `Прибрати: ${i.name}`, () => { cart = cart.filter(x => x !== i); drawCart(); }, 'remove')))));
    if (!cart.length) list.append(el('li', { className: 'muted', textContent: 'Кошик порожній. Додайте щось із меню.' }));

    const total = cart.reduce((sum, i) => sum + i.price * i.quantity, 0);
    $('total').textContent = money(total);
    updateCartLink();
    $('cart-link').textContent = `До кошика: ${money(total)}`;
}

let cartVisible = false;
function updateCartLink() {
    $('cart-link').hidden = !cart.length || cartVisible;
}

// Ховаємо кнопку внизу, коли кошик уже на екрані
new IntersectionObserver(([entry]) => {
    cartVisible = entry.isIntersecting;
    updateCartLink();
}, { rootMargin: '0px 0px -100px 0px' }).observe($('cart'));

function nameError(text) {
    $('name-error').textContent = text;
    $('name').setAttribute('aria-invalid', text ? 'true' : 'false');
    if (text) $('name').focus();
}

$('name').oninput = () => nameError('');

$('order-form').onsubmit = async event => {
    event.preventDefault();
    if (!cart.length) return toast('Спочатку додайте щось у кошик', true);
    const customerName = $('name').value.trim();
    if (customerName.length < 2) return nameError("Введіть ім'я, хоча б 2 букви");

    const button = $('submit');
    button.disabled = true; // захист від подвійного натискання
    button.textContent = 'Відправляємо...';
    try {
        const order = await api('/orders', {
            method: 'POST',
            body: JSON.stringify({ customerName, items: cart.map(i => ({ productId: i.id, quantity: i.quantity })) })
        });
        cart = [];
        $('name').value = '';
        drawCart();
        showOrder(order.id);
        toast(`Замовлення №${order.id} прийнято`);
    } catch (error) {
        toast(error.status ? error.message : "Немає зв'язку з сервером. Кошик збережено.", true);
    } finally {
        button.disabled = false;
        button.textContent = 'Замовити';
    }
};

function showOrder(id) {
    const text = el('p', { textContent: `Замовлення №${id}: прийнято` });
    const check = el('button', { type: 'button', textContent: 'Перевірити статус' });
    check.onclick = async () => {
        try {
            const { status } = await api(`/orders/${id}/status`);
            text.textContent = `Замовлення №${id}: ${statuses[status] || status}`;
        } catch { toast('Не вдалося перевірити статус', true); }
    };
    $('last-order').replaceChildren(text, check);
}

drawCart();
loadMenu();
