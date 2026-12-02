using AIAcademy.Core.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AIAcademy.Core.ValueObjects;

namespace AIAcademy.Core.Persistence.EfCore
{
    // Maps the robot class hierarchy to one table (TPH: Table Per Hierarchy).
    public class RobotTeacherConfiguration : IEntityTypeConfiguration<RobotTeacher>
    {
        public void Configure(EntityTypeBuilder<RobotTeacher> builder)
        {
            builder.ToTable("Robots", table =>
            {
                table.HasCheckConstraint("CK_Robots_BatteryLevel", "[BatteryLevel] BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_Robots_ReactionCount", "[ReactionCount] >= 0");
            });

            builder.HasKey(r => r.Id);
            builder.Property(r => r.Id).ValueGeneratedNever();   // IDs come from the domain, not from the database

            builder.Property(r => r.Name).HasMaxLength(100).IsRequired();
            builder.Property(r => r.BatteryLevel);
            builder.Property(r => r.ReactionCount);
            // Value object stored as a plain text column
            builder.Property(r => r.Group)
                .HasConversion(g => g.Value, v => new GroupName(v))
                .HasMaxLength(GroupName.MaxLength)
                .IsRequired();

            // TPH discriminator: the "Type" column tells EF which class to create for each row.
            // Values are taken from WorldFactory, so the type list exists only in one place.
            var discriminator = builder.HasDiscriminator<string>("Type");
            foreach (var entry in WorldFactory.CreateEmpty())
                discriminator.HasValue(entry.RobotType, entry.Name);
        }
    }
}
