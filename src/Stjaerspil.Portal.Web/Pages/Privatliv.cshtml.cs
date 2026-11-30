using Markdig;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Stjaerspil.Portal.Web.Pages;

public sealed class PrivatlivModel : PageModel
{
    private static readonly Lazy<string> Rendered = new(() =>
    {
        using var stream = typeof(PrivatlivModel).Assembly.GetManifestResourceStream("Stjaerspil.Portal.Web.Content.privatliv.md")
            ?? throw new InvalidOperationException("privatliv.md mangler");
        using var reader = new StreamReader(stream);
        // DisableHtml: teksten må ikke kunne indeholde rå HTML.
        var pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();
        return Markdown.ToHtml(reader.ReadToEnd(), pipeline);
    });

    public string Html => Rendered.Value;
}
