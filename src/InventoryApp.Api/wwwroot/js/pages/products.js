import { api } from '../api.js';
import { html, money, lowBadge, toast, formDialog, confirmDialog } from '../ui.js';

export async function productsPage(root) {
  let products = [];
  let categories = [];
  let lastRequest = 0;

  root.innerHTML = html`
    <div class="page-head">
      <h1>Products</h1>
      <button class="primary" id="add">Add product</button>
    </div>
    <form class="filters">
      <input class="search" type="search" name="search" placeholder="Search by name or SKU" aria-label="Search products">
      <select name="category" aria-label="Category"></select>
      <label class="check"><input type="checkbox" name="lowStock" value="true">Low stock only</label>
    </form>
    <div class="panel" id="list"></div>`;

  const filters = root.querySelector('.filters');
  const list = root.querySelector('#list');

  async function loadCategories() {
    categories = await api.get('products/categories');
    const selected = filters.category.value;
    filters.category.innerHTML = html`<option value="">All categories</option>
      ${categories.map(c => html`<option>${c}</option>`)}`;
    filters.category.value = categories.includes(selected) ? selected : '';
  }

  async function loadProducts() {
    const current = ++lastRequest;
    const result = await api.get(`products?${new URLSearchParams(new FormData(filters))}`);
    if (current !== lastRequest) return; // a newer search was started
    products = result;

    list.innerHTML = products.length ? html`
      <table>
        <thead><tr>
          <th>Product</th><th>Category</th><th class="num">Price</th><th class="num">Stock</th><th>Status</th><th></th>
        </tr></thead>
        <tbody>${products.map(p => html`
          <tr>
            <td class="title">${p.name}<span class="sub">${p.sku}</span></td>
            <td data-label="Category">${p.category}</td>
            <td data-label="Price" class="num">${money(p.price)}</td>
            <td data-label="Stock" class="num">${p.stockQuantity}</td>
            <td data-label="Status">${p.isLowStock ? lowBadge(p) : 'In stock'}</td>
            <td class="row-actions">
              <button class="link" data-edit="${p.id}" aria-label="Edit ${p.name}">Edit</button>
              <button class="link danger" data-delete="${p.id}" aria-label="Delete ${p.name}">Delete</button>
            </td>
          </tr>`)}</tbody>
      </table>` : html`<p class="empty">No products match these filters.</p>`;
  }

  const reload = async () => {
    await loadCategories();
    await loadProducts();
  };
  const refresh = () => loadProducts().catch(e => toast(e.message, 'error'));

  function openForm(product) {
    formDialog({
      title: product ? 'Edit product' : 'Add product',
      submitText: product ? 'Save changes' : 'Add product',
      fields: html`
        <label class="wide">Name<input name="name" value="${product?.name}" maxlength="200" required></label>
        <label>SKU<input name="sku" value="${product?.sku}" maxlength="50" required></label>
        <label>Category<input name="category" value="${product?.category}" maxlength="100" list="categories" required></label>
        <datalist id="categories">${categories.map(c => html`<option>${c}</option>`)}</datalist>
        <label class="wide">Price (€)
          <input name="price" type="number" min="0" max="1000000" step="0.01" value="${product?.price.toFixed(2)}" required></label>
        <label>Stock quantity
          <input name="stockQuantity" type="number" min="0" max="1000000" value="${product?.stockQuantity}" required></label>
        <label>Low-stock threshold
          <input name="lowStockThreshold" type="number" min="0" max="1000000" value="${product?.lowStockThreshold ?? 5}" required></label>`,
      async onSubmit(values) {
        const body = {
          ...values,
          price: Number(values.price),
          stockQuantity: Number(values.stockQuantity),
          lowStockThreshold: Number(values.lowStockThreshold),
          version: product?.version
        };
        if (product) await api.put(`products/${product.id}`, body);
        else await api.post('products', body);
        toast(product ? 'Product saved' : 'Product added');
        reload().catch(e => toast(e.message, 'error'));
      }
    });
  }

  async function remove(product) {
    const confirmed = await confirmDialog({
      title: 'Delete product?',
      text: `${product.name} will be removed permanently.`,
      confirmText: 'Delete product'
    });
    if (!confirmed) return;
    try {
      await api.delete(`products/${product.id}`);
      toast('Product deleted');
      await reload();
    } catch (e) {
      toast(e.message, 'error');
    }
  }

  let timer;
  filters.addEventListener('submit', e => e.preventDefault());
  filters.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(refresh, 200);
  });
  root.querySelector('#add').addEventListener('click', () => openForm());
  list.addEventListener('click', event => {
    const { edit, delete: del } = event.target.dataset;
    if (edit) openForm(products.find(p => p.id === Number(edit)));
    if (del) remove(products.find(p => p.id === Number(del)));
  });

  await reload();
}
