#!/usr/bin/env bash
set -euo pipefail

base="${ORDER_API:-http://localhost:8080}"

for attempt in $(seq 1 60); do
  if curl -fsS "$base/health" | grep -q Healthy; then
    echo "Order API is healthy at $base"
    break
  fi
  if [[ "$attempt" -eq 60 ]]; then
    echo "Order API did not become healthy." >&2
    exit 1
  fi
  echo "Waiting for $base ($attempt/60)..."
  sleep 2
done

submit() {
  local customer="$1" scenario="$2"
  curl -fsS -X POST "$base/api/orders" \
    -H "Content-Type: application/json" \
    -d "{\"customerName\":\"$customer\",\"sku\":\"WIDGET-1\",\"quantity\":1,\"scenario\":\"$scenario\"}"
}

wait_for() {
  local order_id="$1" expected="$2"
  local latest="" status=""
  for _ in $(seq 1 30); do
    sleep 1
    latest="$(curl -fsS "$base/api/orders/$order_id")"
    status="$(printf '%s' "$latest" | sed -n 's/.*"status":"\([^"]*\)".*/\1/p')"
    if [[ "$status" == "$expected" ]]; then
      printf '%s\n' "$latest"
      return 0
    fi
  done
  echo "Order $order_id reached '$status' instead of '$expected'." >&2
  exit 1
}

run_case() {
  local title="$1" customer="$2" scenario="$3" expected="$4"
  local created order_id order
  created="$(submit "$customer" "$scenario")"
  order_id="$(printf '%s' "$created" | sed -n 's/.*"orderId":"\([^"]*\)".*/\1/p')"
  order="$(wait_for "$order_id" "$expected")"
  echo
  echo "=== $title ==="
  echo "$order"
}

run_case "Successful order" "Ada Lovelace" "Success" "Completed"
run_case "Payment declined" "Grace Hopper" "PaymentDeclined" "Failed"
run_case "Out of stock" "Katherine Johnson" "InsufficientStock" "Failed"

echo
echo "All scenarios reached the expected status."
