const API_BASE_URL = "http://localhost:5165";

export async function getProducts() {
    const response = await fetch(`${API_BASE_URL}/api/products`);

    if (!response.ok) {
        throw new Error("Failed to retrieve products.");
    }

    return response.json();
}

export async function getProductByBarcode(barcode) {
    const response = await fetch(
        `${API_BASE_URL}/api/products/${encodeURIComponent(barcode)}`
    );

    if (!response.ok) {
        throw new Error(
            response.status === 404
                ? "Product not found."
                : "Failed to retrieve product."
        );
    }

    return response.json();
}

export async function createProduct(product) {
    const response = await fetch(`${API_BASE_URL}/api/products`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(product),
    });

    const data = await response.json();

    if (!response.ok) {
        throw new Error(data.error || "Failed to create product.");
    }

    return data;
}

export async function getProfiles() {
    const response = await fetch(`${API_BASE_URL}/api/profiles`);

    if (!response.ok) {
        throw new Error("Failed to retrieve profiles.");
    }

    return response.json();
}

export async function createProfile(profile) {
    const response = await fetch(`${API_BASE_URL}/api/profiles`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(profile),
    });

    const data = await response.json();

    if (!response.ok) {
        throw new Error(data.error || "Failed to create profile.");
    }

    return data;
}

export async function analyzeProduct(barcode, userId) {
    const response = await fetch(`${API_BASE_URL}/api/analyze`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ barcode, userId }),
    });

    const data = await response.json();

    if (!response.ok) {
        throw new Error(data.error || "Analysis failed.");
    }

    return data;
}
