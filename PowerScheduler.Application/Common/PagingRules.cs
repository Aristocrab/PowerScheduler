namespace PowerScheduler.Application.Common;

public static class PagingRules
{
    public const int MinPage = 1;
    public const int MinPageSize = 1;
    public const int MaxPageSize = 100;

    public static int ClampPage(int page) => Math.Max(page, MinPage);

    public static int ClampPageSize(int pageSize) => Math.Clamp(pageSize, MinPageSize, MaxPageSize);

    public static int Skip(int page, int pageSize) => (ClampPage(page) - 1) * ClampPageSize(pageSize);
}
