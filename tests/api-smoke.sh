#!/usr/bin/env bash
set -euo pipefail

BASE_URL="http://127.0.0.1:5165"
API_LOG="${TMPDIR:-/tmp}/smartfoodscanner-api-smoke.log"

dotnet run --project src/SmartFoodScanner.API/SmartFoodScanner.API.csproj \
  --no-build --no-launch-profile -- --urls "$BASE_URL" >"$API_LOG" 2>&1 &
API_PID=$!
cleanup() {
  kill "$API_PID" 2>/dev/null || true
  wait "$API_PID" 2>/dev/null || true
}
trap cleanup EXIT

ready=0
for attempt in $(seq 1 30); do
  if curl --silent --fail "$BASE_URL/" >/dev/null; then
    ready=1
    break
  fi
  sleep 1
done
if [ "$ready" -ne 1 ]; then
  echo "API did not start. Recent server output:"
  tail -n 40 "$API_LOG"
  exit 1
fi

echo "[1/7] API health"
curl --silent --show-error --fail "$BASE_URL/" >/dev/null

echo "[2/7] Required products and dietary profiles"
curl --silent --show-error --fail "$BASE_URL/api/products" -o /tmp/sfs-products.json
curl --silent --show-error --fail "$BASE_URL/api/profiles" -o /tmp/sfs-profiles.json
python3 - <<'PY'
import json
products = json.load(open("/tmp/sfs-products.json", encoding="utf-8"))
profiles = json.load(open("/tmp/sfs-profiles.json", encoding="utf-8"))
required = {"100001", "100002", "100003", "100004", "100005"}
assert required.issubset({p["barcode"] for p in products}), "Required sample barcodes are missing"
assert len(profiles) >= 2, "At least two sample profiles are required"
assert any(p["dietType"] == "Vegetarian" and "peanuts" in p["allergies"] for p in profiles)
assert any(p["dietType"] == "Vegan" and "milk" in p["allergies"] for p in profiles)
print(f"Verified {len(products)} products and {len(profiles)} profiles")
PY

echo "[3/7] Explainable allergen-priority analysis"
curl --silent --show-error --fail \
  -H "Content-Type: application/json" \
  -d '{"Barcode":"100001","UserId":2}' \
  "$BASE_URL/api/analyze" -o /tmp/sfs-analysis.json
python3 - <<'PY'
import json
result = json.load(open("/tmp/sfs-analysis.json", encoding="utf-8"))
assert result["compatibility"] == "Incompatible", result
assert result["detectedAllergens"], "Expected milk allergy alert"
assert result["reasons"], "Analysis reasons are missing"
assert "criteriaNotSatisfied" in result
assert "missingInformation" in result
print("Allergen priority and explainability fields verified")
PY

echo "[4/7] Nutrition comparison with unavailable values"
curl --silent --show-error --fail \
  -H "Content-Type: application/json" \
  -d '{"FirstBarcode":"100001","SecondBarcode":"100002","UserId":2}' \
  "$BASE_URL/api/compare" -o /tmp/sfs-comparison.json
python3 - <<'PY'
import json
result = json.load(open("/tmp/sfs-comparison.json", encoding="utf-8"))
assert result["differences"]["energyKcal"] == 470
assert result["availableFields"]["carbs"] is False
assert result["differences"]["carbs"] is None
assert result["firstOnlyIngredients"], "First-only ingredient list is missing"
print("Differences and N/A handling verified")
PY

echo "[5/9] Profile compatibility overview"
curl --silent --show-error --fail "$BASE_URL/api/profiles/2/compatibility" -o /tmp/sfs-compatibility.json
python3 - <<'PY'
import json
results = json.load(open("/tmp/sfs-compatibility.json", encoding="utf-8"))
assert len(results) >= 5
assert any(item["compatibility"] == "Incompatible" for item in results)
PY

echo "[6/9] Name search"
curl --silent --show-error --fail \
  "$BASE_URL/api/products/search?name=chocolate" -o /tmp/sfs-search.json
python3 - <<'PY'
import json
results = json.load(open("/tmp/sfs-search.json", encoding="utf-8"))
assert len(results) == 1 and results[0]["barcode"] == "100001"
PY

echo "[7/9] Unknown barcode returns 404"
missing_status=$(curl --silent --output /tmp/sfs-missing.json --write-out "%{http_code}" "$BASE_URL/api/products/does-not-exist")
test "$missing_status" = "404"

echo "[8/9] Duplicate barcode rejection"
duplicate_status=$(curl --silent --output /tmp/sfs-duplicate.json --write-out "%{http_code}" \
  -H "Content-Type: application/json" \
  -d '{"Name":"Duplicate","Brand":"Test","Barcode":"100001","Category":"Test","Ingredients":[]}' \
  "$BASE_URL/api/products")
test "$duplicate_status" = "400"

echo "[9/9] Product creation and persistence"
create_status=$(curl --silent --output /tmp/sfs-created.json --write-out "%{http_code}" \
  -H "Content-Type: application/json" \
  -d '{"Name":"Smoke Test Oats","Brand":"Test Brand","Barcode":"999991","Category":"Cereal","EnergyKcal":120,"Proteins":4,"Carbs":20,"Sugars":2,"Fats":1,"Salt":0.1,"Ingredients":[{"Name":"Oats","IsAllergen":false,"IsAnimalOrigin":false,"OriginStatus":"Plant"}]}' \
  "$BASE_URL/api/products")
test "$create_status" = "201"
curl --silent --show-error --fail "$BASE_URL/api/products/999991" -o /tmp/sfs-created-check.json
python3 - <<'PY'
import json
product = json.load(open("/tmp/sfs-created-check.json", encoding="utf-8"))
assert product["name"] == "Smoke Test Oats"
assert product["barcode"] == "999991"
print("Created product is retrievable")
PY

echo "All SmartFoodScanner API smoke tests passed."
