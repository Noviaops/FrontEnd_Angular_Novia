$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$workspace = Split-Path -Parent $PSScriptRoot
$project = Join-Path $workspace 'backend\BORahaeHub.API\BORahaeHub.API.csproj'
$apiBase = 'http://localhost:5080/api'
$secretLines = @(& dotnet user-secrets list --project $project 2>$null)
if ($LASTEXITCODE -ne 0) {
    throw 'Could not read Development User Secrets. No secret values were displayed.'
}

$secrets = @{}
foreach ($line in $secretLines) {
    if ($line -match '^\s*([^=]+?)\s*=\s*(.*)$') {
        $secrets[$Matches[1].Trim()] = $Matches[2]
    }
}
if (-not $secrets.ContainsKey('SeedAdmin:Email') -or -not $secrets.ContainsKey('SeedAdmin:Password')) {
    throw 'Development Admin credentials are not configured in User Secrets.'
}

$testSuffix = [Guid]::NewGuid().ToString('N')
$testPassword = "Audit!2026$testSuffix"
$userEmails = @(
    "audit.editor.$testSuffix@example.com",
    "audit.viewer.$testSuffix@example.com",
    "audit.disabled.$testSuffix@example.com"
)
$createdUserEmails = [System.Collections.Generic.List[string]]::new()
$createdProductIds = [System.Collections.Generic.List[int]]::new()
$createdSaleIds = [System.Collections.Generic.List[int]]::new()
$adminToken = $null
$testCount = 0

function Invoke-Api {
    param(
        [Parameter(Mandatory = $true)][string]$Method,
        [Parameter(Mandatory = $true)][string]$Path,
        [string]$Token,
        [object]$Body,
        [object]$Session
    )

    $request = @{
        Uri = "$apiBase/$Path"
        Method = $Method
        UseBasicParsing = $true
        TimeoutSec = 20
    }
    if ($Token) { $request.Headers = @{ Authorization = "Bearer $Token" } }
    if ($null -ne $Body) {
        $request.ContentType = 'application/json'
        $request.Body = ConvertTo-Json -InputObject $Body -Depth 20 -Compress
    }
    if ($null -ne $Session) { $request.WebSession = $Session }

    try {
        $response = Invoke-WebRequest @request
        $responseBody = if ($response.Content) { ConvertFrom-Json -InputObject $response.Content } else { $null }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Body = $responseBody }
    }
    catch {
        $response = $_.Exception.Response
        if ($null -eq $response) { throw }
        return [pscustomobject]@{ Status = [int]$response.StatusCode; Body = $null }
    }
}

function Assert-Status {
    param(
        [Parameter(Mandatory = $true)]$Response,
        [Parameter(Mandatory = $true)][int]$Expected,
        [Parameter(Mandatory = $true)][string]$Name
    )
    if ($Response.Status -ne $Expected) {
        throw "$Name failed: expected HTTP $Expected, received HTTP $($Response.Status)."
    }
    $script:testCount++
    Write-Host "PASS $Name (HTTP $Expected)"
}

function Get-Login {
    param(
        [Parameter(Mandatory = $true)][string]$Email,
        [Parameter(Mandatory = $true)][string]$Password,
        [Parameter(Mandatory = $true)][object]$Session
    )
    $result = Invoke-Api -Method POST -Path 'auth/login' -Body @{ email = $Email; password = $Password } -Session $Session
    Assert-Status $result 200 "Login $Email"
    return $result.Body.accessToken
}

try {
    $adminSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $invalidLogin = Invoke-Api -Method POST -Path 'auth/login' -Body @{
        email = "missing.$testSuffix@example.com"
        password = $testPassword
    }
    Assert-Status $invalidLogin 401 'Invalid login is rejected'
    Assert-Status (Invoke-Api -Method GET -Path 'products') 401 'Unauthenticated API request is rejected'

    $adminToken = Get-Login $secrets['SeedAdmin:Email'] $secrets['SeedAdmin:Password'] $adminSession
    Assert-Status (Invoke-Api -Method GET -Path 'auth/me' -Token $adminToken) 200 'Authenticated session restoration'

    $roleResponse = Invoke-Api -Method GET -Path 'roles' -Token $adminToken
    Assert-Status $roleResponse 200 'Admin reads role permissions'
    $adminRole = @($roleResponse.Body | Where-Object { $_.name -eq 'Admin' }) | Select-Object -First 1
    if ($null -eq $adminRole -or $adminRole.permissions.Count -lt 20) {
        throw 'Super Admin role did not expose the complete permission catalog.'
    }
    Assert-Status (Invoke-Api -Method PUT -Path "roles/$($adminRole.id)/permissions" -Token $adminToken -Body @{ permissionKeys = @() }) 400 'Super Admin permissions cannot be removed'
    Assert-Status (Invoke-Api -Method GET -Path 'menus' -Token $adminToken) 200 'Sidebar menus load from the API'

    $editorEmail = $userEmails[0]
    $viewerEmail = $userEmails[1]
    $disabledEmail = $userEmails[2]
    foreach ($index in 0..2) {
        $email = $userEmails[$index]
        $role = if ($index -eq 0) { 'Editor' } else { 'Viewer' }
        $created = Invoke-Api -Method POST -Path 'users' -Token $adminToken -Body @{
            fullName = "API Audit $role $testSuffix"
            email = $email
            password = $testPassword
            role = $role
            isActive = $true
        }
        Assert-Status $created 201 "Create test $role account"
        $createdUserEmails.Add($email)
    }

    $editorSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $editorToken = Get-Login $editorEmail $testPassword $editorSession
    $viewerSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $viewerToken = Get-Login $viewerEmail $testPassword $viewerSession
    $disabledSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $disabledToken = Get-Login $disabledEmail $testPassword $disabledSession

    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $editorToken) 200 'Editor can read products'
    Assert-Status (Invoke-Api -Method GET -Path 'users' -Token $editorToken) 403 'Editor cannot manage users'
    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $viewerToken) 200 'Viewer can read products'
    Assert-Status (Invoke-Api -Method POST -Path 'products' -Token $viewerToken -Body @{
        name = "Forbidden $testSuffix"; description = 'Denied test'; category = 'Test'; price = 1; stock = 1
    }) 403 'Viewer cannot create products'
    Assert-Status (Invoke-Api -Method POST -Path 'orders' -Token $editorToken -Body @{
        productId = 1; quantity = 1
    }) 403 'Editor cannot submit shopper orders'

    $product = Invoke-Api -Method POST -Path 'products' -Token $adminToken -Body @{
        name = "Audit Product $testSuffix"
        description = 'Temporary automated integration test product.'
        category = 'Audit'
        brand = 'BORahae Hub'
        price = 12.5
        stock = 5
        imageUrl = $null
    }
    Assert-Status $product 201 'Admin creates a SQL-backed product'
    $productId = [int]$product.Body.id
    $createdProductIds.Add($productId)
    Assert-Status (Invoke-Api -Method GET -Path "products/$productId" -Token $adminToken) 200 'Product read returns the created record'

    Assert-Status (Invoke-Api -Method POST -Path 'orders' -Token $viewerToken -Body @{
        productId = $productId
        quantity = 0
    }) 400 'Shopper quantity must be positive'
    Assert-Status (Invoke-Api -Method POST -Path 'orders' -Token $viewerToken -Body @{
        productId = $productId
        quantity = 6
    }) 409 'Shopper cannot order beyond available stock'

    $shopperOrder = Invoke-Api -Method POST -Path 'orders' -Token $viewerToken -Body @{
        productId = $productId
        quantity = 2
    }
    Assert-Status $shopperOrder 201 'Viewer places an order through the shopper endpoint'
    $shopperOrderId = [int]$shopperOrder.Body.id
    $createdSaleIds.Add($shopperOrderId)
    if ($shopperOrder.Body.status -ne 'Pending' -or $shopperOrder.Body.buyer -ne "API Audit Viewer $testSuffix") {
        throw 'Shopper order did not use the authenticated account and Pending status.'
    }
    $testCount++
    Write-Output 'PASS Shopper order uses the authenticated buyer and Pending status'
    $viewerSales = Invoke-Api -Method GET -Path 'sales' -Token $viewerToken
    if ($viewerSales.Status -ne 200 -or -not (@($viewerSales.Body | Where-Object { $_.id -eq $shopperOrderId }).Count)) {
        throw 'Shopper could not find their order in Sales History.'
    }
    $testCount++
    Write-Output 'PASS Shopper can see their order in Sales History'
    $stockAfterOrder = (Invoke-Api -Method GET -Path "products/$productId" -Token $adminToken).Body.stock
    if ($stockAfterOrder -ne 3) { throw 'Shopper order did not decrement SQL inventory.' }
    $testCount++
    Write-Output 'PASS Shopper order decrements SQL inventory'

    $sale = Invoke-Api -Method POST -Path 'sales' -Token $adminToken -Body @{
        buyer = "Audit Buyer $testSuffix"
        productId = $productId
        quantity = 2
        status = 'Pending'
        notes = $null
    }
    Assert-Status $sale 201 'Admin creates a sale and updates stock'
    $saleId = [int]$sale.Body.id
    $createdSaleIds.Add($saleId)
    $stockAfterSale = (Invoke-Api -Method GET -Path "products/$productId" -Token $adminToken).Body.stock
    if ($stockAfterSale -ne 1) { throw "Sale did not reduce product stock as expected." }
    $popular = Invoke-Api -Method GET -Path 'dashboard/popular-products' -Token $adminToken
    if ($popular.Status -ne 200 -or -not (@($popular.Body | Where-Object { $_.id -eq $productId -and $_.sold -eq 4 }).Count)) {
        throw 'Dashboard popular-product totals did not match SQL sale items.'
    }
    $testCount++
    Write-Output 'PASS Dashboard popular-product totals match SQL sale items'

    $updatedSale = Invoke-Api -Method PUT -Path "sales/$saleId" -Token $adminToken -Body @{
        buyer = "Updated Audit Buyer $testSuffix"
        productId = $productId
        quantity = 1
        status = 'Paid'
        notes = $null
    }
    Assert-Status $updatedSale 200 'Admin updates a sale'
    $stockAfterUpdate = (Invoke-Api -Method GET -Path "products/$productId" -Token $adminToken).Body.stock
    if ($stockAfterUpdate -ne 2) { throw 'Updating the sale did not reconcile product stock.' }
    $testCount++
    Write-Output 'PASS Sale update reconciles product stock'
    Assert-Status (Invoke-Api -Method DELETE -Path "sales/$saleId" -Token $adminToken) 204 'Admin deletes a sale'
    [void]$createdSaleIds.Remove($saleId)
    $stockAfterDelete = (Invoke-Api -Method GET -Path "products/$productId" -Token $adminToken).Body.stock
    if ($stockAfterDelete -ne 3) { throw 'Deleting the sale did not restore product stock.' }
    $testCount++
    Write-Output 'PASS Sale delete restores product stock'
    Assert-Status (Invoke-Api -Method DELETE -Path "sales/$shopperOrderId" -Token $adminToken) 204 'Admin cleans up the test shopper order'
    [void]$createdSaleIds.Remove($shopperOrderId)
    $stockAfterOrderCleanup = (Invoke-Api -Method GET -Path "products/$productId" -Token $adminToken).Body.stock
    if ($stockAfterOrderCleanup -ne 5) { throw 'Removing the test shopper order did not restore stock.' }
    $testCount++
    Write-Output 'PASS Test shopper-order cleanup restores stock'

    $updatedProduct = Invoke-Api -Method PUT -Path "products/$productId" -Token $adminToken -Body @{
        name = "Updated Audit Product $testSuffix"
        description = 'Updated automated integration test product.'
        category = 'Audit'
        brand = 'BORahae Hub'
        price = 15
        stock = 7
        imageUrl = $null
    }
    Assert-Status $updatedProduct 200 'Admin updates a product'
    Assert-Status (Invoke-Api -Method DELETE -Path "products/$productId" -Token $adminToken) 204 'Admin deletes a product'
    [void]$createdProductIds.Remove($productId)

    $editorProduct = Invoke-Api -Method POST -Path 'products' -Token $editorToken -Body @{
        name = "Editor Audit Product $testSuffix"
        description = 'Temporary editor CRUD integration test product.'
        category = 'Audit'
        price = 4
        stock = 2
    }
    Assert-Status $editorProduct 201 'Editor can create products'
    $editorProductId = [int]$editorProduct.Body.id
    $createdProductIds.Add($editorProductId)
    Assert-Status (Invoke-Api -Method DELETE -Path "products/$editorProductId" -Token $editorToken) 204 'Editor can delete products'
    [void]$createdProductIds.Remove($editorProductId)

    $editorUserId = (Invoke-Api -Method GET -Path 'users' -Token $adminToken).Body |
        Where-Object { $_.email -eq $editorEmail } | Select-Object -ExpandProperty id
    $changedRole = Invoke-Api -Method PUT -Path "users/$editorUserId" -Token $adminToken -Body @{
        fullName = "API Audit Editor $testSuffix"
        email = $editorEmail
        role = 'Viewer'
        isActive = $true
    }
    Assert-Status $changedRole 200 'Admin changes a user role'
    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $editorToken) 401 'Role change revokes existing access tokens'
    Assert-Status (Invoke-Api -Method POST -Path 'auth/refresh' -Session $editorSession) 401 'Role change revokes existing refresh tokens'

    $refreshedSession = Invoke-Api -Method POST -Path 'auth/refresh' -Session $adminSession
    Assert-Status $refreshedSession 200 'Refresh rotates the session token'
    $adminToken = $refreshedSession.Body.accessToken
    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $adminToken) 200 'Rotated access token is accepted'

    Assert-Status (Invoke-Api -Method POST -Path 'auth/logout' -Token $viewerToken -Session $viewerSession) 204 'Logout revokes the refresh session'
    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $viewerToken) 401 'Logout immediately revokes the access token'

    $disabledUserId = (Invoke-Api -Method GET -Path 'users' -Token $adminToken).Body |
        Where-Object { $_.email -eq $disabledEmail } | Select-Object -ExpandProperty id
    Assert-Status (Invoke-Api -Method DELETE -Path "users/$disabledUserId" -Token $adminToken) 204 'Admin deactivates a user'
    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $disabledToken) 401 'Deactivation revokes existing access tokens'
    Assert-Status (Invoke-Api -Method POST -Path 'auth/refresh' -Session $disabledSession) 401 'Deactivation revokes existing refresh tokens'

    $currentUsers = (Invoke-Api -Method GET -Path 'users' -Token $adminToken).Body
    foreach ($email in $createdUserEmails) {
        $testUser = @($currentUsers | Where-Object { $_.email -eq $email -and $_.status -eq 'Active' }) | Select-Object -First 1
        if ($null -ne $testUser) {
            Assert-Status (Invoke-Api -Method DELETE -Path "users/$($testUser.id)" -Token $adminToken) 204 'Cleanup deactivates a temporary test user'
        }
    }
    $createdUserEmails.Clear()

    Assert-Status (Invoke-Api -Method POST -Path 'auth/logout' -Token $adminToken -Session $adminSession) 204 'Admin logout revokes its session'
    Assert-Status (Invoke-Api -Method GET -Path 'products' -Token $adminToken) 401 'Admin logout immediately revokes its access token'
    Write-Output "PASS Completed $testCount API integration checks."
}
finally {
    if ($null -ne $adminToken) {
        foreach ($saleId in $createdSaleIds) {
            try { Invoke-Api -Method DELETE -Path "sales/$saleId" -Token $adminToken | Out-Null }
            catch { Write-Warning "Temporary sale $saleId could not be removed during test cleanup." }
        }
        foreach ($productId in $createdProductIds) {
            try { Invoke-Api -Method DELETE -Path "products/$productId" -Token $adminToken | Out-Null }
            catch { Write-Warning "Temporary product $productId could not be removed during test cleanup." }
        }
    }

    if ($null -ne $adminToken -and $createdUserEmails.Count -gt 0) {
        try {
            $currentUsers = (Invoke-Api -Method GET -Path 'users' -Token $adminToken).Body
            foreach ($email in $createdUserEmails) {
                $testUser = @($currentUsers | Where-Object { $_.email -eq $email -and $_.status -eq 'Active' }) | Select-Object -First 1
                if ($null -ne $testUser) {
                    Invoke-Api -Method DELETE -Path "users/$($testUser.id)" -Token $adminToken | Out-Null
                }
            }
        }
        catch {
            Write-Warning 'One or more temporary test accounts could not be deactivated during cleanup.'
        }
    }
}
