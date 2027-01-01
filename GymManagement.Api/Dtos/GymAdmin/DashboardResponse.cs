namespace GymManagement.Api.Dtos;

/// <summary>
/// A null figure means the Admin's role has no access to its area. Members and ActiveMemberships have no earlier
/// figure, because the database does not record when somebody became inactive.
/// </summary>
public record DashboardResponse(int? Members, int? ActiveMemberships, Stat? CheckIns, Stat? Revenue, Stat? Expenses,
    List<TrendDay>? Trend, List<PlanShare>? Plans, List<Activity> Activity, TodayCounts Today, ToDo ToDo);
