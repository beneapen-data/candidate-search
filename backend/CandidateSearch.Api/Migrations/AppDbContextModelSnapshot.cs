using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using CandidateSearch.Api.Data;

#nullable disable

namespace CandidateSearch.Api.Migrations;

[DbContext(typeof(AppDbContext))]
partial class AppDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "8.0.11")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

        modelBuilder.Entity("CandidateSearch.Api.Models.Candidate", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("integer").HasColumnName("id");
            NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

            b.Property<DateTime>("CreatedAt").HasColumnType("timestamp with time zone").HasColumnName("created_at");
            b.Property<DateOnly?>("DateOfBirth").HasColumnType("date").HasColumnName("date_of_birth");
            b.Property<string>("Education").HasMaxLength(40).HasColumnType("character varying(40)").HasColumnName("education");
            b.Property<string>("Email").IsRequired().HasMaxLength(254).HasColumnType("character varying(254)").HasColumnName("email");
            b.Property<string>("Gender").HasMaxLength(20).HasColumnType("character varying(20)").HasColumnName("gender");
            b.Property<DateTime?>("LastLoginAt").HasColumnType("timestamp with time zone").HasColumnName("last_login_at");
            b.Property<string>("Location").HasMaxLength(120).HasColumnType("character varying(120)").HasColumnName("location");
            b.Property<string>("Name").IsRequired().HasMaxLength(120).HasColumnType("character varying(120)").HasColumnName("name");
            b.Property<string>("PasswordHash").IsRequired().HasMaxLength(100).HasColumnType("character varying(100)").HasColumnName("password_hash");

            b.HasKey("Id");
            b.HasIndex("CreatedAt");
            b.HasIndex("DateOfBirth");
            b.HasIndex("Education");
            b.HasIndex("Email").IsUnique();
            b.HasIndex("Gender");
            b.HasIndex("LastLoginAt");

            b.ToTable("candidates");
        });
#pragma warning restore 612, 618
    }
}
