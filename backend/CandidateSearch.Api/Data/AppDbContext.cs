using CandidateSearch.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CandidateSearch.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Candidate> Candidates => Set<Candidate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Candidate>(e =>
        {
            e.ToTable("candidates");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("id");
            e.Property(c => c.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
            e.Property(c => c.PasswordHash).HasColumnName("password_hash").HasMaxLength(100).IsRequired();
            e.Property(c => c.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            e.Property(c => c.DateOfBirth).HasColumnName("date_of_birth");
            e.Property(c => c.Gender).HasColumnName("gender").HasMaxLength(20);
            e.Property(c => c.Location).HasColumnName("location").HasMaxLength(120);
            e.Property(c => c.Education).HasColumnName("education").HasMaxLength(40);
            e.Property(c => c.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
            e.Property(c => c.LastLoginAt).HasColumnName("last_login_at").HasColumnType("timestamp with time zone");

            e.HasIndex(c => c.Email).IsUnique();
            e.HasIndex(c => c.Education);
            e.HasIndex(c => c.Gender);
            e.HasIndex(c => c.DateOfBirth);
            e.HasIndex(c => c.CreatedAt);
            e.HasIndex(c => c.LastLoginAt);
        });
    }
}
