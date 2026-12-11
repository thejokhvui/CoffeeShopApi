// Спільні функції для сайту і панелі адміністратора
const $ = id => document.getElementById(id);

// Текст вставляємо тільки через textContent, щоб не було XSS
function el(tag, props = {}, ...children) {
    const node = Object.assign(document.createElement(tag), props);
    node.append(...children);
    return node;
}

const money = value => `${Number(value).toLocaleString('uk-UA')} грн`;

async function api(path, options = {}) {
    const headers = { 'Content-Type': 'application/json', ...options.headers };
    const response = await fetch('/api' + path, { ...options, headers });
    const data = await response.json().catch(() => null);
    if (!response.ok) {
        const error = new Error(data?.message || Object.values(data?.errors || {}).flat()[0] || 'Сталася помилка. Спробуйте ще раз.');
        error.status = response.status;
        throw error;
    }
    return data;
}

let toastTimer;
function toast(text, bad = false) {
    const box = $('toast');
    box.textContent = text;
    box.className = 'toast show' + (bad ? ' bad' : '');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => box.className = 'toast', 4000);
}
