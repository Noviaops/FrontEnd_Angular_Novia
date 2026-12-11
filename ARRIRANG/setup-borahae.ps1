$ErrorActionPreference = 'Stop'

$projectPath = Join-Path $PSScriptRoot 'backend\BORahaeHub.API\BORahaeHub.API.csproj'
if (-not (Test-Path -LiteralPath $projectPath)) {
    throw 'BORahaeHub.API.csproj was not found. Run this script from the BORahae Hub workspace.'
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET SDK was not found. Install the .NET 10 SDK and retry.'
}

[xml]$project = Get-Content -LiteralPath $projectPath -Raw
$userSecretsId = @($project.Project.PropertyGroup | ForEach-Object { $_.UserSecretsId } | Where-Object { $_ }) | Select-Object -First 1
if ([string]::IsNullOrWhiteSpace($userSecretsId)) {
    throw 'The API project has no UserSecretsId. Configure User Secrets in the project before running setup.'
}

$requiredKeys = @('Jwt:Key', 'SeedAdmin:Email', 'SeedAdmin:Password', 'SeedDemoUsers:Password')
$listedSecrets = @(& dotnet user-secrets list --project $projectPath 2>$null)
if ($LASTEXITCODE -ne 0) {
    throw 'Could not read the API project User Secrets store. No secret values were displayed.'
}
$existingKeys = @(
    foreach ($line in $listedSecrets) {
        if ($line -match '^\s*([^=]+?)\s*=') {
            $Matches[1].Trim()
        }
    }
)
$existingTargetKeys = @($requiredKeys | Where-Object { $existingKeys -contains $_ })
$overwriteExisting = $false

if ($existingTargetKeys.Count -gt 0) {
    Write-Host "Existing BORahae Hub User Secrets keys: $($existingTargetKeys -join ', ')"
    $answer = Read-Host 'Overwrite these existing values? Enter yes to replace them; any other answer keeps them'
    $overwriteExisting = $answer -match '^(?i:yes)$'
    if (-not $overwriteExisting) {
        Write-Host 'Existing values will be retained. Only missing required keys will be added.'
    }
}

$keysToWrite = @(
    $requiredKeys | Where-Object {
        $overwriteExisting -or $existingKeys -notcontains $_
    }
)
if ($keysToWrite.Count -eq 0) {
    Write-Host 'All required User Secrets are already configured. No changes were made.'
    return
}

$secretBytes = $null
$randomNumberGenerator = $null
$jwtKey = $null
$adminPassword = $null
$passwordConfirmation = $null
$demoPassword = $null
$demoPasswordConfirmation = $null
$passwordSecureString = $null
$confirmationSecureString = $null
$demoPasswordSecureString = $null
$demoConfirmationSecureString = $null
$passwordPointer = [IntPtr]::Zero
$confirmationPointer = [IntPtr]::Zero
$demoPasswordPointer = [IntPtr]::Zero
$demoConfirmationPointer = [IntPtr]::Zero
$secretValue = $null
$values = @{}

try {
    if ($keysToWrite -contains 'Jwt:Key') {
        $secretBytes = New-Object byte[] 48
        $randomNumberGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        $randomNumberGenerator.GetBytes($secretBytes)
        $jwtKey = [Convert]::ToBase64String($secretBytes)
        $values['Jwt:Key'] = $jwtKey
    }

    if ($keysToWrite -contains 'SeedAdmin:Email') {
        $adminEmail = (Read-Host 'Admin email').Trim()
        $parsedEmail = $null
        try {
            $parsedEmail = [System.Net.Mail.MailAddress]::new($adminEmail)
        }
        catch {
            throw 'The Admin email is not valid. No secret values were displayed.'
        }
        if ([string]::IsNullOrWhiteSpace($adminEmail) -or $parsedEmail.Address -cne $adminEmail) {
            throw 'The Admin email is not valid. No secret values were displayed.'
        }
        $values['SeedAdmin:Email'] = $adminEmail
    }

    if ($keysToWrite -contains 'SeedAdmin:Password') {
        $passwordSecureString = Read-Host 'Admin password (hidden)' -AsSecureString
        $confirmationSecureString = Read-Host 'Confirm Admin password (hidden)' -AsSecureString
        $passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($passwordSecureString)
        $confirmationPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($confirmationSecureString)
        $adminPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
        $passwordConfirmation = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($confirmationPointer)

        if ($adminPassword -cne $passwordConfirmation) {
            throw 'The passwords did not match. No password value was displayed.'
        }

        $hasUppercase = $false
        $hasLowercase = $false
        $hasDigit = $false
        $hasNonAlphanumeric = $false
        foreach ($character in $adminPassword.ToCharArray()) {
            if ([char]::IsUpper($character)) { $hasUppercase = $true }
            if ([char]::IsLower($character)) { $hasLowercase = $true }
            if ([char]::IsDigit($character)) { $hasDigit = $true }
            if (-not [char]::IsLetterOrDigit($character)) { $hasNonAlphanumeric = $true }
        }
        if ($adminPassword.Length -lt 12 -or -not $hasUppercase -or -not $hasLowercase -or -not $hasDigit -or -not $hasNonAlphanumeric) {
            throw 'The password must be at least 12 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character.'
        }
        $values['SeedAdmin:Password'] = $adminPassword
    }

    if ($keysToWrite -contains 'SeedDemoUsers:Password') {
        $demoPasswordSecureString = Read-Host 'Shared demo customer password (hidden)' -AsSecureString
        $demoConfirmationSecureString = Read-Host 'Confirm demo customer password (hidden)' -AsSecureString
        $demoPasswordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($demoPasswordSecureString)
        $demoConfirmationPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($demoConfirmationSecureString)
        $demoPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($demoPasswordPointer)
        $demoPasswordConfirmation = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($demoConfirmationPointer)

        if ($demoPassword -cne $demoPasswordConfirmation) {
            throw 'The demo customer passwords did not match. No password value was displayed.'
        }

        $hasUppercase = $false
        $hasLowercase = $false
        $hasDigit = $false
        $hasNonAlphanumeric = $false
        foreach ($character in $demoPassword.ToCharArray()) {
            if ([char]::IsUpper($character)) { $hasUppercase = $true }
            if ([char]::IsLower($character)) { $hasLowercase = $true }
            if ([char]::IsDigit($character)) { $hasDigit = $true }
            if (-not [char]::IsLetterOrDigit($character)) { $hasNonAlphanumeric = $true }
        }
        if ($demoPassword.Length -lt 12 -or -not $hasUppercase -or -not $hasLowercase -or -not $hasDigit -or -not $hasNonAlphanumeric) {
            throw 'The demo customer password must be at least 12 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character.'
        }
        $values['SeedDemoUsers:Password'] = $demoPassword
    }

    foreach ($key in $requiredKeys) {
        if ($keysToWrite -notcontains $key) { continue }
        $secretValue = [string]$values[$key]
        $commandOutput = @(& dotnet user-secrets set $key $secretValue --project $projectPath 2>&1)
        $secretValue = $null
        if ($LASTEXITCODE -ne 0) {
            throw "Could not save User Secrets key $key. No secret values were displayed."
        }
    }

    $verifiedLines = @(& dotnet user-secrets list --project $projectPath 2>$null)
    if ($LASTEXITCODE -ne 0) {
        throw 'User Secrets were written, but their presence could not be verified. No values were displayed.'
    }
    $verifiedKeys = @(
        foreach ($line in $verifiedLines) {
            if ($line -match '^\s*([^=]+?)\s*=') {
                $Matches[1].Trim()
            }
        }
    )
    $missingKeys = @($requiredKeys | Where-Object { $verifiedKeys -notcontains $_ })
    if ($missingKeys.Count -gt 0) {
        throw "User Secrets verification is incomplete for: $($missingKeys -join ', '). No values were displayed."
    }

    Write-Host "User Secrets configured successfully: $($requiredKeys -join ', '). Values were not displayed."
}
finally {
    if ($null -ne $secretBytes) {
        [Array]::Clear($secretBytes, 0, $secretBytes.Length)
    }
    if ($null -ne $randomNumberGenerator) {
        $randomNumberGenerator.Dispose()
    }
    if ($passwordPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
    }
    if ($confirmationPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($confirmationPointer)
    }
    if ($demoPasswordPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($demoPasswordPointer)
    }
    if ($demoConfirmationPointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($demoConfirmationPointer)
    }
    if ($null -ne $passwordSecureString) {
        $passwordSecureString.Dispose()
    }
    if ($null -ne $confirmationSecureString) {
        $confirmationSecureString.Dispose()
    }
    if ($null -ne $demoPasswordSecureString) {
        $demoPasswordSecureString.Dispose()
    }
    if ($null -ne $demoConfirmationSecureString) {
        $demoConfirmationSecureString.Dispose()
    }
    foreach ($key in @($values.Keys)) {
        $values[$key] = $null
    }
    $jwtKey = $null
    $adminPassword = $null
    $passwordConfirmation = $null
    $demoPassword = $null
    $demoPasswordConfirmation = $null
    $secretValue = $null
}
