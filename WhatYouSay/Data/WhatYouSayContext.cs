using Microsoft.EntityFrameworkCore;

namespace WhatYouSay.Data;

public class WhatYouSayContext : DbContext
{
    public WhatYouSayContext(DbContextOptions<WhatYouSayContext> options)
        : base(options)
    {
    }

    public DbSet<Topic> Topics => this.Set<Topic>();

    public DbSet<Response> Responses => this.Set<Response>();

    public DbSet<ResponseRevision> ResponseRevisions => this.Set<ResponseRevision>();

    public DbSet<Summary> Summaries => this.Set<Summary>();

    public DbSet<SummaryNode> SummaryNodes => this.Set<SummaryNode>();

    public DbSet<SummaryNodeReference> References => this.Set<SummaryNodeReference>();

    public DbSet<NodeReaction> NodeReactions => this.Set<NodeReaction>();

    public DbSet<NodeComment> NodeComments => this.Set<NodeComment>();

    public DbSet<ResponseReaction> ResponseReactions => this.Set<ResponseReaction>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Covers DateTimeOffset? too. Without this, every OrderBy on a timestamp throws.
        builder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Triggers on each table of summariser input move Topic.InputRevision in the same
        // statement as the change, so no write path can forget to. The InputRevisions migration
        // holds their SQL. They are declared here only to record that they exist, because EF
        // neither creates nor recreates them.
        model.Entity<Topic>(topic =>
        {
            topic.ToTable(table => table.HasTrigger("Topics_MoveInputRevision_Update"));

            topic.HasIndex(s => s.Code).IsUnique();
            topic.HasIndex(s => s.SummariserTokenHash);

            // Enums as strings throughout: a sqlite3 session should show "Anonymous", not
            // "2", and reordering members must never reinterpret existing rows.
            topic.Property(s => s.ResponseIdentity).HasConversion<string>();
            topic.Property(s => s.SummaryPolicy).HasConversion<string>();
            topic.Property(s => s.ResponseTiming).HasConversion<string>();
        });

        model.Entity<Response>(response =>
        {
            response.ToTable(table =>
            {
                table.HasTrigger("Responses_MoveInputRevision_Insert");
                table.HasTrigger("Responses_MoveInputRevision_Update");
                table.HasTrigger("Responses_MoveInputRevision_Delete");
            });

            response.HasIndex(r => r.AuthTokenHash);

            // Declared because the partial index below can't stand in for it.
            response.HasIndex(r => r.TopicId);

            // At most one live response per responder on a topic.
            // A withdrawn one is left out, so its author can respond again.
            response.HasIndex(r => new { r.TopicId, r.AuthTokenHash })
                .IsUnique()
                .HasFilter("""
                    "IsDeleted" = 0
                    """);

            response.HasOne(r => r.Topic)
                .WithMany(s => s.Responses)
                .HasForeignKey(r => r.TopicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ResponseRevision>(revision =>
        {
            revision.HasKey(r => new { r.ResponseId, r.Number });

            revision.HasOne(r => r.Response)
                .WithMany(r => r.Revisions)
                .HasForeignKey(r => r.ResponseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Summary>(summary =>
        {
            summary.Property(s => s.Revision).IsConcurrencyToken();

            // Declared explicitly, because EF would otherwise let the partial index below
            // stand in for it. A partial index only serves queries that repeat its filter.
            summary.HasIndex(s => s.TopicId);

            // At most one live summary per topic. The database enforces it, so two writers
            // racing to create the live summary cannot both succeed.
            summary.HasIndex(s => s.TopicId, "IX_Summaries_LiveTopicId")
                .IsUnique()
                .HasFilter("""
                    "IsLive" = 1
                    """);

            summary.HasOne(s => s.Topic)
                .WithMany(s => s.Summaries)
                .HasForeignKey(s => s.TopicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SummaryNode>(node =>
        {
            // Indexed because loading a tree is one query filtered on nothing else.
            node.HasIndex(n => n.SummaryId);

            node.HasOne(n => n.Summary)
                .WithMany(s => s.Nodes)
                .HasForeignKey(n => n.SummaryId)
                .OnDelete(DeleteBehavior.Cascade);

            node.HasOne(n => n.Parent)
                .WithMany(n => n.Children)
                .HasForeignKey(n => n.ParentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SummaryNodeReference>(reference =>
        {
            reference.HasOne(r => r.Node)
                .WithMany(n => n.References)
                .HasForeignKey(r => r.NodeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Responses are soft-deleted, never hard-deleted, so this restrict should be
            // unreachable. It is here so a stray hard delete fails loudly rather than
            // silently taking summary citations with it.
            reference.HasOne(r => r.Response)
                .WithMany(r => r.References)
                .HasForeignKey(r => r.ResponseId)
                .OnDelete(DeleteBehavior.Restrict);

            reference.HasOne(r => r.Revision)
                .WithMany()
                .HasForeignKey(r => new { r.ResponseId, r.RevisionNumber })
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<NodeReaction>(reaction =>
        {
            reaction.ToTable(table =>
            {
                table.HasTrigger("NodeReactions_MoveInputRevision_Insert");
                table.HasTrigger("NodeReactions_MoveInputRevision_Delete");
            });

            reaction.Property(r => r.Kind).HasConversion<string>();

            // One toggle per kind per reactor per node. Conflicting kinds are allowed;
            // what must not happen is the same one counted twice.
            reaction.HasIndex(r => new { r.NodeId, r.ReactorTokenHash, r.Kind }).IsUnique();

            reaction.HasOne(r => r.Node)
                .WithMany(n => n.Reactions)
                .HasForeignKey(r => r.NodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ResponseReaction>(reaction =>
        {
            reaction.ToTable(table =>
            {
                table.HasTrigger("ResponseReactions_MoveInputRevision_Insert");
                table.HasTrigger("ResponseReactions_MoveInputRevision_Delete");
            });

            reaction.Property(r => r.Kind).HasConversion<string>();

            // One reaction per kind per reactor per response, so a duplicate click is counted
            // once however the requests interleave.
            reaction.HasIndex(r => new { r.ResponseId, r.ReactorTokenHash, r.Kind }).IsUnique();

            reaction.HasOne(r => r.Response)
                .WithMany(r => r.Reactions)
                .HasForeignKey(r => r.ResponseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<NodeComment>(comment =>
        {
            comment.ToTable(table =>
            {
                table.HasTrigger("NodeComments_MoveInputRevision_Insert");
                table.HasTrigger("NodeComments_MoveInputRevision_Update");
                table.HasTrigger("NodeComments_MoveInputRevision_Delete");
            });

            comment.HasIndex(c => c.NodeId);

            comment.HasOne(c => c.Node)
                .WithMany(n => n.Comments)
                .HasForeignKey(c => c.NodeId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
