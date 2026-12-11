# TyFi.TransactionImport

Parse decoded bank statements and mark possible duplicates in memory on .NET 8. The
library does not read files, authorize accounts, or write transactions to a database.

Reading and parsing are separate. A reader splits a file into a `RawStatement` (a stable
`Format` name, a header and one entry per record, kept as written) without interpreting
it. A parser turns a stored `RawStatement` into transactions and uses nothing else, so an
app can keep the records and parse them again after a fix. Record text appears only in
`RawStatement`: parse errors name a record's position, never its text. Version 0.2.0 is
a breaking change from 0.1.0, which had a single `Parse(StatementFile)` and a
`RawText` field on each transaction.

## Supported imports

| Import type | How the parser recognizes it | What the application receives |
| --- | --- | --- |
| OFX or ASO | OFX SGML or XML containing one bank or credit-card statement; ASO uses the same payload. | Signed amounts in the statement currency, account number and transaction IDs when present, and the ledger closing balance when supplied. |
| RBC CSV | `Transaction Date`, `Description 1`, `CAD$`, `USD$` | Each row uses its one populated currency column. An optional `Account Number` is retained per row, so a single export can contain multiple accounts. |
| Simplii CSV | `Date`, `Transaction Details`, `Funds Out`, `Funds In` | CAD transactions; an outgoing amount becomes negative. Exactly one amount column must be populated per row. |
| Tangerine CSV | `Date`, `Amount`, `Transaction`, `Name`; or `Date`, `Description`, `Amount` **with** `FormatHint: "Tangerine"` | Signed CAD amounts. The generic layout needs an explicit source because the headers alone do not identify the bank. |
| PayPal CSV | `Date`, `Currency`, `Net`, `Transaction ID`, `Name`, `Type` | The signed **net** amount in each row's currency, its transaction ID, and the name (or type if the name is blank). |

CSV dates with slashes are month-first. Recognition uses content, not filenames.

**Historical Mint replay (0.3.0):** The migration supplies a `RawStatement` with format
`Mint`, the stored CSV header, and the original ordered records. There is no Mint upload
reader. The parser reads `Description`, uses CAD for this Canadian history, and retains
each row's `Account Name` as a hint. It preserves `Amount` regardless of `Transaction Type`,
except for the legacy `chequing personal` rule: negate the signed amount when the third
CSV field is nonempty. Migration assigns the account from the old processed row's `Bank`,
not the hint; it should compare date, amount and description by raw-row ID before cut-over.

## Application example

This console example shows the review stage of an import. Reference the library project
and `Microsoft.Extensions.DependencyInjection` in the application. In a web app, register
`AddTransactionImport()` once at startup and inject the parsers and pipeline into the
upload handler. The statement and stored transaction below are synthetic.

```csharp
using Microsoft.Extensions.DependencyInjection;
using TyFi.TransactionImport;

using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
var file = new StatementFile("Date,Transaction Details,Funds Out,Funds In\n2025-03-04,Books,10.00,");
var readers = services.GetServices<IStatementReader>().Where(reader => reader.CanRead(file)).ToArray();
if (readers.Length != 1)
        throw new FormatException("Expected exactly one supported statement format.");

// Store raw.Format, raw.Header and each of raw.Records exactly as they are.
var raw = readers[0].Read(file);

// Parsing needs only the stored values, so it can be repeated later, for example after a parser fix.
var statement = services.GetServices<IStatementParser>().Single(parser => parser.Format == raw.Format).Parse(raw);

// The app has authorized the selected account and loaded its stored transactions.
const string account = "demo-chequing";
var context = new ImportContext(Account: account, Upload: "upload-002", TrustBankIds: false,
        Existing: [new StoredTransaction("tx-001", "upload-001",
                new Fingerprint(account, -10m, "Books", new DateOnly(2025, 3, 4)), null)]);
var drafts = statement.Transactions.Select(row => new TransactionDraft(row)).ToArray();
var review = services.GetRequiredService<EnrichmentPipeline>().Apply(drafts, context);
foreach (var draft in review)
        Console.WriteLine($"{draft.Transaction.Description}: {draft.DuplicateOf ?? "new"}");
```

Output: `Books: tx-001`. The outgoing amount became `-10.00`, and its fingerprint
matched a transaction from an earlier upload. The pipeline marks the new draft; it
does not delete it or change the original. The app decides what to commit after review.

For a mixed RBC export, group rows by `AccountHint`, resolve and authorize each target
account, and run enrichment separately with that account's `ImportContext`. A hint is
not permission to import. For OFX/ASO, `statement.ClosingBalance` is available separately
from the transactions. `statement.Institution` names the issuer so an app can tell apart
account numbers from different banks: the format name for CSV, the normalized `FI/ORG`
for OFX/ASO, and null when a statement does not identify one (including Mint). Register custom `IEnrichmentStep` implementations after
`AddTransactionImport()` to run them after duplicate detection.

Run `dotnet test tests/TyFi.TransactionImport.Tests` and
`dotnet pack src/TyFi.TransactionImport -c Release -o artifacts`. Only synthetic
fixtures belong in this repository.

## Consumer references and release

Consumers use a versioned `PackageReference` to `TyFi.TransactionImport` from nuget.org.
For unpublished changes, pack to a temporary local feed and test the resulting NuGet
package rather than depending on a sibling checkout.

Pull requests build and run the tests. Only version-tag pushes pack and publish. To release, configure a
nuget.org trusted publishing policy for the `TyFi-Consulting/transaction-import`
repository and the `release.yml` workflow, and set the GitHub Actions variable
`NUGET_USER` to the matching NuGet username. Push a version tag (for example
`v0.1.0`) on the reviewed commit. The tag supplies the package version; the publish
job uses a short-lived OIDC credential, not a stored API key.