import { useEffect, useMemo, useState } from "react";

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5000/api";
const currencyFormatter = new Intl.NumberFormat("tr-TR", {
  style: "currency",
  currency: "TRY"
});

async function fetchJson(path, options) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: { "Content-Type": "application/json" },
    ...options
  });

  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.detail || problem?.title || "Request failed.");
  }

  if (response.status === 204) {
    return null;
  }

  return response.json();
}

export default function App() {
  const [activeTab, setActiveTab] = useState("products");
  const [productsVersion, setProductsVersion] = useState(0);
  const [ordersVersion, setOrdersVersion] = useState(0);

  function handleOrderCreated() {
    setProductsVersion((version) => version + 1);
    setOrdersVersion((version) => version + 1);
    setActiveTab("orders");
  }

  return (
    <main className="app-shell">
      <header className="topbar">
        <div>
          <p className="eyebrow">Order Management</p>
          <h1>Mini Order App</h1>
        </div>
        <nav className="tabs" aria-label="Application views">
          <button className={activeTab === "products" ? "active" : ""} onClick={() => setActiveTab("products")}>
            Products
          </button>
          <button className={activeTab === "create" ? "active" : ""} onClick={() => setActiveTab("create")}>
            Create Order
          </button>
          <button className={activeTab === "orders" ? "active" : ""} onClick={() => setActiveTab("orders")}>
            Orders
          </button>
        </nav>
      </header>

      {activeTab === "products" && <ProductList version={productsVersion} />}
      {activeTab === "create" && <CreateOrder onOrderCreated={handleOrderCreated} productsVersion={productsVersion} />}
      {activeTab === "orders" && <OrderList version={ordersVersion} />}
    </main>
  );
}

function ProductList({ version }) {
  const [search, setSearch] = useState("");
  const [products, setProducts] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState("");

  useEffect(() => {
    const controller = new AbortController();
    const timeoutId = setTimeout(async () => {
      setStatus("loading");
      setError("");

      try {
        const query = search.trim() ? `?search=${encodeURIComponent(search.trim())}` : "";
        const data = await fetchJson(`/products${query}`, { signal: controller.signal });
        setProducts(data);
        setStatus("ready");
      } catch (err) {
        if (err.name !== "AbortError") {
          setError(err.message);
          setStatus("error");
        }
      }
    }, 250);

    return () => {
      clearTimeout(timeoutId);
      controller.abort();
    };
  }, [search, version]);

  return (
    <section className="page-section">
      <div className="section-header">
        <h2>Products</h2>
        <input
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          placeholder="Search by name or stock code"
        />
      </div>

      <StatusBlock status={status} error={error} empty={!products.length} emptyText="No products found." />

      <div className="product-grid">
        {products.map((product) => (
          <article className="product-card" key={product.id}>
            <div>
              <span className="stock-code">{product.stockCode}</span>
              <h3>{product.name}</h3>
            </div>
            <div className="product-meta">
              <strong>{currencyFormatter.format(product.price)}</strong>
              <span>{product.stockQuantity} in stock</span>
            </div>
          </article>
        ))}
      </div>
    </section>
  );
}

function CreateOrder({ onOrderCreated, productsVersion }) {
  const [products, setProducts] = useState([]);
  const [customerName, setCustomerName] = useState("");
  const [quantities, setQuantities] = useState({});
  const [status, setStatus] = useState("loading");
  const [message, setMessage] = useState({ type: "", text: "" });

  useEffect(() => {
    let ignore = false;

    async function loadProducts() {
      setStatus("loading");
      setMessage({ type: "", text: "" });

      try {
        const data = await fetchJson("/products");
        if (!ignore) {
          setProducts(data);
          setStatus("ready");
        }
      } catch (err) {
        if (!ignore) {
          setStatus("error");
          setMessage({ type: "error", text: err.message });
        }
      }
    }

    loadProducts();
    return () => {
      ignore = true;
    };
  }, [productsVersion]);

  const selectedItems = useMemo(() => {
    return Object.entries(quantities)
      .map(([productId, quantity]) => ({ productId: Number(productId), quantity: Number(quantity) }))
      .filter((item) => item.quantity > 0);
  }, [quantities]);

  const estimatedTotal = selectedItems.reduce((total, item) => {
    const product = products.find((entry) => entry.id === item.productId);
    return total + (product ? product.price * item.quantity : 0);
  }, 0);

  async function submitOrder(event) {
    event.preventDefault();

    if (customerName.trim().length < 2) {
      setMessage({ type: "error", text: "Customer name must be at least 2 characters." });
      return;
    }

    if (selectedItems.length === 0) {
      setMessage({ type: "error", text: "Select at least one product." });
      return;
    }

    setStatus("submitting");
    setMessage({ type: "", text: "" });

    try {
      await fetchJson("/orders", {
        method: "POST",
        body: JSON.stringify({
          customerName,
          items: selectedItems
        })
      });

      setCustomerName("");
      setQuantities({});
      setStatus("ready");
      setMessage({ type: "success", text: "Order created successfully." });
      onOrderCreated();
    } catch (err) {
      setStatus("ready");
      setMessage({ type: "error", text: err.message });
    }
  }

  return (
    <section className="page-section">
      <div className="section-header">
        <h2>Create Order</h2>
        <div className="total-chip">{currencyFormatter.format(estimatedTotal)}</div>
      </div>

      {message.text && <p className={`message ${message.type}`}>{message.text}</p>}
      {status === "loading" && <p className="muted">Loading products...</p>}

      <form className="order-form" onSubmit={submitOrder}>
        <label className="field">
          Customer name
          <input value={customerName} onChange={(event) => setCustomerName(event.target.value)} />
        </label>

        <div className="line-items">
          {products.map((product) => {
            const quantity = quantities[product.id] ?? "";
            return (
              <label className="line-item" key={product.id}>
                <span>
                  <strong>{product.name}</strong>
                  <small>
                    {product.stockCode} · {currencyFormatter.format(product.price)} · {product.stockQuantity} in stock
                  </small>
                </span>
                <input
                  type="number"
                  min="0"
                  max={product.stockQuantity}
                  value={quantity}
                  onChange={(event) =>
                    setQuantities((current) => ({
                      ...current,
                      [product.id]: event.target.value
                    }))
                  }
                />
              </label>
            );
          })}
        </div>

        <button className="primary-action" type="submit" disabled={status === "submitting"}>
          {status === "submitting" ? "Creating..." : "Create Order"}
        </button>
      </form>
    </section>
  );
}

function OrderList({ version }) {
  const [orders, setOrders] = useState([]);
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [status, setStatus] = useState("loading");
  const [detailStatus, setDetailStatus] = useState("idle");
  const [error, setError] = useState("");

  useEffect(() => {
    let ignore = false;

    async function loadOrders() {
      setStatus("loading");
      setError("");

      try {
        const data = await fetchJson("/orders");
        if (!ignore) {
          setOrders(data);
          setStatus("ready");
        }
      } catch (err) {
        if (!ignore) {
          setStatus("error");
          setError(err.message);
        }
      }
    }

    loadOrders();
    return () => {
      ignore = true;
    };
  }, [version]);

  async function openOrder(orderId) {
    setDetailStatus("loading");
    setSelectedOrder(null);

    try {
      const data = await fetchJson(`/orders/${orderId}`);
      setSelectedOrder(data);
      setDetailStatus("ready");
    } catch (err) {
      setError(err.message);
      setDetailStatus("error");
    }
  }

  return (
    <section className="page-section two-column">
      <div>
        <div className="section-header">
          <h2>Orders</h2>
        </div>

        <StatusBlock status={status} error={error} empty={!orders.length} emptyText="No orders yet." />

        <div className="order-list">
          {orders.map((order) => (
            <button className="order-row" key={order.id} onClick={() => openOrder(order.id)}>
              <span>
                <strong>#{order.id} · {order.customerName}</strong>
                <small>{new Date(order.createdAtUtc).toLocaleString("tr-TR")}</small>
              </span>
              <span>
                <strong>{currencyFormatter.format(order.totalAmount)}</strong>
                <small>{order.totalQuantity} items</small>
              </span>
            </button>
          ))}
        </div>
      </div>

      <aside className="detail-panel">
        <h2>Order Detail</h2>
        {detailStatus === "idle" && <p className="muted">Select an order.</p>}
        {detailStatus === "loading" && <p className="muted">Loading detail...</p>}
        {selectedOrder && (
          <>
            <div className="detail-summary">
              <strong>#{selectedOrder.id} · {selectedOrder.customerName}</strong>
              <span>{currencyFormatter.format(selectedOrder.totalAmount)}</span>
            </div>
            <div className="detail-lines">
              {selectedOrder.items.map((item) => (
                <div className="detail-line" key={`${selectedOrder.id}-${item.productId}`}>
                  <span>
                    <strong>{item.productName}</strong>
                    <small>{item.productStockCode}</small>
                  </span>
                  <span>
                    {item.quantity} x {currencyFormatter.format(item.unitPrice)}
                  </span>
                  <strong>{currencyFormatter.format(item.lineTotal)}</strong>
                </div>
              ))}
            </div>
          </>
        )}
      </aside>
    </section>
  );
}

function StatusBlock({ status, error, empty, emptyText }) {
  if (status === "loading") {
    return <p className="muted">Loading...</p>;
  }

  if (status === "error") {
    return <p className="message error">{error}</p>;
  }

  if (empty) {
    return <p className="muted">{emptyText}</p>;
  }

  return null;
}
