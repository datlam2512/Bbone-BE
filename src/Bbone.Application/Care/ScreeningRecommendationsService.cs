using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class ScreeningRecommendationsService(IBboneDb database, IActor actor)
{
    public async Task<object> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = Guard.Found(await database.ScreeningResults.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken));
        var definition = Guard.Found(await database.ScreeningDefinitions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == result.DefinitionId, cancellationToken));
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var answers = JsonSerializer.Deserialize<Dictionary<string, string>>(result.AnswersJson, json)!;
        var rule = ScreeningEngine.Assess(JsonSerializer.Deserialize<ScreeningRule[]>(definition.RulesJson, json)!, answers);
        var serviceIds = rule.ServiceIds ?? [];
        var slugs = rule.ArticleSlugs ?? [];
        return new
        {
            result.Id, result.Revision, result.Level, result.AdviceSnapshot, rule.Priority,
            services = await database.ClinicServices.AsNoTracking().Where(x => serviceIds.Contains(x.Id) && x.Active &&
                database.Clinics.Any(c => c.Id == x.ClinicId && c.Active)).ToListAsync(cancellationToken),
            articles = await database.Articles.AsNoTracking().Where(x => slugs.Contains(x.Slug) && x.Published)
                .Select(x => new ArticlePreview(x.Id, x.Title, x.Slug, x.Category, x.CoverImageUrl)).ToListAsync(cancellationToken)
        };
    }
}

