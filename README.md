# Event Booking Platform

A full-stack demo of **safe concurrent seat booking** — solving the exact
race condition every ticketing system has to handle: what happens when two
people try to grab the same seat at the same moment?

- **Backend:** ASP.NET Core 8 Web API (C#), EF Core + PostgreSQL, JWT auth
  with role-based authorization, and a genuine EF Core **optimistic
  concurrency** guarantee — enforced at the database level, not just an
  in-memory check — so only one of two simultaneous hold requests for the
  same seat ever succeeds.
- **Frontend:** Next.js 14 (TypeScript, App Router) — login/register, an
  event/seat-map UI, and a live demo of the conflict response.

## Features

- Organizers create events with a configurable seat layout (rows × seats per row)
- Attendees browse events and see a live seat map (Available / Held / Booked)
- Attendees place a temporary **hold** on a seat (5 minutes) while checking out
- Holds auto-expire and release the seat automatically
- Confirming converts a hold into a permanent booking
- **Two simultaneous hold requests for the same seat: exactly one succeeds
  (`200`), the other gets `409 Conflict`** — enforced at the database write
- JWT auth with two roles (`Organizer`, `Attendee`), enforced per-endpoint
- Swagger/OpenAPI for exploring and testing the API directly

## Tech stack

| Layer     | Stack |
|-----------|-------|
| Backend   | ASP.NET Core 8, C#, EF Core 8, Npgsql (PostgreSQL), JWT Bearer auth, Swashbuckle |
| Frontend  | Next.js 14 (App Router), TypeScript, Tailwind CSS |

## How the concurrency guarantee works

`Seat.RowVersion` (a plain `int`) is configured in `AppDbContext` as an EF
Core **concurrency token**. `AppDbContext` increments it on every seat update
right before saving.

The effect: every `UPDATE` EF Core issues for a seat includes
`WHERE Id = @id AND RowVersion = @originalValueReadEarlier`. If another
request already updated that row, zero rows match and EF Core throws
`DbUpdateConcurrencyException` — which the API turns into `409 Conflict`.

This is real database-level enforcement, not a check-then-act race in
application code. The thing that actually prevents two people from booking
the same seat is the database refusing the second `UPDATE`.

## Project structure

\```
EventBookingPlatform.Api/
  Models/               Event, Seat, User, Booking, enums
  DTOs/                 Request/response shapes, grouped by feature
  Data/                 AppDbContext — concurrency-token config lives here
  Services/             Business logic (Auth, Event, Booking)
  BackgroundServices/   HoldExpiryService — sweeps expired holds
  Controllers/          Validate/authorize, delegate to Services
  Common/                Custom exceptions, middleware, JWT, password hashing
frontend/
  app/                   Next.js pages (login, register, events, bookings)
  lib/api.ts             Typed API client
  lib/auth-context.tsx   Auth state (JWT) via React context
\```

Backend layering: **Controller → Service → AppDbContext**. Controllers never
touch EF Core directly; services throw domain exceptions that middleware
translates into the right HTTP status code (404 / 409 / 403 / 400).

## Getting started

### Prerequisites

- .NET 8 SDK
- Node.js 18+
- PostgreSQL running locally

### Backend

\```bash
cd EventBookingPlatform.Api
\```

Edit `appsettings.json`: set `ConnectionStrings:DefaultConnection` to match
your local Postgres, and replace `Jwt:Key` with a random string 32+
characters long.

\```bash
dotnet tool install --global dotnet-ef   # one-time
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update
dotnet run
\```

Swagger UI: `http://localhost:5000/swagger`

### Frontend

\```bash
cd frontend
npm install
copy .env.local.example .env.local
npm run dev
\```

Opens at `http://localhost:3000`. Expects the API at `http://localhost:5000`.

## Trying the concurrency demo

Register two Attendee accounts (e.g. one normal browser window, one
incognito). Have an Organizer create an event with a few seats. Open the
same event as both Attendees and click the same seat in both at close to
the same moment — one shows the seat turn `Held`, the other shows a
conflict message.

## API reference

| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| POST | `/api/auth/register` | — | Create an account, returns a JWT |
| POST | `/api/auth/login` | — | Log in, returns a JWT |
| POST | `/api/events` | Organizer | Create an event with a seat layout |
| GET | `/api/events` | Any | List events |
| GET | `/api/events/{eventId}` | Any | Event details + seat map |
| GET | `/api/events/{eventId}/seats` | Any | Seats for an event |
| POST | `/api/bookings/hold` | Attendee | Hold a seat — `409` if unavailable |
| POST | `/api/bookings/{bookingId}/confirm` | Attendee | Confirm a held seat |
| GET | `/api/bookings/mine` | Attendee | List your own bookings |

## Known limitations

- No refresh tokens — access tokens simply expire and the user logs in again
- No rate limiting
- Deleting an `Event` cascades to its `Seats`/`Bookings`; deleting a `User`
  with existing events or bookings is restricted rather than cascading
