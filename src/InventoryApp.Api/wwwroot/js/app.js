import { html } from './ui.js';
import { dashboardPage } from './pages/dashboard.js';
import { productsPage } from './pages/products.js';
import { ordersPage } from './pages/orders.js';
import { orderDetailsPage } from './pages/order-details.js';
import { newOrderPage } from './pages/new-order.js';
import { customersPage } from './pages/customers.js';

const routes = [
  [/^\/$/, 'dashboard', 'Dashboard', dashboardPage],
  [/^\/products$/, 'products', 'Products', productsPage],
  [/^\/orders$/, 'orders', 'Orders', ordersPage],
  [/^\/orders\/new$/, 'orders', 'New order', newOrderPage],
  [/^\/orders\/(\d+)$/, 'orders', 'Order', orderDetailsPage],
  [/^\/customers$/, 'customers', 'Customers', customersPage]
];

const main = document.querySelector('#page');

async function navigate() {
  const path = location.hash.slice(1) || '/';
  const route = routes.find(([pattern]) => pattern.test(path));
  if (!route) {
    location.replace('#/');
    return;
  }

  const [pattern, section, title, page] = route;
  document.title = `${title} · Stockroom`;
  document.querySelectorAll('dialog').forEach(dialog => dialog.close());
  document.querySelectorAll('[data-nav]').forEach(link =>
    link.dataset.nav === section ? link.setAttribute('aria-current', 'page') : link.removeAttribute('aria-current'));

  // Each page gets its own element, so a slow old page cannot draw over a new one
  const root = document.createElement('div');
  main.replaceChildren(root);
  window.scrollTo(0, 0);

  try {
    await page(root, path.match(pattern)[1]);
  } catch (error) {
    root.innerHTML = html`<div class="panel empty">${error.message}</div>`;
  }
}

window.addEventListener('hashchange', navigate);
navigate();
