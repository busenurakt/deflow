import { useEffect, useMemo, useState } from "react";
import {
  AlertTriangle,
  Boxes,
  Minus,
  Package,
  PackageSearch,
  Plus,
  ReceiptText,
  Search,
  ShoppingCart,
  Sparkles,
  WalletCards
} from "lucide-react";

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5000/api";

const currencyFormatter = new Intl.NumberFormat("tr-TR", {
  style: "currency",
  currency: "TRY"
});

const dateFormatter = new Intl.DateTimeFormat("tr-TR", {
  dateStyle: "medium",
  timeStyle: "short"
});

const tabs = [
  { key: "products", label: "Ürünler", Icon: PackageSearch },
  { key: "create", label: "Sipariş Oluştur", Icon: ShoppingCart },
  { key: "orders", label: "Siparişler", Icon: ReceiptText }
];

async function fetchJson(path, options) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: { "Content-Type": "application/json" },
    ...options
  });

  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.detail || problem?.title || "İstek tamamlanamadı.");
  }

  if (response.status === 204) {
    return null;
  }

  return response.json();
}

function getStockTone(stockQuantity) {
  if (stockQuantity <= 10) {
    return "critical";
  }

  if (stockQuantity <= 20) {
    return "watch";
  }

  return "healthy";
}

function getStockLabel(stockQuantity) {
  if (stockQuantity <= 10) {
    return "Kritik stok";
  }

  if (stockQuantity <= 20) {
    return "Takipte";
  }

  return "Güçlü stok";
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
        <div className="brand-block">
          <div className="brand-mark">
            <span className="brand-icon">
              <Sparkles size={18} />
            </span>
            <span>Mini Order App</span>
          </div>
          <h1>Satış ve stok kontrol paneli</h1>
          <p className="subtitle">Sipariş akışı, stok durumu ve geçmiş kayıtlar tek ekranda.</p>
        </div>

        <nav className="tabs" aria-label="Uygulama sayfaları">
          {tabs.map(({ key, label, Icon }) => (
            <button className={activeTab === key ? "active" : ""} key={key} onClick={() => setActiveTab(key)}>
              <Icon size={17} />
              <span>{label}</span>
            </button>
          ))}
        </nav>
      </header>

      <div className="page-frame" key={activeTab}>
        {activeTab === "products" && <ProductList version={productsVersion} />}
        {activeTab === "create" && <CreateOrder onOrderCreated={handleOrderCreated} productsVersion={productsVersion} />}
        {activeTab === "orders" && <OrderList version={ordersVersion} />}
      </div>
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
    }, 220);

    return () => {
      clearTimeout(timeoutId);
      controller.abort();
    };
  }, [search, version]);

  const productStats = useMemo(() => {
    const totalStock = products.reduce((sum, product) => sum + product.stockQuantity, 0);
    const inventoryValue = products.reduce((sum, product) => sum + product.price * product.stockQuantity, 0);
    const criticalStock = products.filter((product) => product.stockQuantity <= 10).length;

    return { totalStock, inventoryValue, criticalStock };
  }, [products]);

  return (
    <section className="page-section">
      <div className="section-header">
        <div>
          <p className="eyebrow">Envanter</p>
          <h2>Ürün kataloğu</h2>
        </div>
        <label className="search-field">
          <Search size={17} />
          <input
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Ürün adı veya stok kodu"
          />
        </label>
      </div>

      {status === "ready" && (
        <div className="stats-grid">
          <Stat Icon={Package} label="Ürün" value={products.length} />
          <Stat Icon={Boxes} label="Toplam stok" value={productStats.totalStock} />
          <Stat Icon={AlertTriangle} label="Kritik stok" value={productStats.criticalStock} tone={productStats.criticalStock ? "warning" : "success"} />
          <Stat Icon={WalletCards} label="Stok değeri" value={currencyFormatter.format(productStats.inventoryValue)} />
        </div>
      )}

      <StatusBlock status={status} error={error} empty={!products.length} emptyText="Ürün bulunamadı." />

      <div className="product-grid">
        {products.map((product, index) => {
          const tone = getStockTone(product.stockQuantity);
          return (
            <article
              className={`product-card ${tone}`}
              key={product.id}
              style={{
                "--stock-level": `${(Math.min(product.stockQuantity, 30) / 30) * 100}%`,
                "--delay": `${index * 70}ms`
              }}
            >
              <div className="product-card-top">
                <span className="stock-code">{product.stockCode}</span>
                <span className={`stock-badge ${tone}`}>{getStockLabel(product.stockQuantity)}</span>
              </div>

              <div className="product-title">
                <h3>{product.name}</h3>
                <p>{currencyFormatter.format(product.price)}</p>
              </div>

              <div className="stock-panel">
                <div className="stock-line">
                  <span>Stok</span>
                  <strong>{product.stockQuantity}</strong>
                </div>
                <div className="stock-meter" aria-hidden="true">
                  <span />
                </div>
                <div className="stock-foot">
                  <span>Satılabilir adet</span>
                  <span>{product.stockQuantity > 0 ? "Aktif" : "Kapalı"}</span>
                </div>
              </div>
            </article>
          );
        })}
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

  const selectedLines = selectedItems.map((item) => {
    const product = products.find((entry) => entry.id === item.productId);
    return {
      ...item,
      product,
      lineTotal: product ? product.price * item.quantity : 0
    };
  });

  const estimatedTotal = selectedLines.reduce((total, item) => total + item.lineTotal, 0);
  const selectedQuantity = selectedItems.reduce((sum, item) => sum + item.quantity, 0);

  function updateQuantity(product, value) {
    const numericValue = Number(value);
    const safeValue = Number.isFinite(numericValue)
      ? Math.min(Math.max(numericValue, 0), product.stockQuantity)
      : 0;

    setQuantities((current) => ({
      ...current,
      [product.id]: safeValue === 0 ? "" : safeValue
    }));
  }

  async function submitOrder(event) {
    event.preventDefault();

    if (customerName.trim().length < 2) {
      setMessage({ type: "error", text: "Müşteri adı en az 2 karakter olmalı." });
      return;
    }

    if (selectedItems.length === 0) {
      setMessage({ type: "error", text: "En az bir ürün seçmelisiniz." });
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
      setMessage({ type: "success", text: "Sipariş başarıyla oluşturuldu." });
      onOrderCreated();
    } catch (err) {
      setStatus("ready");
      setMessage({ type: "error", text: err.message });
    }
  }

  return (
    <section className="page-section">
      <div className="section-header">
        <div>
          <p className="eyebrow">Yeni işlem</p>
          <h2>Sipariş oluştur</h2>
        </div>
        <div className="total-chip">{currencyFormatter.format(estimatedTotal)}</div>
      </div>

      {message.text && <p className={`message ${message.type}`}>{message.text}</p>}
      {status === "loading" && <StatusBlock status="loading" />}
      {status === "error" && message.text && null}

      <form className="order-layout" onSubmit={submitOrder}>
        <div className="order-workspace">
          <label className="field customer-field">
            <span>Müşteri adı</span>
            <input
              value={customerName}
              onChange={(event) => setCustomerName(event.target.value)}
              placeholder="Örn. Example Customer"
            />
          </label>

          <div className="line-items">
            {products.map((product, index) => {
              const quantity = quantities[product.id] ?? "";
              const remainingStock = product.stockQuantity - Number(quantity || 0);
              const tone = getStockTone(product.stockQuantity);

              return (
                <div className="line-item" key={product.id} style={{ "--delay": `${index * 45}ms` }}>
                  <div className="line-item-main">
                    <span className={`line-dot ${tone}`} />
                    <div>
                      <strong>{product.name}</strong>
                      <small>
                        {product.stockCode} - {currencyFormatter.format(product.price)} - kalan {remainingStock}
                      </small>
                    </div>
                  </div>
                  <div className="quantity-control">
                    <button type="button" onClick={() => updateQuantity(product, Number(quantity || 0) - 1)} aria-label={`${product.name} azalt`}>
                      <Minus size={15} />
                    </button>
                    <input
                      type="number"
                      min="0"
                      max={product.stockQuantity}
                      value={quantity}
                      onChange={(event) => updateQuantity(product, event.target.value)}
                    />
                    <button type="button" onClick={() => updateQuantity(product, Number(quantity || 0) + 1)} aria-label={`${product.name} artır`}>
                      <Plus size={15} />
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        </div>

        <aside className="order-summary-panel">
          <p className="eyebrow">Sepet özeti</p>
          <div className="summary-total">{currencyFormatter.format(estimatedTotal)}</div>
          <div className="summary-facts">
            <span>{selectedItems.length} ürün</span>
            <span>{selectedQuantity} adet</span>
          </div>
          <div className="summary-lines">
            {selectedLines.length === 0 && <p className="muted">Henüz ürün seçilmedi.</p>}
            {selectedLines.map((line) => (
              <div className="summary-line" key={line.productId}>
                <span>{line.product?.name}</span>
                <strong>{line.quantity} x {currencyFormatter.format(line.product?.price ?? 0)}</strong>
              </div>
            ))}
          </div>
          <button className="primary-action wide" type="submit" disabled={status === "submitting"}>
            <ShoppingCart size={17} />
            <span>{status === "submitting" ? "Kaydediliyor..." : "Siparişi Kaydet"}</span>
          </button>
        </aside>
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
          <div>
            <p className="eyebrow">Kayıtlar</p>
            <h2>Sipariş geçmişi</h2>
          </div>
        </div>

        <StatusBlock status={status} error={error} empty={!orders.length} emptyText="Henüz sipariş yok." />

        <div className="order-list">
          {orders.map((order, index) => (
            <button className="order-row" key={order.id} onClick={() => openOrder(order.id)} style={{ "--delay": `${index * 55}ms` }}>
              <span className="order-row-title">
                <ReceiptText size={18} />
                <span>
                  <strong>#{order.id} - {order.customerName}</strong>
                  <small>{dateFormatter.format(new Date(order.createdAtUtc))}</small>
                </span>
              </span>
              <span className="order-row-total">
                <strong>{currencyFormatter.format(order.totalAmount)}</strong>
                <small>{order.totalQuantity} adet</small>
              </span>
            </button>
          ))}
        </div>
      </div>

      <aside className="detail-panel">
        <div className="detail-title">
          <ReceiptText size={19} />
          <h2>Sipariş detayı</h2>
        </div>
        {detailStatus === "idle" && <EmptyDetail />}
        {detailStatus === "loading" && <StatusBlock status="loading" />}
        {selectedOrder && (
          <>
            <div className="detail-summary">
              <strong>#{selectedOrder.id} - {selectedOrder.customerName}</strong>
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
    return (
      <div className="status-block loading">
        <span className="loader" />
        <span>Yükleniyor...</span>
      </div>
    );
  }

  if (status === "error") {
    return (
      <p className="message error">
        <AlertTriangle size={17} />
        <span>{error}</span>
      </p>
    );
  }

  if (empty) {
    return <p className="muted empty-text">{emptyText}</p>;
  }

  return null;
}

function EmptyDetail() {
  return (
    <div className="empty-detail">
      <ReceiptText size={34} />
      <p>Sipariş seçilmedi.</p>
    </div>
  );
}

function Stat({ Icon, label, value, tone = "neutral" }) {
  return (
    <div className={`stat-card ${tone}`}>
      <span className="stat-icon">
        <Icon size={18} />
      </span>
      <span>{label}</span>
      <strong>{value}</strong>
    </div>
  );
}
