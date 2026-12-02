using NUnit.Framework;
using pagmo;
using Tests.Pagmo.NET.TestProblems;

namespace Tests.Pagmo.NET.Algorithms;

[TestFixture]
public class Test_nsga2 : TestAlgorithmBase
{
    public override IAlgorithm CreateAlgorithm()
    {
        return new nsga2(8u);
    }

    [Test]
    public override void TestNameIsCorrect()
    {
        using var algorithm = CreateAlgorithm();
        // pagmo 2.20 completed the previously truncated "NSGA-II:" name string.
        Assert.AreEqual("NSGA-II: Non-dominated Sorting Genetic Algorithm II", algorithm.get_name());
    }

    public override bool SupportsGeneration => false;
    public override bool Constrained => false;
    public override bool Unconstrained => true;
    public override bool SingleObjective => false;
    public override bool MultiObjective => true;
    public override bool IntegerProgramming => false;
    public override bool Stochastic => false;

    [Test]
    public void PopulationSizeNeedNotBeDivisibleByFour()
    {
        // pagmo 2.20 relaxed the multiple-of-four requirement for NSGA-II/III.
        using var problem = new TwoDimensionalMultiObjectiveProblemWrapper();
        using var algorithm = new nsga2(2u);
        using var pop = new population(problem, 15u, 2u);

        using var evolved = algorithm.evolve(pop);
        Assert.That(evolved.size(), Is.EqualTo(15u));
    }
}
