<#
.SYNOPSIS
    Adds the public remote and seeds public/main with an initial orphan commit.
.EXAMPLE
    .\git_public_init.ps1 -PublicRepoUrl "https://github.com/your-username/your-repo.git" -Version "v1.0"
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$PublicRepoUrl,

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

function Invoke-Git {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & git @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

# Verify we are in a git repo with a clean working tree
$status = git status --porcelain
if ($LASTEXITCODE -ne 0) {
    throw "Could not determine repository status."
}
if ($status) {
    throw "Working tree is not clean. Commit or stash your changes before initializing the public repo."
}

# Add the public remote (fail if it already exists with a different URL)
$remotes = git remote
if ($remotes -contains $RemoteName) {
    $existingRemote = git remote get-url $RemoteName
    if ($LASTEXITCODE -ne 0) {
        throw "Could not read URL for remote '$RemoteName'."
    }
    if ($existingRemote -ne $PublicRepoUrl) {
        throw "Remote '$RemoteName' already exists and points to '$existingRemote'."
    }
    Write-Host "Remote '$RemoteName' is already configured." -ForegroundColor Yellow
} else {
    git remote add $RemoteName $PublicRepoUrl
    if ($LASTEXITCODE -ne 0) {
        throw "Could not add remote '$RemoteName'."
    }
}

Write-Host "`n--- Configured remotes ---" -ForegroundColor Cyan
git remote -v
if ($LASTEXITCODE -ne 0) {
    throw "Could not list configured remotes."
}

# Refuse to run against a public branch that has already been initialized.
$publicHeads = git ls-remote --heads $RemoteName $Branch
if ($LASTEXITCODE -ne 0) {
    throw "Could not query remote '$RemoteName/$Branch'."
}
if ($publicHeads) {
    throw "Remote '$RemoteName/$Branch' already exists. Use the public release script instead."
}

# Sync local main with origin
Invoke-Git -Arguments @("switch", $Branch)
Invoke-Git -Arguments @("pull", "--ff-only", "origin", $Branch)

# Create a clean, disconnected orphan branch in a temporary worktree so ignored
# files in the user's working tree are never removed during branch switches.
$tempBranch = "public-release"
git show-ref --verify --quiet "refs/heads/$tempBranch"
if ($LASTEXITCODE -eq 0) {
    throw "Temporary branch '$tempBranch' already exists. Remove it before initializing the public repo."
}
$tempWorktree = Join-Path ([System.IO.Path]::GetTempPath()) ("git-public-init-" + [guid]::NewGuid().ToString("N"))
if (Test-Path $tempWorktree) {
    throw "Temporary worktree path '$tempWorktree' already exists."
}
$worktreeCreated = $false

try {
    Invoke-Git -Arguments @("worktree", "add", "--detach", $tempWorktree, $Branch)
    $worktreeCreated = $true

    Push-Location $tempWorktree
    try {
        Invoke-Git -Arguments @("switch", "--orphan", $tempBranch)
        Invoke-Git -Arguments @("checkout", $Branch, "--", ".")
        Invoke-Git -Arguments @("add", "-A")
        Invoke-Git -Arguments @("commit", "-m", "Release $Version")

        # Push to the public repository's main branch
        Invoke-Git -Arguments @("push", $RemoteName, "${tempBranch}:${Branch}")

        Write-Host "`nSuccessfully initialized '$RemoteName/$Branch' with Release $Version" -ForegroundColor Green
    } finally {
        Pop-Location
    }
}
finally {
    # The temporary worktree is isolated, so force-removing it cannot discard
    # files from the user's working tree.
    $savedErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = "Continue"
        if ($worktreeCreated) {
            git worktree remove --force $tempWorktree | Out-Null
            $removeExitCode = $LASTEXITCODE

            if ($removeExitCode -ne 0) {
                Write-Warning "Could not remove temporary worktree '$tempWorktree' (git exit code $removeExitCode); temporary branch cleanup was skipped."
            } else {
                git show-ref --verify --quiet "refs/heads/$tempBranch"
                $branchCheckExitCode = $LASTEXITCODE
                if ($branchCheckExitCode -eq 0) {
                    git branch -D $tempBranch | Out-Null
                    if ($LASTEXITCODE -ne 0) {
                        Write-Warning "Could not delete temporary branch '$tempBranch'."
                    }
                } elseif ($branchCheckExitCode -ne 1) {
                    Write-Warning "Could not check whether temporary branch '$tempBranch' exists (git exit code $branchCheckExitCode)."
                }
            }
        } else {
            Write-Warning "Temporary worktree was not created; temporary branch cleanup was skipped."
        }
    } finally {
        $ErrorActionPreference = $savedErrorActionPreference
    }
}
