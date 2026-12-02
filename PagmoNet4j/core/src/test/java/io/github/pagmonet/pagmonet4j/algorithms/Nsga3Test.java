package io.github.pagmonet.pagmonet4j.algorithms;

import io.github.pagmonet.pagmonet4j.*;
import io.github.pagmonet.pagmonet4j.testproblems.*;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

/** Mirrors Test_nsga3.cs. */
class Nsga3Test extends AlgorithmTestBase {
    @Override public IAlgorithm createAlgorithm()      { return new nsga3(8L); }
    @Override public boolean supportsUnconstrained()   { return true; }
    @Override public boolean supportsConstrained()     { return false; }
    @Override public boolean supportsSingleObjective() { return false; }
    @Override public boolean supportsMultiObjective()  { return true; }

    @Test void nameStartsWithNSGAIII() { try (nsga3 a = new nsga3(4L)) { assertTrue(a.get_name().startsWith("NSGA-III")); } }

    @Test
    void constructorArgumentsAreReflectedInObservableState() {
        try (nsga3 a = new nsga3(5L, 0.9, 20.0, 0.2, 15.0, 6L, 2L, false, 42L, true)) {
            assertEquals(42L, a.get_seed());
            String info = a.get_extra_info();
            assertTrue(info.contains("Generations: 5"), info);
            assertTrue(info.contains("Reference direction divisions: 6"), info);
            assertTrue(info.contains("Reference direction inner divisions: 2"), info);
            assertTrue(info.contains("Seed: 42"), info);
        }
    }

    @Test
    void invalidConstructorArgumentsAreRejected() {
        assertThrows(RuntimeException.class, () -> new nsga3(1L, 1.5, 30.0, 0.1, 20.0, 12L, 0L, true, 1L, false));
        assertThrows(RuntimeException.class, () -> new nsga3(1L, 1.0, 0.5, 0.1, 20.0, 12L, 0L, true, 1L, false));
        assertThrows(RuntimeException.class, () -> new nsga3(1L, 1.0, 30.0, -0.1, 20.0, 12L, 0L, true, 1L, false));
        assertThrows(RuntimeException.class, () -> new nsga3(1L, 1.0, 30.0, 0.1, 200.0, 12L, 0L, true, 1L, false));
        assertThrows(RuntimeException.class, () -> new nsga3(1L, 1.0, 30.0, 0.1, 20.0, 0L, 0L, true, 1L, false));
        assertThrows(RuntimeException.class, () -> new nsga3(1L, 1.0, 30.0, 0.1, 20.0, 4L, 5L, true, 1L, false));
    }

    @Test
    void populationSmallerThanReferenceDirectionsIsRejected() {
        // 2 objectives with 12 divisions give 13 reference directions; 8 individuals cannot cover them.
        try (TwoDimensionalMultiObjectiveProblem prob = new TwoDimensionalMultiObjectiveProblem();
             problem wrapped = new problem(prob);
             nsga3 algo = new nsga3(2L);
             population pop = new population(wrapped, 8L, 2L)) {
            RuntimeException ex = assertThrows(RuntimeException.class, () -> algo.evolve(pop));
            assertTrue(ex.getMessage().contains("reference"), ex.getMessage());
        }
    }

    @Test
    void populationSizeNeedNotBeDivisibleByFour() {
        // pagmo 2.20 relaxed the multiple-of-four requirement for NSGA-II/III.
        try (TwoDimensionalMultiObjectiveProblem prob = new TwoDimensionalMultiObjectiveProblem();
             problem wrapped = new problem(prob);
             nsga3 algo = new nsga3(3L, 1.0, 30.0, 0.1, 20.0, 4L, 0L, true, 7L, false);
             population pop = new population(wrapped, 15L, 2L);
             population evolved = algo.evolve(pop)) {
            assertEquals(15L, evolved.size());
        }
    }

    @Test
    void batchFitnessEvaluatorCanBeSet() {
        try (TwoDimensionalMultiObjectiveProblem prob = new TwoDimensionalMultiObjectiveProblem();
             problem wrapped = new problem(prob);
             nsga3 algo = new nsga3(3L, 1.0, 30.0, 0.1, 20.0, 4L, 0L, true, 7L, false);
             default_bfe raw = new default_bfe()) {
            bfe evaluator = raw.to_bfe();
            try {
                algo.set_bfe(evaluator);
                try (population pop = new population(wrapped, 16L, 2L);
                     population evolved = algo.evolve(pop);
                     problem evolvedProblem = evolved.get_problem()) {
                    assertEquals(16L, evolved.size());
                    assertTrue(evolvedProblem.get_fevals().longValue() > 16L);
                }
            } finally {
                evaluator.delete();
            }
        }
    }

    @Test
    void typedAndGenericLogsAreExposed() {
        try (TwoDimensionalMultiObjectiveProblem prob = new TwoDimensionalMultiObjectiveProblem();
             problem wrapped = new problem(prob);
             nsga3 algo = new nsga3(4L, 1.0, 30.0, 0.1, 20.0, 4L, 0L, true, 3L, false);
             population pop = new population(wrapped, 16L, 2L)) {
            algo.set_verbosity(1L);
            try (population ignored = algo.evolve(pop)) {}

            var typed = algo.getTypedLogLines();
            assertFalse(typed.isEmpty());
            assertEquals(2, typed.get(0).fitnessVector().size());

            IAlgorithm iface = algo;
            var generic = iface.getLogLines();
            assertEquals(typed.size(), generic.size());
            var first = generic.get(0);
            assertEquals("nsga3", first.getAlgorithmName());
            assertTrue(first.getRawFields().containsKey("fitness_vector"));
            assertTrue(first.getRawFields().containsKey("generation"));
            assertTrue(first.getRawFields().containsKey("function_evaluations"));
            assertTrue(first.toDisplayString().contains("objectives=2"));
        }
    }
}
