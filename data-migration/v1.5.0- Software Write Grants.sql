-- Grants for the website's write login on the Software's database (issue #295).
-- The product owner runs this as an administrator on every copy of the database, before the code deploys.
-- Replace <write-user>, <password> and <ssn-column>. Keep the real names out of the repository.

IF DATABASE_PRINCIPAL_ID(N'<write-user>') IS NULL  -- NOSONAR
    CREATE USER [<write-user>] WITH PASSWORD = N'<password>';  -- or: FOR LOGIN [<write-login>]
GO

GRANT SELECT ON dbo.Bowlers (Id, MailingAddress_Street, MailingAddress_City, MailingAddress_State,
    MailingAddress_Zip, MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified, Deceased)
    TO [<write-user>];

GRANT UPDATE ON dbo.Bowlers (MailingAddress_Street, MailingAddress_City, MailingAddress_State,
    MailingAddress_Zip, MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified)
    TO [<write-user>];
GO

-- Checks. Expect only the column grants above (and CONNECT), no DENY and no role.
SELECT permission_name, state_desc, OBJECT_NAME(major_id) AS object_name, COL_NAME(major_id, minor_id) AS column_name
FROM sys.database_permissions
WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID(N'<write-user>');

SELECT USER_NAME(role_principal_id) AS role_name
FROM sys.database_role_members
WHERE member_principal_id = DATABASE_PRINCIPAL_ID(N'<write-user>');

EXECUTE AS USER = N'<write-user>';
SELECT
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'UPDATE', N'MailingAddress_Street', N'COLUMN') AS update_street,  -- 1 NOSONAR
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'SELECT', N'<ssn-column>', N'COLUMN') AS read_ssn,                -- 0
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'UPDATE', N'LastName', N'COLUMN') AS update_name,                 -- 0
    HAS_PERMS_BY_NAME(N'dbo.Bowlers', N'OBJECT', N'UPDATE', N'Deceased', N'COLUMN') AS update_deceased;             -- 0
REVERT;
