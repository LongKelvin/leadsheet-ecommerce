# pgAdmin Server Configuration Reference
# Use these values when manually setting up the server in pgAdmin

## pgAdmin Access
- URL: http://localhost:5050
- Email: admin@leadsheet.com
- Password: admin@123

## PostgreSQL Server Setup
**General Tab:**
- Name: LeadSheet Server

**Connection Tab:**
- Host name/address: leadsheet-db
- Port: 5432
- Maintenance database: postgres
- Username: postgres
- Password: admin@123

## Available Databases
After connecting, you'll see:
- **postgres** - Default PostgreSQL system database
- **UsersDB** - Created when UserService starts (for authentication, users)
- **FileStorageDB** - Created when FileStorageService starts (for file metadata)

## Quick Setup Steps
1. Open pgAdmin at http://localhost:5050
2. Login with the credentials above
3. Right-click "Servers" → "Create" → "Server"
4. Fill in the General and Connection details above
5. Click "Save" and you're connected!

## Database Usage
- **UserService** connects to `UsersDB` for user management and OpenIddict auth
- **FileStorageService** connects to `FileStorageDB` for file metadata
- Both services share the same PostgreSQL instance but use separate databases
