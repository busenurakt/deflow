import { useEffect, useMemo, useState } from "react";
import {
  AlertTriangle,
  ArrowDownUp,
  BarChart3,
  Boxes,
  CheckCircle2,
  CheckSquare,
  Minus,
  Package,
  PackageSearch,
  Plus,
  ReceiptText,
  RefreshCw,
  Search,
  ShoppingCart,
  SlidersHorizontal,
  Sparkles,
  Tags,
  TrendingUp,
  Trash2,
  UserRound,
  WalletCards,
  X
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
  { key: "create", label: "Sipariş", Icon: ShoppingCart },
  { key: "orders", label: "Kayıtlar", Icon: ReceiptText }
];

const tabKeys = new Set(tabs.map((tab) => tab.key));

const stockFilters = [
  { key: "all", label: "Tümü" },
  { key: "critical", label: "Kritik" },
  { key: "healthy", label: "Rahat" }
];

const orderStatuses = ["Hazırlanıyor", "Tamamlandı", "İptal edildi"];

const customerSuggestions = ["Example Customer", "Kurumsal Müşteri", "Perakende Müşteri"];

async function fetchJson(path, options) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: { "Content-Type": "application/json" },
    ...options
  });

  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.detail || problem?.title || "İstek tamamlanamadı.");
  }

  return response.status === 204 ? null : response.json();
}

function stockTone(stockQuantity) {
  if (stockQuantity <= 10) return "critical";
  if (stockQuantity <= 20) return "watch";
  return "healthy";
}

function stockLabel(stockQuantity) {
  if (stockQuantity <= 10) return "Kritik stok";
  if (stockQuantity <= 20) return "Takipte";
  return "Rahat stok";
}

function calculateProductStats(products) {
  return {
    productCount: products.length,
    totalStock: products.reduce((sum, product) => sum + product.stockQuantity, 0),
    stockValue: products.reduce((sum, product) => sum + product.price * product.stockQuantity, 0),
    criticalCount: products.filter((product) => product.stockQuantity <= 10).length
  };
}

function getActiveTabFromHash() {
  if (typeof window === "undefined") return "products";
  const hashTab = window.location.hash.replace("#", "");
  return tabKeys.has(hashTab) ? hashTab : "products";
}

export default function App() {
  const [activeTab, setActiveTab] = useState(getActiveTabFromHash);
  const [productsVersion, setProductsVersion] = useState(0);
  const [ordersVersion, setOrdersVersion] = useState(0);
  const [toast, setToast] = useState(null);

  useEffect(() => {
    function syncTabFromHash() {
      setActiveTab(getActiveTabFromHash());
    }

    syncTabFromHash();
    window.addEventListener("hashchange", syncTabFromHash);
    return () => window.removeEventListener("hashchange", syncTabFromHash);
  }, []);

  function refreshData() {
    setProductsVersion((version) => version + 1);
    setOrdersVersion((version) => version + 1);
  }

  function showToast(type, text) {
    setToast({ id: Date.now(), type, text });
  }

  function navigateToTab(tabKey) {
    setActiveTab(tabKey);
    if (typeof window !== "undefined" && window.location.hash !== `#${tabKey}`) {
      window.location.hash = tabKey;
    }
  }

  function handleOrderCreated() {
    refreshData();
    navigateToTab("orders");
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
          <h1>Satış operasyon paneli</h1>
          <p className="subtitle">Stok görünürlüğü, sipariş oluşturma ve geçmiş kayıtlar için uçtan uca mini yönetim ekranı.</p>
        </div>

        <div className="top-actions">
          <button className="ghost-action" type="button" onClick={refreshData}>
            <RefreshCw size={16} />
            <span>Yenile</span>
          </button>
          <nav className="tabs" aria-label="Uygulama sayfaları">
            {tabs.map(({ key, label, Icon }) => (
              <button aria-current={activeTab === key ? "page" : undefined} className={activeTab === key ? "active" : ""} key={key} onClick={() => navigateToTab(key)} type="button">
                <Icon size={17} />
                <span>{label}</span>
              </button>
            ))}
          </nav>
        </div>
      </header>

      <OverviewStrip productsVersion={productsVersion} ordersVersion={ordersVersion} />

      <div className="page-frame" key={activeTab}>
        {activeTab === "products" && <ProductList notify={showToast} onDataChanged={refreshData} version={productsVersion} />}
        {activeTab === "create" && <CreateOrder notify={showToast} onOrderCreated={handleOrderCreated} productsVersion={productsVersion} />}
        {activeTab === "orders" && <OrderList notify={showToast} onDataChanged={refreshData} version={ordersVersion} />}
      </div>

      <Toast toast={toast} onClose={() => setToast(null)} />
    </main>
  );
}

function OverviewStrip({ productsVersion, ordersVersion }) {
  const [snapshot, setSnapshot] = useState({ products: [], orders: [], analytics: { dailySales: [], topProducts: [] }, status: "loading", error: "" });

  useEffect(() => {
    let ignore = false;

    async function loadOverview() {
      setSnapshot((current) => ({ ...current, status: "loading", error: "" }));

      try {
        const [products, orders, analytics] = await Promise.all([fetchJson("/products"), fetchJson("/orders"), fetchJson("/orders/analytics")]);
        if (!ignore) {
          setSnapshot({ products, orders, analytics, status: "ready", error: "" });
        }
      } catch (err) {
        if (!ignore) {
          setSnapshot({ products: [], orders: [], analytics: { dailySales: [], topProducts: [] }, status: "error", error: err.message });
        }
      }
    }

    loadOverview();
    return () => {
      ignore = true;
    };
  }, [productsVersion, ordersVersion]);

  const productStats = calculateProductStats(snapshot.products);
  const activeOrders = snapshot.orders.filter((order) => order.status !== "İptal edildi");
  const revenue = activeOrders.reduce((sum, order) => sum + order.totalAmount, 0);
  const unitsSold = activeOrders.reduce((sum, order) => sum + order.totalQuantity, 0);
  const criticalProducts = snapshot.products.filter((product) => product.stockQuantity <= 10);
  const latestOrder = snapshot.orders[0];
  const maxDailyRevenue = Math.max(...snapshot.analytics.dailySales.map((day) => day.revenue), 1);

  return (
    <>
      <section className="overview-strip" aria-label="Genel özet">
        <MiniMetric Icon={Package} label="Ürün" value={productStats.productCount} />
        <MiniMetric Icon={Boxes} label="Stok" value={productStats.totalStock} />
        <MiniMetric Icon={ReceiptText} label="Sipariş" value={snapshot.orders.length} />
        <MiniMetric Icon={TrendingUp} label="Satılan adet" value={unitsSold} />
        <MiniMetric Icon={WalletCards} label="Ciro" value={currencyFormatter.format(revenue)} />
        <div className={`api-state ${snapshot.status}`}>
          {snapshot.status === "error" ? <AlertTriangle size={16} /> : <CheckCircle2 size={16} />}
          <span>{snapshot.status === "error" ? snapshot.error : "API aktif"}</span>
        </div>
      </section>

      <section className="insight-strip" aria-label="Operasyon içgörüleri">
        <InsightCard
          Icon={AlertTriangle}
          label="Stok alarmı"
          tone={criticalProducts.length ? "warning" : "success"}
          value={criticalProducts.length ? `${criticalProducts.length} ürün kritik` : "Risk yok"}
          detail={criticalProducts.length ? criticalProducts.map((product) => product.stockCode).join(", ") : "Tüm ürünler satışa uygun seviyede."}
        />
        <InsightCard
          Icon={ReceiptText}
          label="Son sipariş"
          value={latestOrder ? `#${latestOrder.id} - ${latestOrder.customerName}` : "Henüz kayıt yok"}
          detail={latestOrder ? dateFormatter.format(new Date(latestOrder.createdAtUtc)) : "İlk sipariş oluşturulduğunda burada görünür."}
        />
        <InsightCard
          Icon={TrendingUp}
          label="Sepet performansı"
          value={snapshot.orders.length ? currencyFormatter.format(revenue / snapshot.orders.length) : currencyFormatter.format(0)}
          detail="Ortalama sipariş tutarı"
        />
      </section>

      <section className="analytics-strip" aria-label="Satış analitiği">
        <div className="analytics-card">
          <div className="analytics-title">
            <BarChart3 size={18} />
            <span>Günlük satış</span>
          </div>
          <div className="mini-chart">
            {snapshot.analytics.dailySales.length === 0 && <span className="muted">Henüz grafik verisi yok.</span>}
            {snapshot.analytics.dailySales.map((day) => (
              <div className="bar-item" key={day.label}>
                <span style={{ height: `${Math.max((day.revenue / maxDailyRevenue) * 100, 10)}%` }} />
                <small>{day.label}</small>
              </div>
            ))}
          </div>
        </div>
        <div className="analytics-card">
          <div className="analytics-title">
            <CheckSquare size={18} />
            <span>Çok satanlar</span>
          </div>
          <div className="top-products">
            {snapshot.analytics.topProducts.length === 0 && <span className="muted">Henüz satış verisi yok.</span>}
            {snapshot.analytics.topProducts.map((product) => (
              <div className="top-product" key={product.productName}>
                <span>{product.productName}</span>
                <strong>{product.quantity} adet</strong>
              </div>
            ))}
          </div>
        </div>
      </section>
    </>
  );
}

function ProductList({ notify, onDataChanged, version }) {
  const [search, setSearch] = useState("");
  const [sortBy, setSortBy] = useState("name");
  const [stockFilter, setStockFilter] = useState("all");
  const [categoryFilter, setCategoryFilter] = useState("all");
  const [categories, setCategories] = useState([]);
  const [products, setProducts] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState("");

  useEffect(() => {
    let ignore = false;

    async function loadCategories() {
      try {
        const data = await fetchJson("/products/categories");
        if (!ignore) {
          setCategories(data);
        }
      } catch {
        if (!ignore) {
          setCategories([]);
        }
      }
    }

    loadCategories();
    return () => {
      ignore = true;
    };
  }, [version]);

  useEffect(() => {
    const controller = new AbortController();
    const timeoutId = setTimeout(async () => {
      setStatus("loading");
      setError("");

      try {
        const params = new URLSearchParams();
        if (search.trim()) params.set("search", search.trim());
        if (categoryFilter !== "all") params.set("category", categoryFilter);
        const query = params.toString() ? `?${params}` : "";
        const data = await fetchJson(`/products${query}`, { signal: controller.signal });
        setProducts(data);
        setStatus("ready");
      } catch (err) {
        if (err.name !== "AbortError") {
          setError(err.message);
          setStatus("error");
        }
      }
    }, 180);

    return () => {
      clearTimeout(timeoutId);
      controller.abort();
    };
  }, [categoryFilter, search, version]);

  const displayedProducts = useMemo(() => {
    return [...products]
      .filter((product) => {
        if (stockFilter === "critical") return product.stockQuantity <= 10;
        if (stockFilter === "healthy") return product.stockQuantity > 10;
        return true;
      })
      .sort((first, second) => {
        if (sortBy === "price-desc") return second.price - first.price;
        if (sortBy === "stock-asc") return first.stockQuantity - second.stockQuantity;
        return first.name.localeCompare(second.name);
      });
  }, [products, sortBy, stockFilter]);

  const stats = calculateProductStats(displayedProducts);
  const hasActiveFilters = search.trim().length > 0 || stockFilter !== "all" || categoryFilter !== "all";

  function clearCatalogFilters() {
    setSearch("");
    setSortBy("name");
    setStockFilter("all");
    setCategoryFilter("all");
  }

  async function updateStock(productId, stockQuantity) {
    try {
      await fetchJson(`/products/${productId}/stock`, {
        method: "PATCH",
        body: JSON.stringify({ stockQuantity })
      });
      notify("success", "Stok güncellendi.");
      onDataChanged();
    } catch (err) {
      notify("error", err.message);
    }
  }

  return (
    <section className="page-section">
      <div className="section-header">
        <div>
          <p className="eyebrow">Envanter</p>
          <h2>Ürün kataloğu</h2>
        </div>
      </div>

      <div className="catalog-controls">
        <div className="control-copy">
          <span>Listeyi daralt</span>
          <strong>Arama ve filtreleme</strong>
          <p>{status === "loading" ? "Ürünler güncelleniyor." : `${displayedProducts.length} ürün gösteriliyor.`}</p>
          {hasActiveFilters && (
            <button className="clear-filter" type="button" onClick={clearCatalogFilters}>
              <X size={15} />
              <span>Filtreleri temizle</span>
            </button>
          )}
        </div>

        <div className="control-grid">
          <label className="search-field wide">
            <Search size={17} />
            <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Ürün adı veya stok kodu ara" />
          </label>

          <label className="select-field">
            <ArrowDownUp size={16} />
            <select value={sortBy} onChange={(event) => setSortBy(event.target.value)}>
              <option value="name">Sıralama: ada göre</option>
              <option value="stock-asc">Sıralama: stok azdan çoğa</option>
              <option value="price-desc">Sıralama: fiyat yüksekten düşüğe</option>
            </select>
          </label>

          <label className="select-field">
            <SlidersHorizontal size={16} />
            <select value={stockFilter} onChange={(event) => setStockFilter(event.target.value)} aria-label="Stok filtresi">
              {stockFilters.map((filter) => (
                <option key={filter.key} value={filter.key}>
                  Stok: {filter.label}
                </option>
              ))}
            </select>
          </label>

          <label className="select-field">
            <Tags size={16} />
            <select value={categoryFilter} onChange={(event) => setCategoryFilter(event.target.value)} aria-label="Kategori filtresi">
              <option value="all">Kategori: Tümü</option>
              {categories.map((category) => (
                <option key={category} value={category}>
                  Kategori: {category}
                </option>
              ))}
            </select>
          </label>
        </div>
      </div>

      {status === "ready" && (
        <div className="stats-grid">
          <Stat Icon={Package} label="Listelenen ürün" value={stats.productCount} />
          <Stat Icon={Boxes} label="Toplam stok" value={stats.totalStock} />
          <Stat Icon={AlertTriangle} label="Kritik ürün" value={stats.criticalCount} tone={stats.criticalCount ? "warning" : "success"} />
          <Stat Icon={WalletCards} label="Stok değeri" value={currencyFormatter.format(stats.stockValue)} />
        </div>
      )}

      <StatusBlock status={status} error={error} empty={!displayedProducts.length} emptyText="Bu filtreyle eşleşen ürün bulunamadı." />

      <div className="product-grid">
        {displayedProducts.map((product, index) => (
          <ProductCard index={index} key={product.id} onStockUpdate={updateStock} product={product} />
        ))}
      </div>
    </section>
  );
}

function ProductCard({ product, index, onStockUpdate }) {
  const [stockDraft, setStockDraft] = useState(product.stockQuantity);
  const [isSaving, setIsSaving] = useState(false);
  const tone = stockTone(product.stockQuantity);
  const stockPercentage = (Math.min(product.stockQuantity, 30) / 30) * 100;
  const hasStockChange = Number(stockDraft) !== product.stockQuantity;

  useEffect(() => {
    setStockDraft(product.stockQuantity);
  }, [product.stockQuantity]);

  async function saveStock() {
    const nextStock = Math.max(0, Number(stockDraft || 0));
    setIsSaving(true);
    await onStockUpdate(product.id, nextStock);
    setIsSaving(false);
  }

  return (
    <article className={`product-card ${tone}`} style={{ "--stock-level": `${stockPercentage}%`, "--delay": `${index * 60}ms` }}>
      <div className="product-card-top">
        <span className="stock-code">{product.stockCode}</span>
        <span className={`stock-badge ${tone}`}>{stockLabel(product.stockQuantity)}</span>
      </div>

      <div className="product-title">
        <h3>{product.name}</h3>
        <span>{product.category}</span>
        <p>{currencyFormatter.format(product.price)}</p>
      </div>

      <div className="stock-panel">
        <div className="stock-line">
          <span>Mevcut stok</span>
          <strong>{product.stockQuantity}</strong>
        </div>
        <div className="stock-meter" aria-hidden="true">
          <span />
        </div>
        <div className="stock-foot">
          <span>Durum</span>
          <span>{product.stockQuantity > 0 ? "Satışa açık" : "Satış kapalı"}</span>
        </div>
        <div className="stock-edit">
          <input aria-label={`${product.name} stok miktarı`} min="0" type="number" value={stockDraft} onChange={(event) => setStockDraft(event.target.value)} />
          <button disabled={!hasStockChange || isSaving} onClick={saveStock} type="button">
            {isSaving ? "..." : "Güncelle"}
          </button>
        </div>
      </div>
    </article>
  );
}

function CreateOrder({ notify, onOrderCreated, productsVersion }) {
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
    return { ...item, product, lineTotal: product ? product.price * item.quantity : 0 };
  });

  const estimatedTotal = selectedLines.reduce((total, item) => total + item.lineTotal, 0);
  const selectedQuantity = selectedItems.reduce((sum, item) => sum + item.quantity, 0);
  const canSubmit = customerName.trim().length >= 2 && selectedItems.length > 0 && status !== "submitting";
  const hasCriticalSelection = selectedLines.some((line) => line.product && line.product.stockQuantity <= 10);
  const customerError = customerName.length > 0 && customerName.trim().length < 2 ? "En az 2 karakter gir." : "";
  const cartError = customerName.trim().length >= 2 && selectedItems.length === 0 ? "Sepete en az bir ürün ekle." : "";
  const submitLabel = status === "submitting"
    ? "Kaydediliyor..."
    : customerName.trim().length < 2
      ? "Müşteri adı gerekli"
      : selectedItems.length === 0
        ? "Ürün seçmelisin"
        : "Siparişi Kaydet";

  function updateQuantity(product, value) {
    const numericValue = Number(value);
    const safeValue = Number.isFinite(numericValue)
      ? Math.min(Math.max(numericValue, 0), product.stockQuantity)
      : 0;

    setQuantities((current) => ({ ...current, [product.id]: safeValue }));
  }

  function clearCart() {
    setQuantities({});
    setMessage({ type: "", text: "" });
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
        body: JSON.stringify({ customerName, items: selectedItems })
      });

      setCustomerName("");
      setQuantities({});
      setStatus("ready");
      setMessage({ type: "success", text: "Sipariş başarıyla oluşturuldu." });
      notify("success", "Sipariş başarıyla oluşturuldu.");
      onOrderCreated();
    } catch (err) {
      setStatus("ready");
      setMessage({ type: "error", text: err.message });
      notify("error", err.message);
    }
  }

  return (
    <section className="page-section">
      <div className="section-header">
        <div>
          <p className="eyebrow">Yeni işlem</p>
          <h2>Sipariş oluştur</h2>
        </div>
      </div>

      {message.text && (
        <p className={`message ${message.type}`}>
          {message.type === "success" ? <CheckCircle2 size={17} /> : <AlertTriangle size={17} />}
          <span>{message.text}</span>
        </p>
      )}
      {status === "loading" && <StatusBlock status="loading" />}

      <form className="order-layout" onSubmit={submitOrder}>
        <div className="order-workspace">
          <section className="field customer-field">
            <label className="field-title" htmlFor="customer-name">
              <UserRound size={16} />
              Müşteri adı
            </label>
            <input id="customer-name" value={customerName} onChange={(event) => setCustomerName(event.target.value)} placeholder="Örn. Example Customer" />
            {customerError && <span className="field-error">{customerError}</span>}
            <div className="suggestion-row">
              {customerSuggestions.map((customer) => (
                <button className={customerName === customer ? "active" : ""} key={customer} type="button" onClick={() => setCustomerName(customer)}>
                  {customer}
                </button>
              ))}
            </div>
          </section>

          <div className="line-items">
            {products.map((product, index) => {
              const quantity = quantities[product.id] ?? 0;
              const numericQuantity = Number(quantity || 0);
              const remainingStock = product.stockQuantity - Number(quantity || 0);
              const tone = stockTone(product.stockQuantity);
              const lineTotal = product.price * numericQuantity;

              return (
                <div className={`line-item ${numericQuantity > 0 ? "selected" : ""}`} key={product.id} style={{ "--delay": `${index * 45}ms` }}>
                  <div className="line-item-main">
                    <span className={`line-dot ${tone}`} />
                    <div>
                      <strong>{product.name}</strong>
                      <small>{product.stockCode} - {currencyFormatter.format(product.price)} - kalan {remainingStock}</small>
                    </div>
                  </div>
                  <div className="line-actions">
                    {numericQuantity > 0 && <span className="line-total">{currencyFormatter.format(lineTotal)}</span>}
                    <div className="quantity-control">
                      <button type="button" onClick={() => updateQuantity(product, Number(quantity || 0) - 1)} aria-label={`${product.name} azalt`} disabled={numericQuantity === 0}>
                        <Minus size={15} />
                      </button>
                      <input type="number" min="0" max={product.stockQuantity} value={quantity} onChange={(event) => updateQuantity(product, event.target.value)} />
                      <button type="button" onClick={() => updateQuantity(product, Number(quantity || 0) + 1)} aria-label={`${product.name} artır`} disabled={numericQuantity >= product.stockQuantity}>
                        <Plus size={15} />
                      </button>
                    </div>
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
          <div className={`summary-alert ${hasCriticalSelection ? "warning" : "success"}`}>
            {hasCriticalSelection ? <AlertTriangle size={16} /> : <CheckCircle2 size={16} />}
            <span>{hasCriticalSelection ? "Sepette kritik stoklu ürün var." : "Sepet stok açısından uygun."}</span>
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
          {cartError && <span className="field-error">{cartError}</span>}
          {selectedItems.length > 0 && (
            <button className="clear-cart" type="button" onClick={clearCart}>
              <Trash2 size={16} />
              <span>Sepeti temizle</span>
            </button>
          )}
          <button className="primary-action wide" type="submit" disabled={!canSubmit}>
            <ShoppingCart size={17} />
            <span>{submitLabel}</span>
          </button>
        </aside>
      </form>
    </section>
  );
}

function OrderList({ notify, onDataChanged, version }) {
  const [orders, setOrders] = useState([]);
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [statusFilter, setStatusFilter] = useState("all");
  const [status, setStatus] = useState("loading");
  const [detailStatus, setDetailStatus] = useState("idle");
  const [error, setError] = useState("");

  useEffect(() => {
    let ignore = false;

    async function loadOrders() {
      setStatus("loading");
      setError("");

      try {
        const query = statusFilter === "all" ? "" : `?status=${encodeURIComponent(statusFilter)}`;
        const data = await fetchJson(`/orders${query}`);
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
  }, [statusFilter, version]);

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

  async function updateSelectedStatus(nextStatus) {
    if (!selectedOrder) return;

    try {
      const updatedOrder = await fetchJson(`/orders/${selectedOrder.id}/status`, {
        method: "PATCH",
        body: JSON.stringify({ status: nextStatus })
      });
      setSelectedOrder(updatedOrder);
      notify("success", "Sipariş durumu güncellendi.");
      onDataChanged();
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function cancelSelectedOrder() {
    if (!selectedOrder) return;

    try {
      const updatedOrder = await fetchJson(`/orders/${selectedOrder.id}/cancel`, { method: "POST" });
      setSelectedOrder(updatedOrder);
      notify("success", "Sipariş iptal edildi, stok geri alındı.");
      onDataChanged();
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function deleteSelectedOrder() {
    if (!selectedOrder) return;

    try {
      await fetchJson(`/orders/${selectedOrder.id}`, { method: "DELETE" });
      setSelectedOrder(null);
      setDetailStatus("idle");
      notify("success", "Sipariş silindi.");
      onDataChanged();
    } catch (err) {
      notify("error", err.message);
    }
  }

  const orderTotal = orders.reduce((sum, order) => sum + order.totalAmount, 0);

  return (
    <section className="page-section">
      <div className="orders-shell">
        <div className="section-header">
          <div>
            <p className="eyebrow">Kayıtlar</p>
            <h2>Sipariş geçmişi</h2>
          </div>
          <div className="orders-actions">
            <label className="select-field compact">
              <SlidersHorizontal size={16} />
              <select value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)} aria-label="Sipariş durumu filtresi">
                <option value="all">Durum: Tümü</option>
                {orderStatuses.map((orderStatus) => (
                  <option key={orderStatus} value={orderStatus}>
                    Durum: {orderStatus}
                  </option>
                ))}
              </select>
            </label>
            <div className="total-chip">{currencyFormatter.format(orderTotal)}</div>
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
              <span className={`status-pill ${statusClass(order.status)}`}>{order.status}</span>
              <span className="order-row-total">
                <strong>{currencyFormatter.format(order.totalAmount)}</strong>
                <small>{order.totalQuantity} adet</small>
              </span>
            </button>
          ))}
        </div>
      </div>

      <OrderDetailModal
        detailStatus={detailStatus}
        onCancel={cancelSelectedOrder}
        onClose={() => setSelectedOrder(null)}
        onDelete={deleteSelectedOrder}
        onStatusChange={updateSelectedStatus}
        order={selectedOrder}
      />
    </section>
  );
}

function statusClass(status) {
  if (status === "Tamamlandı") return "success";
  if (status === "İptal edildi") return "danger";
  return "warning";
}

function OrderDetailModal({ detailStatus, onCancel, onClose, onDelete, onStatusChange, order }) {
  if (!order && detailStatus !== "loading") {
    return null;
  }

  return (
    <div className="modal-backdrop" role="presentation">
      <aside className="detail-modal" role="dialog" aria-modal="true" aria-label="Sipariş detayı">
        <div className="modal-head">
          <div className="detail-title">
            <ReceiptText size={19} />
            <h2>Sipariş detayı</h2>
          </div>
          <button className="icon-action" onClick={onClose} type="button" aria-label="Detayı kapat">
            <X size={18} />
          </button>
        </div>

        {detailStatus === "loading" && <StatusBlock status="loading" />}

        {order && (
          <>
            <div className="detail-summary">
              <strong>#{order.id} - {order.customerName}</strong>
              <span>{currencyFormatter.format(order.totalAmount)}</span>
            </div>
            <label className="select-field">
              <SlidersHorizontal size={16} />
              <select value={order.status} onChange={(event) => onStatusChange(event.target.value)} disabled={order.status === "İptal edildi"}>
                {orderStatuses.map((status) => (
                  <option key={status} value={status}>
                    {status}
                  </option>
                ))}
              </select>
            </label>
            <div className="detail-lines">
              {order.items.map((item) => (
                <div className="detail-line" key={`${order.id}-${item.productId}`}>
                  <span>
                    <strong>{item.productName}</strong>
                    <small>{item.productStockCode}</small>
                  </span>
                  <span>{item.quantity} x {currencyFormatter.format(item.unitPrice)}</span>
                  <strong>{currencyFormatter.format(item.lineTotal)}</strong>
                </div>
              ))}
            </div>
            <div className="modal-actions">
              <button className="clear-cart" disabled={order.status === "İptal edildi"} onClick={onCancel} type="button">
                <X size={16} />
                <span>İptal et</span>
              </button>
              <button className="danger-action" onClick={onDelete} type="button">
                <Trash2 size={16} />
                <span>Sil</span>
              </button>
            </div>
          </>
        )}
      </aside>
    </div>
  );
}

function Toast({ toast, onClose }) {
  useEffect(() => {
    if (!toast) return undefined;

    const timeoutId = setTimeout(onClose, 3200);
    return () => clearTimeout(timeoutId);
  }, [onClose, toast]);

  if (!toast) return null;

  const isError = toast.type === "error";

  return (
    <div className={`toast ${isError ? "error" : "success"}`} role="status">
      {isError ? <AlertTriangle size={17} /> : <CheckCircle2 size={17} />}
      <span>{toast.text}</span>
      <button onClick={onClose} type="button" aria-label="Bildirimi kapat">
        <X size={15} />
      </button>
    </div>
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

function MiniMetric({ Icon, label, value }) {
  return (
    <div className="mini-metric">
      <Icon size={16} />
      <span>{label}</span>
      <strong>{value}</strong>
    </div>
  );
}

function InsightCard({ Icon, label, value, detail, tone = "neutral" }) {
  return (
    <article className={`insight-card ${tone}`}>
      <span className="insight-icon">
        <Icon size={18} />
      </span>
      <div>
        <span>{label}</span>
        <strong>{value}</strong>
        <p>{detail}</p>
      </div>
    </article>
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
