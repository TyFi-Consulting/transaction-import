using Microsoft.Extensions.DependencyInjection;

namespace TyFi.TransactionImport;

public sealed record Fingerprint(string Account, decimal Amount, string Description, DateOnly Date);
public sealed record StoredTransaction(string Id, string Upload, Fingerprint Fingerprint, string? BankTransactionId);
public sealed record ImportContext(string Account, string Upload, bool TrustBankIds, IReadOnlyList<StoredTransaction> Existing);
public sealed record TransactionDraft(ParsedTransaction Transaction, Fingerprint? Fingerprint = null,
    string? DuplicateOf = null, IReadOnlyList<string>? Suggestions = null);

public interface IEnrichmentStep
{
    IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context);
}

public sealed class FingerprintStep : IEnrichmentStep
{
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context) =>
        batch.Select(draft => draft with { Fingerprint = new(context.Account, draft.Transaction.Amount,
            draft.Transaction.Description.Replace(" - ", " "), draft.Transaction.Date) }).ToArray();
}

public sealed class DuplicateStep : IEnrichmentStep
{
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context)
    {
        var stored = context.Existing.Where(row => row.Fingerprint.Account == context.Account).ToArray();
        var byId = stored.Where(row => !string.IsNullOrWhiteSpace(row.BankTransactionId)).ToLookup(row => row.BankTransactionId);
        var byFingerprint = stored.ToLookup(row => row.Fingerprint);
        return batch.Select(draft =>
        {
            var fingerprint = draft.Fingerprint ?? throw new InvalidOperationException("Fingerprint step must run first.");
            var bankId = draft.Transaction.BankTransactionId;
            var match = byId[bankId].FirstOrDefault() ?? byFingerprint[fingerprint].FirstOrDefault(row =>
                row.Upload != context.Upload && (!context.TrustBankIds || string.IsNullOrWhiteSpace(bankId) ||
                    string.IsNullOrWhiteSpace(row.BankTransactionId)));
            return draft with { DuplicateOf = match?.Id };
        }).ToArray();
    }
}

public sealed class EnrichmentPipeline(IEnumerable<IEnrichmentStep> steps)
{
    public IReadOnlyList<TransactionDraft> Apply(IReadOnlyList<TransactionDraft> batch, ImportContext context) =>
        steps.Aggregate(batch, (current, step) => step.Apply(current, context));
}

public static class ImportRegistration
{
    public static IServiceCollection AddTransactionImport(this IServiceCollection services) => services
        .AddSingleton<IAmountParser, AmountParser>()
        .AddSingleton<IStatementDateParser, StatementDateParser>()
        .AddSingleton<IStatementReader, OfxReader>()
        .AddSingleton<IStatementReader, RbcReader>()
        .AddSingleton<IStatementReader, SimpliiReader>()
        .AddSingleton<IStatementReader, TangerineReader>()
        .AddSingleton<IStatementReader, PayPalReader>()
        .AddSingleton<IStatementParser, OfxParser>()
        .AddSingleton<IStatementParser, RbcParser>()
        .AddSingleton<IStatementParser, SimpliiParser>()
        .AddSingleton<IStatementParser, TangerineParser>()
        .AddSingleton<IStatementParser, PayPalParser>()
        .AddSingleton<IEnrichmentStep, FingerprintStep>()
        .AddSingleton<IEnrichmentStep, DuplicateStep>()
        .AddTransient<EnrichmentPipeline>();
}