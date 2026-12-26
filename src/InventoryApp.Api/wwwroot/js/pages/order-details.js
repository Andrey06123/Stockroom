import { api } from '../api.js';
import { html, money, date, statusBadge, toast, busy, confirmDialog } from '../ui.js';

const nextStep = {
  Pending: { status: 'Paid', text: 'Mark as paid' },
  Paid: { status: 'Shipped', text: 'Mark as shipped' }
};

export async function orderDetailsPage(root, id) {
  function render(order) {
    const next = nextStep[order.status];

    root.innerHTML = html`
      <a class="back" href="#/orders">← All orders</a>
      <div class="page-head">
        <div>
          <h1>Order #${order.id}</h1>
          <p>${order.customerName}, ${date(order.createdAt)}</p>
        </div>
        <div class="actions">
          ${next ? html`
            <button class="danger" data-status="Cancelled">Cancel order</button>
            <button class="primary" data-status="${next.status}">${next.text}</button>` : ''}
        </div>
      </div>
      <section class="panel">
        <div class="panel-head"><h2>Items</h2>${statusBadge(order.status)}</div>
        <table>
          <thead><tr><th>Product</th><th class="num">Unit price</th><th class="num">Quantity</th><th class="num">Total</th></tr></thead>
          <tbody>${order.items.map(i => html`
            <tr>
              <td class="title">${i.productName}<span class="sub">${i.sku}</span></td>
              <td data-label="Unit price" class="num">${money(i.unitPrice)}</td>
              <td data-label="Quantity" class="num">${i.quantity}</td>
              <td data-label="Total" class="num">${money(i.lineTotal)}</td>
            </tr>`)}</tbody>
          <tfoot><tr><td colspan="4" class="num"><span>Order total</span>${money(order.total)}</td></tr></tfoot>
        </table>
      </section>`;

    root.querySelectorAll('[data-status]').forEach(button =>
      button.addEventListener('click', () => busy(button, () => changeStatus(button.dataset.status))));
  }

  async function changeStatus(status) {
    if (status === 'Cancelled') {
      const confirmed = await confirmDialog({
        title: 'Cancel this order?',
        text: 'The products go back into stock. This cannot be undone.',
        confirmText: 'Cancel order',
        cancelText: 'Keep order'
      });
      if (!confirmed) return;
    }

    try {
      render(await api.patch(`orders/${id}/status`, { status }));
      toast(status === 'Cancelled' ? 'Order cancelled, stock restored' : `Order marked as ${status.toLowerCase()}`);
    } catch (e) {
      toast(e.message, 'error');
      // Someone else may have changed the order, so show its current state
      api.get(`orders/${id}`).then(render, () => {});
    }
  }

  render(await api.get(`orders/${id}`));
}
