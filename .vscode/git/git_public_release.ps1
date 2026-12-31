<#
.SYNOPSIS
    Publishes a single linear, squashed release commit from private main to public/main.
.EXAMPLE
    .\git_public_release.ps1 -Version "v1.1"
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$Version,

    [ValidateNotNullOrEmpty()]
    [string]$RemoteName = "public",
    [ValidateNotNullOrEmpty()]
    [string]$Branch = "main"
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$repositoryRoot = git rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0 -or -not $repositoryRoot) {
    throw "Could not determine the repository root."
}

function Invoke-Git {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & git -C $repositoryRoot @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

# Verify working tree is clean before switching branches
$status = git -C $repositoryRoot status --porcelain
if ($LASTEXITCODE -ne 0) {
    throw "Could not determine repository status."
}
if ($status) {
    throw "Working tree is not clean. Commit or stash your changes before releasing."
}

# Fetch latest status across remotes
Invoke-Git -Arguments @("fetch", "--prune", "origin")
Invoke-Git -Arguments @("fetch", "--prune", $RemoteName)

# Update local main
Invoke-Git -Arguments @("switch", $Branch)
Invoke-Git -Arguments @("pull", "--ff-only", "origin", $Branch)

# A release branch cannot be created from an unknown or uninitialized public branch.
$publicRef = "refs/remotes/$RemoteName/$Branch"
git -C $repositoryRoot show-ref --verify --quiet $publicRef
if ($LASTEXITCODE -eq 1) {
    throw "Remote '$RemoteName/$Branch' does not exist. Initialize it before releasing."
}
if ($LASTEXITCODE -ne 0) {
    throw "Could not verify remote '$RemoteName/$Branch'."
}

# Branch from current public state
$tempBranch = "public-release"
git -C $repositoryRoot show-ref --verify --quiet "refs/heads/$tempBranch"
if ($LASTEXITCODE -eq 0) {
    throw "Temporary branch '$tempBranch' already exists. Remove it before releasing."
}
if ($LASTEXITCODE -ne 1) {
    throw "Could not check whether temporary branch '$tempBranch' exists."
}

Invoke-Git -Arguments @("switch", "-c", $tempBranch, "$RemoteName/$Branch")

try {
    # Replace tree state with private main contents
    Invoke-Git -Arguments @("rm", "-rf", "--ignore-unmatch", ".")
    Invoke-Git -Arguments @("checkout", $Branch, "--", ".")
    Invoke-Git -Arguments @("add", "-A")

    git -C $repositoryRoot diff --cached --quiet
    $diffExitCode = $LASTEXITCODE
    if ($diffExitCode -eq 0) {
        throw "No release changes are staged; the private and public branch trees are identical."
    }
    if ($diffExitCode -ne 1) {
        throw "Could not verify staged release changes (git diff exit code $diffExitCode)."
    }

    # Interactive verification checkpoint
    Write-Host "`n--- Staged changes for Release $Version ---" -ForegroundColor Cyan
    git -C $repositoryRoot status -s
    if ($LASTEXITCODE -ne 0) {
        throw "Could not inspect staged release changes."
    }
    git -C $repositoryRoot diff --cached --stat
    if ($LASTEXITCODE -ne 0) {
        throw "Could not summarize staged release changes."
    }

    $confirm = Read-Host "`nCommit and push to $RemoteName/${Branch}? (y/n)"
    if ($confirm -match '^y(es)?$') {
        Invoke-Git -Arguments @("commit", "-m", "Release $Version")
        Invoke-Git -Arguments @("push", $RemoteName, "${tempBranch}:${Branch}")

        Write-Host "`nSuccessfully released $Version to $RemoteName/$Branch" -ForegroundColor Green
    } else {
        Write-Host "`nRelease aborted by user." -ForegroundColor Yellow
    }
}
finally {
    # Always return to main and clean up the temporary branch
    $savedErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        git -C $repositoryRoot switch -f $Branch 2>$null | Out-Null
        $switchExitCode = $LASTEXITCODE

        if ($switchExitCode -ne 0) {
            Write-Warning "Could not switch back to '$Branch' (git exit code $switchExitCode); temporary branch cleanup was skipped."
        } else {
            git -C $repositoryRoot show-ref --verify --quiet "refs/heads/$tempBranch"
            $branchCheckExitCode = $LASTEXITCODE
            if ($branchCheckExitCode -eq 0) {
                git -C $repositoryRoot branch -D $tempBranch 2>$null | Out-Null
                if ($LASTEXITCODE -ne 0) {
                    Write-Warning "Could not delete temporary branch '$tempBranch'."
                }
            } elseif ($branchCheckExitCode -ne 1) {
                Write-Warning "Could not check whether temporary branch '$tempBranch' exists (git exit code $branchCheckExitCode)."
            }
        }
    } finally {
        $ErrorActionPreference = $savedErrorActionPreference
    }
}
