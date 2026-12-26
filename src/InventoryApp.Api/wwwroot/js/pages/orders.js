import { api } from '../api.js';
import { html, money, date, statusBadge, toast } from '../ui.js';

const statuses = ['Pending', 'Paid', 'Shipped', 'Cancelled'];

export async function ordersPage(root) {
  let lastRequest = 0;

  root.innerHTML = html`
    <div class="page-head">
      <h1>Orders</h1>
      <a class="button primary" href="#/orders/new">New order</a>
    </div>
    <div class="filters single">
      <select aria-label="Status">
        <option value="">All statuses</option>
        ${statuses.map(s => html`<option>${s}</option>`)}
      </select>
    </div>
    <div class="panel" id="list"></div>`;

  const select = root.querySelector('select');

  async function load() {
    const current = ++lastRequest;
    const orders = await api.get(`orders?status=${select.value}`);
    if (current !== lastRequest) return;

    root.querySelector('#list').innerHTML = orders.length ? html`
      <table>
        <thead><tr>
          <th>Order</th><th>Customer</th><th>Date</th><th class="num">Items</th><th>Status</th><th class="num">Total</th>
        </tr></thead>
        <tbody>${orders.map(o => html`
          <tr>
            <td class="title"><a href="#/orders/${o.id}">Order #${o.id}</a></td>
            <td data-label="Customer">${o.customerName}</td>
            <td data-label="Date" class="nowrap">${date(o.createdAt)}</td>
            <td data-label="Items" class="num">${o.itemCount}</td>
            <td data-label="Status">${statusBadge(o.status)}</td>
            <td data-label="Total" class="num">${money(o.total)}</td>
          </tr>`)}</tbody>
      </table>` : html`<p class="empty">No orders found.</p>`;
  }

  select.addEventListener('change', () => load().catch(e => toast(e.message, 'error')));
  await load();
}
