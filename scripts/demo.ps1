$ErrorActionPreference = "Stop"
$base = if ($env:ORDER_API) { $env:ORDER_API } else { "http://localhost:8080" }

function Wait-OrderApi {
    for ($attempt = 1; $attempt -le 60; $attempt++) {
        try {
            $health = Invoke-RestMethod -Uri "$base/health" -TimeoutSec 3
            if ($health.status -eq "Healthy") {
                Write-Host "Order API is healthy at $base"
                return
            }
        }
        catch {
            Write-Host "Waiting for $base ($attempt/60)..."
        }

        Start-Sleep -Seconds 2
    }

    throw "Order API did not become healthy."
}

function Submit-Order {
    param(
        [string]$CustomerName,
        [string]$Scenario,
        [string]$Sku = "WIDGET-1",
        [int]$Quantity = 1
    )

    $body = @{
        customerName = $CustomerName
        sku          = $Sku
        quantity     = $Quantity
        scenario     = $Scenario
    } | ConvertTo-Json

    return Invoke-RestMethod -Method Post -Uri "$base/api/orders" -ContentType "application/json" -Body $body
}

function Wait-OrderStatus {
    param(
        [string]$OrderId,
        [string]$Expected,
        [int]$TimeoutSeconds = 30
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $latest = $null
    do {
        Start-Sleep -Seconds 1
        $latest = Invoke-RestMethod -Uri "$base/api/orders/$OrderId"
        if ($latest.status -eq $Expected) {
            return $latest
        }
    } while ((Get-Date) -lt $deadline)

    $actual = if ($null -eq $latest) { "unknown" } else { $latest.status }
    throw "Order $OrderId reached '$actual' instead of '$Expected'."
}

function Show-Order {
    param($Order, [string]$Title)

    Write-Host ""
    Write-Host "=== $Title ==="
    Write-Host "Order $($Order.orderId) is $($Order.status). Payment $($Order.paymentStatus). Stock $($Order.stockStatus)."
    if ($Order.failureReason) {
        Write-Host "Reason: $($Order.failureReason)"
    }
}

Wait-OrderApi

$cases = @(
    @{ Title = "Successful order"; Customer = "Ada Lovelace"; Scenario = "Success"; Expected = "Completed" },
    @{ Title = "Payment declined"; Customer = "Grace Hopper"; Scenario = "PaymentDeclined"; Expected = "Failed" },
    @{ Title = "Out of stock"; Customer = "Katherine Johnson"; Scenario = "InsufficientStock"; Expected = "Failed" }
)

foreach ($case in $cases) {
    $created = Submit-Order -CustomerName $case.Customer -Scenario $case.Scenario
    $order = Wait-OrderStatus -OrderId $created.orderId -Expected $case.Expected
    Show-Order -Order $order -Title $case.Title
}

Write-Host ""
Write-Host "All scenarios reached the expected status."
