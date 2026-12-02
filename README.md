# SkyRoute Travel Platform

SkyRoute is a local demo for searching one-way flights, comparing fares, and confirming a booking. It uses an Angular frontend and an ASP.NET Core API.

## Requirements and installation

- .NET SDK 10.0 (verified with 10.0.404).
- Node.js 24.x (verified with 24.5.0) and npm **11.21.3**.
- Chrome for the manual walkthroughs.

From the repository root, restore the API and install frontend dependencies from `frontend/package-lock.json`.

```sh
dotnet restore SkyRoute.slnx
cd frontend
npx --yes npm@11.21.3 --version
npx --yes npm@11.21.3 ci
```

## Run locally

Open two terminals at the repository root. In terminal 1, start the API on port 5056.

```sh
dotnet run --project src/SkyRoute.Api --launch-profile http
```

In terminal 2, start Angular. Its dev proxy forwards `/api` requests to the API.

```sh
cd frontend
npm start
```

Open [http://localhost:4200](http://localhost:4200). Stop the API with Ctrl+C before building or testing the solution, as the running process can lock build outputs on Windows.

## Build and test

From the repository root:

```sh
dotnet build SkyRoute.slnx
dotnet test SkyRoute.slnx
cd frontend
npm run build
npm test -- --watch=false
```

The production frontend bundle is written to `frontend/dist/`.

## Demo walkthroughs

Use departure date **2027-01-15**, **2 passengers**, and **Economy** in both searches. Press **Buscar vuelos**, then use **Seleccionar oferta** on the specified flight. Enter the fictional holder details and press **Confirmar reserva**. The confirmation should show **Reserva confirmada**, a generated `SR-` reference, and the same amounts as the selected offer.

| Route | Select | Fictional holder | Document field | Expected per passenger | Expected total |
| --- | --- | --- | --- | ---: | ---: |
| AEP → COR | BudgetWings BW301 | Alex Demo, alex@example.com | National ID, `12345678` | USD 72.00 | USD 144.00 |
| EZE → GRU | BudgetWings BW401 | Sam Demo, sam@example.com | Passport Number, `DEMO1234` | USD 162.00 | USD 324.00 |

For a valid search with no availability, use **AEP → EZE** with the same date, passenger count, and cabin. Both airports serve Buenos Aires. Expect **No hay vuelos disponibles para esta búsqueda.**

## Implementation and demo limits

- **Providers.** The API registers GlobalAir and BudgetWings as `IFlightProvider` implementations with dependency injection. `FlightSearch` aggregates the providers it receives. New providers can implement the interface and register alongside the existing ones.
- **Pricing.** Cabin multipliers are 1× for Economy, 2× for Business, and 3× for First. GlobalAir applies a 15% markup. BudgetWings applies a 10% discount with a USD 29.99 floor per passenger. Using decimal arithmetic, the API rounds the unit fare to two decimal places with midpoint rounding away from zero, then multiplies it by the passenger count.
- **Results.** Angular sorts its loaded offers by total price (ascending by default or descending), duration, or departure time. Changing the sort does not issue a new request.
- **Booking.** The API validates the original query, runs its search and pricing again, and matches the submitted offer ID. It takes price and currency from that recalculated offer. There is one holder per booking, including for groups of up to nine passengers.
- **Documents.** The airport country codes determine the label and validation rule. After trimming, domestic routes require a National ID with 7–9 ASCII digits. International routes require a Passport Number with 6–12 ASCII letters or digits. These are demo format checks.
- **Mock schedules.** Each provider offers one flight in each direction between airports in different cities, covering 28 directed routes. The schedules repeat on every accepted date using a fixed UTC−03:00 offset. Searches between AEP and EZE return no offers in either direction.
- **Storage and inventory.** The singleton store keeps the offer and confirmation in memory until the API restarts. Holder details are validated and discarded. There is no live inventory, seat allocation, payment, email delivery, or durable storage.

## Booking API example

Send this JSON with `Content-Type: application/json` to `POST http://localhost:5056/api/bookings`. The offer ID is available from `GET /api/flights` for the same search.

```json
{
  "offerId": "BudgetWings-BW301-AEP-COR-20270115-Economy-2",
  "query": {
    "origin": "AEP",
    "destination": "COR",
    "departureDate": "2027-01-15",
    "passengers": 2,
    "cabinClass": "Economy"
  },
  "holder": {
    "fullName": "Alex Demo",
    "email": "alex@example.com",
    "documentNumber": "12345678"
  }
}
```

A successful response is HTTP 201. The reference below is illustrative.

```json
{
  "reference": "SR-0123456789abcdef0123456789abcdef",
  "currency": "USD",
  "pricePerPassenger": 72.00,
  "passengers": 2,
  "totalPrice": 144.00
}
```

The API returns HTTP 400 with field errors for invalid data and HTTP 404 when the offer ID does not match the submitted search.

### Verification environment

On the Windows Codex sandbox, the normal `dotnet build SkyRoute.slnx` exited with code 1 and reported “ERROR al compilar” with zero warnings and zero errors. The normal `dotnet test SkyRoute.slnx` exited with code 1 and produced no output. This build command succeeded inside that sandbox:

```sh
dotnet build SkyRoute.slnx -m:1 -nodeReuse:false -p:UseSharedCompilation=false
```

With the same MSBuild flags, the sandboxed test run reached VSTest, but VSTest could not connect to testhost within 90 seconds. Outside the sandbox on the same Windows host, the normal build and test commands both succeeded. Restore reported `NU1900` when vulnerability data from NuGet was unavailable. A separate audit completed successfully with `dotnet package list --project SkyRoute.slnx --vulnerable --include-transitive --no-restore`.
