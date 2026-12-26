class SafeHtml {
  constructor(value) { this.value = value; }
  toString() { return this.value; }
}

const escapes = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };

function toHtml(value) {
  if (value instanceof SafeHtml) return value.value;
  if (Array.isArray(value)) return value.map(toHtml).join('');
  return String(value ?? '').replace(/[&<>"']/g, c => escapes[c]);
}

// Template tag that escapes every value, so user input cannot inject HTML
export const html = (strings, ...values) =>
  new SafeHtml(strings.reduce((result, text, i) => result + toHtml(values[i - 1]) + text));

const currency = new Intl.NumberFormat('en', { style: 'currency', currency: 'EUR' });
const dateTime = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' });

export const money = value => currency.format(value);
export const date = value => dateTime.format(new Date(value));

export const statusBadge = status => html`<span class="badge ${status.toLowerCase()}">${status}</span>`;
export const lowBadge = product =>
  product.isLowStock ? html`<span class="badge low">${product.stockQuantity === 0 ? 'Out of stock' : 'Low stock'}</span>` : '';

export function toast(message, type = '') {
  const element = document.createElement('div');
  element.className = `toast ${type}`;
  element.textContent = message;
  document.querySelector('#toasts').append(element);
  setTimeout(() => element.remove(), type === 'error' ? 7000 : 3500);
}

// Runs an action once: the button stays disabled until it is finished
export async function busy(button, action) {
  button.disabled = true;
  try {
    await action();
  } finally {
    button.disabled = false;
  }
}

function openDialog(content) {
  const dialog = document.createElement('dialog');
  dialog.innerHTML = content;
  dialog.addEventListener('close', () => dialog.remove());
  dialog.querySelector('[data-close]').addEventListener('click', () => dialog.close());
  document.body.append(dialog);
  dialog.showModal();
  return dialog;
}

export function formDialog({ title, fields, submitText, onSubmit }) {
  const dialog = openDialog(html`
    <form>
      <h2>${title}</h2>
      <div class="fields">${fields}</div>
      <p class="form-error" role="alert"></p>
      <div class="dialog-actions">
        <button type="button" data-close>Cancel</button>
        <button class="primary">${submitText}</button>
      </div>
    </form>`);

  dialog.querySelector('form').addEventListener('submit', event => {
    event.preventDefault();
    const error = dialog.querySelector('.form-error');
    error.textContent = '';
    busy(event.submitter ?? dialog.querySelector('.primary'), async () => {
      try {
        await onSubmit(Object.fromEntries(new FormData(event.target)));
        dialog.close();
      } catch (e) {
        error.textContent = e.message;
      }
    });
  });
}

export function confirmDialog({ title, text, confirmText, cancelText = 'Cancel' }) {
  return new Promise(resolve => {
    const dialog = openDialog(html`
      <form method="dialog">
        <h2>${title}</h2>
        <p>${text}</p>
        <div class="dialog-actions">
          <button type="button" data-close>${cancelText}</button>
          <button class="danger" value="yes">${confirmText}</button>
        </div>
      </form>`);
    dialog.addEventListener('close', () => resolve(dialog.returnValue === 'yes'));
  });
}
