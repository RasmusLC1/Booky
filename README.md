# Booky

An online bookstore I built to learn how a real shop fits together: accounts, payments, emails, downloads, an admin area and an internal tool for staff. It started as a Next.js app with a Node/Prisma backend. I have since moved the backend to a custom **ASP.NET Core Web API** and added a **Blazor** warehouse app for employees.

**Live demo:** [booky-mu.vercel.app](https://booky-mu.vercel.app) *(on free hosting, so the first login or order can take up to a minute)*

This is a portfolio project, not a real shop. Payments run in Stripe test mode, and the "DEMO Add Order" button adds a book to your account without paying.

## How it's put together

```
Customer → Next.js shop      ── service key ──┐
                                              ├→ ASP.NET Core API → SQL Server
Employee → Blazor warehouse  ── JWT ──────────┘
```

The shop runs on Vercel, and the API on Azure App Service with an Azure SQL database. The warehouse app only runs locally for now. See [Deployment](#deployment).

- **Booky.Api** owns the data and business rules: orders, users, employees, products, reviews, password resets and downloads.
- **Booky.Frontend** is the customer shop and the `/admin` area. It handles login sessions with NextAuth, then calls the API from the server with a shared service key and the user's email. The API rejects shop requests without that key.
- **Booky.Warehouse** is the staff app. Employees log in through the API and get a JWT containing their role, which decides what they can do.
- **Booky.Contracts** holds the request and response types shared by the API and the warehouse app.

## Tech stack

| Area | What I used |
|---|---|
| Backend | C#, .NET 11, ASP.NET Core Web API, Entity Framework Core, SQL Server |
| Shop frontend | TypeScript, React 18, Next.js 15, Tailwind CSS |
| Warehouse app | Blazor (interactive server) |
| Auth | NextAuth (credentials, Google, GitHub), JWT for employees, bcrypt password hashing |
| Payments and email | Stripe (test mode), Resend |
| File storage | EdgeStore |
| Hosting | Azure App Service and Azure SQL Database (API), Vercel (shop) |
| CI/CD | GitHub Actions |
| Validation and protection | Zod, Upstash rate limiting (shop), .NET rate limiting (employee login) |
| Tests | xUnit, run on SQL Server in CI |

## What it does

**Shop**

- **Accounts:** register, log in with email, Google or GitHub, and view your orders.
- **Payments:** Stripe checkout for logged-in customers, with a webhook that records each payment once.
- **Downloads:** only someone who bought a book can download it. The API issues links that expire after 24 hours and streams the file, so the storage URL is not shown to the browser.
- **Password reset:** emailed links that expire after 10 minutes.
- **Order history emails:** customers can have their orders and fresh download links sent to their inbox.
- **Ratings:** star ratings are shown per product. Submitting reviews has not been moved to the new backend yet.
- **Admin area:** a sales dashboard, plus products, users and orders.

**Warehouse**

- **Products:** search by name, edit and create.
- **Employees:** Admin and HR can create accounts. Only an Admin can create another Admin.
- **Password resets:** Admin and IT can issue a temporary password, which the employee must change at the next login.
- **Login protection:** each email gets 5 login attempts per 5 minutes. A failed login gives the same answer, and takes about the same time, whether or not the email exists.

## Running it locally

### Prerequisites

| Tool | Check with | Notes |
|---|---|---|
| .NET SDK 11 | `dotnet --version` | |
| Node.js 20 or newer | `node -v` | |
| EF Core CLI | `dotnet ef --version` | Install with `dotnet tool install --global dotnet-ef` |
| SQL Server LocalDB | `sqllocaldb info` | Windows only. Run the [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) installer, then choose **Download Media** and **LocalDB**. |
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
- `dotnet ef database update` creates a `Booky` database in LocalDB and applies the migrations.

The connection string is in `appsettings.Development.json`. To use another SQL Server, override it:

```sh
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;Database=Booky;..."
```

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
NEXT_PUBLIC_STRIPE_PUBLISHABLE_KEY=pk_test_...
STRIPE_WEBHOOK_SECRET=whsec_...

# Email
RESEND_API_KEY=
SENDER_EMAIL=

# File uploads
EDGE_STORE_ACCESS_KEY=
EDGE_STORE_SECRET_KEY=

# Rate limiting (optional, off when empty)
UPSTASH_REDIS_REST_URL=
UPSTASH_REDIS_REST_TOKEN=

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

**First employee.** Only a logged-in Admin or HR employee can create employees, so create the first admin from the `Booky.Api` folder:

```sh
dotnet run -- create-admin admin@example.com
```

It prints a temporary password, which must be changed at the first login.

**Using the deployed API.** The app uses your local API unless you override the address. In PowerShell:

```powershell
$env:Api__BaseUrl = "https://<your-app>.azurewebsites.net"
dotnet run
```

This works on the live data. To go back to the local API, run `Remove-Item Env:Api__BaseUrl` or open a new window.

## Tests

```sh
dotnet test Booky.Api.Tests
```

By default they use an in-memory SQLite database, so they need no setup. GitHub Actions runs them on SQL Server on every push, including the migrations, and also builds both web apps.

To run them on SQL Server yourself, set `BOOKY_TEST_SQLSERVER` to a connection string without a database name. The tests create their own temporary databases and delete them afterwards. In PowerShell:

```powershell
$env:BOOKY_TEST_SQLSERVER = "Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True"
dotnet test Booky.Api.Tests
```

## Deployment

Every push to `main` runs the API tests on SQL Server. If they pass, GitHub Actions publishes the API to Azure. The workflow is in [node.js.yml](.github/workflows/node.js.yml). Vercel builds and deploys the shop from the same push, without waiting for the tests.

| Part | Where it runs |
|---|---|
| Shop | Vercel (Stockholm, close to the API) |
| API | Azure App Service (Linux, free F1 plan) |
| Database | Azure SQL Database (free offer, pauses when idle) |

The parts trust each other in different ways:

- **GitHub to Azure:** the workflow logs in with OpenID Connect, so no password is stored. Azure only trusts runs on this repository's `main` branch.
- **API to database:** the API logs in with its managed identity, also without a password. It can read and write data, but not change or drop tables.
- **Shop to API:** every request carries the shared service key.

Because of the free plans, the first request after a quiet period can take up to a minute while the database wakes up.

### API settings

The API needs these environment variables in App Service:

| Name | Value |
|---|---|
| `ConnectionStrings__Default` | `Server=tcp:<server>.database.windows.net,1433;Database=booky;Authentication=Active Directory Managed Identity;Encrypt=True;Connect Timeout=90` |
| `Jwt__Key` | A long random string that is not used anywhere else |
| `InternalApiKey` | A long random string, the same as the shop's `INTERNAL_API_KEY` |

The workflow needs the GitHub secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID`.

### Shop settings

In the Vercel project:

- Set **Root Directory** to `Booky.Frontend`.
- Set the function region to one close to the API.
- Add the variables from [Start the shop](#2-start-the-shop) as environment variables, with these differences:

| Name | Value |
|---|---|
| `API_URL` | The API's address on Azure, without a `/` at the end |
| `INTERNAL_API_KEY` | The same as `InternalApiKey` in App Service |
| `NEXT_PUBLIC_SERVER_URL`, `NEXTAUTH_URL` | The shop's public address |
| `NEXTAUTH_SECRET` | A new value, not the local one |
| `STRIPE_WEBHOOK_SECRET` | From a webhook in the Stripe dashboard that sends `charge.succeeded` to `https://<your-shop>/webhooks/stripe` |

Vercel only uses changed variables after a new deployment.

### Migrations and the first admin

The deployment does not run migrations, because the API isn't allowed to change tables. Run them from your own computer as the database's Microsoft Entra admin, before you deploy code that needs them. Your IP address must be allowed in the SQL server's firewall.

In PowerShell, from the `Booky.Api` folder:

```powershell
$env:ConnectionStrings__Default = "Server=tcp:<server>.database.windows.net,1433;Database=booky;Authentication=Active Directory Interactive;Encrypt=True;Connect Timeout=90"
dotnet ef database update
dotnet run -- create-admin admin@example.com
Remove-Item Env:ConnectionStrings__Default
```

A browser window opens for the login. Don't skip the last line, or later commands in that window will keep using the Azure database.

## Other commands

| Command | Run in | What it does |
|---|---|---|
| `npm run build` | `Booky.Frontend` | Production build of the shop |
| `npm run start` | `Booky.Frontend` | Serve the production build |
| `npm run lint` | `Booky.Frontend` | Check for lint errors |
| `npm run email` | `Booky.Frontend` | Preview the email templates on port 3001 |
| `dotnet ef migrations add <Name>` | `Booky.Api` | Create a migration after changing the entities |
| `dotnet ef database update` | `Booky.Api` | Apply migrations to the database |
| `dotnet run -- create-admin <email>` | `Booky.Api` | Create an admin employee |

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| The API stops with "Jwt:Key is missing" | The secret isn't set. Check with `dotnet user-secrets list` in `Booky.Api`. |
| The API stops with "ConnectionStrings:Default is missing" | Only development has a default. Elsewhere, set the environment variable `ConnectionStrings__Default`. |
| LocalDB won't start, and its log mentions "misaligned log IOs" | The SSD reports sectors larger than 4 KB, which SQL Server doesn't support. See [Microsoft's fix](https://learn.microsoft.com/en-us/troubleshoot/sql/database-engine/database-file-operations/troubleshoot-os-4kb-disk-sector-size). |
| Every shop request returns 401 | `InternalApiKey` and `INTERNAL_API_KEY` differ, or one isn't set. |
| "Internal Server Error" from the shop's API routes | The API isn't running, or `API_URL` has the wrong port. |
| The deployed API is slow, times out or returns a 500 on the first request | The free database was paused. Wait a minute and try again. |
| "Client with IP address ... is not allowed" from Azure SQL | Add your current IP address under **Networking** on the SQL server. |
| The deploy job fails with `AADSTS700213` | The federated credential in Azure doesn't match the repository or branch. |
| Vercel says "No Next.js version detected" | **Root Directory** isn't set to `Booky.Frontend`. |
| "Failed to parse URL from undefined/api/..." | `API_URL` isn't set. On Vercel, redeploy after adding it. |
| "User not found" when ordering | The logged-in email doesn't exist in the database. Sign up again. |
| Admin login always fails | `ADMIN_HASHED_PASSWORD` must be the SHA-512 hash from step 2, not a bcrypt hash. |
| `dotnet ef` says the build failed | Run `dotnet build` to see the compiler errors. |

## What's next

- Move review submission to the API.
- Replace the single admin login with proper admin accounts.
- Host the warehouse app.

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
│   └── middleware.ts       # Admin login and rate limiting
├── Booky.Warehouse/        # Blazor staff app
│   ├── Components/         # Pages, layout and shared components
│   └── Services/           # API clients and login state
└── .github/workflows/      # Tests, builds and API deployment
```
