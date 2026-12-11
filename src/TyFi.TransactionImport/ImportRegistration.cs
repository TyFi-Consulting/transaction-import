using Microsoft.Extensions.DependencyInjection;

namespace TyFi.TransactionImport;

/// <summary>
/// Registers the supported statement formats and their shared enrichment pipeline.
/// </summary>
public static class ImportRegistration
{
    /// <summary>
    /// Registers readers, parsers and enrichment steps with fingerprinting before duplicate detection.
    /// </summary>
    /// <param name="services">The application's dependency injection registrations.</param>
    /// <returns>The same collection for further registrations.</returns>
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
        .AddSingleton<IStatementParser, MintParser>()
        .AddSingleton<IEnrichmentStep, FingerprintStep>()
        .AddSingleton<IEnrichmentStep, DuplicateStep>()
        .AddTransient<EnrichmentPipeline>()
        .AddTransient<IEnrichmentPipeline, EnrichmentPipeline>();
}
