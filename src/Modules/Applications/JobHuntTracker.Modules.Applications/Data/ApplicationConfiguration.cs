using JobHuntTracker.Modules.Applications.Domain.Applications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobHuntTracker.Modules.Applications.Data;

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> builder)
    {
        builder.ToTable("applications");
        builder.HasKey(application => application.Id).HasName("pk_applications");

        builder.Property(application => application.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(application => application.Company)
            .HasColumnName("company")
            .HasMaxLength(Application.CompanyMaxLength);

        builder.Property(application => application.Position)
            .HasColumnName("position")
            .HasMaxLength(Application.PositionMaxLength);

        builder.Property(application => application.JobDescription)
            .HasColumnName("job_description")
            .HasMaxLength(Application.JobDescriptionMaxLength);

        builder.Property(application => application.IsB2B)
            .HasColumnName("is_b2b");

        builder.Property(application => application.IsInSerbia)
            .HasColumnName("is_in_serbia");

        builder.Property(application => application.ExpectedSalary)
            .HasColumnName("expected_salary")
            .HasMaxLength(Application.ExpectedSalaryMaxLength);

        builder.Property(application => application.SalaryRange)
            .HasColumnName("salary_range")
            .HasMaxLength(Application.SalaryRangeMaxLength);

        builder.Property(application => application.Conclusion)
            .HasColumnName("conclusion")
            .HasMaxLength(Application.ConclusionMaxLength);

        builder.Property(application => application.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(application => application.CreatedAtUtc)
            .HasColumnName("created_at_utc");
    }
}
