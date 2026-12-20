# QR Table Ordering

Web ordering and restaurant management app built with ASP.NET MVC 5, .NET Framework 4.5, SQL Server, and SignalR 2.

## Prerequisites

- Windows with the **.NET Framework 4.5 Developer Pack** and IIS Express.
- Visual Studio Build Tools/MSBuild and NuGet 5 or newer. VS Code can be used as the editor; it does not include the legacy ASP.NET build tools.
- SQL Server Express (`.\SQLEXPRESS`) or change the connection string in `Web.config` to your SQL Server instance.
- VS Code extensions: C# (Microsoft) and C# Dev Kit.

## First run

1. Restore NuGet packages and build from a Visual Studio Developer PowerShell:

   ```powershell
   nuget restore .\QRTableOrdering.sln
   msbuild .\QRTableOrdering.sln /p:Configuration=Debug
   ```

2. Create the database and schema. Run `Database\Database.sql` in SSMS or:

   ```powershell
   sqlcmd -S .\SQLEXPRESS -i .\Database\Database.sql
   ```

3. Create the first administrator. The script prompts for credentials and stores a salted PBKDF2 hash:

   ```powershell
   .\Deployment\CreateSuperAdmin.ps1
   ```

4. Start the app with IIS Express on port 5000, matching `BaseUrl` in `Web.config`:

   ```powershell
   iisexpress /path:"$PWD" /port:5000
   ```

5. Visit `http://localhost:5000/Auth/Login`, sign in as the account created above, and configure roles, tables, menu items, and banners.

## MoMo sandbox

Set `MoMo:PartnerCode`, `MoMo:AccessKey`, and `MoMo:SecretKey` in `Web.config`. Set `MoMo:ReturnUrl` to `/Payment/MoMoReturn` and `MoMo:IpnUrl` to `/Payment/MoMoIpn`. The IPN URL must be HTTPS and reachable by MoMo; localhost alone cannot receive callbacks. Use your approved public HTTPS tunnel or deployed host for sandbox testing. Keep the secret key out of source control.

The server signs payment requests and verifies MoMo's HMAC-SHA256 callback before updating SQL. The browser return URL only displays the database status; it never marks an order paid. IPN responds with HTTP 204 after successful processing.

## Main flows

- Scan `/q/{random-token}`; QR tokens are generated with cryptographic randomness and stored as hashes. A Super Admin can revoke a QR by generating another one.
- The customer submits their name and phone before the menu. The server keeps the table session in ASP.NET Session and validates that it is still active when the order is created.
- The server reloads product prices, snapshots them into order items, and enforces the configured order limit.
- A verified MoMo payment changes payment state and order processing state separately, then sends an authorized SignalR event to admin clients.
- Admin status changes are checked on the server and recorded in order history and audit logs. Refund requests remain `RefundPending` until a staff member completes the refund with MoMo and records its transaction reference.
- Image uploads are limited by size and dimensions, accept raster PNG/JPEG only, and are re-encoded to PNG with a random filename. Article body text is stored as plain text and HTML-encoded when rendered.

## Settings and deployment

Business settings (store name, maximum order value, phone rule, ordering pause, and HTTPS redirect) are stored in `SystemSettings` and refresh on application workers within one minute. Set HTTPS at the host before enabling the HTTPS setting. For production, use an encrypted connection string or protected configuration, set `RequireHttps` to true, configure secure cookies, replace sandbox MoMo credentials, and set the public callback URLs.

Bootstrap, jQuery, SignalR's browser client, and Chart.js are loaded from public CDNs. The notification tone is the local `Content\audio\new-order.wav`; staff must click **Bật âm báo** once because browsers block autoplay before user interaction.

### Current verification constraint

The source environment used to prepare this project has no .NET SDK, MSBuild, or NuGet executable installed. Restore/build must be run on a Windows machine with the prerequisites above.
