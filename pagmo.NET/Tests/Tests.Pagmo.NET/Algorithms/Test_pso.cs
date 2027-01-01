using System;
using NUnit.Framework;
using pagmo;
using Tests.Pagmo.NET.TestProblems;

namespace Tests.Pagmo.NET.Algorithms
{
    [TestFixture]
    public class Test_pso : TestAlgorithmBase
    {
        public override IAlgorithm CreateAlgorithm()
        {
            return new pagmo.pso(10);
        }

        [Test]
        public override void TestNameIsCorrect()
        {
            using (var problem = new TwoDimensionalSingleObjectiveProblemWrapper())
            using (var algorithm = CreateAlgorithm(problem))
            {
                Assert.AreEqual("PSO: Particle Swarm Optimization", algorithm.get_name());
            }
        }

        public override bool SupportsGeneration => false;

        /// <inheritdoc />
        public override bool Constrained => false;

        /// <inheritdoc />
        public override bool Unconstrained => true;

        /// <inheritdoc />
        public override bool SingleObjective => true;

        /// <inheritdoc />
        public override bool MultiObjective => false;

        /// <inheritdoc />
        public override bool IntegerProgramming => false;

        /// <inheritdoc />
        public override bool Stochastic => false;

        [Test]
        public void TypedAndGenericLogsAreExposed()
        {
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var algorithm = new pagmo.pso(10u);
            using var population = new population(problem, 48u, 2u);

            algorithm.set_seed(2u);
            algorithm.set_verbosity(1u);

            using var _ = algorithm.evolve(population);

            var typedLines = algorithm.GetTypedLogLines();
            Assert.That(typedLines.Count, Is.GreaterThan(0), "pso verbosity should produce at least one log line");

            IAlgorithm algorithmInterface = algorithm;
            var genericLines = algorithmInterface.GetLogLines();
            Assert.That(genericLines.Count, Is.EqualTo(typedLines.Count));

            var raw = genericLines[0].RawFields;
            Assert.That(genericLines[0].AlgorithmName, Is.EqualTo("pso"));
            Assert.That(raw.ContainsKey("generation"), Is.True);
            Assert.That(raw.ContainsKey("function_evaluations"), Is.True);
            Assert.That(raw.ContainsKey("best_fitness"), Is.True);
            Assert.That(raw.ContainsKey("inertia"), Is.True);
            Assert.That(genericLines[0].ToDisplayString(), Does.Contain("gen="));

            Assert.That((uint)raw["generation"], Is.EqualTo(typedLines[0].Generation));
            Assert.That((ulong)raw["function_evaluations"], Is.EqualTo(typedLines[0].FunctionEvaluations));
            Assert.That((double)raw["best_fitness"], Is.EqualTo(typedLines[0].BestFitness));
        }

        private static pso MakePso(uint generations, bool memory)
            => new pso(generations, 0.7298, 2.05, 2.05, 0.5, 5u, 2u, 4u, memory, 7u);

        private static double[] Flatten(population pop)
        {
            using var xs = pop.get_x();
            var values = new System.Collections.Generic.List<double>();
            for (var i = 0; i < xs.Count; i++)
            {
                using var x = xs[i];
                for (var j = 0; j < x.Count; j++) values.Add(x[j]);
            }
            return values.ToArray();
        }

        private static double[] EvolveTwice(bool memory)
        {
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var start = new population(problem, 16u, 2u);
            using var algorithm = MakePso(5u, memory);
            using var middle = algorithm.evolve(start);
            using var end = algorithm.evolve(middle);
            return Flatten(end);
        }

        private static double[] EvolveOnce(bool memory)
        {
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var start = new population(problem, 16u, 2u);
            using var algorithm = MakePso(10u, memory);
            using var end = algorithm.evolve(start);
            return Flatten(end);
        }

        [Test]
        public void MemoryCarriesFullSwarmStateAcrossEvolveCalls()
        {
            // pagmo 2.20: with memory on, 5 + 5 generations is the same run as 10 generations.
            Assert.That(EvolveTwice(memory: true), Is.EqualTo(EvolveOnce(memory: true)));
        }

        [Test]
        public void WithoutMemorySwarmStateIsRebuiltOnEachEvolveCall()
        {
            Assert.That(EvolveTwice(memory: false), Is.Not.EqualTo(EvolveOnce(memory: false)));
        }

        [TestCase(double.NaN, 2.05, 2.05, 0.5, TestName = "Pso_RejectsNonFiniteOmega")]
        [TestCase(0.7, double.NaN, 2.05, 0.5, TestName = "Pso_RejectsNonFiniteEta1")]
        [TestCase(0.7, 2.05, double.NaN, 0.5, TestName = "Pso_RejectsNonFiniteEta2")]
        [TestCase(0.7, 2.05, 2.05, double.NaN, TestName = "Pso_RejectsNonFiniteMaxVelocity")]
        public void NonFiniteParametersAreRejected(double omega, double eta1, double eta2, double maxVelocity)
        {
            Assert.Catch(() => { using var _ = new pso(1u, omega, eta1, eta2, maxVelocity); });
        }
    }
}
