using Budgeting.Api.Accounts;
using Budgeting.Api.Categories;
using Budgeting.Api.Common;
using Budgeting.Api.Goals;
using Budgeting.Api.Investments;
using Budgeting.Api.Recurring;
using Budgeting.Api.Retirement;
using Budgeting.Api.Transactions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Budgeting.Api.Data;

internal sealed class AppDb(DbContextOptions<AppDb> options) : IdentityUserContext<IdentityUser>(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        // Names survive someone reordering an enum. Numbers would silently change meaning.
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.OnModelCreating(builder);
        Owned<Account>(builder);
        Describe(Owned<Transaction>(builder));
        Describe(Owned<RecurringItem>(builder));
        Describe(Owned<Goal>(builder));
        Describe(Owned<Holding>(builder));
        Owned<CategoryLimit>(builder).HasIndex(limit => new { limit.UserId, limit.Category }).IsUnique();
        Owned<RetirementPlan>(builder).HasIndex(plan => plan.UserId).IsUnique();
    }

    private static EntityTypeBuilder<T> Owned<T>(ModelBuilder builder)
        where T : class, IOwned
    {
        EntityTypeBuilder<T> entity = builder.Entity<T>();
        // Ids are made in code. Unless EF knows that, it takes a new row that has an id for one to update.
        entity.Property(row => row.Id).ValueGeneratedNever();
        entity.HasOne<IdentityUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
        return entity;
    }

    private static void Describe(EntityTypeBuilder<Transaction> entity)
    {
        entity.HasIndex(entry => new { entry.UserId, entry.Date });
        entity.HasIndex(entry => new { entry.RecurringItemId, entry.ScheduledFor }).IsUnique();
        entity.HasIndex(entry => new { entry.UserId, entry.ImportKey }).IsUnique();
        entity.HasOne<Account>().WithMany().HasForeignKey(entry => entry.AccountId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Account>().WithMany().HasForeignKey(entry => entry.ToAccountId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<RecurringItem>().WithMany().HasForeignKey(entry => entry.RecurringItemId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void Describe(EntityTypeBuilder<RecurringItem> entity)
    {
        entity.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Account>().WithMany().HasForeignKey(item => item.ToAccountId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void Describe(EntityTypeBuilder<Goal> entity) =>
        entity.HasOne<Account>().WithMany().HasForeignKey(goal => goal.AccountId).OnDelete(DeleteBehavior.Restrict);

    private static void Describe(EntityTypeBuilder<Holding> entity) =>
        entity.HasOne<Account>().WithMany().HasForeignKey(holding => holding.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
}
