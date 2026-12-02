<#
.SYNOPSIS
    Builds the Development (Debug) and Release Windows players into R:\MindAttic\Apps\Unity.Rea.Ricochet\{Debug,Release}.
.DESCRIPTION
    The run menu's Redeploy (..\run.ps1 -Redeploy, deploy-lib.ps1's Publish-Unity; Unity batch mode, so the Editor
    must be closed). Tools/play.ps1 launches the Debug player. Each config's Unity log is unity-build.log in its
    deploy folder. (Hosting a dedicated server is mp-host's job, not this script's.)
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $root 'run.ps1') -Redeploy
exit $LASTEXITCODE
