using CandidateSearch.Api.Models;
using CandidateSearch.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace CandidateSearch.Api.Data;

/// <summary>Deterministic demo data. Every seeded account's password is Password@123.</summary>
public static class DbSeeder
{
    private static readonly string[] First =
        { "Anjali", "Rahul", "Priya", "Arjun", "Meera", "Vishnu", "Sneha", "Kiran", "Divya", "Nikhil", "Asha", "Rohan", "Lakshmi", "Aditya", "Nithya", "Sanjay", "Fathima", "Ravi", "Maya", "Varun" };
    private static readonly string[] Last =
        { "Nair", "Menon", "Pillai", "Kumar", "Sharma", "Iyer", "Thomas", "Varma", "Reddy", "Das" };
    private static readonly string[] Cities =
        { "Kochi", "Kochi", "Thiruvananthapuram", "Kozhikode", "Thrissur", "Bengaluru", "Chennai", "Hyderabad", "Mumbai", "Pune" };

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Candidates.AnyAsync()) return;

        var rng = new Random(42);
        var hash = BCrypt.Net.BCrypt.HashPassword("Password@123"); // hashed once, reused for every demo row
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var people = new List<Candidate>();

        people.Add(new Candidate
        {
            Email = "demo@example.com", PasswordHash = hash, Name = "Demo Recruiter",
            DateOfBirth = today.AddYears(-30), Gender = "Other", Location = "Kochi",
            Education = "MBA", CreatedAt = now.AddDays(-200)
        });

        for (var i = 0; i < 250; i++)
        {
            var first = First[rng.Next(First.Length)];
            var last = Last[rng.Next(Last.Length)];
            var created = now.AddDays(-rng.Next(1, 150)).AddMinutes(-rng.Next(0, 1440));
            people.Add(new Candidate
            {
                Email = $"{first}.{last}.{i}@example.com".ToLowerInvariant(),
                PasswordHash = hash,
                Name = $"{first} {last}",
                DateOfBirth = today.AddYears(-rng.Next(21, 46)).AddDays(-rng.Next(0, 365)),
                Gender = rng.Next(100) < 48 ? "Female" : rng.Next(100) < 96 ? "Male" : "Other",
                Location = Cities[rng.Next(Cities.Length)],
                Education = EducationCatalog.All[rng.Next(EducationCatalog.All.Length)],
                CreatedAt = created,
                // ~25% have never logged in
                LastLoginAt = rng.Next(100) < 25 ? null : created.AddDays(rng.Next(0, (int)Math.Max(1, (now - created).TotalDays)))
            });
        }

        db.Candidates.AddRange(people);
        await db.SaveChangesAsync();
    }
}
