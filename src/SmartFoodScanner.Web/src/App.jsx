import { useEffect, useState } from "react";
import {
  analyzeProduct,
  createProduct,
  createProfile,
  getProducts,
  getProfiles,
  getProductByBarcode,
  getApiStatus,
  compareProducts,
  getProfileCompatibility,
} from "./services/api";
import "./App.css";

const navigation = [
  { name: "Overview", icon: "▦" },
  { name: "Product Scanner", icon: "⌕" },
  { name: "Products", icon: "▤" },
  { name: "Dietary Profiles", icon: "♙" },
  { name: "Analysis", icon: "◫" },
  { name: "Compare Products", icon: "⇄" },
  { name: "Compatibility", icon: "✓" },
  { name: "Nutrition Statistics", icon: "▥" },
];

const emptyProduct = {
  name: "", brand: "", barcode: "", category: "",
  energyKcal: "", proteins: "", carbs: "",
  sugars: "", fats: "", salt: "", ingredients: "", traceAllergens: "", certifications: "",
};

const emptyProfile = {
  fullName: "", age: "18", dietType: "Balanced",
  isVegetarian: false, isVegan: false, maxSugar: "25",
  maxSalt: "5", allergies: "", dietaryRestrictions: "",
};

function optionalNumber(value) {
  return value.trim() === "" ? null : Number(value);
}

function parseIngredients(value) {
  return value.split(/\r?\n/)
    .flatMap(line => line.includes("|") ? [line] : line.split(","))
    .map(line => line.split("|").map(part => part.trim()))
    .filter(parts => parts[0])
    .map(([Name, allergen = "no", animalOrigin = "no", origin = "Unknown"]) => ({
      Name,
      IsAllergen: ["yes", "true", "1"].includes(allergen.toLowerCase()),
      IsAnimalOrigin: ["yes", "true", "1"].includes(animalOrigin.toLowerCase()),
      OriginStatus: ["animal", "plant", "unknown"].includes(origin.toLowerCase())
        ? origin[0].toUpperCase() + origin.slice(1).toLowerCase()
        : "Unknown",
    }));
}

function safeHttpUrl(value) {
  if (!value) return null;
  try {
    const url = new URL(value);
    return ["http:", "https:"].includes(url.protocol) ? url.href : null;
  } catch {
    return null;
  }
}

function field(item, lower, upper) {
  return item?.[lower] ?? item?.[upper] ?? "";
}

function App() {
  const [products, setProducts] = useState([]);
  const [profiles, setProfiles] = useState([]);
  const [activePage, setActivePage] = useState("Overview");
  const [loading, setLoading] = useState(true);
  const [apiOnline, setApiOnline] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [barcode, setBarcode] = useState("");
  const [selectedProduct, setSelectedProduct] = useState(null);
  const [searching, setSearching] = useState(false);
  const [productForm, setProductForm] = useState(emptyProduct);
  const [productFilter, setProductFilter] = useState("");
  const [profileForm, setProfileForm] = useState(emptyProfile);
  const [saving, setSaving] = useState(false);
  const [analysisBarcode, setAnalysisBarcode] = useState("");
  const [analysisProfile, setAnalysisProfile] = useState("");
  const [analysis, setAnalysis] = useState(null);
  const [analyzing, setAnalyzing] = useState(false);
  const [firstBarcode, setFirstBarcode] = useState("");
  const [secondBarcode, setSecondBarcode] = useState("");
  const [compareProfile, setCompareProfile] = useState("");
  const [comparison, setComparison] = useState(null);
  const [comparing, setComparing] = useState(false);
  const [compatibilityProfile, setCompatibilityProfile] = useState("");
  const [compatibilityResults, setCompatibilityResults] = useState(null);
  const [checkingCompatibility, setCheckingCompatibility] = useState(false);

  async function loadDashboard() {
    setLoading(true);
    setError("");
    try {
      const [productData, profileData] = await Promise.all([getProducts(), getProfiles()]);
      setProducts(Array.isArray(productData) ? productData : []);
      setProfiles(Array.isArray(profileData) ? profileData : []);
      await getApiStatus();
      setApiOnline(true);
    } catch (err) {
      setApiOnline(false);
      setError(err.message || "Unable to load application data.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    let cancelled = false;
    Promise.all([getProducts(), getProfiles(), getApiStatus()])
      .then(([productData, profileData]) => {
        if (cancelled) return;
        setProducts(Array.isArray(productData) ? productData : []);
        setProfiles(Array.isArray(profileData) ? profileData : []);
        setApiOnline(true);
        setError("");
      })
      .catch(err => {
        if (!cancelled) {
          setApiOnline(false);
          setError(err.message || "Unable to load application data.");
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => { cancelled = true; };
  }, []);

  async function handleSearch(event) {
    event.preventDefault();
    if (!barcode.trim()) return;
    setSearching(true);
    setError("");
    setNotice("");
    setSelectedProduct(null);
    try {
      setSelectedProduct(await getProductByBarcode(barcode.trim()));
    } catch (err) {
      setError(err.message);
    } finally {
      setSearching(false);
    }
  }

  async function handleCreateProduct(event) {
    event.preventDefault();
    setSaving(true);
    setError("");
    setNotice("");
    try {
      const payload = {
        Name: productForm.name.trim(),
        Brand: productForm.brand.trim(),
        Barcode: productForm.barcode.trim(),
        Category: productForm.category.trim() || "Uncategorized",
        EnergyKcal: optionalNumber(productForm.energyKcal),
        Proteins: optionalNumber(productForm.proteins),
        Carbs: optionalNumber(productForm.carbs),
        Sugars: optionalNumber(productForm.sugars),
        Fats: optionalNumber(productForm.fats),
        Salt: optionalNumber(productForm.salt),
        Ingredients: parseIngredients(productForm.ingredients),
        TraceAllergens: productForm.traceAllergens.split(",").map(x => x.trim()).filter(Boolean),
        Certifications: productForm.certifications.split(/\r?\n/)
          .map(line => line.split("|").map(part => part.trim()))
          .filter(parts => parts.length >= 3 && parts[0] && parts[1] && parts[2])
          .map(([Type, Issuer, Status, EvidenceUrl = "", CheckedAt = ""]) => ({
            Type, Issuer,
            Status: Status || "NeedsVerification",
            EvidenceUrl,
            CheckedAt: CheckedAt || null,
          })),
      };
      await createProduct(payload);
      setProductForm(emptyProduct);
      setNotice("Product added successfully.");
      await loadDashboard();
    } catch (err) {
      setError(err.message);
    } finally {
      setSaving(false);
    }
  }

  async function handleCreateProfile(event) {
    event.preventDefault();
    setSaving(true);
    setError("");
    setNotice("");
    try {
      const payload = {
        FullName: profileForm.fullName.trim(),
        Age: Number(profileForm.age),
        DietType: profileForm.dietType,
        IsVegetarian: profileForm.dietType === "Vegetarian" || profileForm.dietType === "Vegan" || profileForm.isVegetarian || profileForm.isVegan,
        IsVegan: profileForm.dietType === "Vegan" || profileForm.isVegan,
        MaxSugar: Number(profileForm.maxSugar),
        MaxSalt: Number(profileForm.maxSalt),
        Allergies: profileForm.allergies.split(",").map(x => x.trim()).filter(Boolean),
        DietaryRestrictions: profileForm.dietaryRestrictions.split(",").map(x => x.trim()).filter(Boolean),
      };
      await createProfile(payload);
      setProfileForm(emptyProfile);
      setNotice("Dietary profile created successfully.");
      await loadDashboard();
    } catch (err) {
      setError(err.message);
    } finally {
      setSaving(false);
    }
  }

  async function handleAnalysis(event) {
    event.preventDefault();
    if (!analysisBarcode.trim() || !analysisProfile) return;
    setAnalyzing(true);
    setError("");
    setAnalysis(null);
    try {
      setAnalysis(await analyzeProduct(analysisBarcode.trim(), Number(analysisProfile)));
    } catch (err) {
      setError(err.message);
    } finally {
      setAnalyzing(false);
    }
  }

  async function handleCompare(event) {
    event.preventDefault();
    if (!firstBarcode.trim() || !secondBarcode.trim()) return;
    setComparing(true);
    setError("");
    setComparison(null);
    try {
      setComparison(await compareProducts(
        firstBarcode.trim(),
        secondBarcode.trim(),
        compareProfile ? Number(compareProfile) : null
      ));
    } catch (err) {
      setError(err.message);
    } finally {
      setComparing(false);
    }
  }

  async function handleLoadCompatibility(event) {
    event.preventDefault();
    if (!compatibilityProfile) return;
    setCheckingCompatibility(true);
    setError("");
    setCompatibilityResults(null);
    try {
      setCompatibilityResults(await getProfileCompatibility(compatibilityProfile));
    } catch (err) {
      setError(err.message);
    } finally {
      setCheckingCompatibility(false);
    }
  }

  const pageTitle = activePage === "Overview" ? "Good to see you." : activePage;

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-icon">S</div>
          <div><h2>SmartFood<span>Scanner</span></h2><small>FOOD INTELLIGENCE</small></div>
        </div>
        <div className="nav-label">WORKSPACE</div>
        <nav>
          {navigation.map(item => (
            <button key={item.name} className={`nav-item ${activePage === item.name ? "active" : ""}`}
              onClick={() => { setActivePage(item.name); setError(""); setNotice(""); }}>
              <span className="nav-icon">{item.icon}</span>{item.name}
              {activePage === item.name && <span className="nav-indicator" />}
            </button>
          ))}
        </nav>
        <div className="sidebar-bottom">
          <div className="api-status">
            <span className={`status-dot ${apiOnline ? "online" : "offline"}`} />
            <div><strong>Backend API</strong><small>{apiOnline ? "Connected" : "Disconnected"}</small></div>
          </div>
          <div className="sidebar-footer">SMARTFOODSCANNER · 2026</div>
        </div>
      </aside>

      <main className="main-content">
        <header className="topbar">
          <div className="breadcrumb">Workspace <span>/</span> {activePage}</div>
          <div className="topbar-right">
            <span className={`connection-label ${apiOnline ? "connected" : ""}`}>
              <span className="status-dot" />{apiOnline ? "System operational" : "API unavailable"}
            </span>
            <div className="avatar">N</div>
          </div>
        </header>

        <div className="page-content">
          <section className="welcome-section">
            <div><div className="eyebrow">YOUR FOOD INTELLIGENCE PLATFORM</div>
              <h1>{pageTitle}</h1><p>Understand what goes into your food. Make smarter choices.</p></div>
            <button className="refresh-button" onClick={loadDashboard}>↻ <span>Refresh data</span></button>
          </section>

          {error && <div className="error-banner" role="alert"><span>!</span>{error}</div>}
          {notice && <div className="success-banner" role="status">{notice}</div>}

          {activePage === "Overview" && (
            <>
              <section className="stats-grid">
                <Stat label="REGISTERED PRODUCTS" value={loading ? "—" : products.length} caption="Products in your database" icon="▤" tone="purple" />
                <Stat label="DIETARY PROFILES" value={loading ? "—" : profiles.length} caption="Personalized user profiles" icon="♙" tone="blue" />
                <Stat label="API STATUS" value={loading ? "..." : apiOnline ? "Online" : "Offline"} caption="ASP.NET Core · Port 5165" icon="⌁" tone="green" />
              </section>
              <Scanner barcode={barcode} setBarcode={setBarcode} onSubmit={handleSearch} searching={searching} selectedProduct={selectedProduct} />
              <ProductList products={products.slice(0, 5)} loading={loading} />
            </>
          )}

          {activePage === "Product Scanner" && (
            <Scanner barcode={barcode} setBarcode={setBarcode} onSubmit={handleSearch} searching={searching} selectedProduct={selectedProduct} />
          )}

          {activePage === "Products" && (
            <div className="workspace-grid">
              <section className="content-panel">
                <PanelTitle eyebrow="PRODUCT LIBRARY" title="Registered products" />
                <ProductList products={products} loading={loading} filter={productFilter} onFilterChange={setProductFilter} />
              </section>
              <section className="content-panel">
                <PanelTitle eyebrow="DATABASE" title="Add a product" />
                <form className="data-form" onSubmit={handleCreateProduct}>
                  <label>Product name<input required value={productForm.name} onChange={e => setProductForm({...productForm,name:e.target.value})} /></label>
                  <label>Brand<input required value={productForm.brand} onChange={e => setProductForm({...productForm,brand:e.target.value})} /></label>
                  <label>Barcode<input required value={productForm.barcode} onChange={e => setProductForm({...productForm,barcode:e.target.value})} /></label>
                  <label>Category<input value={productForm.category} onChange={e => setProductForm({...productForm,category:e.target.value})} /></label>
                  <div className="form-grid">
                    {["energyKcal","proteins","carbs","sugars","fats","salt"].map((key,i) => <label key={key}>{["Energy kcal","Protein (g)","Carbs (g)","Sugar (g)","Fat (g)","Salt (g)"][i]}<input type="number" min="0" step="0.01" value={productForm[key]} onChange={e => setProductForm({...productForm,[key]:e.target.value})} /></label>)}
                  </div>
                  <label>Ingredients (one per line: name | allergen yes/no | animal origin yes/no | origin)<textarea value={productForm.ingredients} onChange={e => setProductForm({...productForm,ingredients:e.target.value})} placeholder={"Oats | no | no | Plant\nMilk | yes | yes | Animal"} rows="4" /></label>
                  <label>Possible traces (comma separated)<input value={productForm.traceAllergens} onChange={e => setProductForm({...productForm,traceAllergens:e.target.value})} placeholder="Peanuts, milk, sesame..." /></label>
                  <label>Certifications (one per line: type | issuer | status | evidence URL | checked date)<textarea value={productForm.certifications} onChange={e => setProductForm({...productForm,certifications:e.target.value})} placeholder="Organic | Certification body | NeedsVerification | https://... | 2026-12-07" rows="3" /></label>
                  <p className="panel-description">Status: Verified, Declared, NeedsVerification, or IngredientFlagged. A Verified record requires a checked date. Ingredient analysis is not official proof of Halal certification.</p>
                  <button className="primary-action" disabled={saving}>{saving ? "Saving..." : "Add product"}</button>
                </form>
              </section>
            </div>
          )}

          {activePage === "Dietary Profiles" && (
            <div className="workspace-grid">
              <section className="content-panel">
                <PanelTitle eyebrow="PERSONALIZATION" title="Dietary profiles" />
                {profiles.length === 0 ? <div className="empty-state">No profiles created yet.</div> :
                  <div className="product-list">{profiles.map(p => <div className="product-row" key={field(p,"userId","UserId")}>
                    <div className="product-symbol">U</div><div className="product-info"><strong>{field(p,"fullName","FullName")}</strong><span>{field(p,"dietType","DietType")} · {field(p,"age","Age")} years</span></div>
                    <span className="product-barcode">#{field(p,"userId","UserId")}</span>
                  </div>)}</div>}
              </section>
              <section className="content-panel">
                <PanelTitle eyebrow="NEW PROFILE" title="Create a profile" />
                <form className="data-form" onSubmit={handleCreateProfile}>
                  <label>Full name<input required value={profileForm.fullName} onChange={e => setProfileForm({...profileForm,fullName:e.target.value})} /></label>
                  <label>Age<input required type="number" min="1" max="120" value={profileForm.age} onChange={e => setProfileForm({...profileForm,age:e.target.value})} /></label>
                  <label>Diet type<select value={profileForm.dietType} onChange={e => setProfileForm({...profileForm,dietType:e.target.value})}><option>Balanced</option><option>Vegetarian</option><option>Vegan</option><option>GlutenFree</option><option>LowSugar</option><option>Other</option></select></label>
                  <div className="form-grid">
                    <label>Maximum sugar (g)<input type="number" min="0" step="0.1" value={profileForm.maxSugar} onChange={e => setProfileForm({...profileForm,maxSugar:e.target.value})} /></label>
                    <label>Maximum salt (g)<input type="number" min="0" step="0.1" value={profileForm.maxSalt} onChange={e => setProfileForm({...profileForm,maxSalt:e.target.value})} /></label>
                  </div>
                  <label>Allergies (comma separated)<input value={profileForm.allergies} onChange={e => setProfileForm({...profileForm,allergies:e.target.value})} placeholder="Peanuts, milk..." /></label>
                  <label>Dietary restrictions (comma separated)<input value={profileForm.dietaryRestrictions} onChange={e => setProfileForm({...profileForm,dietaryRestrictions:e.target.value})} placeholder="GlutenFree, LowSugar..." /></label>
                  <label className="check-line"><input type="checkbox" checked={profileForm.isVegetarian} onChange={e => setProfileForm({...profileForm,isVegetarian:e.target.checked})} /> Vegetarian</label>
                  <label className="check-line"><input type="checkbox" checked={profileForm.isVegan} onChange={e => setProfileForm({...profileForm,isVegan:e.target.checked,isVegetarian:e.target.checked || profileForm.isVegetarian})} /> Vegan</label>
                  <button className="primary-action" disabled={saving}>{saving ? "Saving..." : "Create profile"}</button>
                </form>
              </section>
            </div>
          )}

          {activePage === "Compatibility" && (
            <section className="content-panel analysis-panel">
              <PanelTitle eyebrow="DIETARY SAFETY CHECK" title="Product compatibility overview" />
              <p className="panel-description">Review every registered product against one dietary profile. Products with incomplete information are kept in Needs Verification rather than being marked safe.</p>
              <form className="analysis-form" onSubmit={handleLoadCompatibility}>
                <label>Dietary profile<select required value={compatibilityProfile} onChange={e=>setCompatibilityProfile(e.target.value)}><option value="">Select a profile</option>{profiles.map(p=><option key={field(p,"userId","UserId")} value={field(p,"userId","UserId")}>{field(p,"fullName","FullName")} — {field(p,"dietType","DietType")}</option>)}</select></label>
                <button className="primary-action" disabled={checkingCompatibility || !compatibilityProfile}>{checkingCompatibility ? "Checking..." : "Check compatibility"}</button>
              </form>
              {compatibilityResults && <CompatibilityList results={compatibilityResults} />}
            </section>
          )}

          {activePage === "Nutrition Statistics" && (
            <NutritionStatistics products={products} loading={loading} />
          )}

          {activePage === "Compare Products" && (
            <section className="content-panel analysis-panel">
              <PanelTitle eyebrow="SIDE-BY-SIDE" title="Compare two products" />
              <p className="panel-description">Compare verified nutritional values per 100g and optionally check both products against a dietary profile.</p>
              <form className="analysis-form" onSubmit={handleCompare}>
                <label>First product barcode<input required value={firstBarcode} onChange={e=>setFirstBarcode(e.target.value)} placeholder="First barcode" /></label>
                <label>Second product barcode<input required value={secondBarcode} onChange={e=>setSecondBarcode(e.target.value)} placeholder="Second barcode" /></label>
                <label>Dietary profile (optional)<select value={compareProfile} onChange={e=>setCompareProfile(e.target.value)}><option value="">No profile</option>{profiles.map(p=><option key={field(p,"userId","UserId")} value={field(p,"userId","UserId")}>{field(p,"fullName","FullName")}</option>)}</select></label>
                <button className="primary-action" disabled={comparing}>{comparing ? "Comparing..." : "Compare products"}</button>
              </form>
              {comparison && <ComparisonResult comparison={comparison} />}
            </section>
          )}

          {activePage === "Analysis" && (
            <section className="content-panel analysis-panel">
              <PanelTitle eyebrow="FOOD INTELLIGENCE" title="Analyze product compatibility" />
              <p className="panel-description">Choose a registered product and a dietary profile to generate a nutrition and compatibility report.</p>
              <form className="analysis-form" onSubmit={handleAnalysis}>
                <label>Product barcode<input required value={analysisBarcode} onChange={e => setAnalysisBarcode(e.target.value)} placeholder="Enter product barcode" /></label>
                <label>Dietary profile<select required value={analysisProfile} onChange={e => setAnalysisProfile(e.target.value)}><option value="">Select a profile</option>{profiles.map(p => <option key={field(p,"userId","UserId")} value={field(p,"userId","UserId")}>{field(p,"fullName","FullName")} — {field(p,"dietType","DietType")}</option>)}</select></label>
                <button className="primary-action" disabled={analyzing || profiles.length===0}>{analyzing ? "Analyzing..." : "Generate analysis"}</button>
              </form>
              {analysis && <div className="analysis-result">
                <div className="result-heading"><div><span className="result-label">ANALYSIS REPORT</span><h2>{analysis.product || analysis.Product}</h2></div><span className="grade-pill">Grade {analysis.nutritionGrade || analysis.NutritionGrade || "N/A"}</span></div>
                <p><strong>Nutrition:</strong> {analysis.nutritionalAssessment || analysis.NutritionalAssessment}</p>
                <p><strong>Compatibility:</strong> {analysis.compatibility || analysis.Compatibility}</p>
                {(analysis.detectedAllergens || analysis.DetectedAllergens || []).length > 0 && <div className="analysis-detail-block alert"><h3>Priority allergen alerts</h3><ul>{(analysis.detectedAllergens || analysis.DetectedAllergens).map((item,i)=><li key={i}>{item}</li>)}</ul></div>}
                {(analysis.criteriaNotSatisfied || analysis.CriteriaNotSatisfied || []).length > 0 && <div className="analysis-detail-block"><h3>Dietary criteria not satisfied</h3><ul>{(analysis.criteriaNotSatisfied || analysis.CriteriaNotSatisfied).map((item,i)=><li key={i}>{item}</li>)}</ul></div>}
                {(analysis.missingInformation || analysis.MissingInformation || []).length > 0 && <div className="analysis-detail-block warning"><h3>Information requiring verification</h3><ul>{(analysis.missingInformation || analysis.MissingInformation).map((item,i)=><li key={i}>{item}</li>)}</ul></div>}
                <h3>Explainable analysis</h3><ul>{(analysis.reasons || analysis.Reasons || []).map((line,i)=><li key={i}>{line}</li>)}</ul>
                <h3>Detailed report</h3><ul>{(analysis.report || analysis.Report || []).map((line,i)=><li key={i}>{line}</li>)}</ul>
              </div>}
            </section>
          )}

          <footer className="main-footer"><span>SmartFoodScanner</span><span>Food transparency starts with knowledge.</span></footer>
        </div>
      </main>
    </div>
  );
}

function Stat({label,value,caption,icon,tone}) {
  return <div className="stat-card"><div className="stat-top"><span>{label}</span><div className={`stat-icon ${tone}`}>{icon}</div></div><div className="stat-value">{value}</div><div className="stat-caption">{caption}</div></div>;
}
function PanelTitle({eyebrow,title}) { return <div className="section-title-row"><div><div className="eyebrow">{eyebrow}</div><h2>{title}</h2></div></div>; }
function CompatibilityList({results}) {
  if (!results.length) return <div className="empty-state">No products are registered.</div>;
  return <div className="compatibility-list">{results.map((item,index)=>{
    const product = item.product || item.Product;
    const status = item.compatibility || item.Compatibility;
    const allergens = item.allergenWarnings || item.AllergenWarnings || [];
    const dietary = item.dietaryWarnings || item.DietaryWarnings || [];
    const warnings = [...allergens, ...dietary];
    return <div className="compatibility-item" key={field(product,"barcode","Barcode") || index}>
      <div className="compatibility-item-heading"><div><strong>{field(product,"name","Name")}</strong><span>{field(product,"barcode","Barcode")}</span></div><span className={`compatibility-status ${String(status).toLowerCase()}`}>{status}</span></div>
      {warnings.length > 0 && <ul>{warnings.map((warning,i)=><li key={i}>{warning}</li>)}</ul>}
      {(item.missingNutritionData || item.MissingNutritionData || item.missingIngredients || item.MissingIngredients) && <p className="missing-note">Additional product information is missing. Verify the label before relying on this result.</p>}
    </div>;
  })}</div>;
}

function NutritionStatistics({products,loading}) {
  if (loading) return <div className="content-panel">Loading nutrition statistics...</div>;
  const energy = products.filter(p=>p.hasEnergyKcal || p.HasEnergyKcal);
  const sugars = products.filter(p=>p.hasSugars || p.HasSugars);
  const salts = products.filter(p=>p.hasSalt || p.HasSalt);
  const average = energy.length ? energy.reduce((sum,p)=>sum+Number(field(p,"energyKcal","EnergyKcal")),0)/energy.length : null;
  const topSugar = [...sugars].sort((a,b)=>Number(field(b,"sugars","Sugars"))-Number(field(a,"sugars","Sugars"))).slice(0,3);
  const lowestSalt = [...salts].sort((a,b)=>Number(field(a,"salt","Salt"))-Number(field(b,"salt","Salt")))[0];
  const highSugar = sugars.filter(p=>Number(field(p,"sugars","Sugars"))>25);
  return <section className="content-panel">
    <PanelTitle eyebrow="NUTRITION INSIGHTS" title="Nutrition statistics" />
    <div className="stats-grid stats-grid-two">
      <Stat label="AVERAGE ENERGY" value={average===null ? "N/A" : `${average.toFixed(1)} kcal`} caption={`${energy.length} products with verified energy values`} icon="◉" tone="purple" />
      <Stat label="PRODUCTS WITH SUGAR > 25G" value={highSugar.length} caption="Per 100g, using available values only" icon="!" tone="blue" />
    </div>
    <div className="statistics-columns">
      <div><h3>Highest sugar products</h3>{topSugar.length ? topSugar.map(p=><p key={field(p,"barcode","Barcode")}>{field(p,"name","Name")} — {field(p,"sugars","Sugars")} g</p>) : <p>No verified sugar values.</p>}</div>
      <div><h3>Lowest salt product</h3>{lowestSalt ? <p>{field(lowestSalt,"name","Name")} — {field(lowestSalt,"salt","Salt")} g</p> : <p>No verified salt values.</p>}</div>
    </div>
    <p className="panel-description">Statistics exclude fields that were not supplied or verified. Missing values are never counted as zero.</p>
  </section>;
}

function ComparisonResult({comparison}) {
  const first = comparison.firstProduct || comparison.FirstProduct;
  const second = comparison.secondProduct || comparison.SecondProduct;
  const available = comparison.availableFields || comparison.AvailableFields || {};
  const differences = comparison.differences || comparison.Differences || {};
  const rows = [
    ["Calories (kcal)", "energyKcal", "EnergyKcal", "energyKcal", "energyKcal"],
    ["Protein (g)", "proteins", "Proteins", "proteins", "proteins"],
    ["Carbohydrates (g)", "carbs", "Carbs", "carbs", "carbs"],
    ["Sugar (g)", "sugars", "Sugars", "sugars", "sugars"],
    ["Fat (g)", "fats", "Fats", "fats", "fats"],
    ["Salt (g)", "salt", "Salt", "salt", "salt"],
  ];
  return <div className="comparison-result">
    <p>{comparison.comparisonNote || comparison.ComparisonNote}</p>
    <div className="comparison-grid">
      {[first,second].map((product,index)=><div className="comparison-card" key={product.barcode || product.Barcode}>
        <span className="result-label">{index===0 ? "PRODUCT A" : "PRODUCT B"}</span>
        <h3>{product.name || product.Name}</h3>
        <p>{product.brand || product.Brand}</p>
        <strong>Grade {product.nutritionGrade || product.NutritionGrade}</strong>
        {(product.compatibility || product.Compatibility) && <p>Compatibility: {product.compatibility || product.Compatibility}</p>}
      </div>)}
    </div>
    <div className="comparison-table">
      <div className="comparison-row comparison-header"><span>Metric</span><strong>Product A</strong><strong>Product B</strong><strong>Difference</strong></div>
      {rows.map(([label,lower,upper,flag,differenceKey])=><div className="comparison-row" key={label}>
        <span>{label}</span>
        <strong>{available[flag] ? (first[lower] ?? first[upper]) : "N/A"}</strong>
        <strong>{available[flag] ? (second[lower] ?? second[upper]) : "N/A"}</strong>
        <strong>{available[flag] ? differences[differenceKey] : "N/A"}</strong>
      </div>)}
    </div>
    <div className="first-only-ingredients"><strong>Ingredients found only in Product A</strong>
      <p>{(comparison.firstOnlyIngredients || comparison.FirstOnlyIngredients || []).join(", ") || "No unique ingredients found."}</p>
    </div>
  </div>;
}

function ProductList({products,loading,filter,onFilterChange}) {
  if (loading) return <div className="empty-state">Loading products...</div>;
  if (!products.length) return <div className="empty-state"><div className="empty-icon">▤</div><h3>Your product library is empty</h3><p>Add a product to start scanning and analyzing.</p></div>;
  const visible = products.filter(p => [field(p,"name","Name"),field(p,"brand","Brand"),field(p,"barcode","Barcode")]
    .some(value => String(value).toLowerCase().includes((filter || "").toLowerCase())));
  return <>
    {onFilterChange && <input className="product-filter" value={filter} onChange={e=>onFilterChange(e.target.value)} placeholder="Filter by product, brand or barcode..." aria-label="Filter products" />}
    {visible.length ? <div className="product-list">{visible.map((p,i)=><div className="product-row" key={field(p,"barcode","Barcode") || i}><div className="product-symbol">P</div><div className="product-info"><strong>{field(p,"name","Name")}</strong><span>{field(p,"brand","Brand")} · {field(p,"category","Category")}</span></div><span className="product-barcode">{field(p,"barcode","Barcode")}</span></div>)}</div> : <div className="empty-state">No products match that search.</div>}
  </>;
}
function Scanner({barcode,setBarcode,onSubmit,searching,selectedProduct}) {
  return <section className="scanner-section"><div className="section-heading"><div><div className="eyebrow">PRODUCT INTELLIGENCE</div><h2>Discover what's inside.</h2><p>Search for a product using its barcode.</p></div><div className="scanner-decoration">⌕</div></div>
    <form className="search-form" onSubmit={onSubmit}><span className="search-icon">⌕</span><input required value={barcode} onChange={e=>setBarcode(e.target.value)} placeholder="Enter a product barcode..." /><button disabled={searching || !barcode.trim()}>{searching ? "Searching..." : "Find product →"}</button></form>
    {selectedProduct && <div className="product-result product-result-details">
      <div className="result-product-heading"><div><span className="result-label">PRODUCT FOUND</span><h3>{field(selectedProduct,"name","Name")}</h3><p>{field(selectedProduct,"brand","Brand")} · {field(selectedProduct,"barcode","Barcode")}</p></div><div className="result-category">{field(selectedProduct,"category","Category") || "Uncategorized"}</div></div>
      <div className="data-status-row">
        <span className={selectedProduct.isNutritionDataComplete || selectedProduct.IsNutritionDataComplete ? "data-complete" : "data-missing"}>{selectedProduct.isNutritionDataComplete || selectedProduct.IsNutritionDataComplete ? "All nutrition values available" : "Some nutrition values unavailable"}</span>
        <span className={selectedProduct.isDataComplete || selectedProduct.IsDataComplete ? "data-complete" : "data-missing"}>{selectedProduct.isDataComplete || selectedProduct.IsDataComplete ? "Ingredient data available" : "Product information incomplete"}</span>
      </div>
      <div className="scanner-nutrition-grid">
        {[
          ["Energy", "energyKcal", "EnergyKcal", "kcal", "hasEnergyKcal", "HasEnergyKcal"],
          ["Protein", "proteins", "Proteins", "g", "hasProteins", "HasProteins"],
          ["Carbs", "carbs", "Carbs", "g", "hasCarbs", "HasCarbs"],
          ["Sugar", "sugars", "Sugars", "g", "hasSugars", "HasSugars"],
          ["Fat", "fats", "Fats", "g", "hasFats", "HasFats"],
          ["Salt", "salt", "Salt", "g", "hasSalt", "HasSalt"],
        ].map(([label,lower,upper,unit,flag,upperFlag])=><div key={label}><span>{label}</span><strong>{(selectedProduct[flag] ?? selectedProduct[upperFlag]) ? `${field(selectedProduct,lower,upper)} ${unit}` : "Not provided"}</strong></div>)}
      </div>
      <div className="scanner-info-columns">
        <div><strong>Ingredients and declared flags</strong>{(selectedProduct.ingredients || selectedProduct.Ingredients || []).length ? <ul className="ingredient-detail-list">{(selectedProduct.ingredients || selectedProduct.Ingredients).map((item,index)=><li key={item.id || item.Id || index}><span>{item.name || item.Name}</span><small>{(item.isAllergen || item.IsAllergen) ? "Declared allergen" : "No allergen flag"} · {(item.isAnimalOrigin || item.IsAnimalOrigin) ? "Animal origin" : "Not marked animal origin"} · Origin: {item.originStatus || item.OriginStatus || "Unknown"}</small></li>)}</ul> : <p>Ingredient list not provided.</p>}</div>
        <div><strong>Possible traces</strong><p>{(selectedProduct.traceAllergens || selectedProduct.TraceAllergens || []).join(", ") || "No trace information supplied"}</p></div>
        <div><strong>Certifications and evidence</strong>{(selectedProduct.certifications || selectedProduct.Certifications || []).length ? (selectedProduct.certifications || selectedProduct.Certifications).map((item,index) => <p key={item.certificationId || item.CertificationId || index}>{item.type || item.Type || item.name || item.Name} — {item.status || item.Status || (item.isVerified || item.IsVerified ? "Verified" : "Declared")} · {item.issuer || item.Issuer || item.issuingOrganization || item.IssuingOrganization}{safeHttpUrl(item.evidenceUrl || item.EvidenceUrl) ? <> · <a href={safeHttpUrl(item.evidenceUrl || item.EvidenceUrl)} target="_blank" rel="noreferrer">Evidence</a></> : " · No valid evidence link supplied"}</p>) : <p>No certification information. Ingredient analysis is not official proof of Halal certification.</p>}</div>
        <div><strong>Possible traces</strong><p>{(selectedProduct.traceAllergens || selectedProduct.TraceAllergens || []).join(", ") || "No trace information provided"}</p></div>
      </div>
    </div>}
  </section>;
}

export default App;
