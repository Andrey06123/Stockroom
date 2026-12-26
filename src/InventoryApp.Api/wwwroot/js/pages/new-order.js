import { api } from '../api.js';
import { html, money, toast, busy } from '../ui.js';

export async function newOrderPage(root) {
  let [customers, products] = await Promise.all([api.get('customers'), api.get('products')]);

  root.innerHTML = html`
    <a class="back" href="#/orders">← All orders</a>
    <div class="page-head"><h1>New order</h1></div>
    <form class="order-form">
      <section class="panel order-main">
        <label>Customer
          <select name="customer" required>
            <option value="">Choose a customer</option>
            ${customers.map(c => html`<option value="${c.id}">${c.name} (${c.email})</option>`)}
          </select>
        </label>
        <h2>Products</h2>
        <div class="lines"></div>
        <div><button type="button" id="add-line">Add product</button></div>
      </section>
      <aside class="panel summary">
        <div><span>Items</span><output id="items">0</output></div>
        <div class="total"><span>Total</span><output id="total"></output></div>
        <p class="form-error" role="alert"></p>
        <button class="primary">Create order</button>
      </aside>
    </form>`;

  const form = root.querySelector('form');
  const lines = root.querySelector('.lines');
  const error = root.querySelector('.form-error');

  const readLine = line => ({
    product: products.find(p => p.id === Number(line.querySelector('select').value)),
    quantity: Number(line.querySelector('input').value)
  });

  function addLine() {
    const line = document.createElement('div');
    line.className = 'line';
    line.innerHTML = html`
      <select aria-label="Product" required></select>
      <input type="number" min="1" max="10000" value="1" aria-label="Quantity" required>
      <output></output>
      <button type="button" class="link danger">Remove</button>
      <span class="hint"></span>`;
    line.querySelector('button').addEventListener('click', () => {
      line.remove();
      update();
    });
    lines.append(line);
    fillProducts(line);
    update();
  }

  function fillProducts(line) {
    const select = line.querySelector('select');
    const selected = select.value;
    select.innerHTML = html`<option value="">Choose a product</option>
      ${products.map(p => html`<option value="${p.id}">${p.name}, ${money(p.price)} (${p.stockQuantity} in stock)</option>`)}`;
    select.value = selected;
  }

  function update() {
    const all = [...lines.children];
    const chosen = all.map(line => line.querySelector('select').value);
    let items = 0;
    let total = 0;

    all.forEach((line, index) => {
      const { product, quantity } = readLine(line);
      const lineTotal = product ? product.price * quantity : 0;
      line.querySelector('output').textContent = money(lineTotal);
      line.querySelector('.hint').textContent = product && quantity > product.stockQuantity
        ? `Only ${product.stockQuantity} in stock.` : '';

      // A product can be picked on one line only, and only if there is any left
      for (const option of line.querySelectorAll('option')) {
        const usedElsewhere = chosen.some((id, i) => i !== index && id !== '' && id === option.value);
        const soldOut = products.find(p => p.id === Number(option.value))?.stockQuantity === 0;
        option.disabled = usedElsewhere || soldOut === true;
      }

      if (product) items += quantity;
      total += lineTotal;
    });

    root.querySelector('#items').textContent = items;
    root.querySelector('#total').textContent = money(total);
  }

  async function submit() {
    error.textContent = '';
    if (!lines.children.length) {
      error.textContent = 'Add at least one product.';
      return;
    }

    try {
      const order = await api.post('orders', {
        customerId: Number(form.customer.value),
        items: [...lines.children].map(readLine).map(l => ({ productId: l.product.id, quantity: l.quantity }))
      });
      toast(`Order #${order.id} created`);
      location.hash = `#/orders/${order.id}`;
    } catch (e) {
      error.textContent = e.message;
      // Stock may have changed, so show the latest numbers
      products = await api.get('products').catch(() => products);
      [...lines.children].forEach(fillProducts);
      update();
    }
  }

  lines.addEventListener('input', update);
  root.querySelector('#add-line').addEventListener('click', addLine);
  form.addEventListener('submit', event => {
    event.preventDefault();
    busy(form.querySelector('.primary'), submit);
  });

  addLine();
}
