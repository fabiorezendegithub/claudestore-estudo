-- Drop all tables in the ClaudeStore database (PostgreSQL)
-- Equivalent to DROP DATABASE but works when connected to the target database

DROP TABLE IF EXISTS "IdentityRoleClaim" CASCADE;
DROP TABLE IF EXISTS "IdentityUserRole" CASCADE;
DROP TABLE IF EXISTS "IdentityUserLogin" CASCADE;
DROP TABLE IF EXISTS "IdentityUserToken" CASCADE;
DROP TABLE IF EXISTS "IdentityClaim" CASCADE;
DROP TABLE IF EXISTS "IdentityRole" CASCADE;
DROP TABLE IF EXISTS "Transaction" CASCADE;
DROP TABLE IF EXISTS "Category" CASCADE;
DROP TABLE IF EXISTS "IdentityUser" CASCADE;