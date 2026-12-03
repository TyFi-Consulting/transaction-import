# TyFi.TransactionImport

In-memory .NET 8 statement parsing and duplicate detection. Register the library with
`services.AddTransactionImport()`. Supply decoded text in a `StatementFile`, select exactly
one `IStatementParser` via `CanParse`, then call `Parse`. For the generic Tangerine
`Date,Description,Amount` layout, pass `FormatHint: "Tangerine"` only after the caller
has established the source. Never infer the bank from the filename.

Parsers cover single-account bank/card OFX (including ASO), RBC CAD/USD, Simplii,
Tangerine and PayPal CSV. CSV date strings with slashes are month-first. PayPal uses
the signed `Net` amount. RBC rows retain their own account hint: group a mixed statement
by account before enrichment. No Mint parser or storage adapter is included.

Wrap parsed transactions in `TransactionDraft` and call `EnrichmentPipeline.Apply`
with a target account, upload identity, account ID-trust setting and original stored
transactions. Caller-defined `IEnrichmentStep` registrations after `AddTransactionImport`
run after fingerprinting and duplicate marking. The caller owns persistence and access checks.

Run `dotnet test tests/TyFi.TransactionImport.Tests` and
`dotnet pack src/TyFi.TransactionImport -c Release -o artifacts`. Only synthetic
fixtures belong in this repository.

## Consumer references and release

During development, the personal finance app (`bank-account-transaction-importer`)
and `business-books` should use a local `ProjectReference` to the library project in
this sibling checkout. When development is complete, add a GitHub Actions release
workflow to publish `TyFi.TransactionImport` to nuget.org. Then replace both apps'
local project references with versioned `PackageReference` entries and verify each
app restores and builds without the library checkout. Do not publish during development.