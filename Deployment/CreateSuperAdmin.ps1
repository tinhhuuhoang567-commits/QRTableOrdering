param(
    [string]$ServerInstance = '.\SQLEXPRESS',
    [string]$Database = 'QRTableOrderingDB'
)

$ErrorActionPreference = 'Stop'
$userName = (Read-Host 'Super Admin username').Trim()
if ([string]::IsNullOrWhiteSpace($userName) -or $userName.Length -gt 80) {
    throw 'Username must contain 1 to 80 characters.'
}

$securePassword = Read-Host 'Super Admin password (at least 10 characters)' -AsSecureString
$passwordPtr = [IntPtr]::Zero
$plainPassword = $null
$derive = $null
$connection = $null
try {
    $passwordPtr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
    $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPtr)
    if ($plainPassword.Length -lt 10 -or $plainPassword.Length -gt 128) {
        throw 'Password must contain 10 to 128 characters.'
    }

    $salt = New-Object byte[] 16
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    $random.GetBytes($salt)
    $derive = [Security.Cryptography.Rfc2898DeriveBytes]::new($plainPassword, $salt, 100000)
    $hash = $derive.GetBytes(32)
    $passwordHash = 'PBKDF2-SHA1$100000$' + [Convert]::ToBase64String($salt) + '$' + [Convert]::ToBase64String($hash)

    $builder = [Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder.DataSource = $ServerInstance
    $builder.InitialCatalog = $Database
    $builder.IntegratedSecurity = $true
    $connection = [Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    $connection.Open()

    $command = $connection.CreateCommand()
    $command.CommandText = @'
IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserName=@UserName)
    THROW 50001, 'That username already exists.', 1;
DECLARE @RoleID int = (SELECT RoleID FROM dbo.Roles WHERE RoleName=N'Super Admin' AND IsActive=1);
IF @RoleID IS NULL THROW 50002, 'The Super Admin role is missing. Run Database.sql first.', 1;
INSERT dbo.Users(UserName,DisplayName,PasswordHash,RoleID,IsActive)
VALUES(@UserName,@DisplayName,@PasswordHash,@RoleID,1);
'@
    [void]$command.Parameters.Add('@UserName',[Data.SqlDbType]::NVarChar,80)
    [void]$command.Parameters.Add('@DisplayName',[Data.SqlDbType]::NVarChar,120)
    [void]$command.Parameters.Add('@PasswordHash',[Data.SqlDbType]::NVarChar,300)
    $command.Parameters['@UserName'].Value = $userName
    $command.Parameters['@DisplayName'].Value = $userName
    $command.Parameters['@PasswordHash'].Value = $passwordHash
    [void]$command.ExecuteNonQuery()
    Write-Host 'Super Admin account created.'
}
finally {
    if ($derive) { $derive.Dispose() }
    if ($connection) { $connection.Dispose() }
    if ($passwordPtr -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPtr) }
    $plainPassword = $null
    $passwordHash = $null
    $securePassword.Dispose()
}
