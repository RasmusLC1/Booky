# Booky

An online bookstore I built to learn how a real shop fits together: accounts, payments, emails, downloads, an admin area and an internal tool for staff. It started as a Next.js app with a Node/Prisma backend. I have since moved the backend to a custom **ASP.NET Core Web API** and added a **Blazor** warehouse app for employees.

**Live demo:** [booky-mu.vercel.app](https://booky-mu.vercel.app) *(currently down: the frontend is on Vercel, but the API still needs a public host)*

This is a portfolio project, not a real shop. Payments run in Stripe test mode, and the "DEMO Add Order" button adds a book to your account without paying.

## How it's put together

```
Customer → Next.js shop      ── service key ──┐
                                              ├→ ASP.NET Core API → SQLite
Employee → Blazor warehouse  ── JWT ──────────┘
```

- **Booky.Api** owns the data and business rules: orders, users, employees, products, reviews, password resets and downloads.
- **Booky.Frontend** is the customer shop and the `/admin` area. It handles login sessions with NextAuth, then calls the API from the server with a shared service key and the user's email. The API is not meant to be reachable from the public internet.
- **Booky.Warehouse** is the staff app. Employees log in through the API and get a JWT containing their role, which decides what they can do.
- **Booky.Contracts** holds the request and response types shared by the API and the warehouse app.

## Tech stack

| Area | What I used |
|---|---|
| Backend | C#, .NET 11, ASP.NET Core Web API, Entity Framework Core, SQLite |
| Shop frontend | TypeScript, React 18, Next.js 15, Tailwind CSS |
| Warehouse app | Blazor (interactive server) |
| Auth | NextAuth (credentials, Google, GitHub), JWT for employees, bcrypt password hashing |
| Payments and email | Stripe (test mode), Resend |
| File storage | EdgeStore |
| Validation | Zod |
| Tests | xUnit |

## What it does

**Shop**

- **Accounts:** register, log in with email, Google or GitHub, and view your orders.
- **Payments:** Stripe checkout, with a webhook that records the order in the API.
- **Downloads:** the API issues download links that expire after 24 hours and streams the file, so the storage URL is not shown to the browser.
- **Password reset:** emailed links that expire after 10 minutes.
- **Order history emails:** customers can have their orders and fresh download links sent to their inbox.
- **Ratings:** star ratings are shown per product. Submitting reviews has not been moved to the new backend yet.
- **Admin area:** a sales dashboard, plus products, users and orders.

**Warehouse**

- **Products:** search by name, edit and create.
- **Employees:** Admin and HR can create accounts.
- **Password resets:** Admin and IT can issue a temporary password, which the employee must change at the next login.

## Running it locally

### Prerequisites

| Tool | Check with | Notes |
|---|---|---|
| .NET SDK 11 | `dotnet --version` | |
| Node.js 20 or newer | `node -v` | |
| EF Core CLI | `dotnet ef --version` | Install with `dotnet tool install --global dotnet-ef` |
| Stripe CLI | `stripe --version` | `npm run dev` uses it to forward webhooks. Run `stripe login` once. |

The shop also needs free accounts for Stripe (test mode), Resend and EdgeStore. Google and GitHub login are optional.

### 1. Start the API

```sh
cd Booky.Api
dotnet user-secrets set "InternalApiKey" "pick-a-long-random-string"
dotnet user-secrets set "Jwt:Key" "another-random-string-of-at-least-32-characters"
dotnet ef database update
dotnet run
```

- `InternalApiKey` is the service key the shop must send with every request.
- `Jwt:Key` signs employee logins. The API won't start without it.
- `dotnet ef database update` applies the migrations to `booky.db` in the `Booky.Api` folder.
- If that command reports `PendingModelChangesWarning`, a migration is missing (see [Known issues](#known-issues)). Run `dotnet ef migrations add AddMustChangePassword`, then update again.

The API runs at http://localhost:5042. To check it:

```sh
curl -i http://localhost:5042/api/products/newest
# 401: no service key

curl -i -H "X-Internal-Key: pick-a-long-random-string" http://localhost:5042/api/products/newest
# 200
```

In Windows PowerShell, use `curl.exe` instead of `curl`.

### 2. Start the shop

Create `Booky.Frontend/.env.local`:

```
# API (the key must match InternalApiKey)
API_URL=http://localhost:5042
INTERNAL_API_KEY=pick-a-long-random-string

# Public address of the shop, used in emails and the Stripe redirect
NEXT_PUBLIC_SERVER_URL=http://localhost:3000

# Login sessions
NEXTAUTH_URL=http://localhost:3000
NEXTAUTH_SECRET=

# Social login (optional)
GOOGLE_ID=
GOOGLE_SECRET=
GITHUB_ID=
GITHUB_SECRET=

# Payments
STRIPE_SECRET_KEY=sk_test_...
NEXT_PUBLIC_STRIPE_PUBLIC_KEY=pk_test_...
STRIPE_WEBHOOK_SECRET=whsec_...

# Email
RESEND_API_KEY=
SENDER_EMAIL=

# File uploads
EDGE_STORE_ACCESS_KEY=
EDGE_STORE_SECRET_KEY=

# Admin area
ADMIN_USERNAME=
ADMIN_HASHED_PASSWORD=
```

Generate `NEXTAUTH_SECRET`:

```sh
node -e "console.log(require('crypto').randomBytes(32).toString('base64'))"
```

Generate `ADMIN_HASHED_PASSWORD`, which is a base64-encoded SHA-512 hash:

```sh
node -e "console.log(require('crypto').createHash('sha512').update('your-password').digest('base64'))"
```

Then start the shop:

```sh
cd Booky.Frontend
npm install
npm run dev
```

The shop runs at http://localhost:3000. The same command starts `stripe listen`, which prints the `whsec_...` value for `STRIPE_WEBHOOK_SECRET`. Restart after adding it.

To add books, go to http://localhost:3000/admin and log in with the admin username and your plain password. New products are inactive until you activate them.

### 3. Start the warehouse app

With the API running:

```sh
cd Booky.Warehouse
dotnet run
```

It runs at http://localhost:5118 and finds the API through `Api:BaseUrl` in `appsettings.Development.json`.

**First employee.** Only a logged-in Admin or HR employee can create employees, so the first one has to be added to the database by hand. Create a bcrypt hash from the `Booky.Frontend` folder, after `npm install`:

```sh
node -e "console.log(require('bcrypt').hashSync('your-password', 12))"
```

Then run this against `Booky.Api/booky.db`, for example in DB Browser for SQLite. The email must be lowercase:

```sql
INSERT INTO Employees (Id, Email, Password, Name, Role, MustChangePassword, CreatedAt, UpdatedAt)
VALUES ('first-admin', 'admin@example.com', '<bcrypt hash>', 'Admin', 'Admin', 0, datetime('now'), datetime('now'));
```

## Tests

The API tests need a JWT key from the environment, because they don't read user-secrets.

```sh
# macOS, Linux or Git Bash
Jwt__Key="any-test-string-of-at-least-32-characters" dotnet test Booky.Api.Tests
```

```powershell
# PowerShell
$env:Jwt__Key = "any-test-string-of-at-least-32-characters"
dotnet test Booky.Api.Tests
```

## Other commands

| Command | Run in | What it does |
|---|---|---|
| `npm run build` | `Booky.Frontend` | Production build of the shop |
| `npm run start` | `Booky.Frontend` | Serve the production build |
| `npm run lint` | `Booky.Frontend` | Check for lint errors |
| `dotnet ef migrations add <Name>` | `Booky.Api` | Create a migration after changing the entities |
| `dotnet ef database update` | `Booky.Api` | Apply migrations to `booky.db` |

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| The API stops with "Jwt:Key is missing" | The secret isn't set. Check with `dotnet user-secrets list` in `Booky.Api`. |
| Every shop request returns 401 | `InternalApiKey` and `INTERNAL_API_KEY` differ, or one isn't set. |
| "Internal Server Error" from the shop's API routes | The API isn't running, or `API_URL` has the wrong port. |
| "User not found" when ordering | The logged-in email doesn't exist in `booky.db`. Sign up again. |
| Admin login always fails | `ADMIN_HASHED_PASSWORD` must be the SHA-512 hash from step 2, not a bcrypt hash. |
| `dotnet ef` says the build failed | Run `dotnet build` to see the compiler errors. |

## Known issues

- The migration for `Employee.MustChangePassword` is missing, so `dotnet ef database update` fails until one is added.
- Employees are asked to change their password at every login, which blocks the rest of the warehouse app.
- Resetting a customer password saves one that can't be used to log in.
- Orders paid through Stripe are not recorded. Use "DEMO Add Order" instead.
- Expiring download links always lead to the "expired" page.
- Editing products and deleting users from `/admin` fails.
- `UserServiceTests` is out of date, so the test project doesn't compile.
- The CI workflow still uses .NET 9 and the old frontend location.

## What's next

- Fix the issues above.
- Move review submission to the API.
- Turn rate limiting back on. The Upstash code exists, but isn't active.
- Replace the single admin login with proper admin accounts.
- Host the API publicly so the demo works again.

## Project structure

```
Booky/
├── Booky.Api/              # ASP.NET Core Web API
│   ├── Controllers/        # Endpoints: Frontend (shop), Warehouse (staff), Shared
│   ├── Services/           # Business rules
│   ├── Data/               # EF Core DbContext
│   ├── Migrations/         # EF Core migrations
│   ├── Extensions/         # Service registration and request pipeline
│   └── Utility/            # Access middleware, JWTs, password hashing
├── Booky.Api.Tests/        # xUnit tests for the services and API
├── Booky.Contracts/        # Entities and types shared by the .NET projects
├── Booky.Frontend/         # Next.js shop and admin area
│   ├── app/                # Pages, route handlers and the Stripe webhook
│   ├── actions/            # Server actions
│   ├── components/         # UI components
│   ├── email/              # React Email templates
│   ├── lib/                # Helpers and API clients
│   └── middleware.ts       # Admin login
├── Booky.Warehouse/        # Blazor staff app
│   ├── Components/         # Pages, layout and shared components
│   └── Services/           # API clients and login state
└── .github/workflows/      # CI
```
