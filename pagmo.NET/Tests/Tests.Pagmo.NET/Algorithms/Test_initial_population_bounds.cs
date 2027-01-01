using System;
using System.Collections.Generic;
using NUnit.Framework;
using pagmo;
using Tests.Pagmo.NET.TestProblems;

namespace Tests.Pagmo.NET.Algorithms;

/// <summary>
/// pagmo 2.20 rejects initial populations with genes that are non-finite or outside the problem bounds
/// in the algorithms whose genetic operators assume feasible parents.
/// </summary>
[TestFixture]
public class Test_initial_population_bounds
{
    private static TestCaseData Case(string name, Func<IAlgorithm> algorithm, Func<IProblem> problem)
        => new TestCaseData(algorithm, problem).SetName(name);

    public static IEnumerable<TestCaseData> BoundsValidatingAlgorithms()
    {
        Func<IProblem> multi = () => new TwoDimensionalMultiObjectiveProblemWrapper();
        Func<IProblem> single = () => new TwoDimensionalSingleObjectiveProblemWrapper();

        yield return Case("Bounds_nsga2", () => new nsga2(1u), multi);
        yield return Case("Bounds_nsga3", () => new nsga3(1u, 1.0, 30.0, 0.1, 20.0, 4u, 0u, true, 1u), multi);
        yield return Case("Bounds_moead", () => new moead(1u), multi);
        yield return Case("Bounds_moead_gen", () => new moead_gen(1u), multi);
        yield return Case("Bounds_sga", () => new sga(1u), single);
    }

    [TestCaseSource(nameof(BoundsValidatingAlgorithms))]
    public void OutOfBoundsIndividualIsRejected(Func<IAlgorithm> createAlgorithm, Func<IProblem> createProblem)
    {
        AssertPoisonedPopulationIsRejected(createAlgorithm, createProblem, upper => upper + 1.0);
    }

    [TestCaseSource(nameof(BoundsValidatingAlgorithms))]
    public void NonFiniteGeneIsRejected(Func<IAlgorithm> createAlgorithm, Func<IProblem> createProblem)
    {
        AssertPoisonedPopulationIsRejected(createAlgorithm, createProblem, _ => double.NaN);
    }

    private static void AssertPoisonedPopulationIsRejected(
        Func<IAlgorithm> createAlgorithm, Func<IProblem> createProblem, Func<double, double> poison)
    {
        using var problem = createProblem();
        using var algorithm = createAlgorithm();
        using var pop = new population(problem, 24u, 2u);

        // Control: the same setup is accepted before an individual is poisoned.
        using (algorithm.evolve(pop))
        {
        }

        using var bounds = problem.get_bounds();
        using var upper = bounds.second;
        var genes = new double[upper.Count];
        for (var i = 0; i < genes.Length; i++) genes[i] = poison(upper[i]);
        using var x = new DoubleVector(genes);
        pop.set_x(0u, x);

        var ex = Assert.Catch(() => { using var _ = algorithm.evolve(pop); });
        Assert.That(ex!.Message, Does.Contain("outside the problem bounds"));
    }
}
