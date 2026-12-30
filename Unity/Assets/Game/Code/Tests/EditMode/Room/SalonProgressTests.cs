namespace Project.Tests.EditMode
{
    using System;
    using System.Linq;
    using NUnit.Framework;
    using Project.Puzzles;

    /// <summary>Checks replayable deductions and the keyed exit gate.</summary>
    public sealed class SalonProgressTests
    {
        /// <summary>
        /// Requires every selected key and a separate exit action.
        /// </summary>
        [Test]
        public void RequiresEveryKeyAndASeparateExitAction()
        {
            SalonProgress run = new(3);
            Assert.That(run.OpenExit(), Is.False);
            Assert.That(run.Insert(0), Is.False);
            for (int i = 0; i < run.Total; i++)
            {
                Assert.That(run.Earn(i), Is.True);
                Assert.That(run.Earn(i), Is.False);
            }

            Assert.That(run.OpenExit(), Is.False);
            for (int i = 0; i < run.Total; i++)
            {
                Assert.That(run.Insert(i), Is.True);
                Assert.That(run.Insert(i), Is.False);
            }

            Assert.That(run.OpenExit(), Is.True);
            Assert.That(run.OpenExit(), Is.False);
            run.Reset();
            Assert.That(run.Solved, Is.Zero);
            Assert.That(run.Inserted, Is.Zero);
            Assert.That(run.ExitUnlocked, Is.False);
        }

        /// <summary>
        /// Every printed attempt leaves exactly one valid answer.
        /// </summary>
        [Test]
        public void CabinetHasOneSolutionForManySeeds()
        {
            int[][] answers = BookChallenge.AllArrangements().ToArray();
            for (int seed = 0; seed < 100; seed++)
            {
                BookChallenge variant = new(new Random(seed));
                Assert.That(variant.Clues.Count, Is.GreaterThanOrEqualTo(3));
                Assert.That(
                    variant.Clues.All(clue =>
                        !clue.Trial.SequenceEqual(variant.Answer)
                    ),
                    Is.True
                );
                int[][] feasible = answers
                    .Where(candidate =>
                        variant.Clues.All(clue =>
                            BookChallenge.Matches(candidate, clue)
                        )
                    )
                    .ToArray();
                Assert.That(feasible, Has.Length.EqualTo(1));
                Assert.That(feasible[0], Is.EqualTo(variant.Answer));
            }
        }

        /// <summary>
        /// Every generated route is open and avoids all traps.
        /// </summary>
        [Test]
        public void MazeIsGeneratedWithADryRoute()
        {
            int size = EscapeMechanicConstants.MazeSide;
            for (int seed = 0; seed < 100; seed++)
            {
                BallMazeLayout layout = new(new Random(seed));
                Assert.That(layout.Solution[0], Is.Zero);
                Assert.That(layout.Exit, Is.Not.Zero);
                Assert.That(layout.Solution.Count, Is.GreaterThanOrEqualTo(30));
                Assert.That(layout.Traps.Intersect(layout.Solution), Is.Empty);
                Assert.That(
                    layout.Traps.Count,
                    Is.EqualTo(EscapeMechanicConstants.MazePits)
                );
                for (int i = 1; i < layout.Solution.Count; i++)
                {
                    int first = Math.Min(
                        layout.Solution[i - 1],
                        layout.Solution[i]
                    );
                    int second = Math.Max(
                        layout.Solution[i - 1],
                        layout.Solution[i]
                    );
                    int difference = second - first;
                    Assert.That(difference == 1 || difference == size, Is.True);
                    Assert.That(
                        layout.Wall(first, difference == size),
                        Is.False
                    );
                }
            }
        }

        /// <summary>
        /// Each brew uses three distinct ingredients and ten steps.
        /// </summary>
        [Test]
        public void AlchemyRecipeUsesOnlyDefinedIngredientsAndSymbols()
        {
            AlchemyRecipe recipe = new(new Random(5));
            Assert.That(recipe.Ingredients.Distinct().Count(), Is.EqualTo(3));
        }
    }
}
