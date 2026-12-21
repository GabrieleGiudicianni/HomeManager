using HomeManager.Domain.Entities;
using HomeManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HomeManager.Infrastructure;

/// <summary>
/// Main application DbContext, including ASP.NET Core Identity tables.
/// </summary>
public sealed class HomeManagerDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public HomeManagerDbContext(DbContextOptions<HomeManagerDbContext> options)
        : base(options)
    {
    }

    public DbSet<House> Houses => Set<House>();

    public DbSet<HouseMember> HouseMembers => Set<HouseMember>();

    public DbSet<Invitation> Invitations => Set<Invitation>();

    public DbSet<Chore> Chores => Set<Chore>();

    public DbSet<ChoreCompletion> ChoreCompletions => Set<ChoreCompletion>();

    public DbSet<ShoppingItem> ShoppingItems => Set<ShoppingItem>();

    public DbSet<FinanceEntry> FinanceEntries => Set<FinanceEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.DisplayName)
                .HasMaxLength(50)
                .IsRequired();
        });

        builder.Entity<House>(house =>
        {
            house.Property(h => h.Name)
                .HasMaxLength(100)
                .IsRequired();

            house.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(h => h.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            house.HasMany(h => h.Members)
                .WithOne(m => m.House)
                .HasForeignKey(m => m.HouseId)
                .OnDelete(DeleteBehavior.Cascade);

            house.HasMany(h => h.Invitations)
                .WithOne(i => i.House)
                .HasForeignKey(i => i.HouseId)
                .OnDelete(DeleteBehavior.Cascade);

            house.HasMany(h => h.Chores)
                .WithOne(c => c.House)
                .HasForeignKey(c => c.HouseId)
                .OnDelete(DeleteBehavior.Cascade);

            house.HasMany(h => h.ShoppingItems)
                .WithOne(i => i.House)
                .HasForeignKey(i => i.HouseId)
                .OnDelete(DeleteBehavior.Cascade);

            house.HasMany(h => h.FinanceEntries)
                .WithOne(e => e.House)
                .HasForeignKey(e => e.HouseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HouseMember>(member =>
        {
            member.HasKey(m => new { m.HouseId, m.UserId });

            member.Property(m => m.Role)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            member.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Invitation>(invitation =>
        {
            invitation.Property(i => i.CodeHash)
                .HasMaxLength(64)
                .IsRequired();

            invitation.HasIndex(i => i.CodeHash)
                .IsUnique();

            invitation.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(i => i.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            invitation.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(i => i.UsedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Chore>(chore =>
        {
            chore.Property(c => c.Title)
                .HasMaxLength(100)
                .IsRequired();

            chore.Property(c => c.Notes)
                .HasMaxLength(500);

            chore.Property(c => c.Recurrence)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            chore.Property(c => c.Priority)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            chore.Property(c => c.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            chore.HasIndex(c => new { c.HouseId, c.DueDate });

            chore.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(c => c.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            chore.HasMany(c => c.Completions)
                .WithOne(cc => cc.Chore)
                .HasForeignKey(cc => cc.ChoreId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ChoreCompletion>(completion =>
        {
            completion.HasIndex(cc => new { cc.ChoreId, cc.CompletedAt });

            completion.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(cc => cc.CompletedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ShoppingItem>(item =>
        {
            item.Property(i => i.Name)
                .HasMaxLength(100)
                .IsRequired();

            item.Property(i => i.Quantity)
                .HasMaxLength(50);

            item.HasIndex(i => new { i.HouseId, i.IsPurchased });

            item.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(i => i.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FinanceEntry>(entry =>
        {
            entry.Property(e => e.Type)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entry.Property(e => e.Amount)
                .HasPrecision(18, 2);

            entry.Property(e => e.Description)
                .HasMaxLength(200)
                .IsRequired();

            entry.Property(e => e.Category)
                .HasMaxLength(50)
                .IsRequired();

            entry.HasIndex(e => new { e.HouseId, e.Date });

            entry.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
