using Microsoft.Extensions.DependencyInjection;

namespace TyFi.TransactionImport;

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
        .AddTransient<EnrichmentPipeline>()
        .AddTransient<IEnrichmentPipeline, EnrichmentPipeline>();
}
