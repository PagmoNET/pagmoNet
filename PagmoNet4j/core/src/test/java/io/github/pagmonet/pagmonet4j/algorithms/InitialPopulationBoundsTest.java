package io.github.pagmonet.pagmonet4j.algorithms;

import io.github.pagmonet.pagmonet4j.*;
import io.github.pagmonet.pagmonet4j.problems.*;
import io.github.pagmonet.pagmonet4j.testproblems.*;
import java.util.function.DoubleUnaryOperator;
import java.util.function.Function;
import java.util.function.Supplier;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

/**
 * Mirrors Test_initial_population_bounds.cs: pagmo 2.20 rejects initial populations with genes that
 * are non-finite or outside the problem bounds.
 */
class InitialPopulationBoundsTest {

    private static final Supplier<IProblem> MULTI = TwoDimensionalMultiObjectiveProblem::new;
    private static final Supplier<IProblem> SINGLE = TwoDimensionalSingleObjectiveProblem::new;
    private static final DoubleUnaryOperator ABOVE_UPPER = upper -> upper + 1.0;
    private static final DoubleUnaryOperator NOT_A_NUMBER = upper -> Double.NaN;

    @Test void nsga2OutOfBounds()   { check(MULTI, p -> { try (nsga2 a = new nsga2(1L)) { return a.evolve(p); } }, ABOVE_UPPER); }
    @Test void nsga3OutOfBounds()   { check(MULTI, p -> { try (nsga3 a = smallNsga3()) { return a.evolve(p); } }, ABOVE_UPPER); }
    @Test void moeadOutOfBounds()   { check(MULTI, p -> { try (moead a = new moead(1L)) { return a.evolve(p); } }, ABOVE_UPPER); }
    @Test void moeadGenOutOfBounds(){ check(MULTI, p -> { try (moead_gen a = new moead_gen(1L)) { return a.evolve(p); } }, ABOVE_UPPER); }
    @Test void sgaOutOfBounds()     { check(SINGLE, p -> { try (sga a = new sga(1L)) { return a.evolve(p); } }, ABOVE_UPPER); }

    @Test void nsga2NonFinite()     { check(MULTI, p -> { try (nsga2 a = new nsga2(1L)) { return a.evolve(p); } }, NOT_A_NUMBER); }
    @Test void nsga3NonFinite()     { check(MULTI, p -> { try (nsga3 a = smallNsga3()) { return a.evolve(p); } }, NOT_A_NUMBER); }
    @Test void moeadNonFinite()     { check(MULTI, p -> { try (moead a = new moead(1L)) { return a.evolve(p); } }, NOT_A_NUMBER); }
    @Test void moeadGenNonFinite()  { check(MULTI, p -> { try (moead_gen a = new moead_gen(1L)) { return a.evolve(p); } }, NOT_A_NUMBER); }
    @Test void sgaNonFinite()       { check(SINGLE, p -> { try (sga a = new sga(1L)) { return a.evolve(p); } }, NOT_A_NUMBER); }

    private static nsga3 smallNsga3() {
        return new nsga3(1L, 1.0, 30.0, 0.1, 20.0, 4L, 0L, true, 1L, false);
    }

    private static void check(Supplier<IProblem> problems, Function<population, population> evolve,
                              DoubleUnaryOperator poison) {
        IProblem udp = problems.get();
        try (problem wrapped = new problem(udp);
             population pop = new population(wrapped, 24L, 2L)) {

            // Control: the same setup is accepted before an individual is poisoned.
            evolve.apply(pop).delete();

            PairOfDoubleVectors bounds = udp.get_bounds();
            DoubleVector upper = bounds.getSecond();
            DoubleVector x = new DoubleVector();
            for (int i = 0; i < upper.size(); i++) x.add(poison.applyAsDouble(upper.get(i)));
            pop.set_x(0L, x);

            RuntimeException ex = assertThrows(RuntimeException.class, () -> evolve.apply(pop));
            assertTrue(ex.getMessage().contains("outside the problem bounds"), ex.getMessage());
        }
    }
}
