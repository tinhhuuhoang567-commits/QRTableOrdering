# Deployment checklist

1. Build the web application and deploy the project output to IIS with ASP.NET 4.5 enabled.
2. Run `Database\Database.sql` against the target SQL Server database.
3. Set the `QRTableOrderingConnection` connection string for the target database.
4. Create the first Super Admin with `CreateSuperAdmin.ps1`, then remove or restrict that script on the production host.
5. Set MoMo production credentials and public HTTPS `ReturnUrl`/`IpnUrl`; never use localhost callback URLs in a deployed environment.
6. Configure TLS, set the system `RequireHttps` setting, and ensure the app pool can write only to the image upload directory.
7. Replace the CDN dependencies with locally hosted assets if the deployment environment has no outbound internet access.
8. Back up SQL Server. SignalR messages are transient; the database remains the source of truth and clients reload recent orders after reconnect.
