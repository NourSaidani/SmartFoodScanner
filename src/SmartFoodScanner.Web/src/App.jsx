import { useEffect, useState } from "react";
import { getProducts, getProfiles, getProductByBarcode } from "./services/api";
import "./App.css";

function App() {
  const [products, setProducts] = useState([]);
  const [profiles, setProfiles] = useState([]);
  const [barcode, setBarcode] = useState("");
  const [selectedProduct, setSelectedProduct] = useState(null);
  const [loading, setLoading] = useState(true);
  const [searching, setSearching] = useState(false);
  const [error, setError] = useState("");
  const [apiOnline, setApiOnline] = useState(false);
  const [activePage, setActivePage] = useState("Overview");

  async function loadDashboard() {
    setLoading(true);
    try {
      const [productData, profileData] = await Promise.all([
        getProducts(),
        getProfiles()
      ]);

      setProducts(Array.isArray(productData) ? productData : []);
      setProfiles(Array.isArray(profileData) ? profileData : []);
      setApiOnline(true);
      setError("");
    } catch (err) {
      setApiOnline(false);
      setError(err.message || "Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadDashboard();
  }, []);

  async function handleSearch(event) {
    event.preventDefault();
    if (!barcode.trim()) return;

    setSearching(true);
    setError("");
    setSelectedProduct(null);

    try {
      const result = await getProductByBarcode(barcode.trim());
      setSelectedProduct(result);
    } catch (err) {
      setError(err.message);
    } finally {
      setSearching(false);
    }
  }

  const navigation = [
    { name: "Overview", icon: "▦" },
    { name: "Product Scanner", icon: "⌕" },
    { name: "Products", icon: "▤" },
    { name: "Dietary Profiles", icon: "♙" },
    { name: "Analysis", icon: "◫" },
  ];

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-icon">S</div>
          <div>
            <h2>SmartFood<span>Scanner</span></h2>
            <small>FOOD INTELLIGENCE</small>
          </div>
        </div>

        <div className="nav-label">WORKSPACE</div>
        <nav>
          {navigation.map((item) => (
            <button
              key={item.name}
              className={`nav-item ${activePage === item.name ? "active" : ""}`}
              onClick={() => setActivePage(item.name)}
            >
              <span className="nav-icon">{item.icon}</span>
              {item.name}
              {activePage === item.name && <span className="nav-indicator" />}
            </button>
          ))}
        </nav>

        <div className="sidebar-bottom">
          <div className="api-status">
            <span className={`status-dot ${apiOnline ? "online" : "offline"}`} />
            <div>
              <strong>Backend API</strong>
              <small>{apiOnline ? "Connected" : "Disconnected"}</small>
            </div>
          </div>
          <div className="sidebar-footer">SMARTFOODSCANNER · 2026</div>
        </div>
      </aside>

      <main className="main-content">
        <header className="topbar">
          <div className="breadcrumb">Workspace <span>/</span> {activePage}</div>
          <div className="topbar-right">
            <span className={`connection-label ${apiOnline ? "connected" : ""}`}>
              <span className="status-dot" />
              {apiOnline ? "System operational" : "API unavailable"}
            </span>
            <div className="avatar">N</div>
          </div>
        </header>

        <div className="page-content">
          <section className="welcome-section">
            <div>
              <div className="eyebrow">YOUR FOOD INTELLIGENCE PLATFORM</div>
              <h1>{activePage === "Overview" ? "Good to see you." : activePage}</h1>
              <p>
                Understand what goes into your food. Make smarter choices.
              </p>
            </div>
            <button className="refresh-button" onClick={loadDashboard}>
              ↻ <span>Refresh data</span>
            </button>
          </section>

          {error && (
            <div className="error-banner">
              <span>!</span> {error}
            </div>
          )}

          <section className="stats-grid">
            <div className="stat-card">
              <div className="stat-top">
                <span>REGISTERED PRODUCTS</span>
                <div className="stat-icon purple">▤</div>
              </div>
              <div className="stat-value">{loading ? "—" : products.length}</div>
              <div className="stat-caption">Products in your database</div>
            </div>

            <div className="stat-card">
              <div className="stat-top">
                <span>DIETARY PROFILES</span>
                <div className="stat-icon blue">♙</div>
              </div>
              <div className="stat-value">{loading ? "—" : profiles.length}</div>
              <div className="stat-caption">Personalized user profiles</div>
            </div>

            <div className="stat-card">
              <div className="stat-top">
                <span>API STATUS</span>
                <div className="stat-icon green">⌁</div>
              </div>
              <div className="stat-value status-value">
                {loading ? "..." : apiOnline ? "Online" : "Offline"}
              </div>
              <div className="stat-caption">ASP.NET Core · Port 5165</div>
            </div>
          </section>

          <section className="scanner-section">
            <div className="section-heading">
              <div>
                <div className="eyebrow">PRODUCT INTELLIGENCE</div>
                <h2>Discover what's inside.</h2>
                <p>Search for a product using its barcode.</p>
              </div>
              <div className="scanner-decoration">⌕</div>
            </div>

            <form className="search-form" onSubmit={handleSearch}>
              <span className="search-icon">⌕</span>
              <input
                type="text"
                value={barcode}
                onChange={(e) => setBarcode(e.target.value)}
                placeholder="Enter a product barcode..."
              />
              <button type="submit" disabled={searching || !barcode.trim()}>
                {searching ? "Searching..." : "Find product →"}
              </button>
            </form>

            {selectedProduct && (
              <div className="product-result">
                <div>
                  <span className="result-label">PRODUCT FOUND</span>
                  <h3>{selectedProduct.name || selectedProduct.Name}</h3>
                  <p>
                    {selectedProduct.brand || selectedProduct.Brand || "Unknown brand"}
                    {" · "}
                    {selectedProduct.barcode || selectedProduct.Barcode}
                  </p>
                </div>
                <div className="result-category">
                  {selectedProduct.category || selectedProduct.Category || "Uncategorized"}
                </div>
              </div>
            )}
          </section>

          <section className="products-section">
            <div className="section-title-row">
              <div>
                <div className="eyebrow">YOUR DATABASE</div>
                <h2>Recent products</h2>
              </div>
              <button className="text-button" onClick={() => setActivePage("Products")}>
                View all →
              </button>
            </div>

            {loading ? (
              <div className="empty-state">Loading your products...</div>
            ) : products.length === 0 ? (
              <div className="empty-state">
                <div className="empty-icon">▤</div>
                <h3>Your product library is empty</h3>
                <p>Products will appear here once they are added to your database.</p>
              </div>
            ) : (
              <div className="product-list">
                {products.slice(0, 5).map((product, index) => (
                  <div className="product-row" key={product.barcode || product.Barcode || index}>
                    <div className="product-symbol">P</div>
                    <div className="product-info">
                      <strong>{product.name || product.Name}</strong>
                      <span>{product.brand || product.Brand || "Unknown brand"}</span>
                    </div>
                    <span className="product-barcode">
                      {product.barcode || product.Barcode}
                    </span>
                  </div>
                ))}
              </div>
            )}
          </section>

          <footer className="main-footer">
            <span>SmartFoodScanner</span>
            <span>Food transparency starts with knowledge.</span>
          </footer>
        </div>
      </main>
    </div>
  );
}

export default App;
