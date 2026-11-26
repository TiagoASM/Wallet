-- Runs on every container start (connected as SYSDBA to the CDB root), so every statement must be idempotent.
-- The Oracle Free image ships a pre-built database, so "run once on creation" setup scripts never execute.

-- Local dev only: Aspire's health check keeps logging in while the database is still opening (ORA-01033),
-- and Oracle counts those as failed logins until SYSTEM gets locked (ORA-28000).
ALTER PROFILE DEFAULT LIMIT FAILED_LOGIN_ATTEMPTS UNLIMITED;
ALTER USER SYSTEM ACCOUNT UNLOCK;

ALTER SESSION SET CONTAINER = FREEPDB1;
ALTER PROFILE DEFAULT LIMIT FAILED_LOGIN_ATTEMPTS UNLIMITED;

-- Schema-only accounts: nobody can log in as them, so no passwords live in this file.
-- Services connect with the application user and select their schema via HasDefaultSchema.
CREATE USER IF NOT EXISTS LEDGER NO AUTHENTICATION DEFAULT TABLESPACE USERS QUOTA UNLIMITED ON USERS;
CREATE USER IF NOT EXISTS PAYMENTS NO AUTHENTICATION DEFAULT TABLESPACE USERS QUOTA UNLIMITED ON USERS;
CREATE USER IF NOT EXISTS CARDS NO AUTHENTICATION DEFAULT TABLESPACE USERS QUOTA UNLIMITED ON USERS;
CREATE USER IF NOT EXISTS FRAUD NO AUTHENTICATION DEFAULT TABLESPACE USERS QUOTA UNLIMITED ON USERS;
