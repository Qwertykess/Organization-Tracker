# Organization-Tracker
The Student Organization Membership Tracker is a web-based application that records and monitors member participation in activities. 

Each role has its own dashboard: 

- Officers verify accounts, manage events, and track attendance and contributions
- Members view and register for events and review their participation history
- Developers manage the user database and assign roles
- Guests can view and join from a list of events

## Database Variables

Shown in [this link](https://docs.google.com/spreadsheets/d/1JhimyuDdRq58oTiGzVBAQTMbE2dnYnrwkztJwqKCn4s/edit?usp=sharing) are the tables and attributes that will be used for this system.

## OCR (ID scanning)

Officers can record attendance by uploading a photo of a participant's ID. The name is read with [Sdcb.SimdPaddleOCR](https://github.com/sdcb/SimdPaddleOCR), a C# library based on PaddleOCR (primarily for python). The text found is matched against the people registered for the selected event, and if exactly one person matches they are marked Present.

## Local Setup

1. Clone and restore:
   ```
   git clone <repo address>
   cd Organization-Tracker-System
   dotnet restore
   ```

2. Set the connection string:
   ```
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Database=mvc_test;Trusted_Connection=True;TrustServerCertificate=True"
   ```

3. Create the tables:
   ```
   dotnet tool install --global dotnet-ef
   dotnet ef database update
   ```

4. Set the Gmail address and an app password for the verification emails. The following should be executed locally for the 2FA registration to work:
   ```
   dotnet user-secrets set "Email:Address" "stud.orgtracker@gmail.com"
   dotnet user-secrets set "Email:AppPassword" "disf xnhd rlxx ncte"
   ```

5. Run the app:
   ```
   dotnet watch run
   ```

## Test accounts

On start-up (Development only), the app fills the database with the sample dataset from `Data/SampleDataset.cs`: users, events, hosts, registrations, attendance and contributions. Rows that already exist are skipped.

| Role | Email | Password |
|---|---|---|
| Developer | rafael.garcia@email.com | `Password123!` |
| Officer | paolo.mendoza@email.com | `Password123!` |
| Member | maria.santos@email.com | `Password123!` |
| Member | carlo.reyes@email.com | `Password123!` |
| Member | angela.cruz@email.com | `Password123!` |

The sample guest, Liza Ramos (`liza.ramos@email.com`), has no account because guests don't log in.

## Notes

- New accounts verify their email with a 6-digit code, then wait for an officer or developer to accept them.
- Guests do not need an account: they give a name and email when joining an event.