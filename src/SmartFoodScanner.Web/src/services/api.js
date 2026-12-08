const configuredApiUrl = (import.meta.env.VITE_API_BASE_URL || "http://localhost:5165").trim();
const API_BASE_URL = (/^https?:\/\//i.test(configuredApiUrl)
    ? configuredApiUrl
    : `https://${configuredApiUrl}`).replace(/\/$/, "");

async function request(path, options = {}) {
    let response;

    try {
        response = await fetch(`${API_BASE_URL}${path}`, {
            ...options,
            headers: {
                ...(options.body ? { "Content-Type": "application/json" } : {}),
                ...options.headers,
            },
        });
    } catch {
        throw new Error("Cannot reach SmartFoodScanner API. Make sure the backend is running.");
    }

    const contentType = response.headers.get("content-type") || "";
    const data = contentType.includes("application/json")
        ? await response.json()
        : await response.text();

    if (!response.ok) {
        const message = typeof data === "object" && data !== null
            ? data.error || data.message || `Request failed (${response.status}).`
            : data || `Request failed (${response.status}).`;
        throw new Error(message);
    }

    return data;
}

export function getApiStatus() {
    return request("/");
}

export function getProducts() {
    return request("/api/products");
}

export function getProductByBarcode(barcode) {
    return request(`/api/products/${encodeURIComponent(barcode)}`);
}

export function createProduct(product) {
    return request("/api/products", {
        method: "POST",
        body: JSON.stringify(product),
    });
}

export function getProfiles() {
    return request("/api/profiles");
}

export function createProfile(profile) {
    return request("/api/profiles", {
        method: "POST",
        body: JSON.stringify(profile),
    });
}

export function analyzeProduct(barcode, userId) {
    return request("/api/analyze", {
        method: "POST",
        body: JSON.stringify({ barcode, userId }),
    });
}

export function compareProducts(firstBarcode, secondBarcode, userId = null) {
    return request("/api/compare", {
        method: "POST",
        body: JSON.stringify({ firstBarcode, secondBarcode, userId }),
    });
}

export function getProfileCompatibility(userId) {
    return request(`/api/profiles/${encodeURIComponent(userId)}/compatibility`);
}
