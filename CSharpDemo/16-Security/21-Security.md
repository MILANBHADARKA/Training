# Security in .NET (Cryptography & Best Practices)

As a backend developer building `TrainingTracker`, security is your responsibility. If the database is hacked, the data must be unreadable. 

There are two primary concepts in Cryptography: **Hashing** and **Encryption**.

---

## 1. Hashing (One-Way)
Hashing is a **one-way** mathematical algorithm. You put text in, and you get a random-looking string of characters out. **It is mathematically impossible to reverse a hash.**

### When do we use Hashing?
**Passwords.** You should *never* store a user's password as plain text in your database. 
If Milan signs up with the password `"MySecret123"`, you hash it into `"A7F9E8B2..."` and save that in MySQL. 
When Milan logs in tomorrow, you hash whatever he types into the login box, and check if it matches `"A7F9E8B2..."`.

*Note: In modern .NET, we use `Rfc2898DeriveBytes` (PBKDF2) or third-party libraries like BCrypt for passwords because they are slow by design, making them resistant to brute-force attacks. Standard `SHA256` is fast and used for file integrity.*

---

## 2. Encryption (Two-Way)
Encryption is a **two-way** street. You use a "Secret Key" to scramble the data (Encrypt), and you use that exact same Secret Key to unscramble it back to readable text (Decrypt).

### When do we use Encryption?
**Sensitive Data.** If you are storing API Keys, Social Security Numbers, or Credit Cards in your database, you must encrypt them. If the database is stolen, the hackers cannot read the data unless they also steal your C# Web Server where the Secret Key is securely stored!

*In .NET, the standard algorithm for this is `AES` (Advanced Encryption Standard).*

---

## 3. Secure Coding Best Practices

### A. Prevent SQL Injection
Never ever concatenate strings into a database query.
**BAD:** `string query = "SELECT * FROM Users WHERE Name = '" + userInput + "'";` (A hacker can type `' OR 1=1; DROP TABLE Users;` and destroy your database!)
**GOOD:** Use Parameterized Queries (ADO.NET) or an ORM like **ORMLite** which protects against this automatically!

### B. Never Hardcode Secrets
**BAD:** Putting `string dbPassword = "SuperSecretDbPassword";` directly in your `Program.cs` file. If you upload your code to GitHub, the world has your password.
**GOOD:** Store connection strings and API keys in `appsettings.json` or Windows Environment Variables, and tell git to ignore those files.
