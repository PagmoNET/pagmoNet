using System;
using System.Collections.Generic;
using NUnit.Framework;
using pagmo;
using Tests.Pagmo.NET.TestProblems;

namespace Tests.Pagmo.NET
{
    [TestFixture]
    public class Test_archipelago
    {
        private static void AssertArchipelagoIslandConfiguration(
            archipelago archi,
            uint islandIndex,
            uint expectedPopulationSize,
            string expectedAlgorithmName = "ABC: Artificial Bee Colony",
            uint? expectedObjectiveCount = 1u,
            bool assertChampionShape = true)
        {
            using var islandSnapshot = archi.GetIslandCopy(islandIndex);
            using var configuredAlgorithm = islandSnapshot.get_algorithm();
            Assert.AreEqual(expectedAlgorithmName, configuredAlgorithm.get_name());

            using var population = islandSnapshot.get_population();
            Assert.AreEqual(expectedPopulationSize, population.size());

            using var problem = population.get_problem();
            if (expectedObjectiveCount.HasValue)
            {
                Assert.AreEqual(expectedObjectiveCount.Value, problem.get_nobj());
            }

            if (assertChampionShape)
            {
                using var championDecisionVector = population.champion_x();
                using var championFitnessVector = population.champion_f();
                Assert.AreEqual(2, championDecisionVector.Count);
                Assert.AreEqual(1, championFitnessVector.Count);
            }
        }

        private static List<DoubleVector> SnapshotObjectivePoints(population populationSnapshot)
        {
            using var allFitness = populationSnapshot.get_f();
            var objectivePoints = new List<DoubleVector>(allFitness.Count);
            for (var i = 0; i < allFitness.Count; i++)
            {
                var fitness = allFitness[i];
                if (fitness.Count < 2)
                {
                    throw new AssertionException("Expected at least 2 objective values for multi-objective population.");
                }

                objectivePoints.Add(new DoubleVector(new[] { fitness[0], fitness[1] }));
            }

            return objectivePoints;
        }

        private static (double objective1, double objective2) GetIdealPoint(List<DoubleVector> objectivePoints)
        {
            using var container = new VectorOfVectorOfDoubles(objectivePoints);
            using var ideal = pagmo.pagmo.ideal(container);
            return (ideal[0], ideal[1]);
        }

        // Managed custom algorithm used to validate callback-bridge type-erased execution.
        private sealed class ThrowingAlgorithm : IAlgorithm
        {
            public population evolve(population pop) => throw new InvalidOperationException("Managed algorithm failure from ThrowingAlgorithm.");
            public void set_seed(uint seed) { }
            public uint get_seed() => 0;
            public uint get_verbosity() => 0;
            public void set_verbosity(uint level) { }
            public string get_name() => "ThrowingAlgorithm";
            public string get_extra_info() => string.Empty;
            public void Dispose() { }
        }

        [Test]
        public void PushBackIslandRejectsManagedProblemWithThreadSafetyNone()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new bee_colony();
            using var problem = new OneDimensionalSimpleProblem();

            var ex = Assert.Throws<InvalidOperationException>(
                () => archi.push_back_island(algo, problem, 8, 2));
            Assert.That(ex!.Message, Does.Contain("ThreadSafety.Basic or ThreadSafety.Constant"));
        }

        [Test]
        public void ManagedThreadSafeProblemCanEvolveInArchipelago()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new bee_colony();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();

            archi.push_back_island(algo, problem, 32, 2);
            Assert.AreEqual(1u, archi.size());
            AssertArchipelagoIslandConfiguration(archi, 0, 32);

            archi.evolve(1);
            archi.wait_check();
            Assert.AreEqual(EvolveStatus.Idle, archi.status());
            AssertArchipelagoIslandConfiguration(archi, 0, 32);

            var db = archi.MigrantsDb;
            Assert.That(db, Is.Not.Null);
            var dbCount = db.Count;
            Assert.That(archi.MigrantsDb.Count, Is.EqualTo(dbCount), "MigrantsDb should be queryable repeatedly without mutating size");
            var log = archi.MigrationLog;
            Assert.That(log, Is.Not.Null);
            var logCount = log.Count;
            Assert.That(archi.MigrationLog.Count, Is.EqualTo(logCount), "MigrationLog should be queryable repeatedly without mutating size");
        }

        [Test]
        public void ManagedThreadSafeProblemCanEvolveUsingPascalCaseAliases()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new bee_colony();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();

            archi.PushBackIsland(algo, problem, 24, 2);
            Assert.AreEqual(1u, archi.size());
            using var islandSnapshot = archi.GetIsland(0u);
            using var population = islandSnapshot.get_population();
            Assert.AreEqual(24u, population.size());

            archi.evolve(1);
            archi.wait_check();
            Assert.AreEqual(EvolveStatus.Idle, archi.status());
        }

        [Test]
        public void ManagedThreadSafeProblemCanEvolveInArchipelagoWithIhs()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new ihs(12u);
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();

            var expectedName = algo.get_name();
            var expectedObjectiveCount = problem.get_nobj();
            archi.push_back_island(algo, problem, 32, 2);
            Assert.AreEqual(1u, archi.size());
            AssertArchipelagoIslandConfiguration(archi, 0, 32, expectedName, expectedObjectiveCount, false);

            archi.evolve(1);
            archi.wait_check();
            Assert.AreEqual(EvolveStatus.Idle, archi.status());
            AssertArchipelagoIslandConfiguration(archi, 0, 32, expectedName, expectedObjectiveCount, false);
        }

        [Test]
        public void ManagedMultiObjectiveProblemCanEvolveInArchipelagoWithNsga2()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new nsga2(8u);
            using var problem = new TwoDimensionalMultiObjectiveProblemWrapper();

            algo.set_seed(2u);
            var expectedName = algo.get_name();
            var expectedObjectiveCount = problem.get_nobj();
            archi.push_back_island(algo, problem, 32, 2);
            Assert.AreEqual(1u, archi.size());
            AssertArchipelagoIslandConfiguration(archi, 0, 32, expectedName, expectedObjectiveCount, false);

            using var initialIsland = archi.GetIslandCopy(0u);
            using var initialPopulation = initialIsland.get_population();
            var initialObjectivePoints = SnapshotObjectivePoints(initialPopulation);
            var initialIdeal = GetIdealPoint(initialObjectivePoints);

            archi.evolve(4);
            archi.wait_check();
            Assert.AreEqual(EvolveStatus.Idle, archi.status());
            AssertArchipelagoIslandConfiguration(archi, 0, 32, expectedName, expectedObjectiveCount, false);

            using var evolvedIsland = archi.GetIslandCopy(0u);
            using var evolvedPopulation = evolvedIsland.get_population();
            var evolvedObjectivePoints = SnapshotObjectivePoints(evolvedPopulation);
            var evolvedIdeal = GetIdealPoint(evolvedObjectivePoints);

            Assert.That(evolvedIdeal.objective1, Is.LessThanOrEqualTo(initialIdeal.objective1 + 1e-12));
            Assert.That(evolvedIdeal.objective2, Is.LessThanOrEqualTo(initialIdeal.objective2 + 1e-12));
            Assert.That(
                evolvedIdeal.objective1 < initialIdeal.objective1 - 1e-9 ||
                evolvedIdeal.objective2 < initialIdeal.objective2 - 1e-9,
                Is.True,
                "NSGA-II evolve should improve at least one ideal-point objective in this end-to-end managed runtime flow.");

            using var evolvedObjectiveContainer = new VectorOfVectorOfDoubles(evolvedObjectivePoints);
            using var front = pagmo.pagmo.non_dominated_front_2d(evolvedObjectiveContainer);
            Assert.That(front.Count, Is.GreaterThan(1), "Evolved MO population should contain a non-trivial non-dominated front.");
        }

        [Test]
        public void ManagedConstrainedProblemCanEvolveInArchipelagoWithSelfAdaptiveConstraints()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new cstrs_self_adaptive(5u);
            using var problem = new TwoDimensionalConstrainedProblem();

            var expectedName = algo.get_name();
            archi.push_back_island(algo, problem, 32, 2);
            Assert.AreEqual(1u, archi.size());
            AssertArchipelagoIslandConfiguration(archi, 0, 32, expectedName, null, false);

            archi.evolve(1);
            archi.wait_check();
            Assert.AreEqual(EvolveStatus.Idle, archi.status());
            AssertArchipelagoIslandConfiguration(archi, 0, 32, expectedName, null, false);
        }

        [Test]
        public void ManagedThreadSafeProblemCanEvolveInArchipelagoWithBfeAndThreadIsland()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new bee_colony();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var bfe = new default_bfe().to_bfe();
            using var threadIsland = new thread_island();
            using var replacementPolicy = new fair_replace();
            using var selectionPolicy = new select_best();

            archi.push_back_island(algo, problem, bfe, 24, replacementPolicy, selectionPolicy, 2, threadIsland);
            Assert.AreEqual(1u, archi.size());
            AssertArchipelagoIslandConfiguration(archi, 0, 24);

            archi.evolve(1);
            archi.wait_check();
            Assert.AreEqual(EvolveStatus.Idle, archi.status());
            AssertArchipelagoIslandConfiguration(archi, 0, 24);
        }

        [Test]
        public void PushBackIslandBubblesManagedAlgorithmCallbackExceptionOnWaitCheck()
        {
            using var archi = new archipelago();
            using IAlgorithm algo = new ThrowingAlgorithm();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();

            archi.push_back_island(algo, problem, 8, 2);
            archi.evolve(1u);

            var ex = Assert.Throws<ApplicationException>(() => archi.wait_check());
            Assert.That(ex!.Message, Does.Contain("managed algorithm evolve"));
            Assert.That(ex!.Message, Does.Contain("ThrowingAlgorithm"));
        }

        [Test]
        public void MigrationAndTopologyControlsCanBeSet()
        {
            using var archi = new archipelago();
            using var ringTopo = new ring();  // empty ring on an empty archipelago (counts match)

            archi.set_migration_type(MigrationType.Broadcast);
            archi.set_migrant_handling(MigrantHandling.Evict);
            archi.set_topology_ring(ringTopo);

            Assert.AreEqual(MigrationType.Broadcast, archi.get_migration_type());
            Assert.AreEqual(MigrantHandling.Evict, archi.get_migrant_handling());
            Assert.AreEqual("Ring", archi.get_topology_name());
        }

        [Test]
        public void PresizedRingTopologyOnMismatchedArchipelagoIsRejected()
        {
            // A ring pre-sized to 8 vertices, set on an archipelago that does not already have 8
            // islands, would leave the topology with more vertices than islands. pagmo does not
            // validate this, so it used to surface much later and cryptically as "cannot access the
            // migrants of the island" during evolve(). The wrapper now rejects it up front.
            using var archi = new archipelago();
            using var ringTopo = new ring(8, 0.7);

            var ex = Assert.Catch(() => archi.set_topology_ring(ringTopo));
            Assert.That(ex.Message, Does.Contain("vertices").And.Contain("island"),
                "A topology whose vertex count exceeds the island count must be rejected with a clear message.");
        }

        [Test]
        public void RingTopologyGrowsWithIslandsAndEvolvesCleanly()
        {
            // The correct pattern: set an EMPTY ring on an empty archipelago, then push islands.
            // The ring grows one vertex per island, so topology and island counts stay in sync and
            // evolve/wait_check complete without the migrants-db error.
            using var archi = new archipelago();
            using var ringTopo = new ring();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();

            archi.set_topology_ring(ringTopo);
            for (var i = 0; i < 8; i++)
            {
                using IAlgorithm algorithm = new de(20u, 0.8, 0.9, 2u, 1e-6, 1e-6, (uint)(100 + i));
                archi.push_back_island(algorithm, problem, 24u, (uint)(200 + i));
            }

            archi.evolve(1u);
            Assert.DoesNotThrow(() => archi.wait_check());
            Assert.That(archi.status(), Is.EqualTo(EvolveStatus.Idle));
            Assert.That(archi.get_topology_name(), Is.EqualTo("Ring"));
        }

        [Test]
        public void SetTopologyUnconnectedAfterInsertionRemainsRuntimeSafe()
        {
            using var archi = new archipelago();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var topology = new unconnected();
            for (var i = 0; i < 4; i++)
            {
                using IAlgorithm algorithm = new de(20u, 0.8, 0.9, 2u, 1e-6, 1e-6, (uint)(123 + i));
                archi.push_back_island(algorithm, problem, 24u, (uint)(77 + i));
            }
            archi.set_topology_unconnected(topology);

            archi.evolve(1u);
            Assert.DoesNotThrow(() => archi.wait_check());
            Assert.That(archi.status(), Is.EqualTo(EvolveStatus.Idle));
            Assert.That(archi.get_topology_name(), Is.EqualTo("Unconnected"));
        }

        [Test]
        public void MigrationAndFreeFormTopologyControlsCanBeSet()
        {
            using var archi = new archipelago();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var topology = new free_form();
            topology.push_back();
            topology.push_back();
            topology.add_edge(0u, 1u, 0.6);

            // The free-form topology has 2 vertices, so the archipelago must have 2 islands before
            // it is set — the vertex count may not exceed the island count.
            for (var i = 0; i < 2; i++)
            {
                using IAlgorithm algorithm = new de(10u, 0.8, 0.9, 2u, 1e-6, 1e-6, (uint)(50 + i));
                archi.push_back_island(algorithm, problem, 16u, (uint)(60 + i));
            }
            archi.set_topology_free_form(topology);

            Assert.That(archi.get_topology_name(), Is.EqualTo("Free form"));
        }

        [Test]
        public void SetTopologyPadsUndersizedTopologyToIslandCount()
        {
            // pagmo 2.20: set_topology auto-syncs an undersized topology up to the island count.
            using var archi = new archipelago();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            for (var i = 0; i < 3; i++)
            {
                using IAlgorithm algorithm = new de(10u, 0.8, 0.9, 2u, 1e-6, 1e-6, (uint)(10 + i));
                archi.push_back_island(algorithm, problem, 16u, (uint)(20 + i));
            }
            using var topo = new ring();
            Assert.That(topo.num_vertices(), Is.EqualTo(0u));

            archi.set_topology_ring(topo);

            Assert.That(archi.get_topology_num_vertices(), Is.EqualTo(3u));
        }

        [Test]
        public void TopologyVertexCountTracksPushedIslands()
        {
            using var archi = new archipelago();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var topo = new ring();
            archi.set_topology_ring(topo);
            Assert.That(archi.get_topology_num_vertices(), Is.EqualTo(0u));

            for (var i = 0; i < 2; i++)
            {
                using IAlgorithm algorithm = new de(10u, 0.8, 0.9, 2u, 1e-6, 1e-6, (uint)(30 + i));
                archi.push_back_island(algorithm, problem, 16u, (uint)(40 + i));
            }

            Assert.That(archi.get_topology_num_vertices(), Is.EqualTo(2u));
        }

        [Test]
        public void GetTopologyReturnsAnIndependentGenericCopy()
        {
            using var archi = new archipelago();
            using var problem = new TwoDimensionalSingleObjectiveProblemWrapper();
            using var ringTopo = new ring();
            archi.set_topology_ring(ringTopo);
            for (var i = 0; i < 4; i++)
            {
                using IAlgorithm algorithm = new de(10u, 0.8, 0.9, 2u, 1e-6, 1e-6, (uint)(60 + i));
                archi.push_back_island(algorithm, problem, 16u, (uint)(70 + i));
            }

            using var topology = archi.get_topology();

            Assert.That(topology.get_name(), Is.EqualTo("Ring"));
            Assert.That(topology.num_vertices(), Is.EqualTo(4u));
            Assert.That(topology.GetConnectionsData(0u).NeighborIds, Is.EquivalentTo(new[] { 1u, 3u }));

            topology.push_back();
            Assert.That(topology.num_vertices(), Is.EqualTo(5u));
            Assert.That(archi.get_topology_num_vertices(), Is.EqualTo(4u), "mutating the copy must not affect the archipelago");
        }
    }
}
