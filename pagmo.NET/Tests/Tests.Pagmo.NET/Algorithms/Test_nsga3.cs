using System;
using NUnit.Framework;
using pagmo;
using Tests.Pagmo.NET.TestProblems;

namespace Tests.Pagmo.NET.Algorithms;

[TestFixture]
public class Test_nsga3 : TestAlgorithmBase
{
    public override IAlgorithm CreateAlgorithm()
    {
        return new nsga3(8u);
    }

    [Test]
    public override void TestNameIsCorrect()
    {
        using var algorithm = CreateAlgorithm();
        Assert.That(algorithm.get_name(), Does.StartWith("NSGA-III"));
    }

    public override bool SupportsGeneration => false;
    public override bool Constrained => false;
    public override bool Unconstrained => true;
    public override bool SingleObjective => false;
    public override bool MultiObjective => true;
    public override bool IntegerProgramming => false;
    public override bool Stochastic => false;

    [Test]
    public void ConstructorArgumentsAreReflectedInObservableState()
    {
        using var algorithm = new nsga3(5u, 0.9, 20.0, 0.2, 15.0, 6u, 2u, false, 42u, true);

        Assert.That(algorithm.get_seed(), Is.EqualTo(42u));
        var info = algorithm.get_extra_info();
        Assert.That(info, Does.Contain("Generations: 5"));
        Assert.That(info, Does.Contain("Reference direction divisions: 6"));
        Assert.That(info, Does.Contain("Reference direction inner divisions: 2"));
        Assert.That(info, Does.Contain("Seed: 42"));
    }

    [TestCase(1.5, 30.0, 0.1, 20.0, 12u, 0u, TestName = "Nsga3_RejectsCrossoverProbabilityAboveOne")]
    [TestCase(1.0, 0.5, 0.1, 20.0, 12u, 0u, TestName = "Nsga3_RejectsCrossoverDistributionIndexBelowOne")]
    [TestCase(1.0, 30.0, -0.1, 20.0, 12u, 0u, TestName = "Nsga3_RejectsNegativeMutationProbability")]
    [TestCase(1.0, 30.0, 0.1, 200.0, 12u, 0u, TestName = "Nsga3_RejectsMutationDistributionIndexAboveOneHundred")]
    [TestCase(1.0, 30.0, 0.1, 20.0, 0u, 0u, TestName = "Nsga3_RejectsZeroDivisions")]
    [TestCase(1.0, 30.0, 0.1, 20.0, 4u, 5u, TestName = "Nsga3_RejectsInnerDivisionsAboveOuter")]
    public void InvalidConstructorArgumentsAreRejected(double cr, double etaC, double mut, double etaMut, uint divisions, uint divisionsInner)
    {
        Assert.Catch(() => { using var _ = new nsga3(1u, cr, etaC, mut, etaMut, divisions, divisionsInner); });
    }

    [Test]
    public void PopulationSmallerThanReferenceDirectionsIsRejected()
    {
        // 2 objectives with 12 divisions give 13 reference directions; 8 individuals cannot cover them.
        using var problem = new TwoDimensionalMultiObjectiveProblemWrapper();
        using var algorithm = new nsga3(2u);
        using var pop = new population(problem, 8u, 2u);

        var ex = Assert.Catch(() => { using var _ = algorithm.evolve(pop); });
        Assert.That(ex!.Message, Does.Contain("reference"));
    }

    [Test]
    public void SingleObjectiveProblemIsRejected()
    {
        using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
        using var algorithm = new nsga3(2u);
        using var pop = new population(problem, 24u, 2u);

        Assert.Catch(() => { using var _ = algorithm.evolve(pop); });
    }

    [Test]
    public void PopulationSizeNeedNotBeDivisibleByFour()
    {
        // pagmo 2.20 relaxed the multiple-of-four requirement for NSGA-II/III.
        using var problem = new TwoDimensionalMultiObjectiveProblemWrapper();
        using var algorithm = new nsga3(3u, 1.0, 30.0, 0.1, 20.0, 4u, 0u, true, 7u);
        using var pop = new population(problem, 15u, 2u);

        using var evolved = algorithm.evolve(pop);
        Assert.That(evolved.size(), Is.EqualTo(15u));
    }

    [Test]
    public void BatchFitnessEvaluatorCanBeSet()
    {
        using var problem = new TwoDimensionalMultiObjectiveProblemWrapper();
        using var algorithm = new nsga3(3u, 1.0, 30.0, 0.1, 20.0, 4u, 0u, true, 7u);
        using var evaluator = new default_bfe().to_bfe();
        algorithm.set_bfe(evaluator);
        using var pop = new population(problem, 16u, 2u);

        using var evolved = algorithm.evolve(pop);
        Assert.That(evolved.size(), Is.EqualTo(16u));
        using var evolvedProblem = evolved.get_problem();
        Assert.That(evolvedProblem.get_fevals(), Is.GreaterThan(16ul));
    }

    [Test]
    public void TypedAndGenericLogsAreExposed()
    {
        using var problem = new TwoDimensionalMultiObjectiveProblemWrapper();
        using var algorithm = new nsga3(4u, 1.0, 30.0, 0.1, 20.0, 4u, 0u, true, 3u);
        using var pop = new population(problem, 16u, 2u);
        algorithm.set_verbosity(1u);

        using var _ = algorithm.evolve(pop);

        var typed = algorithm.GetTypedLogLines();
        Assert.That(typed.Count, Is.GreaterThan(0));
        Assert.That(typed[0].FitnessVector.Count, Is.EqualTo(2));

        var generic = ((IAlgorithm)algorithm).GetLogLines();
        Assert.That(generic.Count, Is.EqualTo(typed.Count));
        Assert.That(generic[0].AlgorithmName, Is.EqualTo("nsga3"));
        Assert.That(generic[0].RawFields.ContainsKey("fitness_vector"), Is.True);
        Assert.That(generic[0].RawFields.ContainsKey("generation"), Is.True);
        Assert.That(generic[0].RawFields.ContainsKey("function_evaluations"), Is.True);
        Assert.That(generic[0].ToDisplayString(), Does.Contain("objectives=2"));
    }

    [Test]
    public void SolvesAThreeObjectiveBenchmark()
    {
        // 3 objectives with 12 divisions give 91 reference directions.
        using var problem = new dtlz(2u, 7u, 3u);
        using var pop = new population(problem, 92u, 2u);
        using var algorithm = new nsga3(50u, 1.0, 30.0, 1.0 / 7.0, 20.0, 12u, 0u, true, 5u);

        using var evolved = algorithm.evolve(pop);

        using var fitness = evolved.get_f();
        Assert.That(fitness.Count, Is.EqualTo(92));
        using var first = fitness[0];
        Assert.That(first.Count, Is.EqualTo(3));
        Assert.That(problem.p_distance(evolved), Is.LessThan(problem.p_distance(pop)),
            "the evolved population should be closer to the DTLZ2 Pareto front than the random start");
    }

    [Test]
    public void InnerReferenceLayerIsAppliedForManyObjectives()
    {
        // 8 objectives, 3 outer + 2 inner divisions give 120 + 36 = 156 reference directions
        // (Deb & Jain, Table I), so 156 individuals are accepted and 155 are not.
        using var problem = new dtlz(2u, 12u, 8u);
        using var algorithm = new nsga3(1u, 1.0, 30.0, 0.1, 20.0, 3u, 2u, true, 5u);

        using var exact = new population(problem, 156u, 2u);
        using var evolved = algorithm.evolve(exact);
        Assert.That(evolved.size(), Is.EqualTo(156u));

        using var tooSmall = new population(problem, 155u, 2u);
        var ex = Assert.Catch(() => { using var _ = algorithm.evolve(tooSmall); });
        Assert.That(ex!.Message, Does.Contain("156"));
    }
}
