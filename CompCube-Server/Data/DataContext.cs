using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;
using CompCube_Server.Data.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CompCube_Server.Data;

public class DataContext(DbContextOptions<DataContext> options) : DbContext(options)
{
    public DbSet<Beatmap> Beatmaps => Set<Beatmap>();
    public DbSet<CompetetiveStatistics> CompetitiveStatistics => Set<CompetetiveStatistics>();
    public DbSet<MatchRound> MatchRounds => Set<MatchRound>();
    public DbSet<MatchInfo> MatchData => Set<MatchInfo>();
    public DbSet<Pool> Pools => Set<Pool>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Score> Scores => Set<Score>();
    public DbSet<UserFlair> UserFlairs => Set<UserFlair>();
    public DbSet<AuthenticationToken> AuthTokens => Set<AuthenticationToken>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PooledBeatmap> PooledBeatmaps => Set<PooledBeatmap>();
    public DbSet<MatchHand> MatchHands => Set<MatchHand>();
    public DbSet<PlayerReport> PlayerReports => Set<PlayerReport>();
    public DbSet<BeatmapSuggestion> BeatmapSuggestions => Set<BeatmapSuggestion>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.ConfigureWarnings(builder =>
        {
            builder.Log(RelationalEventId.PendingModelChangesWarning);
        });
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MatchHand>(entity =>
        {
            entity.ToTable("match_hands");

            entity.HasMany(p => p.InitialCards).WithMany();
            entity.HasMany(p => p.FinalCards).WithMany();
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
        });

        modelBuilder.Entity<PlayerReport>(entity =>
        {
            entity.ToTable("reports");

            entity.HasOne(p => p.AssociatedMatch)
                .WithOne().HasForeignKey<PlayerReport>(p => p.AssociatedMatchGuid)
                .OnDelete(DeleteBehavior.NoAction);
            
            entity.HasOne(p => p.Reporter)
                .WithOne()
                .HasForeignKey<PlayerReport>(p => p.ReporterGuid)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(p => p.Target)
                .WithOne()
                .HasForeignKey<PlayerReport>(p => p.TargetGuid)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BeatmapSuggestion>(entity =>
        {
            entity.ToTable("beatmap_suggestions");

            entity.HasOne(p => p.Suggester)
                .WithMany()
                .HasForeignKey(p => p.SuggesterGuid)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        modelBuilder.Entity<AuthenticationToken>(entity =>
        {
            entity.ToTable("oauth_states");
        });

        modelBuilder.Entity<PooledBeatmap>(entity =>
        {
            entity.ToTable("pooled_beatmaps");
        });
        
        modelBuilder.Entity<Beatmap>(entity =>
        {
            entity.ToTable("beatmaps");
        });
        
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");

            entity.Property(u => u.Permissions).HasDefaultValue(new List<string>());
        });

        modelBuilder.Entity<Pool>(entity =>
        { 
            entity.ToTable("pools");
        });

        modelBuilder.Entity<Score>(entity =>
        {
            entity.ToTable("scores");

            entity.HasOne(p => p.Beatmap)
                .WithMany(p => p.Scores)
                .HasForeignKey(p => p.BeatmapGuid)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(p => p.Owner)
                .WithMany(p => p.Scores)
                .HasForeignKey(p => p.OwnerGuid)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CompetetiveStatistics>(entity =>
        {
            entity.ToTable("competetive_statistics");
            
            entity.HasOne(p => p.User)
                .WithMany(p => p.CompetetiveStatistics)
                .HasForeignKey(p => p.UserGuid)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MatchRound>(entity =>
        {
            entity.ToTable("match_rounds");

            entity.HasOne(p => p.BlueScore)
                .WithOne()
                .HasForeignKey<MatchRound>(p => p.BlueScoreGuid)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(p => p.RedScore)
                .WithOne()
                .HasForeignKey<MatchRound>(p => p.RedScoreGuid)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(p => p.Match)
                .WithMany(p => p.Rounds)
                .HasForeignKey(p => p.MatchGuid)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.PickedMap)
                .WithMany(p => p.MatchRounds)
                .HasForeignKey(p => p.PickedMapGuid)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MatchInfo>(entity =>
        {
            entity.ToTable("matches");
            
            entity.HasOne(p => p.BluePlayerHand)
                .WithOne()
                .HasForeignKey<MatchInfo>(p => p.BluePlayerHandGuid)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(p => p.RedPlayerHand)
                .WithOne()
                .HasForeignKey<MatchInfo>(p => p.RedPlayerHandGuid)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(p => p.Rounds)
                .WithOne(p => p.Match)
                .HasForeignKey(p => p.MatchGuid)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.BluePlayer)
                .WithMany(p => p.MatchesAsBlue)
                .HasForeignKey(p => p.BluePlayerGuid)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(p => p.RedPlayer)
                .WithMany(p => p.MatchesAsRed)
                .HasForeignKey(p => p.RedPlayerGuid)
                .OnDelete(DeleteBehavior.SetNull);
            
            
        });

        modelBuilder.Entity<UserFlair>(entity =>
        {
            entity.ToTable("user_flairs");
        });

        modelBuilder.Entity<User>().HasData(new User
        {
            Guid = "00000000-0000-0000-0000-000000000000",
            Username = "Béla",
            AvatarUrl = "https://cdn.beatkhana.com/view/d8d943968d33a36b00841583ec404c46.jpg",
            Banned = false,
            BeatKhanaId = "bd4e7d4a-dcf0-484c-a065-bbccc78a064b",
            PlatformId = "76561199003743737",
            Country = "",
            Created = DateTimeOffset.UtcNow,
            Updated = DateTimeOffset.UtcNow,
            Permissions = ["role:admin", "role:dev", "role:moderator", "role:pooler"],
            LastPlayed = null,
            Flairs = []
        }, new User
        {
            Guid = "00000000-0000-0000-0000-000000000001",
            Username = "ShyyLuna",
            AvatarUrl = "https://cdn.beatkhana.com/view/b4fce8548f05e9b07dc376cb06b70aed.webp",
            Banned = false,
            BeatKhanaId = "583e1518-9651-4b0a-a568-67c6fae73128",
            PlatformId = "76561199016011545",
            Country = "",
            Created = DateTimeOffset.UtcNow,
            Updated = DateTimeOffset.UtcNow,
            LastPlayed = null,
            Permissions = ["role:dev", "role:moderator"],
            Flairs = []
        });
    }
}