using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Tests;

public class TenantIsolationTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    [Fact]
    public async Task A_gym_reads_only_its_own_records()
    {
        var (a, b) = (await database.AddGym(), await database.AddGym());
        var memberA = await database.AddMember(a.Id);
        var memberB = await database.AddMember(b.Id);

        await using var db = database.Open(a.Id);

        Assert.Equal([memberA.Id], await db.Members.Select(m => m.Id).ToListAsync());
        Assert.Null(await db.Members.FindAsync(memberB.Id));
        Assert.Equal([a.Id], await db.Gyms.Select(g => g.Id).ToListAsync());
        Assert.Equal([memberA.UserId], await db.Users.Select(u => u.Id).ToListAsync());
    }

    [Fact]
    public async Task Without_a_gym_no_gym_records_are_visible()
    {
        await database.AddMember((await database.AddGym()).Id);
        await using var db = database.Open();
        Assert.Empty(await db.Members.ToListAsync());
        Assert.NotEmpty(await db.Members.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Without_a_gym_gym_records_cannot_be_saved()
    {
        await using var db = database.Open();
        db.Branches.Add(new Branch { Name = "Orphan" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task New_records_get_the_current_gym_including_children()
    {
        var gym = await database.AddGym();
        var member = await database.AddMember(gym.Id);
        await using var db = database.Open(gym.Id);
        var plan = new WorkoutPlan
        {
            MemberId = member.Id, Name = "Strength", StartsOn = new DateOnly(2026, 1, 1),
            Exercises = [new WorkoutExercise { Name = "Squat", Day = DayOfWeek.Monday, Sets = 5, Reps = 5 }],
        };
        db.WorkoutPlans.Add(plan);
        await db.SaveChangesAsync();

        Assert.Equal(gym.Id, plan.GymId);
        Assert.Equal(gym.Id, plan.Exercises[0].GymId);
    }

    [Fact]
    public async Task Another_gyms_id_is_refused()
    {
        var (a, b) = (await database.AddGym(), await database.AddGym());
        await using var db = database.Open(a.Id);
        db.Branches.Add(new Branch { Name = "Planted", GymId = b.Id });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Another_gyms_record_cannot_be_changed_or_deleted()
    {
        var (a, b) = (await database.AddGym(), await database.AddGym());
        var branch = (await database.AddMember(b.Id)).Branch;

        await using (var db = database.Open(a.Id))
        {
            db.Branches.Update(branch);
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }
        await using (var db = database.Open(a.Id))
        {
            db.Branches.Remove(branch);
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task An_admin_cannot_create_a_user_in_another_gym()
    {
        var (a, b) = (await database.AddGym(), await database.AddGym());
        await using var db = database.Open(a.Id);
        db.Users.Add(new AppUser { Email = "x@example.com", FullName = "X", Role = UserRole.Admin, GymId = b.Id });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task The_database_refuses_a_link_to_another_gyms_member()
    {
        var (a, b) = (await database.AddGym(), await database.AddGym());
        var memberA = await database.AddMember(a.Id);
        var memberB = await database.AddMember(b.Id);
        await using var db = database.Open(a.Id);
        db.Attendances.Add(new Attendance { MemberId = memberB.Id, BranchId = memberA.BranchId, CheckInAt = DateTime.UtcNow });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task The_database_refuses_a_super_admin_inside_a_gym()
    {
        var gym = await database.AddGym();
        await Assert.ThrowsAsync<DbUpdateException>(() => database.AddUser(UserRole.SuperAdmin, gym.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => database.AddUser(UserRole.Admin));
    }

    [Fact]
    public async Task Dates_times_and_money_survive_a_round_trip()
    {
        var gym = await database.AddGym();
        var member = await database.AddMember(gym.Id);
        var checkIn = new DateTime(2026, 3, 1, 23, 30, 0, DateTimeKind.Utc);
        await using (var db = database.Open(gym.Id))
        {
            db.Attendances.Add(new Attendance { MemberId = member.Id, BranchId = member.BranchId, CheckInAt = checkIn });
            db.DietPlans.Add(new DietPlan
            {
                MemberId = member.Id, Name = "Cut", StartsOn = new DateOnly(2026, 3, 1),
                Meals = [new DietMeal { Name = "Breakfast", EatAt = new TimeOnly(7, 45), Items = "Eggs" }],
            });
            db.Expenses.Add(new Expense { Amount = 1234.56m, Category = ExpenseCategory.Rent, SpentOn = new DateOnly(2026, 3, 1) });
            await db.SaveChangesAsync();
        }

        await using var read = database.Open(gym.Id);
        var attendance = await read.Attendances.SingleAsync();
        Assert.Equal(checkIn, attendance.CheckInAt);
        Assert.Equal(DateTimeKind.Utc, attendance.CheckInAt.Kind);
        var diet = await read.DietPlans.Include(d => d.Meals).SingleAsync();
        Assert.Equal(new DateOnly(2026, 3, 1), diet.StartsOn);
        Assert.Equal(new TimeOnly(7, 45), diet.Meals.Single().EatAt);
        Assert.Equal(1234.56m, (await read.Expenses.SingleAsync()).Amount);
    }
}
