# 65 & Me

A personal finance app for Canada: what is left until payday, where the money goes, savings goals, investments, and whether it all lasts through retirement.

Everything can be typed in by hand, on whatever cycle it repeats. Transactions can also come from a bank's CSV file.

The API is ASP.NET Core with SQLite, in `api/`. The web app is Angular, in `web/`.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 22](https://nodejs.org) or newer.

```sh
cd web
npm ci
npm run build

cd ../api/Budgeting.Api
dotnet run
```

Open http://localhost:5162 and create an account. The account exists only in your own copy of the app.

`npm run build` puts the web app in `api/Budgeting.Api/wwwroot`, so one program serves everything. Run it again after an update.

## Your data

All of it is in `api/Budgeting.Api/budgeting.db`, which is made on the first start. To back it up, stop the app and copy that file. Git ignores it.

To keep it somewhere else, set `ConnectionStrings:Budgeting`, for example with `dotnet user-secrets set "ConnectionStrings:Budgeting" "Data Source=/path/to/budgeting.db"`.

The app answers only on the computer it runs on. Putting it on the internet needs HTTPS in front of it, and a limit on who can create an account.

## Work on it

Run `dotnet run` in `api/Budgeting.Api` and `npm start` in `web`, then open http://localhost:4200. That page reloads as you change the web app.

| Task | Where | Command |
| --- | --- | --- |
| Test the API | `api` | `dotnet test` |
| Test the web app | `web` | `npm test -- --no-watch` |
| Format the web app | `web` | `npx prettier --write src` |
| Change the database | `api` | `dotnet tool restore`, then `dotnet ef migrations add <Name> --project Budgeting.Api --output-dir Data/Migrations` |

The C# build uses the Sonar analyzer and treats every warning as an error. The settings are in `api/Directory.Build.props` and `api/.editorconfig`.

The web app loads styles and scripts only from its own files, which the content security policy in `Startup/PipelineSetup.cs` enforces. Component `styles` and `style="..."` attributes would be blocked, so all styles are in `web/src/styles`.

## How the numbers work

- **Balances.** You confirm a balance, and entries dated after that move it. When it no longer matches your bank, type in the new one. Older entries, such as an imported statement, don't change it.
- **Left until payday** is chequing, less what is owed on cards, less every bill and transfer due before the next pay.
- **Card payments** are transfers. The purchases were counted when they were made.
- **Retirement** is an estimate at today's prices, before any income tax. It starts from these figures, and all of them can be changed:

| Assumption | Starts at | Source |
| --- | --- | --- |
| Inflation | 2.1% a year | [2026 Projection Assumption Guidelines](https://institutpf.org/assets/Documents/Normes-projection/InstituteFP-PAG2026-sheet.pdf) |
| Return after fees | 4.5% a year | The same guidelines, for about 60% shares and 40% bonds, less about 0.65% in fees |
| CPP and OAS from 65 | $19,450 a year | An average [CPP](https://www.canada.ca/en/services/benefits/publicpensions/cpp/amount.html) and a full [OAS](https://www.canada.ca/en/employment-social-development/programs/pensions/pension/statistics/2026-quarterly-october-december.html), October 2026 |
