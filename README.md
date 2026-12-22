# 📚 Lending Library

🇬🇷 **[Ελληνική έκδοση](README.el.md)**

A library lending system built with **ASP.NET Core Razor Pages**. Members register, browse the catalogue and
request books. An administrator approves accounts and requests, hands books out and takes them back, and manages
the catalogue and its copies.

> A learning project, built step by step with the goal of understanding every part: data design,
> business rules in services, security and data consistency.

![Home page](docs/screenshots/home.png)

---

## Features

### Bilingual interface
The whole application is available in **English (default) and Greek**. A language switcher in the menu changes the
language and remembers the choice in a cookie. Dates are shown in a configurable time zone (default `Europe/London`).

### Home page
Adapts to whoever is looking at it:
- **Everyone:** search straight from the home page, genres as quick filters, **new arrivals** and **popular** books (most loans), plus the number of titles and available copies
- **Visitors:** a three-step "How it works", built from the library's real rules in the settings
- **Members:** "Your library", with the books they currently have, pending requests, the next return date and any overdue books
- **Accounts without a profile, or awaiting approval:** a clear message about the next step
- Administrators go straight to the administration area

### For visitors
- Catalogue with **search** (title or author, case- and accent-insensitive), **genre filter** and **paging**
- Book details with cover image and available copies

### For members
- Register, log in and log out (ASP.NET Core Identity, lockout after 5 wrong passwords)
- **Member profile** with required full name, address and phone number
- **Request a loan** in one click, and cancel it while it is still pending
- "My loans": current loans with due dates and an overdue marker, plus the full history
- "Borrow again" and a "You have borrowed this before" badge for books borrowed in the past

### For administrators
A separate area with **Books · Members · Loans** tabs and a summary on its home page.
- **Members:** approve, reject, deactivate and reactivate accounts. Approval requires a complete profile, and the system records **who** reviewed the account and **when**.
- **Requests:** approve (a copy is reserved automatically) or reject with a required reason that the member can see
- **Loans:** active and overdue loans (with days late and the member's phone number), and recording returns
- **Books:** add and edit, **fill in details from an ISBN** through [Open Library](https://openlibrary.org/developers/api), add an optional **Greek translation** of the title, author and description, withdraw and restore
- **Copies:** add copies, mark them lost or found, see who has each copy and how many times it has been loaned

---

## Lending rules

| Rule | Enforced in |
|---|---|
| Borrowing needs an **approved** account and a **complete** profile | `LoanService` |
| At most **3** open loans or requests per member | `LoanService` (setting `MaxActiveLoans`) |
| Loan period of **14 days** | `LoanService` (setting `LoanDays`) |
| No new loan while a book is **overdue** | `LoanService` |
| No second request for the **same** book | `LoanService` |
| Administrators **cannot** borrow | `MemberOnly` policy and `LoanService` |
| A copy is never given to two members, even with simultaneous approvals | Optimistic concurrency (`IsConcurrencyToken`) |
| A book with copies on loan cannot be withdrawn | `BookService` |

The limits are configured in `appsettings.json`:

```json
"Library": {
  "LoanDays": 14,
  "MaxActiveLoans": 3,
  "TimeZone": "Europe/London"
}
```

---

## Tech stack

- **.NET 10**, ASP.NET Core **Razor Pages**
- **Entity Framework Core 9** with **Pomelo** for **MySQL 8**
- **ASP.NET Core Identity** (users, `Admin` / `User` roles, policies)
- **Localization** (`IStringLocalizer`, a single shared `.resx` file, a language cookie, a configurable time zone)
- **Bootstrap 5** and jQuery Validation
- **Open Library Books API** through a typed `HttpClient` (`IHttpClientFactory`)

### Project structure

```
LendingLibrary/
├── Data/          DbContext, roles and policies, seeders
├── Enums/         Genres and statuses of copies, loans and accounts
├── Helpers/       Enum display names (translated), status colours, dates in the library's time zone
├── Migrations/    EF Core migrations
├── Models/        Book, BookCopy, Member, Loan, ApplicationUser
├── Pages/
│   ├── Account/   Register, log in, log out
│   ├── Admin/     Administration area (its own layout with tabs)
│   ├── Books/     Public catalogue
│   └── Index      Home page, different for visitors and members
├── Resources/     SharedResource.el.resx: the Greek translations (the key is the English text)
└── Services/      The business rules: LoanService, BookService, MemberApprovalService and others
```

Pages contain **no** business rules. They call the services, which return a `ServiceResult` (success or an error message).

### How the translation works
- The key of every string is its **English text**, so views read naturally: `@L["My loans"]`.
- English is the default and needs no resource file. `Resources/SharedResource.el.resx` holds the Greek.
- Validation messages, `[Display]` names, enum names and Identity errors go through the same `.resx`.
- **Book content** (title, author, description) is translated through a `BookTranslations` table: the `Books` table holds the default English text and each translation is a row per language. When a translation is missing, the English text is shown.
- System notes stored in the database (for example when a book is withdrawn) are saved as the English key and **translated when displayed**, so each reader sees them in their own language.

---

## Getting started

### Prerequisites
- **Visual Studio 2022 or newer** with the *ASP.NET and web development* workload (.NET 10 SDK)
- **MySQL Server 8.x**, running

### Steps

1. **Get the project:** in Visual Studio, *Clone a repository* with this repository's URL.

2. **(Optional) Create a MySQL user for the app.** In MySQL Workbench, as `root`:
   ```sql
   CREATE USER 'library_app'@'localhost' IDENTIFIED BY 'YourPasswordHere';
   GRANT ALL PRIVILEGES ON lending_library.* TO 'library_app'@'localhost';
   ```

3. **User Secrets:** right-click the project → *Manage User Secrets*:
   ```json
   {
     "ConnectionStrings": {
       "LibraryDb": "server=localhost;port=3306;database=lending_library;user=library_app;password=YourPasswordHere"
     },
     "AdminSeed": {
       "Email": "admin@library.local",
       "Password": "Admin123"
     }
   }
   ```
   User Secrets are stored **outside** the project folder and never reach git.

4. **MySQL version:** in `Program.cs`, the line `new MySqlServerVersion(new Version(8, 0, 46))` must match
   your own MySQL version. Find it with `SELECT VERSION();`.

5. **Press F5.** In Development the application:
   - creates the database and applies the migrations (`MigrateAsync`),
   - creates the roles and the administrator from the User Secrets,
   - fills in demo data: 20 books (English and Greek), 37 copies, 6 users and 5 loans.

> **Windows 11 and Smart App Control:** if Windows blocks `LendingLibrary.exe`, the project already has
> `<UseAppHost>false</UseAppHost>`, so the app starts through `dotnet.exe` instead.

---

## Demo accounts

The demo books are available in both languages. Created automatically in **Development** only. The password for all members is **`user123`**.

| Email | Scenario |
|---|---|
| *(from the User Secrets)* | **Administrator** |
| `emily@library.local` | Approved member with **one overdue loan** (cannot borrow more until it is returned) |
| `james@library.local` | Approved member with a pending request and an old, returned loan |
| `maria@library.local` | Approved member (Greek details) with one regular loan |
| `sophie@library.local` | Account **awaiting approval** (can browse, cannot borrow) |
| `daniel@library.local` | **Rejected** account (cannot log in) |
| `nikos@library.local` | Approved account **without a member profile** (is sent to complete it) |

The **English** demo books have real ISBNs, so you can try *Fill in from ISBN* and see Open Library covers.
The Greek ones have made-up ISBNs. To see the lookup fill in a book that is **not** already in the library, try `9780140328721`.

**Resetting the demo data:** the seeder only runs on an empty database. To start again, in MySQL Workbench as `root`:
```sql
DROP DATABASE lending_library;
CREATE DATABASE lending_library CHARACTER SET utf8mb4;
```
then run the app again (the `library_app` privileges are kept).

---

## Screenshots

### Home page (member)
![Member home page](docs/screenshots/home-member.png)

### Catalogue
![Catalogue](docs/screenshots/catalog.png)

### Book details
![Book details](docs/screenshots/details.png)

### Book copies
![Book copies](docs/screenshots/admin-copies.png)

### My loans
![My loans](docs/screenshots/my-loans.png)

### Administration: loan requests
![Administration: Loans - Requests](docs/screenshots/admin-requests.png)

### Administration: active loans
![Administration: Loans - Active](docs/screenshots/admin-current-loans.png)

### Administration: members awaiting approval
![Administration: Members - Awaiting approval](docs/screenshots/admin-pending-members.png)

### Administration: approved members
![Administration: Members - Approved](docs/screenshots/admin-approved-members.png)

### Administration: rejected members
![Administration: Members - Rejected](docs/screenshots/admin-declined-members.png)

### Administration: new book from an ISBN
![Administration: book from an ISBN](docs/screenshots/admin-isbn.png)

---

## Ideas for the future

- A "member lost the book" flow
- Email confirmation
- A waiting list when no copy is available
- Loan extensions
- Hosting with a permanent link
