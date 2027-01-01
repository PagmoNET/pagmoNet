package io.github.pagmonet.pagmonet4j.algorithms;

import io.github.pagmonet.pagmonet4j.*;
import io.github.pagmonet.pagmonet4j.testproblems.*;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

class PsoTest extends AlgorithmTestBase {

    @Override public IAlgorithm createAlgorithm()     { return new pso(25L); }
    @Override public boolean supportsUnconstrained()  { return true; }
    @Override public boolean supportsConstrained()    { return false; }
    @Override public boolean supportsSingleObjective(){ return true; }
    @Override public boolean supportsMultiObjective() { return false; }

    @Test
    void nameIsCorrect() {
        try (pso algo = new pso(10L)) {
            assertEquals("PSO: Particle Swarm Optimization", algo.get_name());
        }
    }

    @Test
    void typedLogLinesAreExposed() {
        try (pso algo = new pso(25L)) {
            var lines = algo.getTypedLogLines();
            assertNotNull(lines);
        }
    }

    private static pso makePso(long generations, boolean memory) {
        return new pso(generations, 0.7298, 2.05, 2.05, 0.5, 5L, 2L, 4L, memory, 7L);
    }

    private static java.util.List<Double> flatten(population pop) {
        var xs = pop.get_x();
        java.util.List<Double> values = new java.util.ArrayList<>();
        for (int i = 0; i < xs.size(); i++) {
            DoubleVector x = xs.get(i);
            for (int j = 0; j < x.size(); j++) values.add(x.get(j));
        }
        return values;
    }

    private static java.util.List<Double> evolveTwice(boolean memory) {
        try (TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
             problem wrapped = new problem(prob);
             population start = new population(wrapped, 16L, 2L);
             pso algo = makePso(5L, memory);
             population middle = algo.evolve(start);
             population end = algo.evolve(middle)) {
            return flatten(end);
        }
    }

    private static java.util.List<Double> evolveOnce(boolean memory) {
        try (TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
             problem wrapped = new problem(prob);
             population start = new population(wrapped, 16L, 2L);
             pso algo = makePso(10L, memory);
             population end = algo.evolve(start)) {
            return flatten(end);
        }
    }

    @Test
    void memoryCarriesFullSwarmStateAcrossEvolveCalls() {
        // pagmo 2.20: with memory on, 5 + 5 generations is the same run as 10 generations.
        assertEquals(evolveOnce(true), evolveTwice(true));
    }

    @Test
    void withoutMemorySwarmStateIsRebuiltOnEachEvolveCall() {
        assertNotEquals(evolveOnce(false), evolveTwice(false));
    }

    @Test
    void nonFiniteParametersAreRejected() {
        double nan = Double.NaN;
        assertThrows(RuntimeException.class, () -> new pso(1L, nan, 2.05, 2.05, 0.5));
        assertThrows(RuntimeException.class, () -> new pso(1L, 0.7, nan, 2.05, 0.5));
        assertThrows(RuntimeException.class, () -> new pso(1L, 0.7, 2.05, nan, 0.5));
        assertThrows(RuntimeException.class, () -> new pso(1L, 0.7, 2.05, 2.05, nan));
    }
}
