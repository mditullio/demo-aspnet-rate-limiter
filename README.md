# Demo ASP.NET Rate Limiter (.NET 10)

This project demonstrates a **partitioned rate limiter** in ASP.NET Core using a **sliding window** algorithm.

It combines:
- Basic authentication (multiple users)
- Per-user rate limiting partitions
- OpenAPI integration
- A built-in API client UI via Scalar

## Why rate limiting matters

Rate limiting protects APIs from excessive traffic and misuse.

Common goals:
- **Prevent abuse** (bots, brute-force traffic, accidental loops)
- **Ensure fair usage** so one client does not consume all server capacity
- **Improve reliability** by controlling load during spikes
- **Protect downstream resources** (databases, external APIs, CPU/memory)

In short: rate limiting is both a security and stability control.

## What this sample implements

The limiter is configured in `ServiceCollectionExtensions.ConfigureRateLimiter` with:

- `Window = 10 seconds`
- `SegmentsPerWindow = 5`
- `QueueLimit = 0` (no waiting queue)

The `PermitLimit` is dynamic and depends on the partition key (user type):

- `admin` → `10` requests per 10 seconds
- `Anonymous` → `2` requests per 10 seconds
- any other authenticated user (for example `user1`, `user2`) → `5` requests per 10 seconds

The policy is **partitioned by authenticated user name**:

- each user has an independent sliding-window bucket
- unauthenticated requests are grouped under `Anonymous`

So if `admin` hits the limit, `user1` is unaffected.

When a request is rejected:
- status code is `429 Too Many Requests`
- `Retry-After` response header is set

## Authentication in this demo

Basic auth is enabled with in-memory users:

- `admin / password`
- `user1 / password`
- `user2 / password`

The sample controller requires authentication:
- `GET /hello`

The OpenAPI and the Scalar UI are accessible without authentication and excluded from rate limiting to allow testing and exploration.

## Run the project

From the solution root:

1. Restore and build
2. Run the app

Typical local URL from `launchSettings.json`:
- `http://localhost:5120`

OpenAPI endpoint:
- `/openapi/v1.json`

Scalar UI is mapped and launched by the app.

## Manual testing with Scalar

Use Scalar to observe limiter behavior without extra tools.

### 1) Open Scalar

Run the app and open the Scalar API page in your browser (launched automatically by the project profile).

### 2) Authenticate

In Scalar, use the predefined Basic auth scheme and login as:
- username: `admin`
- password: `password`

### 3) Test allowed requests

Call `GET /hello` repeatedly.

Expected:
- first 10 requests within 10 seconds succeed (`200`)

### 4) Trigger throttling

Send a 11th request within the same 10-second window.

Expected:
- response `429 Too Many Requests`
- `Retry-After` header present

### 5) Verify sliding window recovery

Wait a few seconds and try again. Because this is a **sliding window**, permits recover progressively as older requests leave the window (not all at once like a fixed window).

### 6) Verify partition fairness

Change credentials in Scalar from `admin` to `user1` and repeat calls.

Expected:
- `user1` has a fresh, independent quota with a different limit
- first 5 requests within 10 seconds succeed, then the next one is rejected (`429`)
- limits are isolated by user partition key

### 7) About the `Anonymous` bucket

The limiter also defines a stricter `Anonymous` quota (`2` requests per 10 seconds). 

In the current sample, public documentation routes (`/openapi/*` and `/scalar/*`) are excluded from rate limiting.

You can repeat the same exercise as before but without authentication to see how the `Anonymous` bucket is affected.

## Practical scenarios this pattern helps with

- Public APIs with many clients
- Internal APIs where one service can accidentally overload others
- Endpoints vulnerable to brute-force or scraping
- Multi-tenant systems needing user-level fairness

---

This repository is intentionally small so the rate limiting setup is easy to inspect and adapt.

You can find the full documentation for ASP.NET Core Rate Limiting in the official Microsoft docs:

- [Rate limiting middleware in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-8.0)

- [Rate limiter samples](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit-samples?view=aspnetcore-8.0])
