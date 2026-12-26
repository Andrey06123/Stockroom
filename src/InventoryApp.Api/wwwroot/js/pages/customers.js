import { api } from '../api.js';
import { html, toast, formDialog } from '../ui.js';

export async function customersPage(root) {
  root.innerHTML = html`
    <div class="page-head">
      <h1>Customers</h1>
      <button class="primary" id="add">Add customer</button>
    </div>
    <div class="panel" id="list"></div>`;

  async function load() {
    const customers = await api.get('customers');
    root.querySelector('#list').innerHTML = customers.length ? html`
      <table>
        <thead><tr><th>Name</th><th>Email</th><th class="num">Orders</th></tr></thead>
        <tbody>${customers.map(c => html`
          <tr>
            <td class="title">${c.name}</td>
            <td data-label="Email">${c.email}</td>
            <td data-label="Orders" class="num">${c.orderCount}</td>
          </tr>`)}</tbody>
      </table>` : html`<p class="empty">No customers yet.</p>`;
  }

  root.querySelector('#add').addEventListener('click', () => formDialog({
    title: 'Add customer',
    submitText: 'Add customer',
    fields: html`
      <label class="wide">Name<input name="name" maxlength="200" required></label>
      <label class="wide">Email<input name="email" type="email" maxlength="200" required></label>`,
    async onSubmit(values) {
      await api.post('customers', values);
      toast('Customer added');
      load().catch(e => toast(e.message, 'error'));
    }
  }));

  await load();
}
