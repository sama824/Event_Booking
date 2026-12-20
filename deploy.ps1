$ErrorActionPreference = "Stop"

$Root = $PSScriptRoot
$LogDir = Join-Path $Root "logs"
New-Item -ItemType Directory -Path $LogDir -Force | Out-Null

$Timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$LogFile = Join-Path $LogDir "deploy-$Timestamp.log"

$Tag = "build-$Timestamp"
$BookingImage = "booking-service:$Tag"
$CapacityImage = "ticket-capacity-service:$Tag"

$ExitCode = 0

Start-Transcript -Path $LogFile

try {
    Set-Location $Root

    Write-Host "n===== STEP 1: BUILD PROJECTS =====" -ForegroundColor Cyan

    dotnet build .\BookingService\BookingService.csproj -c Release
    if ($LASTEXITCODE -ne 0) {
        throw "BookingService build failed."
    }

    dotnet build .\TicketCapacityService\TicketCapacityService.csproj -c Release
    if ($LASTEXITCODE -ne 0) {
        throw "TicketCapacityService build failed."
    }

    Write-Host "n===== STEP 2: BUILD DOCKER IMAGES =====" -ForegroundColor Cyan

    docker build -f .\BookingService\Dockerfile -t $BookingImage .
    if ($LASTEXITCODE -ne 0) {
        throw "Booking Docker image build failed."
    }

    docker build -f .\TicketCapacityService\Dockerfile -t $CapacityImage .
    if ($LASTEXITCODE -ne 0) {
        throw "TicketCapacity Docker image build failed."
    }

    Write-Host "n===== STEP 3: CONNECT TO KIND =====" -ForegroundColor Cyan

    kubectl config use-context kind-event-booking-cluster
    if ($LASTEXITCODE -ne 0) {
        throw "Could not select Kubernetes context."
    }

    kubectl get namespace scm-147
    if ($LASTEXITCODE -ne 0) {
        throw "Namespace scm-147 was not found."
    }

    Write-Host "n===== STEP 4: LOAD IMAGES INTO KIND =====" -ForegroundColor Cyan

    kind load docker-image $BookingImage --name event-booking-cluster
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to load Booking image into kind."
    }

    kind load docker-image $CapacityImage --name event-booking-cluster
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to load Capacity image into kind."
    }

    Write-Host "n===== STEP 5: UPDATE DEPLOYMENTS =====" -ForegroundColor Cyan

    kubectl set image deployment/booking-deployment booking=$BookingImage -n scm-147
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to update Booking deployment."
    }

    kubectl set image deployment/ticket-capacity-deployment ticket-capacity=$CapacityImage -n scm-147
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to update Capacity deployment."
    }

    Write-Host "n===== STEP 6: WAIT FOR ROLLOUT =====" -ForegroundColor Cyan

    kubectl rollout status deployment/booking-deployment -n scm-147 --timeout=180s
    if ($LASTEXITCODE -ne 0) {
        throw "Booking deployment rollout failed."
    }

    kubectl rollout status deployment/ticket-capacity-deployment -n scm-147 --timeout=180s
    if ($LASTEXITCODE -ne 0) {
        throw "Capacity deployment rollout failed."
    }

    Write-Host "n===== FINAL STATUS =====" -ForegroundColor Green

    kubectl get pods -n scm-147
    kubectl get services -n scm-147

    Write-Host "nDEPLOYMENT COMPLETED SUCCESSFULLY!" -ForegroundColor Green
}
catch {
    Write-Host "`nDEPLOYMENT FAILED: $_" -ForegroundColor Red
    $ExitCode = 1
}
finally {
    Stop-Transcript
}

exit $ExitCode