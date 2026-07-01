# How to Create an Admin User

## Overview
Admin users cannot be created through the application's user interface. This is by design, as role and permission management is handled on the developer side. Admin users must be created directly in the database.

## Method: Direct Database Insert

Admin users must be created by executing a SQL statement directly in the MySQL database.

### Steps:

1. **Connect to your MySQL database** using a database management tool (MySQL Workbench, phpMyAdmin, command line, etc.)

2. **Execute the following SQL statement**, replacing the placeholders with actual values:

```sql
INSERT INTO UserList (
    UserName, 
    Password, 
    FirstName, 
    LastName, 
    MiddleName, 
    Address, 
    ContactNo, 
    Gender, 
    role_id
) VALUES (
    'admin_username',           -- Replace with desired username
    '$2a$11$...',              -- Replace with BCrypt hashed password (see below)
    'First',                    -- Replace with first name
    'Last',                     -- Replace with last name
    'Middle',                   -- Replace with middle name (can be empty)
    'Address',                  -- Replace with address
    '09123456789',             -- Replace with contact number
    'Male',                     -- Replace with Gender: 'Male', 'Female', or 'Others'
    1                           -- role_id = 1 is Admin (DO NOT CHANGE)
);
```

### Password Hashing

The password must be hashed using BCrypt. You have two options:

#### Option 1: Use the Application (Temporary User Method)
1. Create a temporary user with Cashier/Sales or Warehouse Manager role through the UI
2. Note the password you used
3. Query the database to get the hashed password:
   ```sql
   SELECT Password FROM UserList WHERE UserName = 'temporary_username';
   ```
4. Copy the hashed password and use it in the INSERT statement above
5. Delete the temporary user

#### Option 2: Use BCrypt Online Tool or Code
- Use an online BCrypt hash generator (ensure it uses the same cost factor)
- Or use C# code to generate the hash:
  ```csharp
  string hashedPassword = BCrypt.Net.BCrypt.HashPassword("your_password");
  ```

### Complete Example

```sql
INSERT INTO UserList (
    UserName, 
    Password, 
    FirstName, 
    LastName, 
    MiddleName, 
    Address, 
    ContactNo, 
    Gender, 
    role_id
) VALUES (
    'admin',
    '$2a$11$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy',  -- Password: "admin123"
    'System',
    'Administrator',
    '',
    '123 Admin Street',
    '09123456789',
    'Male',
    1
);
```

## Important Notes

1. **role_id = 1** is reserved for Admin role. Do not use any other value.
2. **Password must be BCrypt hashed** - plain text passwords will not work.
3. **Username must be unique** - check if username exists before inserting:
   ```sql
   SELECT COUNT(*) FROM UserList WHERE UserName = 'desired_username';
   ```
4. **Only developers or database administrators** should create admin users.
5. **Admin users have full access** to all system features and can manage other users.

## Verification

After creating the admin user, verify it was created correctly:

```sql
SELECT 
    u.UserName, 
    u.FirstName, 
    u.LastName, 
    r.name AS RoleName 
FROM UserList u 
LEFT JOIN roles r ON u.role_id = r.id 
WHERE u.role_id = 1;
```

Then test login using the Admin login page in the application.

## Security Reminder

- Keep admin credentials secure
- Limit the number of admin users
- Regularly audit admin user accounts
- Use strong passwords for admin accounts

