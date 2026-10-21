# Javna CPaaS Notification Engine

Enterprise-grade, event-driven CPaaS notification engine built with .NET 9, Clean Architecture, MediatR (CQRS), and Azure local emulators.

---

## Architecture Blueprint

```
src/
├── Javna.Domain/           # Core Entities (Client, MessageRequest, DeliveryReceiptLog),
│                           # Value Objects (PhoneNumber, MessageStatus), Domain Events.
├── Javna.Application/      # Commands (SubmitMessageCommand), CQRS Pipeline (MediatR),
│                           # FluentValidation, Logging & Validation Behaviors, Interfaces.
├── Javna.Infrastructure/   # EF Core (SQL Server), BlobStorageService (Azurite),
│                           # ServiceBusPublisher, CosmosLogRepository (Cosmos DB Emulator).
├── Javna.Api/              # ASP.NET Core Web API, POST /api/v1/messages/dispatch,
│                           # ProblemDetails (RFC 7807), OpenAPI specification.
└── Javna.Functions/        # .NET Isolated Worker:
                            # 1. ProcessOutboundMessageFunction (ServiceBusTrigger)
                            # 2. DlqMonitorFunction (TimerTrigger on DLQ)
```

---

## Prerequisites

- [.NET 9 SDK / .NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local) (for local worker debugging)

---

## Quick Start

### 1. Start Local Emulators (Docker Compose)

Spin up SQL Server 2022, Azurite, Cosmos DB Emulator, and Azure Service Bus Emulator:

```bash
docker compose up -d
```

### 2. Run the API Gateway

The API automatically initializes the database schema, creates the Azurite media container, creates the Cosmos DB container, and seeds a development client with API Key `dev-api-key-0001`:

```bash
dotnet run --project src/Javna.Api
```
- **Interactive Swagger UI**: `http://localhost:5080/swagger` (also redirects automatically from root `/`).
- **OpenAPI Schema**: `http://localhost:5080/swagger/v1/swagger.json`
- **Authentication in Swagger**: Click **Authorize** (top right) and enter the pre-seeded development API key: `dev-api-key-0001`.

### 3. Run the Background Functions Worker

In a separate terminal:

```bash
cd src/Javna.Functions
func start
```

---

## Testing Dispatch Endpoint

### Dispatch an SMS message:
```bash
curl -X POST "http://localhost:5080/api/v1/messages/dispatch" \
  -H "X-Api-Key: dev-api-key-0001" \
  -F "recipient=+962791234567" \
  -F "body=Your security verification code is 492018." \
  -F "channel=Sms"
```

### Dispatch a WhatsApp message with media attachment:
```bash
curl -X POST "http://localhost:5080/api/v1/messages/dispatch" \
  -H "X-Api-Key: dev-api-key-0001" \
  -F "recipient=+962791234567" \
  -F "body=Here is your monthly invoice receipt." \
  -F "channel=WhatsApp" \
  -F "attachment=@invoice.pdf;type=application/pdf"
```

### Query Delivery Logs from Cosmos DB:
```bash
curl -X GET "http://localhost:5080/api/v1/messages/logs/%2B962791234567"
```

---

## Configuration & Ports Reference

| Service | Host Port | Protocol / Purpose |
|---|---|---|
| **SQL Server 2022** | `1433` | Relational Core (`Clients`, `MessageRequests`) |
| **Azurite (Blob)** | `10000` | Media Attachments (`message-media` container) |
| **Azurite (Queue/Table)** | `10001`, `10002` | Azure Functions Internal State |
| **Cosmos DB Emulator** | `8081` | Delivery Logs & Telemetry (`/recipientId` partition) |
| **Service Bus Emulator** | `5672` | AMQP Queue: `outbound-messages` |
| **Javna.Api** | `5080` | Web API Gateway |
