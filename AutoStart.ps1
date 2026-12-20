$ErrorActionPreference = "SilentlyContinue"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$projectDir = "D:\BHD\QRTableOrdering"
$configFile = "$projectDir\TunnelConfig.json"
$webConfigPath = "$projectDir\Web.config"
$connStr = "Data Source=.\SQLEXPRESS;Initial Catalog=QRTableOrderingDB;Integrated Security=True"

function Load-TunnelConfig {
    if (Test-Path $configFile) {
        return Get-Content $configFile -Raw | ConvertFrom-Json
    }
    return [PSCustomObject]@{
        Provider = "Cloudflare"
        AdminPort = 8080
        QrPort = 8081
        CustomAdminDomain = "https://admin.bhdstar-order.vn"
        CustomQrDomain = "https://qr.bhdstar-order.vn"
        NgrokExePath = "ngrok.exe"
    }
}

function Save-TunnelConfig($cfgObj) {
    $json = $cfgObj | ConvertTo-Json -Depth 3
    $utf8 = New-Object System.Text.UTF8Encoding($true)
    [System.IO.File]::WriteAllText($configFile, $json, $utf8)
}

function Stop-AllServices {
    Write-Host "`n[*] Dang tat toan bo tien trinh IIS Express va Tunnel..." -ForegroundColor Yellow
    Stop-Process -Name "cloudflared" -Force -ErrorAction SilentlyContinue
    Stop-Process -Name "ngrok" -Force -ErrorAction SilentlyContinue
    Stop-Process -Name "iisexpress" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
}

function Update-SystemUrls([string]$adminUrl, [string]$qrUrl) {
    $adminUrl = $adminUrl.TrimEnd('/')
    $qrUrl = $qrUrl.TrimEnd('/')

    # 1. Cập nhật Web.config
    [xml]$cfg = Get-Content $webConfigPath
    foreach ($pair in @(
        @{ Key = "BaseUrl"; Val = $adminUrl },
        @{ Key = "PublicBaseUrl"; Val = $adminUrl },
        @{ Key = "QrPublicBaseUrl"; Val = $qrUrl }
    )) {
        $node = $cfg.SelectSingleNode("//appSettings/add[@key='$($pair.Key)']")
        if ($node) {
            $node.value = $pair.Val
        } else {
            $newNode = $cfg.CreateElement("add")
            $newNode.SetAttribute("key", $pair.Key)
            $newNode.SetAttribute("value", $pair.Val)
            $cfg.configuration.appSettings.AppendChild($newNode) | Out-Null
        }
    }
    $cfg.Save($webConfigPath)

    # 2. Cập nhật bảng SystemSettings trong SQL Server
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = @"
    IF EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = 'PublicBaseUrl')
        UPDATE dbo.SystemSettings SET SettingValue = @AdminUrl, UpdatedAt = GETUTCDATE() WHERE SettingKey = 'PublicBaseUrl';
    ELSE
        INSERT INTO dbo.SystemSettings (SettingKey, SettingValue) VALUES ('PublicBaseUrl', @AdminUrl);

    IF EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = 'BaseUrl')
        UPDATE dbo.SystemSettings SET SettingValue = @AdminUrl, UpdatedAt = GETUTCDATE() WHERE SettingKey = 'BaseUrl';
    ELSE
        INSERT INTO dbo.SystemSettings (SettingKey, SettingValue) VALUES ('BaseUrl', @AdminUrl);

    IF EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = 'QrPublicBaseUrl')
        UPDATE dbo.SystemSettings SET SettingValue = @QrUrl, UpdatedAt = GETUTCDATE() WHERE SettingKey = 'QrPublicBaseUrl';
    ELSE
        INSERT INTO dbo.SystemSettings (SettingKey, SettingValue) VALUES ('QrPublicBaseUrl', @QrUrl);
"@
    [void]$cmd.Parameters.Add("@AdminUrl", [System.Data.SqlDbType]::NVarChar, 500)
    [void]$cmd.Parameters.Add("@QrUrl", [System.Data.SqlDbType]::NVarChar, 500)
    $cmd.Parameters["@AdminUrl"].Value = $adminUrl
    $cmd.Parameters["@QrUrl"].Value = $qrUrl
    [void]$cmd.ExecuteNonQuery()
    $conn.Close()

    # Làm mới cache cấu hình ngay lập tức
    (Get-Item $webConfigPath).LastWriteTime = Get-Date
}

function Get-SampleSeatQrUrl([string]$qrBaseUrl) {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT TOP 1 TableName, QrToken FROM dbo.DiningTables WHERE IsActive = 1 AND QrToken IS NOT NULL AND QrToken <> '' ORDER BY AreaName, TableID"
    $r = $cmd.ExecuteReader()
    $res = $null
    if ($r.Read()) {
        $token = [System.Uri]::EscapeDataString($r["QrToken"].ToString())
        $res = @{
            Name = $r["TableName"].ToString()
            Url  = "$($qrBaseUrl.TrimEnd('/'))/q/$token"
        }
    }
    $r.Close()
    $conn.Close()
    return $res
}

function Start-DualEnvironment {
    Clear-Host
    $tCfg = Load-TunnelConfig
    $adminPort = [int]$tCfg.AdminPort
    $qrPort = [int]$tCfg.QrPort
    $provider = $tCfg.Provider

    Write-Host "======================================================================" -ForegroundColor Cyan
    Write-Host "   TRUNG TAM KHOI DONG NHANH BHD STAR (2 TEN MIEN DOC LAP)            " -ForegroundColor Cyan
    Write-Host "   Che do Host hien tai: [$provider] (Cong $adminPort & $qrPort)      " -ForegroundColor Yellow
    Write-Host "======================================================================" -ForegroundColor Cyan

    Stop-AllServices

    # Bước 1: Khởi chạy 2 cổng IIS Express (8080 cho Web Chính Admin & 8081 cho Web Phụ QR Khách)
    Write-Host "`n[1/3] Dang bat 2 may chu IIS Express (Cong $adminPort & Cong $qrPort)..." -ForegroundColor Yellow
    $iisExe = "C:\Program Files\IIS Express\iisexpress.exe"
    Start-Process -FilePath $iisExe -ArgumentList "/path:`"$projectDir`" /port:$adminPort /clr:v4.0" -WindowStyle Minimized
    Start-Process -FilePath $iisExe -ArgumentList "/path:`"$projectDir`" /port:$qrPort /clr:v4.0" -WindowStyle Minimized
    Start-Sleep -Seconds 2
    Write-Host " -> IIS Express da san sang tren localhost:$adminPort va localhost:$qrPort" -ForegroundColor Green

    $adminUrl = "http://localhost:$adminPort"
    $qrUrl = "http://localhost:$qrPort"

    # Bước 2: Khởi tạo 2 tên miền theo chế độ Host đã chọn
    if ($provider -eq "Cloudflare") {
        Write-Host "`n[2/3] Dang ket noi Cloudflare Tunnel cho ca 2 Ten mien (Goc & Phu)..." -ForegroundColor Yellow
        $adminLog = "$projectDir\cloudflared_admin.log"
        $qrLog = "$projectDir\cloudflared_qr.log"
        if (Test-Path $adminLog) { Remove-Item $adminLog -Force }
        if (Test-Path $qrLog) { Remove-Item $qrLog -Force }

        Start-Process -FilePath "$projectDir\cloudflared.exe" -ArgumentList "tunnel --url http://127.0.0.1:$adminPort --http-host-header `"localhost:$adminPort`" --logfile `"$adminLog`"" -WindowStyle Minimized
        Start-Process -FilePath "$projectDir\cloudflared.exe" -ArgumentList "tunnel --url http://127.0.0.1:$qrPort --http-host-header `"localhost:$qrPort`" --logfile `"$qrLog`"" -WindowStyle Minimized

        $foundAdmin = $null
        $foundQr = $null
        for ($i = 0; $i -lt 30; $i++) {
            Start-Sleep -Seconds 1
            if (-not $foundAdmin -and (Test-Path $adminLog)) {
                $m1 = Select-String -Path $adminLog -Pattern "https://[a-zA-Z0-9-]+\.trycloudflare\.com" | Select-Object -First 1
                if ($m1) { $foundAdmin = $m1.Matches[0].Value }
            }
            if (-not $foundQr -and (Test-Path $qrLog)) {
                $m2 = Select-String -Path $qrLog -Pattern "https://[a-zA-Z0-9-]+\.trycloudflare\.com" | Select-Object -First 1
                if ($m2) { $foundQr = $m2.Matches[0].Value }
            }
            if ($foundAdmin -and $foundQr) { break }
        }

        if ($foundAdmin) { $adminUrl = $foundAdmin }
        if ($foundQr) { $qrUrl = $foundQr }
    }
    elseif ($provider -eq "Custom") {
        Write-Host "`n[2/3] Dang ap dung 2 Ten mien Rieng / VPS / Reverse Proxy..." -ForegroundColor Yellow
        $adminUrl = $tCfg.CustomAdminDomain
        $qrUrl = $tCfg.CustomQrDomain
    }
    else {
        Write-Host "`n[2/3] Dang chay che do Localhost 2 cong doc lap..." -ForegroundColor Yellow
    }

    # Bước 3: Đồng bộ cả 2 tên miền vào Web.config & SQL Server
    Write-Host "[3/3] Dang dong bo 2 Ten mien vao Web.config & SQL Server..." -ForegroundColor Yellow
    Update-SystemUrls -adminUrl $adminUrl -qrUrl $qrUrl

    $sampleSeat = Get-SampleSeatQrUrl -qrBaseUrl $qrUrl
    $adminLoginLink = "$adminUrl/Auth/Login?admin=1"

    Set-Clipboard -Value $adminLoginLink
    Start-Process $adminLoginLink

    return @{
        Provider   = $provider
        AdminUrl   = $adminUrl
        AdminLogin = $adminLoginLink
        QrUrl      = $qrUrl
        SampleSeat = $sampleSeat
    }
}

$state = Start-DualEnvironment

while ($true) {
    Write-Host "`n======================================================================" -ForegroundColor Green
    Write-Host " HE THONG DANG HOAT DONG (CHE DO: $($state.Provider))" -ForegroundColor Green
    Write-Host "----------------------------------------------------------------------" -ForegroundColor DarkGray
    Write-Host " 1. TEN MIEN GOC (WEB CHINH / ADMIN): " -NoNewline
    Write-Host "$($state.AdminUrl)" -ForegroundColor Yellow
    Write-Host "    -> Link Dang nhap Admin (da copy): $($state.AdminLogin)" -ForegroundColor Gray
    Write-Host " 2. TEN MIEN PHU (QUET QR KHACH HANG): " -NoNewline
    Write-Host "$($state.QrUrl)" -ForegroundColor Cyan
    if ($state.SampleSeat) {
        Write-Host "    -> Link Test QR ($($state.SampleSeat.Name)): $($state.SampleSeat.Url)" -ForegroundColor Gray
    }
    Write-Host "======================================================================" -ForegroundColor Green
    Write-Host " PHIM DIEU KHIEN NHANH:" -ForegroundColor White
    Write-Host "  [1] Mo trang Dang nhap Admin (Ten mien Goc)"
    Write-Host "  [2] Mo thu Giao dien Khach quet QR (Ten mien Phu - $($state.SampleSeat.Name))"
    Write-Host "  [3] Chuyen doi phuong thuc Host (Cloudflare / Ten mien rieng / Localhost)"
    Write-Host "  [R] Khoi dong lai & Cap moi 2 ten mien"
    Write-Host "  [X] Tat toan bo IIS + Tunnel va Thoat"
    Write-Host "----------------------------------------------------------------------" -ForegroundColor DarkGray

    $choice = Read-Host "Nhap phim chuc nang (1/2/3/R/X)"
    switch ($choice.ToUpperInvariant()) {
        "1" {
            Set-Clipboard -Value $state.AdminLogin
            Start-Process $state.AdminLogin
        }
        "2" {
            $seat = Get-SampleSeatQrUrl -qrBaseUrl $state.QrUrl
            if ($seat) {
                Set-Clipboard -Value $seat.Url
                Start-Process $seat.Url
                Write-Host " -> Da mo trang dat mon cua [$($seat.Name)] tren Ten mien Phu!" -ForegroundColor Cyan
            }
        }
        "3" {
            $cfg = Load-TunnelConfig
            Write-Host "`nChon phuong thuc Host:" -ForegroundColor Cyan
            Write-Host "  [C] Cloudflare Tunnel (Tu dong cap 2 link https://....trycloudflare.com)"
            Write-Host "  [D] Ten mien rieng / VPS / Reverse Proxy (Nhap 2 ten mien co dinh)"
            Write-Host "  [L] Localhost (Test noi bo http://localhost:8080 & 8081)"
            $modeInput = (Read-Host "Chon (C/D/L)").ToUpperInvariant()
            if ($modeInput -eq "C") {
                $cfg.Provider = "Cloudflare"
            } elseif ($modeInput -eq "D") {
                $cfg.Provider = "Custom"
                $inAdmin = Read-Host "Nhap Ten mien Goc (Admin) [Hien tai: $($cfg.CustomAdminDomain)]"
                if ($inAdmin) { $cfg.CustomAdminDomain = $inAdmin.Trim() }
                $inQr = Read-Host "Nhap Ten mien Phu (QR Khach) [Hien tai: $($cfg.CustomQrDomain)]"
                if ($inQr) { $cfg.CustomQrDomain = $inQr.Trim() }
            } elseif ($modeInput -eq "L") {
                $cfg.Provider = "Localhost"
            }
            Save-TunnelConfig $cfg
            $state = Start-DualEnvironment
        }
        "R" {
            $state = Start-DualEnvironment
        }
        "X" {
            Stop-AllServices
            Write-Host "Da tat toan bo may chu. Tam biet!" -ForegroundColor Green
            Start-Sleep -Seconds 1
            exit
        }
    }
}