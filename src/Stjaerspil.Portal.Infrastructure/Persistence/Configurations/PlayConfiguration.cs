using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Infrastructure.Persistence.Configurations;

internal sealed class SavedStateConfiguration : IEntityTypeConfiguration<SavedState>
{
    public void Configure(EntityTypeBuilder<SavedState> b)
    {
        b.ToTable("saved_states");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property(s => s.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(s => s.Name).HasMaxLength(SavedState.MaxNameLength).IsRequired();
        // Uigennemsigtig JSON fra spillet, gemt som tekst så den kommer uændret tilbage.
        b.Property(s => s.Data).HasColumnType("text").IsRequired();
        b.HasIndex(s => new { s.ProfileId, s.Game, s.Name }).IsUnique();
        // Privat tilstand slettes sammen med profilen (og dermed kontoen).
        b.HasOne<Profile>().WithMany().HasForeignKey(s => s.ProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ShowcaseConfiguration : IEntityTypeConfiguration<Showcase>
{
    public void Configure(EntityTypeBuilder<Showcase> b)
    {
        b.ToTable("showcases");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property(s => s.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(s => s.Data).HasColumnType("text").IsRequired();
        b.Property(s => s.PreviewType).HasMaxLength(32);
        // Ét vindue pr. profil pr. spil.
        b.HasIndex(s => new { s.ProfileId, s.Game }).IsUnique();
        b.HasIndex(s => new { s.Game, s.UpdatedAt });
        b.HasOne<Profile>().WithMany().HasForeignKey(s => s.ProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class GreetingConfiguration : IEntityTypeConfiguration<Greeting>
{
    public void Configure(EntityTypeBuilder<Greeting> b)
    {
        b.ToTable("greetings");
        b.HasKey(g => g.Id);
        b.Property(g => g.Id).ValueGeneratedNever();
        b.Property(g => g.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(g => g.Code).HasMaxLength(Greeting.MaxCodeLength).IsRequired();
        b.Property(g => g.Kind).HasMaxLength(Greeting.MaxCodeLength).IsRequired();
        // Modtagerens indbakke: nyeste hilsner til et vindue.
        b.HasIndex(g => new { g.ShowcaseId, g.CreatedAt });
        // Højst én hilsen af hver art pr. afsender pr. vindue pr. dag (det samlede loft pr. dag styres i ShowcaseService).
        b.HasIndex(g => new { g.ShowcaseId, g.SenderProfileId, g.Day, g.Kind }).IsUnique();
        b.HasIndex(g => g.SenderProfileId);
        b.HasIndex(g => g.CreatedAt);
        b.HasOne<Showcase>().WithMany().HasForeignKey(g => g.ShowcaseId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Profile>().WithMany().HasForeignKey(g => g.SenderProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ScoreConfiguration : IEntityTypeConfiguration<Score>
{
    public void Configure(EntityTypeBuilder<Score> b)
    {
        b.ToTable("scores");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property(s => s.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(s => s.Level).HasDefaultValue(0);
        // Én bedste runde pr. profil pr. spil og bane.
        b.HasIndex(s => new { s.ProfileId, s.Game, s.Level }).IsUnique();
        // Ranglisten: flest point først, ved lige mange den der kom først.
        b.HasIndex(s => new { s.Game, s.Level, s.Points, s.AchievedAt });
        b.HasOne<Profile>().WithMany().HasForeignKey(s => s.ProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StarCountConfiguration : IEntityTypeConfiguration<StarCount>
{
    public void Configure(EntityTypeBuilder<StarCount> b)
    {
        b.ToTable("star_counts");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property(s => s.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        // Ét tal pr. profil pr. spil.
        b.HasIndex(s => new { s.ProfileId, s.Game }).IsUnique();
        b.HasOne<Profile>().WithMany().HasForeignKey(s => s.ProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class GameRoundConfiguration : IEntityTypeConfiguration<GameRound>
{
    public void Configure(EntityTypeBuilder<GameRound> b)
    {
        b.ToTable("game_rounds");
        b.HasKey(r => r.Id);
        b.Property(r => r.Id).ValueGeneratedNever();
        b.Property(r => r.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(r => r.Trophy).HasMaxLength(GameRound.MaxTrophyLength);
        b.Property(r => r.Platform).HasMaxLength(Platform.MaxLength);
        // Statistik pr. spil over tid, og "seneste runde fra enheden" mod gentagelser.
        b.HasIndex(r => new { r.Game, r.CreatedAt });
        b.HasIndex(r => new { r.DeviceId, r.CreatedAt });
        b.HasIndex(r => r.CreatedAt);
        // Slettes profilen, bliver runderne (til statistikken), men uden profil.
        b.HasOne<Profile>().WithMany().HasForeignKey(r => r.ProfileId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class GameVisitConfiguration : IEntityTypeConfiguration<GameVisit>
{
    public void Configure(EntityTypeBuilder<GameVisit> b)
    {
        b.ToTable("game_visits");
        b.HasKey(v => v.Id);
        b.Property(v => v.Id).ValueGeneratedNever();
        b.Property(v => v.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(v => v.Platform).HasMaxLength(Platform.MaxLength);
        // Statistik over en periode, og oprydning.
        b.HasIndex(v => v.StartedAt);
    }
}
