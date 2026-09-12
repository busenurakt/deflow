import { useEffect, useMemo, useState } from "react";
import {
  AlertTriangle,
  ArrowDownUp,
  BarChart3,
  Boxes,
  CheckCircle2,
  Download,
  FileText,
  LogOut,
  Minus,
  Package,
  PackagePlus,
  PackageSearch,
  Plus,
  ReceiptText,
  RefreshCw,
  Save,
  Search,
  Settings,
  ShieldCheck,
  ShoppingCart,
  SlidersHorizontal,
  Sparkles,
  SquarePen,
  Tags,
  Trash2,
  UserPlus,
  UserRound,
  WalletCards,
  X
} from "lucide-react";

const configuredApiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5000/api";
const API_BASE_URL = configuredApiBaseUrl.replace(/\/$/, "");
const SESSION_KEY = "deflow-session";
const AUTH_EXPIRED_EVENT = "deflow-auth-expired";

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
  { key: "orders", label: "Kayıtlar", Icon: ReceiptText },
  { key: "admin", label: "Yönetim", Icon: ShieldCheck }
];

const tabKeys = new Set(tabs.map((tab) => tab.key));
const stockFilters = [
  { key: "all", label: "Tümü" },
  { key: "critical", label: "Kritik" },
  { key: "healthy", label: "Rahat" }
];
const orderStatuses = ["Hazırlanıyor", "Tamamlandı", "İptal edildi"];
const stockReasons = ["Sayım düzeltmesi", "Tedarik girişi", "Hasarlı ürün", "İade işlemi"];
const roleOptions = ["Admin", "Sales", "Warehouse"];

const emptyProductForm = {
  stockCode: "",
  name: "",
  category: "",
  price: 0,
  stockQuantity: 0
};

const emptyCustomerForm = {
  name: "",
  phone: "",
  email: "",
  address: "",
  taxNumber: ""
};

const emptyUserForm = {
  username: "",
  displayName: "",
  role: "Sales",
  password: ""
};

function readSession() {
  try {
    return JSON.parse(localStorage.getItem(SESSION_KEY) ?? "null");
  } catch {
    return null;
  }
}

function clearSavedSession() {
  localStorage.removeItem(SESSION_KEY);
}

function notifyAuthExpired() {
  clearSavedSession();
  window.dispatchEvent(new Event(AUTH_EXPIRED_EVENT));
}

function isExpiredSession(response) {
  return response.status === 401 && Boolean(readSession()?.token);
}

function throwIfExpiredSession(response) {
  if (!isExpiredSession(response)) return;
  notifyAuthExpired();
  throw new Error("Oturum gecersiz kaldi. Lutfen tekrar giris yapin.");
}

async function fetchJson(path, options = {}) {
  const session = readSession();
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      ...(session?.token ? { Authorization: `Bearer ${session.token}` } : {}),
      ...(options.headers ?? {})
    }
  });

  if (!response.ok) {
    throwIfExpiredSession(response);
    const problem = await response.json().catch(() => null);
    throw new Error(getProblemMessage(problem));
  }

  return response.status === 204 ? null : response.json();
}

function getProblemMessage(problem) {
  if (!problem) return "İstek tamamlanamadı.";

  const validationMessages = problem.errors
    ? Object.entries(problem.errors)
        .flatMap(([field, messages]) => (Array.isArray(messages) ? messages.map((message) => `${field}: ${message}`) : []))
    : [];

  if (validationMessages.length > 0) {
    return validationMessages.join(" ");
  }

  return problem.detail || problem.title || "İstek tamamlanamadı.";
}

function can(user, roles) {
  return Boolean(user && roles.includes(user.role));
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

function statusClass(status) {
  if (status === "Tamamlandı") return "success";
  if (status === "İptal edildi") return "danger";
  return "warning";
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
  const [session, setSession] = useState(readSession);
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

  function handleLogin(loginSession) {
    localStorage.setItem(SESSION_KEY, JSON.stringify(loginSession));
    setSession(loginSession);
    showToast("success", "Giriş başarılı.");
  }

  function handleLogout() {
    clearSavedSession();
    setSession(null);
    navigateToTab("products");
  }

  useEffect(() => {
    function handleExpiredSession() {
      setSession(null);
      navigateToTab("products");
      showToast("error", "Oturum temizlendi. Lütfen tekrar giriş yapın.");
    }

    window.addEventListener(AUTH_EXPIRED_EVENT, handleExpiredSession);
    return () => window.removeEventListener(AUTH_EXPIRED_EVENT, handleExpiredSession);
  }, []);

  function handleOrderCreated() {
    refreshData();
    navigateToTab("orders");
  }

  if (!session) {
    return (
      <main className="login-shell">
        <LoginScreen onLogin={handleLogin} />
        <Toast toast={toast} onClose={() => setToast(null)} />
      </main>
    );
  }

  return (
    <main className="app-shell">
      <header className="topbar">
        <div className="brand-block">
          <div className="brand-mark">
            <span className="brand-icon">
              <Sparkles size={18} />
            </span>
            <span>deflow</span>
          </div>
          <h1>Satış operasyon paneli</h1>
          <p className="subtitle">
            Ürün, stok, müşteri, sipariş, fatura ve yönetim akışlarını tek ekranda toparlayan mini ticari yönetim paneli.
          </p>
        </div>

        <div className="top-actions">
          <div className="session-pill">
            <UserRound size={16} />
            <small>{session.user.companyName}{session.user.companySlug ? ` / ${session.user.companySlug}` : ""}</small>
            <span>{session.user.displayName}</span>
            <strong>{session.user.role}</strong>
            <button type="button" onClick={handleLogout} aria-label="Çıkış yap">
              <LogOut size={15} />
            </button>
          </div>
          <button className="ghost-action" type="button" onClick={refreshData}>
            <RefreshCw size={16} />
            <span>Yenile</span>
          </button>
          <nav className="tabs" aria-label="Uygulama sayfaları">
            {tabs.map(({ key, label, Icon }) => (
              <button
                aria-current={activeTab === key ? "page" : undefined}
                className={activeTab === key ? "active" : ""}
                key={key}
                onClick={() => navigateToTab(key)}
                type="button"
              >
                <Icon size={17} />
                <span>{label}</span>
              </button>
            ))}
          </nav>
        </div>
      </header>

      <OverviewStrip productsVersion={productsVersion} ordersVersion={ordersVersion} />

      <div className="page-frame" key={activeTab}>
        {activeTab === "products" && <ProductList notify={showToast} onDataChanged={refreshData} session={session} version={productsVersion} />}
        {activeTab === "create" && <CreateOrder notify={showToast} onOrderCreated={handleOrderCreated} productsVersion={productsVersion} session={session} />}
        {activeTab === "orders" && <OrderList notify={showToast} onDataChanged={refreshData} session={session} version={ordersVersion} />}
        {activeTab === "admin" && <AdminPage notify={showToast} onDataChanged={refreshData} session={session} />}
      </div>

      <Toast toast={toast} onClose={() => setToast(null)} />
    </main>
  );
}

function LoginScreen({ onLogin }) {
  const [mode, setMode] = useState("login");
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [companySlug, setCompanySlug] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [companyName, setCompanyName] = useState("");
  const [status, setStatus] = useState("idle");
  const [error, setError] = useState("");
  const [wakingUp, setWakingUp] = useState(false);

  async function submit(event) {
    event.preventDefault();
    setStatus("loading");
    setError("");
    setWakingUp(false);

    const wakeTimer = setTimeout(() => setWakingUp(true), 4000);

    try {
      const path = mode === "login" ? "/auth/login" : "/auth/register";
      const payload = mode === "login"
        ? { username, password, companySlug }
        : { username, password, displayName, companyName };
      const data = await fetchJson(path, {
        method: "POST",
        body: JSON.stringify(payload)
      });
      onLogin(data);
    } catch (err) {
      setError(err.message);
    } finally {
      clearTimeout(wakeTimer);
      setWakingUp(false);
      setStatus("idle");
    }
  }

  function switchMode(nextMode) {
    setMode(nextMode);
    setError("");
    if (nextMode === "login") {
      setUsername("");
      setPassword("");
      setCompanySlug("");
    } else {
      setUsername("");
      setPassword("");
      setCompanySlug("");
      setDisplayName("");
      setCompanyName("");
    }
  }

  return (
    <section className="auth-stage">
      <div className="auth-showcase">
        <div className="auth-product-badge">
          <span>
            <strong>deflow</strong>
            <small>Stok • Sipariş • Fatura</small>
          </span>
        </div>

        <div className="auth-content">
          <div className="auth-visual" aria-hidden="true">
            <div className="motion-orbit">
              <span className="orbit-ring ring-one" />
              <span className="orbit-ring ring-two" />
              <span className="orbit-core">
                <Sparkles size={26} />
              </span>
              <span className="orbit-dot dot-one" />
              <span className="orbit-dot dot-two" />
              <span className="orbit-dot dot-three" />
            </div>
            <div className="floating-card card-order">
              <ReceiptText size={18} />
              <span>Sipariş</span>
            </div>
            <div className="floating-card card-stock">
              <Boxes size={18} />
              <span>Stok</span>
            </div>
            <div className="floating-card card-invoice">
              <FileText size={18} />
              <span>Fatura</span>
            </div>
            <div className="flow-lines">
              <span />
              <span />
              <span />
            </div>
          </div>

          <div className="login-panel">
          <div className="auth-panel-heading">
            <p>Hoş geldin</p>
            <h1>{mode === "login" ? "Hesabınla devam et" : "Yeni hesap oluştur"}</h1>
          </div>

          <div className="auth-toggle" role="tablist" aria-label="Kimlik doğrulama modu">
            <button className={mode === "login" ? "active" : ""} type="button" onClick={() => switchMode("login")}>
              <ShieldCheck size={16} />
              <span>Giriş yap</span>
            </button>
            <button className={mode === "register" ? "active" : ""} type="button" onClick={() => switchMode("register")}>
              <UserPlus size={16} />
              <span>Üye ol</span>
            </button>
          </div>

          <div>
            <p className="eyebrow">{mode === "login" ? "Hesap doğrulama" : "Firma kurulumu"}</p>
            <h2>{mode === "login" ? "Yetkili panele giriş" : "Şirket hesabını oluştur"}</h2>
          </div>

          <form className="login-form" onSubmit={submit}>
            {mode === "register" && (
              <label className="field">
                <span>Firma adı</span>
                <input value={companyName} onChange={(event) => setCompanyName(event.target.value)} autoComplete="organization" minLength={2} placeholder="Örn. Deflow Ltd." required />
              </label>
            )}
            {mode === "register" && (
              <label className="field">
                <span>Ad soyad</span>
                <input value={displayName} onChange={(event) => setDisplayName(event.target.value)} autoComplete="name" minLength={2} placeholder="Örn. Ayşe Yılmaz" required />
              </label>
            )}
            <label className="field">
              <span>Kullanıcı adı</span>
              <input value={username} onChange={(event) => setUsername(event.target.value)} autoComplete="username" minLength={3} placeholder="kullaniciadi" required />
            </label>
            {mode === "login" && (
              <label className="field">
                <span>Firma kodu</span>
                <input value={companySlug} onChange={(event) => setCompanySlug(event.target.value)} autoComplete="organization" placeholder="ornek-firma" />
              </label>
            )}
            <label className="field">
              <span>Şifre</span>
              <input value={password} onChange={(event) => setPassword(event.target.value)} type="password" autoComplete={mode === "login" ? "current-password" : "new-password"} minLength={6} placeholder="En az 6 karakter" required />
            </label>
            {error && (
              <p className="message error">
                <AlertTriangle size={17} />
                <span>{error}</span>
              </p>
            )}
            {wakingUp && status === "loading" && (
              <p className="message hint">
                <Sparkles size={17} />
                <span>Sunucu bir süredir kullanılmadığı için uyanıyor, bu ilk seferde 30-60 saniye sürebilir...</span>
              </p>
            )}
            <button className="primary-action wide" type="submit" disabled={status === "loading"}>
              {mode === "login" ? <ShieldCheck size={17} /> : <UserPlus size={17} />}
              <span>{status === "loading" ? "İşleniyor..." : mode === "login" ? "Giriş yap" : "Üye ol ve devam et"}</span>
            </button>
          </form>

        </div>
        </div>
      </div>
    </section>
  );
}

function OverviewStrip({ productsVersion, ordersVersion }) {
  const [snapshot, setSnapshot] = useState({
    products: [],
    orders: [],
    settings: { lowStockThreshold: 10 },
    analytics: { dailySales: [], topProducts: [] },
    status: "loading",
    error: ""
  });

  useEffect(() => {
    let ignore = false;

    async function loadOverview() {
      setSnapshot((current) => ({ ...current, status: "loading", error: "" }));

      try {
        const [products, orders, analytics, settings] = await Promise.all([
          fetchJson("/products"),
          fetchJson("/orders"),
          fetchJson("/orders/analytics"),
          fetchJson("/admin/settings")
        ]);
        if (!ignore) {
          setSnapshot({ products, orders, analytics, settings, status: "ready", error: "" });
        }
      } catch (err) {
        if (!ignore) {
          setSnapshot({ products: [], orders: [], settings: { lowStockThreshold: 10 }, analytics: { dailySales: [], topProducts: [] }, status: "error", error: err.message });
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
  const criticalProducts = snapshot.products.filter((product) => product.stockQuantity <= snapshot.settings.lowStockThreshold);
  const preparingOrders = activeOrders.filter((order) => order.status === "Hazırlanıyor");
  const completedOrders = activeOrders.filter((order) => order.status === "Tamamlandı");
  const latestOrder = snapshot.orders[0];
  const maxDailyRevenue = Math.max(...snapshot.analytics.dailySales.map((day) => day.revenue), 1);
  const completionRate = activeOrders.length ? Math.round((completedOrders.length / activeOrders.length) * 100) : 0;

  return (
    <>
      <section className="overview-strip" aria-label="Genel özet">
        <MiniMetric Icon={Package} label="Ürün" value={productStats.productCount} />
        <MiniMetric Icon={Boxes} label="Stok" value={productStats.totalStock} />
        <MiniMetric Icon={ReceiptText} label="Sipariş" value={snapshot.orders.length} />
        <MiniMetric Icon={RefreshCw} label="Hazırlanan" value={preparingOrders.length} />
        <MiniMetric Icon={BarChart3} label="Satılan adet" value={unitsSold} />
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
          detail={criticalProducts.length ? `${criticalProducts.map((product) => product.stockCode).join(", ")} - eşik ${snapshot.settings.lowStockThreshold} adet` : "Tüm ürünler satışa uygun seviyede."}
        />
        <InsightCard
          Icon={ReceiptText}
          label="Son sipariş"
          value={latestOrder ? `#${latestOrder.id} - ${latestOrder.customerName}` : "Henüz kayıt yok"}
          detail={latestOrder ? dateFormatter.format(new Date(latestOrder.createdAtUtc)) : "İlk sipariş oluşturulduğunda burada görünür."}
        />
        <InsightCard
          Icon={BarChart3}
          label="Ortalama sepet"
          value={activeOrders.length ? currencyFormatter.format(revenue / activeOrders.length) : currencyFormatter.format(0)}
          detail="İptal edilmeyen siparişlere göre hesaplanır."
        />
        <InsightCard
          Icon={CheckCircle2}
          label="Tamamlanma oranı"
          tone={completionRate >= 70 ? "success" : "warning"}
          value={`%${completionRate}`}
          detail={`${completedOrders.length} tamamlanan, ${preparingOrders.length} hazırlanan sipariş.`}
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
                <em>{currencyFormatter.format(day.revenue)}</em>
              </div>
            ))}
          </div>
        </div>
        <div className="analytics-card">
          <div className="analytics-title">
            <Package size={18} />
            <span>Çok satanlar</span>
          </div>
          <div className="top-products">
            {snapshot.analytics.topProducts.length === 0 && <span className="muted">Henüz satış verisi yok.</span>}
            {snapshot.analytics.topProducts.map((product) => (
              <div className="top-product" key={product.productName}>
                <span>{product.productName}</span>
                <strong>{product.quantity} adet - {currencyFormatter.format(product.revenue)}</strong>
              </div>
            ))}
          </div>
        </div>
      </section>
    </>
  );
}

function ProductList({ notify, onDataChanged, session, version }) {
  const [search, setSearch] = useState("");
  const [sortBy, setSortBy] = useState("name");
  const [stockFilter, setStockFilter] = useState("all");
  const [categoryFilter, setCategoryFilter] = useState("all");
  const [categories, setCategories] = useState([]);
  const [products, setProducts] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState("");
  const canManageStock = can(session.user, ["Admin", "Warehouse"]);

  useEffect(() => {
    let ignore = false;
    async function loadCategories() {
      try {
        const data = await fetchJson("/products/categories");
        if (!ignore) setCategories(data);
      } catch {
        if (!ignore) setCategories([]);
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
        return first.name.localeCompare(second.name, "tr");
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

  async function updateStock(productId, stockQuantity, reason) {
    try {
      await fetchJson(`/products/${productId}/stock`, {
        method: "PATCH",
        body: JSON.stringify({ stockQuantity, reason })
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
        <label className="search-field wide">
          <Search size={17} />
          <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Ürün adı, kategori veya stok kodu ara" />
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

        {hasActiveFilters && (
          <button className="clear-filter" type="button" onClick={clearCatalogFilters}>
            <X size={15} />
            <span>Temizle</span>
          </button>
        )}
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
          <ProductCard
            canManageStock={canManageStock}
            index={index}
            key={product.id}
            onStockUpdate={updateStock}
            product={product}
          />
        ))}
      </div>
    </section>
  );
}

function ProductCard({ product, index, onStockUpdate, canManageStock }) {
  const [stockDraft, setStockDraft] = useState(product.stockQuantity);
  const [reason, setReason] = useState(stockReasons[0]);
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
    await onStockUpdate(product.id, nextStock, reason);
    setIsSaving(false);
  }

  return (
    <article className={`product-card ${tone}`} style={{ "--stock-level": `${stockPercentage}%`, "--delay": `${index * 45}ms` }}>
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
        {canManageStock && (
          <div className="stock-edit">
            <input aria-label={`${product.name} stok miktarı`} min="0" type="number" value={stockDraft} onChange={(event) => setStockDraft(event.target.value)} />
            <select value={reason} onChange={(event) => setReason(event.target.value)} aria-label="Stok güncelleme sebebi">
              {stockReasons.map((item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ))}
            </select>
            <button disabled={!hasStockChange || isSaving} onClick={saveStock} type="button">
              {isSaving ? "..." : "Kaydet"}
            </button>
          </div>
        )}
      </div>
    </article>
  );
}

function CreateOrder({ notify, onOrderCreated, productsVersion, session }) {
  const [products, setProducts] = useState([]);
  const [customers, setCustomers] = useState([]);
  const [selectedCustomerId, setSelectedCustomerId] = useState("");
  const [customerName, setCustomerName] = useState("");
  const [quantities, setQuantities] = useState({});
  const [status, setStatus] = useState("loading");
  const [message, setMessage] = useState({ type: "", text: "" });

  useEffect(() => {
    let ignore = false;

    async function loadData() {
      setStatus("loading");
      setMessage({ type: "", text: "" });
      try {
        const [productData, customerData] = await Promise.all([fetchJson("/products"), fetchJson("/customers")]);
        if (!ignore) {
          setProducts(productData);
          setCustomers(customerData);
          setStatus("ready");
        }
      } catch (err) {
        if (!ignore) {
          setStatus("error");
          setMessage({ type: "error", text: err.message });
        }
      }
    }

    loadData();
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
  const canCreateOrders = can(session.user, ["Admin", "Sales"]);
  const canSubmit = canCreateOrders && customerName.trim().length >= 2 && selectedItems.length > 0 && status !== "submitting";
  const hasCriticalSelection = selectedLines.some((line) => line.product && line.product.stockQuantity <= 10);

  function selectCustomer(value) {
    setSelectedCustomerId(value);
    const customer = customers.find((entry) => String(entry.id) === value);
    setCustomerName(customer?.name ?? "");
  }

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
    if (!canSubmit) {
      setMessage({ type: "error", text: "Müşteri ve en az bir ürün seçmelisiniz." });
      return;
    }

    setStatus("submitting");
    setMessage({ type: "", text: "" });
    try {
      await fetchJson("/orders", {
        method: "POST",
        body: JSON.stringify({
          customerId: selectedCustomerId ? Number(selectedCustomerId) : null,
          customerName,
          items: selectedItems
        })
      });

      setSelectedCustomerId("");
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
          <section className="customer-field">
            <label className="field-title" htmlFor="customer-select">
              <UserRound size={16} />
              Müşteri
            </label>
            <select id="customer-select" value={selectedCustomerId} onChange={(event) => selectCustomer(event.target.value)}>
              <option value="">Müşteri seç</option>
              {customers.map((customer) => (
                <option key={customer.id} value={customer.id}>
                  {customer.name}
                </option>
              ))}
            </select>
            <input
              value={customerName}
              onChange={(event) => {
                setCustomerName(event.target.value);
                setSelectedCustomerId("");
              }}
              placeholder="Manuel müşteri adı"
            />
          </section>

          <div className="line-items">
            {products.map((product, index) => {
              const quantity = quantities[product.id] ?? 0;
              const numericQuantity = Number(quantity || 0);
              const remainingStock = product.stockQuantity - numericQuantity;
              const tone = stockTone(product.stockQuantity);
              const lineTotal = product.price * numericQuantity;

              return (
                <div className={`line-item ${numericQuantity > 0 ? "selected" : ""}`} key={product.id} style={{ "--delay": `${index * 35}ms` }}>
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
                      <button type="button" onClick={() => updateQuantity(product, numericQuantity - 1)} aria-label={`${product.name} azalt`} disabled={numericQuantity === 0}>
                        <Minus size={15} />
                      </button>
                      <input type="number" min="0" max={product.stockQuantity} value={quantity} onChange={(event) => updateQuantity(product, event.target.value)} />
                      <button type="button" onClick={() => updateQuantity(product, numericQuantity + 1)} aria-label={`${product.name} artır`} disabled={numericQuantity >= product.stockQuantity}>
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
          {selectedItems.length > 0 && (
            <button className="clear-cart" type="button" onClick={clearCart}>
              <Trash2 size={16} />
              <span>Sepeti temizle</span>
            </button>
          )}
          <button className="primary-action wide" type="submit" disabled={!canSubmit}>
            <ShoppingCart size={17} />
            <span>{!canCreateOrders ? "Satış yetkisi gerekli" : status === "submitting" ? "Kaydediliyor..." : "Siparişi kaydet"}</span>
          </button>
        </aside>
      </form>
    </section>
  );
}

function OrderList({ notify, onDataChanged, session, version }) {
  const [orders, setOrders] = useState([]);
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [statusFilter, setStatusFilter] = useState("all");
  const [query, setQuery] = useState("");
  const [dateFrom, setDateFrom] = useState("");
  const [dateTo, setDateTo] = useState("");
  const [status, setStatus] = useState("loading");
  const [detailStatus, setDetailStatus] = useState("idle");
  const [error, setError] = useState("");
  const canManageStatus = can(session.user, ["Admin", "Warehouse"]);
  const canCancel = can(session.user, ["Admin", "Sales"]);
  const canDelete = can(session.user, ["Admin"]);

  useEffect(() => {
    let ignore = false;
    async function loadOrders() {
      setStatus("loading");
      setError("");
      try {
        const queryText = statusFilter === "all" ? "" : `?status=${encodeURIComponent(statusFilter)}`;
        const data = await fetchJson(`/orders${queryText}`);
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

  const filteredOrders = useMemo(() => {
    const term = query.trim().toLowerCase();
    return orders.filter((order) => {
      const created = new Date(order.createdAtUtc);
      const afterFrom = dateFrom ? created >= new Date(`${dateFrom}T00:00:00`) : true;
      const beforeTo = dateTo ? created <= new Date(`${dateTo}T23:59:59`) : true;
      const matchesTerm = !term || order.customerName.toLowerCase().includes(term) || String(order.id).includes(term);
      return afterFrom && beforeTo && matchesTerm;
    });
  }, [dateFrom, dateTo, orders, query]);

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

  async function downloadInvoice(orderId) {
    try {
      const response = await fetch(`${API_BASE_URL}/orders/${orderId}/invoice`, {
        headers: { Authorization: `Bearer ${readSession()?.token}` }
      });
      throwIfExpiredSession(response);
      if (!response.ok) throw new Error("Fatura indirilemedi.");
      const blob = await response.blob();
      downloadBlob(blob, `siparis-${orderId}-fatura.pdf`);
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function downloadOrdersCsv() {
    try {
      const params = new URLSearchParams();
      if (statusFilter !== "all") params.set("status", statusFilter);
      if (dateFrom) params.set("from", dateFrom);
      if (dateTo) params.set("to", dateTo);

      const queryText = params.toString();
      const response = await fetch(`${API_BASE_URL}/orders/export.csv${queryText ? `?${queryText}` : ""}`, {
        headers: { Authorization: `Bearer ${readSession()?.token}` }
      });
      throwIfExpiredSession(response);
      if (!response.ok) throw new Error("Sipariş raporu indirilemedi.");
      const blob = await response.blob();
      downloadBlob(blob, `siparis-raporu-${new Date().toISOString().slice(0, 10)}.csv`);
    } catch (err) {
      notify("error", err.message);
    }
  }

  const orderTotal = filteredOrders.reduce((sum, order) => sum + order.totalAmount, 0);

  return (
    <section className="page-section">
      <div className="orders-shell">
        <div className="section-header">
          <div>
            <p className="eyebrow">Kayıtlar</p>
            <h2>Sipariş geçmişi</h2>
          </div>
          <div className="total-chip">{currencyFormatter.format(orderTotal)}</div>
        </div>

        <div className="catalog-controls compact-controls">
          <label className="search-field wide">
            <Search size={17} />
            <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Sipariş no veya müşteri ara" />
          </label>
          <label className="select-field">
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
          <input className="date-input" type="date" value={dateFrom} onChange={(event) => setDateFrom(event.target.value)} aria-label="Başlangıç tarihi" />
          <input className="date-input" type="date" value={dateTo} onChange={(event) => setDateTo(event.target.value)} aria-label="Bitiş tarihi" />
          <button className="ghost-action" type="button" onClick={downloadOrdersCsv}>
            <Download size={16} />
            <span>CSV</span>
          </button>
        </div>

        <StatusBlock status={status} error={error} empty={!filteredOrders.length} emptyText="Bu filtreyle eşleşen sipariş yok." />

        <div className="order-list">
          {filteredOrders.map((order, index) => (
            <button className="order-row" key={order.id} onClick={() => openOrder(order.id)} style={{ "--delay": `${index * 45}ms` }}>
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
        canCancel={canCancel}
        canDelete={canDelete}
        canManageStatus={canManageStatus}
        detailStatus={detailStatus}
        onCancel={cancelSelectedOrder}
        onClose={() => setSelectedOrder(null)}
        onDelete={deleteSelectedOrder}
        onInvoice={downloadInvoice}
        onStatusChange={updateSelectedStatus}
        order={selectedOrder}
      />
    </section>
  );
}

function AdminPage({ notify, onDataChanged, session }) {
  const [products, setProducts] = useState([]);
  const [customers, setCustomers] = useState([]);
  const [users, setUsers] = useState([]);
  const [auditLogs, setAuditLogs] = useState([]);
  const [settings, setSettings] = useState({ companyName: "", currencyCode: "TRY", taxRate: 20, lowStockThreshold: 10 });
  const [productForm, setProductForm] = useState(emptyProductForm);
  const [customerForm, setCustomerForm] = useState(emptyCustomerForm);
  const [userForm, setUserForm] = useState(emptyUserForm);
  const [editingProductId, setEditingProductId] = useState(null);
  const [editingCustomerId, setEditingCustomerId] = useState(null);
  const [editingUserId, setEditingUserId] = useState(null);
  const [status, setStatus] = useState("loading");
  const isAdmin = can(session.user, ["Admin"]);

  useEffect(() => {
    let ignore = false;
    async function loadAdminData() {
      setStatus("loading");
      try {
        const baseRequests = [fetchJson("/products"), fetchJson("/customers"), fetchJson("/admin/settings")];
        const adminRequests = isAdmin ? [fetchJson("/admin/audit"), fetchJson("/admin/users")] : [Promise.resolve([]), Promise.resolve([])];
        const [productData, customerData, settingsData, auditData, userData] = await Promise.all([...baseRequests, ...adminRequests]);
        if (!ignore) {
          setProducts(productData);
          setCustomers(customerData);
          setSettings(settingsData);
          setAuditLogs(auditData);
          setUsers(userData);
          setStatus("ready");
        }
      } catch (err) {
        if (!ignore) {
          notify("error", err.message);
          setStatus("error");
        }
      }
    }

    loadAdminData();
    return () => {
      ignore = true;
    };
  }, [isAdmin, notify]);

  function editProduct(product) {
    setEditingProductId(product.id);
    setProductForm({
      stockCode: product.stockCode,
      name: product.name,
      category: product.category,
      price: product.price,
      stockQuantity: product.stockQuantity
    });
  }

  function editCustomer(customer) {
    setEditingCustomerId(customer.id);
    setCustomerForm({
      name: customer.name,
      phone: customer.phone,
      email: customer.email,
      address: customer.address,
      taxNumber: customer.taxNumber
    });
  }

  function editUser(user) {
    setEditingUserId(user.id);
    setUserForm({
      username: user.username,
      displayName: user.displayName,
      role: user.role,
      password: ""
    });
  }

  async function saveProduct(event) {
    event.preventDefault();
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      const method = editingProductId ? "PUT" : "POST";
      const path = editingProductId ? `/products/${editingProductId}` : "/products";
      await fetchJson(path, {
        method,
        body: JSON.stringify({
          ...productForm,
          price: Number(productForm.price),
          stockQuantity: Number(productForm.stockQuantity)
        })
      });
      notify("success", editingProductId ? "Ürün güncellendi." : "Ürün eklendi.");
      setProductForm(emptyProductForm);
      setEditingProductId(null);
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
      onDataChanged();
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function deleteProduct(id) {
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      await fetchJson(`/products/${id}`, { method: "DELETE" });
      notify("success", "Ürün silindi.");
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
      onDataChanged();
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function saveCustomer(event) {
    event.preventDefault();
    if (!can(session.user, ["Admin", "Sales"])) return notify("error", "Bu işlem için satış veya admin yetkisi gerekiyor.");
    try {
      const method = editingCustomerId ? "PUT" : "POST";
      const path = editingCustomerId ? `/customers/${editingCustomerId}` : "/customers";
      await fetchJson(path, { method, body: JSON.stringify(customerForm) });
      notify("success", editingCustomerId ? "Müşteri güncellendi." : "Müşteri eklendi.");
      setCustomerForm(emptyCustomerForm);
      setEditingCustomerId(null);
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function deleteCustomer(id) {
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      await fetchJson(`/customers/${id}`, { method: "DELETE" });
      notify("success", "Müşteri silindi.");
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function saveUser(event) {
    event.preventDefault();
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      const method = editingUserId ? "PUT" : "POST";
      const path = editingUserId ? `/admin/users/${editingUserId}` : "/admin/users";
      const body = editingUserId
        ? { displayName: userForm.displayName, role: userForm.role, password: userForm.password || null }
        : userForm;
      await fetchJson(path, { method, body: JSON.stringify(body) });
      notify("success", editingUserId ? "Kullanıcı güncellendi." : "Kullanıcı eklendi.");
      setUserForm(emptyUserForm);
      setEditingUserId(null);
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function deleteUser(id) {
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      await fetchJson(`/admin/users/${id}`, { method: "DELETE" });
      notify("success", "Kullanıcı silindi.");
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function saveSettings(event) {
    event.preventDefault();
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      const updated = await fetchJson("/admin/settings", {
        method: "PUT",
        body: JSON.stringify({
          ...settings,
          taxRate: Number(settings.taxRate),
          lowStockThreshold: Number(settings.lowStockThreshold)
        })
      });
      setSettings(updated);
      notify("success", "Ayarlar kaydedildi.");
      await reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers);
    } catch (err) {
      notify("error", err.message);
    }
  }

  async function downloadBackup() {
    if (!isAdmin) return notify("error", "Bu işlem için admin yetkisi gerekiyor.");
    try {
      const response = await fetch(`${API_BASE_URL}/admin/backup`, {
        headers: { Authorization: `Bearer ${readSession()?.token}` }
      });
      throwIfExpiredSession(response);
      if (!response.ok) throw new Error("Yedek indirilemedi.");
      const blob = await response.blob();
      downloadBlob(blob, "deflow-backup.json");
    } catch (err) {
      notify("error", err.message);
    }
  }

  return (
    <section className="page-section admin-page">
      <div className="section-header">
        <div>
          <p className="eyebrow">Yönetim</p>
          <h2>Ticari ayarlar ve kayıt yönetimi</h2>
        </div>
        <button className="ghost-action" type="button" onClick={downloadBackup} disabled={!isAdmin}>
          <Download size={16} />
          <span>Yedek indir</span>
        </button>
      </div>

      {status === "loading" && <StatusBlock status="loading" />}

      <div className="admin-grid">
        <form className="admin-panel" onSubmit={saveProduct}>
          <PanelTitle Icon={PackagePlus} title={editingProductId ? "Ürün düzenle" : "Ürün ekle"} />
          <FormGrid>
            <input value={productForm.stockCode} onChange={(event) => setProductForm({ ...productForm, stockCode: event.target.value })} placeholder="Stok kodu" required />
            <input value={productForm.name} onChange={(event) => setProductForm({ ...productForm, name: event.target.value })} placeholder="Ürün adı" required />
            <input value={productForm.category} onChange={(event) => setProductForm({ ...productForm, category: event.target.value })} placeholder="Kategori" required />
            <input type="number" min="0" step="0.01" value={productForm.price} onChange={(event) => setProductForm({ ...productForm, price: event.target.value })} placeholder="Fiyat" required />
            <input type="number" min="0" value={productForm.stockQuantity} onChange={(event) => setProductForm({ ...productForm, stockQuantity: event.target.value })} placeholder="Stok" required />
          </FormGrid>
          <div className="form-actions">
            <button className="primary-action" type="submit" disabled={!isAdmin}>
              <Save size={16} />
              <span>{editingProductId ? "Güncelle" : "Ekle"}</span>
            </button>
            {editingProductId && (
              <button className="ghost-action" type="button" onClick={() => { setEditingProductId(null); setProductForm(emptyProductForm); }}>
                <X size={15} />
                <span>Vazgeç</span>
              </button>
            )}
          </div>
          <CompactList
            items={products}
            primary={(item) => item.name}
            secondary={(item) => `${item.stockCode} - ${item.category} - ${currencyFormatter.format(item.price)}`}
            onEdit={editProduct}
            onDelete={deleteProduct}
            canDelete={isAdmin}
          />
        </form>

        <form className="admin-panel" onSubmit={saveCustomer}>
          <PanelTitle Icon={UserPlus} title={editingCustomerId ? "Müşteri düzenle" : "Müşteri ekle"} />
          <FormGrid>
            <input value={customerForm.name} onChange={(event) => setCustomerForm({ ...customerForm, name: event.target.value })} placeholder="Müşteri adı" required />
            <input value={customerForm.phone} onChange={(event) => setCustomerForm({ ...customerForm, phone: event.target.value })} placeholder="Telefon" />
            <input type="email" value={customerForm.email} onChange={(event) => setCustomerForm({ ...customerForm, email: event.target.value })} placeholder="E-posta" />
            <input value={customerForm.taxNumber} onChange={(event) => setCustomerForm({ ...customerForm, taxNumber: event.target.value })} placeholder="Vergi no" />
            <input value={customerForm.address} onChange={(event) => setCustomerForm({ ...customerForm, address: event.target.value })} placeholder="Adres" />
          </FormGrid>
          <div className="form-actions">
            <button className="primary-action" type="submit" disabled={!can(session.user, ["Admin", "Sales"])}>
              <Save size={16} />
              <span>{editingCustomerId ? "Güncelle" : "Ekle"}</span>
            </button>
            {editingCustomerId && (
              <button className="ghost-action" type="button" onClick={() => { setEditingCustomerId(null); setCustomerForm(emptyCustomerForm); }}>
                <X size={15} />
                <span>Vazgeç</span>
              </button>
            )}
          </div>
          <CompactList
            items={customers}
            primary={(item) => item.name}
            secondary={(item) => `${item.phone || "Telefon yok"} - ${item.email || "E-posta yok"}`}
            onEdit={editCustomer}
            onDelete={deleteCustomer}
            canDelete={isAdmin}
          />
        </form>

        <form className="admin-panel" onSubmit={saveSettings}>
          <PanelTitle Icon={Settings} title="Firma ayarları" />
          <FormGrid>
            <input value={settings.companyName} onChange={(event) => setSettings({ ...settings, companyName: event.target.value })} placeholder="Firma adı" required />
            <input value={settings.currencyCode} onChange={(event) => setSettings({ ...settings, currencyCode: event.target.value })} placeholder="Para birimi" required />
            <input type="number" min="0" step="0.01" value={settings.taxRate} onChange={(event) => setSettings({ ...settings, taxRate: event.target.value })} placeholder="KDV oranı" required />
            <input type="number" min="0" value={settings.lowStockThreshold} onChange={(event) => setSettings({ ...settings, lowStockThreshold: event.target.value })} placeholder="Kritik stok eşiği" required />
          </FormGrid>
          <button className="primary-action" type="submit" disabled={!isAdmin}>
            <Save size={16} />
            <span>Ayarları kaydet</span>
          </button>
        </form>

        <form className="admin-panel" onSubmit={saveUser}>
          <PanelTitle Icon={UserPlus} title={editingUserId ? "Kullanıcı düzenle" : "Kullanıcı ekle"} />
          <FormGrid>
            <input value={userForm.username} onChange={(event) => setUserForm({ ...userForm, username: event.target.value })} placeholder="Kullanıcı adı" disabled={Boolean(editingUserId)} required />
            <input value={userForm.displayName} onChange={(event) => setUserForm({ ...userForm, displayName: event.target.value })} placeholder="Görünen ad" required />
            <select value={userForm.role} onChange={(event) => setUserForm({ ...userForm, role: event.target.value })} aria-label="Kullanıcı rolü">
              {roleOptions.map((role) => (
                <option key={role} value={role}>{role}</option>
              ))}
            </select>
            <input type="password" minLength={editingUserId ? undefined : 6} value={userForm.password} onChange={(event) => setUserForm({ ...userForm, password: event.target.value })} placeholder={editingUserId ? "Yeni şifre (opsiyonel, min. 6)" : "Geçici şifre (min. 6)"} required={!editingUserId} />
          </FormGrid>
          <div className="form-actions">
            <button className="primary-action" type="submit" disabled={!isAdmin}>
              <Save size={16} />
              <span>{editingUserId ? "Güncelle" : "Ekle"}</span>
            </button>
            {editingUserId && (
              <button className="ghost-action" type="button" onClick={() => { setEditingUserId(null); setUserForm(emptyUserForm); }}>
                <X size={15} />
                <span>Vazgeç</span>
              </button>
            )}
          </div>
          {!isAdmin && <p className="muted">Kullanıcı yönetimi sadece admin rolüyle yapılır.</p>}
          {isAdmin && (
            <CompactList
              items={users}
              primary={(item) => item.displayName}
              secondary={(item) => `${item.username} - ${item.role}`}
              onEdit={editUser}
              onDelete={deleteUser}
              canDelete={isAdmin}
            />
          )}
        </form>

        <section className="admin-panel audit-panel">
          <PanelTitle Icon={FileText} title="Audit log" />
          {!isAdmin && <p className="muted">Audit kayıtları sadece admin rolüyle görüntülenir.</p>}
          {isAdmin && auditLogs.length === 0 && <p className="muted">Henüz işlem kaydı yok.</p>}
          {isAdmin && (
            <div className="audit-list">
              {auditLogs.map((log) => (
                <div className="audit-row" key={log.id}>
                  <strong>{log.action}</strong>
                  <span>{log.actor} - {log.entityName} #{log.entityId}</span>
                  <small>{dateFormatter.format(new Date(log.createdAtUtc))}</small>
                </div>
              ))}
            </div>
          )}
        </section>
      </div>
    </section>
  );
}

async function reloadLists(setProducts, setCustomers, setAuditLogs, isAdmin, setUsers) {
  const [productData, customerData, auditData, userData] = await Promise.all([
    fetchJson("/products"),
    fetchJson("/customers"),
    isAdmin ? fetchJson("/admin/audit") : Promise.resolve([]),
    isAdmin ? fetchJson("/admin/users") : Promise.resolve([])
  ]);
  setProducts(productData);
  setCustomers(customerData);
  setAuditLogs(auditData);
  if (setUsers) setUsers(userData);
}

function downloadBlob(blob, fileName) {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}

function OrderDetailModal({ canCancel, canDelete, canManageStatus, detailStatus, onCancel, onClose, onDelete, onInvoice, onStatusChange, order }) {
  if (!order && detailStatus !== "loading") return null;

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
              <select value={order.status} onChange={(event) => onStatusChange(event.target.value)} disabled={!canManageStatus || order.status === "İptal edildi"}>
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
              <button className="ghost-action" onClick={() => onInvoice(order.id)} type="button">
                <Download size={16} />
                <span>Fatura</span>
              </button>
              <button className="clear-cart" disabled={!canCancel || order.status === "İptal edildi"} onClick={onCancel} type="button">
                <X size={16} />
                <span>İptal et</span>
              </button>
              <button className="danger-action" disabled={!canDelete} onClick={onDelete} type="button">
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

function CompactList({ items, primary, secondary, onEdit, onDelete, canDelete }) {
  return (
    <div className="compact-list">
      {items.slice(0, 8).map((item) => (
        <div className="compact-row" key={item.id}>
          <span>
            <strong>{primary(item)}</strong>
            <small>{secondary(item)}</small>
          </span>
          <div>
            <button className="icon-action" type="button" onClick={() => onEdit(item)} aria-label="Düzenle">
              <SquarePen size={15} />
            </button>
            <button className="icon-action danger" type="button" onClick={() => onDelete(item.id)} disabled={!canDelete} aria-label="Sil">
              <Trash2 size={15} />
            </button>
          </div>
        </div>
      ))}
    </div>
  );
}

function PanelTitle({ Icon, title }) {
  return (
    <div className="panel-title">
      <Icon size={18} />
      <h3>{title}</h3>
    </div>
  );
}

function FormGrid({ children }) {
  return <div className="form-grid">{children}</div>;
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
    return (
      <div className="empty-state">
        <span>
          <PackageSearch size={20} />
        </span>
        <strong>Kayıt bulunamadı</strong>
        <p>{emptyText}</p>
      </div>
    );
  }

  return null;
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
