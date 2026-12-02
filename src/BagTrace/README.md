# BagTrace handover

BagTrace is the airport staff application for lost-baggage recovery. It uses its own SQL Server database. Check-in, lost-report, verification, payment, and fulfillment events cross the application boundary through RabbitMQ.

## Run locally

1. From the repository root, configure the local ignored environment file using the repository example. Start the dependencies with `docker compose up -d sqlserver rabbitmq`.
2. Configure the BagTrace host using environment variables or .NET user secrets for the project at `src/BagTrace/BagTrace.Web`. Supply `ConnectionStrings__DefaultConnection`, `RabbitMq__HostName`, `RabbitMq__UserName`, and `RabbitMq__Password` for your environment. Configure `RabbitMq__VirtualHost` when using an isolated broker namespace. Omit Multiple Active Result Sets from the BagTrace SQL connection string.
3. Supply `Seed__AdminEmail` and `Seed__AdminPassword` for a fresh database. Development can also seed the fictional Manager and Staff accounts and sample found bags. The host applies the existing EF migrations on startup.
4. Run `dotnet run --project src/BagTrace/BagTrace.Web` and open the address printed by the host. Check `/health` for SQL Server and RabbitMQ connectivity.
5. Set `Uploads__Path` to a protected writable directory outside the web root. In a container, mount durable storage there and configure a persistent, app-specific key directory via `DataProtection__KeysPath`.

| Role | Work |
| --- | --- |
| Staff | Dashboard, manifest, lost cases, found-bag registration, matching, ownership verification, pickup, and delivery processing |
| Manager | Staff operations plus reporting and exports |
| Admin | Manager operations plus staff account management and message diagnostics |

## Staff workflow

- Find check-in records by baggage tag or flight. Open incoming cases from the live dashboard or filter the case list by status, flight, or receipt date.
- Register the found bag with location, attributes and an optional JPG or PNG up to 5 MB. The protected photo endpoint requires a staff account.
- Use optional Gemini analysis during creation or from a saved bag. Set the secret `Gemini__ApiKey` and keep the app’s configured `Gemini__Model` (`gemini-3.5-flash-lite` by default). Review the image for passenger information, confirm consent and select **Analyze photo**. Review the editable suggestions and choose **Register bag** or save the existing bag. Manual entry is available without a Gemini key or during a provider outage.
- Compare photos, attributes, and score reasons. Matching trims tags and compares them without regard to case. Equal readable tags score 100. Conflicting readable tags are excluded. Other bags use the existing flight or route (30), colour (20), type (20), brand (15), and UTC date-window (15) weights. The date window defaults to seven days. Scores rank bags. Staff still need to confirm ownership using a verification question and passenger response.
- For verified cases, prepare airport pickup or issue a delivery quote. Confirm pickup after checking identification. For paid delivery, review the transaction confirmation, dispatch the bag with a named courier, confirm delivery, then close the case. Case history records timestamps, actors and notes.

## Reports and exports

Manager and Admin can open **Reports**, set inclusive UTC dates, and download the same report as a PDF or Excel workbook. The reports chart daily intake and current statuses and list the ten most frequent flights and routes. Aggregate exports omit passenger names and contact details. The PDF uses QuestPDF under the Community license for coursework. Excel uses ClosedXML and writes labels as text values. [QuestPDF license guide](https://www.questpdf.com/license/guide.html)

- Case counts, match rate and recovery metrics use cases first received by BagTrace in the chosen range. Match rate counts cases with a recorded candidate selection divided by all cases received in that period.
- Recoveries count confirmed airport pickups and deliveries. Average time runs from receipt to pickup or delivery confirmation, using only successful cases with valid timestamps.
- Revenue includes recorded delivery payments whose payment dates fall in the selected range. Each currency receives its own row. Airport pickup contributes no delivery revenue.

## Screenshots

- [Operations reports](screenshots/reports.png) shows case counts, status charts, top flights and routes, and separate currency totals.
- [Found-bag registration](screenshots/analysis.png) shows how a controlled analyzer response marks editable suggestions while retaining the chosen photo.
- [Candidate review](screenshots/matching.png) shows a bag photo, exact and weighted candidates, differences, and staff decisions.
- [Delivery confirmation](screenshots/delivery.png) shows a fictional case with separate payment and delivery status and compact case history.

## Joint-review items

C01 and C02 cover when the delivery address is collected and who chooses pickup or delivery. C08 and C09 cover the delivery charge and destination-based quotes and estimates. C10 covers passenger receipt confirmation and disputes. C11 covers the SkyBook lost-report action and backend eligibility after successful recovery. BagTrace displays the fulfillment information received and stored through the existing workflow.
