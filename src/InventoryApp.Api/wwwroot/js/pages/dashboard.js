import { api } from '../api.js';
import { html, money, date, statusBadge, lowBadge } from '../ui.js';

export async function dashboardPage(root) {
  const [stats, lowStock, orders] = await Promise.all([
    api.get('dashboard'),
    api.get('products?lowStock=true'),
    api.get('orders')
  ]);

  const stat = (label, value) => html`<div class="panel stat"><span>${label}</span><strong>${value}</strong></div>`;

  root.innerHTML = html`
    <div class="page-head">
      <h1>Dashboard</h1>
      <a class="button primary" href="#/orders/new">New order</a>
    </div>
    <div class="stats">
      ${stat('Total products', stats.totalProducts)}
      ${stat('Low-stock items', stats.lowStockItems)}
      ${stat('Orders today', stats.ordersToday)}
      ${stat('Revenue this month', money(stats.revenueThisMonth))}
    </div>
    <div class="columns">
      <section class="panel">
        <div class="panel-head"><h2>Recent orders</h2><a href="#/orders">All orders</a></div>
        ${orders.length ? html`<table><tbody>${orders.slice(0, 6).map(o => html`
          <tr>
            <td class="title"><a href="#/orders/${o.id}">${o.customerName}</a>
              <span class="sub">#${o.id}, ${date(o.createdAt)}</span></td>
            <td data-label="Status">${statusBadge(o.status)}</td>
            <td data-label="Total" class="num">${money(o.total)}</td>
          </tr>`)}</tbody></table>` : html`<p class="empty">No orders yet.</p>`}
      </section>
      <section class="panel">
        <div class="panel-head"><h2>Needs restocking</h2><a href="#/products">All products</a></div>
        ${lowStock.length ? html`<table><tbody>${lowStock.map(p => html`
          <tr>
            <td class="title">${p.name}<span class="sub">${p.sku}</span></td>
            <td data-label="Status">${lowBadge(p)}</td>
            <td data-label="Stock" class="num">${p.stockQuantity} left</td>
          </tr>`)}</tbody></table>` : html`<p class="empty">All products are well stocked.</p>`}
      </section>
    </div>`;
}
