using System.Collections.Generic;
using FluentAssertions;
using FolderPruner.Core.Models;
using FolderPruner.Core.Services;
using Xunit;

namespace FolderPruner.Tests.Services
{
    public sealed class FolderCleanupPlannerTests
    {
        [Fact]
        public void BuildDeletionList_Should_Throw_When_PlanIsNull()
        {
            FolderCleanupPlanner planner = new FolderCleanupPlanner();

            FluentActions.Invoking(() => planner.BuildDeletionList(null!))
                .Should()
                .Throw<System.ArgumentNullException>();
        }

        [Fact]
        public void BuildDeletionList_Should_Return_Only_DeletableFolders_OrderedCorrectly()
        {
            FolderCleanupPlanner planner = new FolderCleanupPlanner();

            CleanupPlan plan = new CleanupPlan
            {
                AllResults = new List<FolderEvaluationResult>
                {
                    new FolderEvaluationResult { FolderPath = @"C:\Root\B", CanDelete = true, Depth = 1 },
                    new FolderEvaluationResult { FolderPath = @"C:\Root\A\A1", CanDelete = true, Depth = 2 },
                    new FolderEvaluationResult { FolderPath = @"C:\Root\A", CanDelete = false, Depth = 1 }
                }
            };

            var result = planner.BuildDeletionList(plan);

            result.Should().HaveCount(2);
            result[0].FolderPath.Should().Be(@"C:\Root\A\A1");
            result[1].FolderPath.Should().Be(@"C:\Root\B");
        }
    }
}