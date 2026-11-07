using Bbone.Application;

namespace Bbone.Api.Routing;

public static class HomeEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/home", (HomeOverviewQueries queries, CancellationToken cancellationToken) => queries.GetAsync(cancellationToken))
            .WithTags("Home")
            .WithSummary("Nội dung trang chủ và lịch khám tiếp theo");
    }
}
