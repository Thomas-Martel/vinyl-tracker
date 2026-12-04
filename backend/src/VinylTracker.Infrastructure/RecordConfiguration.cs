using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VinylTracker.Domain;

namespace VinylTracker.Infrastructure;

/// <summary>Maps <see cref="Record"/> to table <c>records</c> (data-model.md, "Persistence").</summary>
internal sealed class RecordConfiguration : IEntityTypeConfiguration<Record>
{
    public void Configure(EntityTypeBuilder<Record> builder)
    {
        builder.ToTable("records");

        builder.HasKey(r => r.Id).HasName("pk_records");
        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(r => r.Artist).HasColumnName("artist").HasMaxLength(200).IsRequired();
        builder.Property(r => r.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(r => r.Year).HasColumnName("year");
        builder.Property(r => r.Format).HasColumnName("format").HasMaxLength(10).HasConversion<string>();
        builder.Property(r => r.Country).HasColumnName("country").HasMaxLength(100);
        builder.Property(r => r.CatalogNumber).HasColumnName("catalog_number").HasMaxLength(50);
        builder.Property(r => r.Note).HasColumnName("note").HasMaxLength(2000);
        builder.Property(r => r.AddedAt).HasColumnName("added_at").IsRequired();

        builder.HasIndex(r => r.AddedAt).HasDatabaseName("ix_records_added_at");
    }
}
