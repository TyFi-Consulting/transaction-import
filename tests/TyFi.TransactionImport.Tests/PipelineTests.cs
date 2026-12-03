using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TyFi.TransactionImport.Tests;

public class PipelineTests
{
    [Theory]
    [InlineData("previous", false, "changed-id", "Test purchase", "target", true)]
    [InlineData("previous", true, "changed-id", "Test purchase", "target", false)]
    [InlineData("previous", true, null, "Test purchase", "target", true)]
    [InlineData("current", false, null, "Test purchase", "target", false)]
    [InlineData("previous", true, "original-id", "Changed description", "target", true)]
    [InlineData("previous", false, "original-id", "Test purchase", "other", false)]
    public void Registered_steps_mark_only_matching_drafts(string upload, bool trust, string? bankId,
        string storedDescription, string account, bool duplicate)
    {
        using var services = new ServiceCollection().AddTransactionImport().BuildServiceProvider();
        var date = new DateOnly(2025, 1, 1);
        var draft = new TransactionDraft(new(date, -10m, "CAD", "Test - purchase", bankId, "synthetic"));
        var stored = new StoredTransaction("original", upload, new(account, -10m, storedDescription, date), "original-id");
        var result = services.GetRequiredService<EnrichmentPipeline>().Apply([draft, draft], new("target", "current", trust, [stored]));
        Assert.Equal(2, result.Count);
        Assert.All(result, item => Assert.Equal(duplicate ? "original" : null, item.DuplicateOf));
        Assert.Null(draft.Fingerprint);
    }
}