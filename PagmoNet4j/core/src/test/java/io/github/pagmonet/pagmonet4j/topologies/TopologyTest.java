package io.github.pagmonet.pagmonet4j.topologies;

import io.github.pagmonet.pagmonet4j.*;
import io.github.pagmonet.pagmonet4j.testproblems.*;
import org.junit.jupiter.api.Test;
import static org.junit.jupiter.api.Assertions.*;

/** Smoke tests for the three built-in topologies. */
class TopologyTest {

    @Test
    void ringTopologyEvolvesWithoutError() {
        TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
        de algo = new de(10L);
        try (ring topo = new ring(); archipelago archi = new archipelago()) {
            archi.set_topology_ring(topo);
            for (int i = 0; i < 4; i++) archi.pushBackIsland(algo, prob, 16L, (long) i);
            archi.evolve(1L);
            archi.waitFor();
            assertEquals(4L, archi.size());
        }
    }

    @Test
    void fullyConnectedTopologyEvolvesWithoutError() {
        TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
        de algo = new de(10L);
        try (fully_connected topo = new fully_connected(); archipelago archi = new archipelago()) {
            archi.set_topology_fully_connected(topo);
            for (int i = 0; i < 4; i++) archi.pushBackIsland(algo, prob, 16L, (long) i);
            archi.evolve(1L);
            archi.waitFor();
            assertEquals(4L, archi.size());
        }
    }

    @Test
    void presizedTopologyExceedingIslandCountIsRejected() {
        // A ring pre-sized to 8 vertices, set on an archipelago that isn't already 8 islands, would
        // leave the topology with more vertices than islands and later crash inside evolve() with
        // "cannot access the migrants of the island". The wrapper rejects it up front instead.
        try (ring topo = new ring(8L, 0.7); archipelago archi = new archipelago()) {
            RuntimeException ex = assertThrows(RuntimeException.class,
                () -> archi.set_topology_ring(topo));
            assertTrue(ex.getMessage().contains("vertices") && ex.getMessage().contains("island"),
                "guard message should explain the vertex/island mismatch, got: " + ex.getMessage());
        }
    }

    @Test
    void freeFormTopologyConstructsCorrectly() {
        free_form topo = new free_form();
        assertNotNull(topo.get_name());
        topo.delete();
    }

    // ── Connection-data tests ─────────────────────────────────────────────────

    @Test
    void ringTopologyHasTwoNeighborsPerIsland() {
        // A ring with N islands: every island has exactly 2 neighbors
        // (the predecessor and the successor in the ring).
        final int N = 5;
        try (ring topo = new ring()) {
            for (int i = 0; i < N; i++) topo.push_back();
            for (int i = 0; i < N; i++) {
                TopologyConnections conn = topo.get_connections(i);
                assertEquals(2, conn.getFirst().size(),
                    "ring island " + i + " must have exactly 2 neighbors, got " + conn.getFirst().size());
            }
        }
    }

    @Test
    void fullyConnectedTopologyHasNMinusOneNeighborsPerIsland() {
        // A fully-connected topology with N islands: every island has N-1 neighbors.
        final int N = 4;
        try (fully_connected topo = new fully_connected()) {
            for (int i = 0; i < N; i++) topo.push_back();
            for (int i = 0; i < N; i++) {
                TopologyConnections conn = topo.get_connections(i);
                assertEquals(N - 1, conn.getFirst().size(),
                    "fully_connected island " + i + " must have " + (N - 1) + " neighbors");
            }
        }
    }

    @Test
    void ringConnectionWeightsArePositive() {
        try (ring topo = new ring()) {
            for (int i = 0; i < 3; i++) topo.push_back();
            TopologyConnections conn = topo.get_connections(0);
            for (int j = 0; j < conn.getSecond().size(); j++) {
                assertTrue(conn.getSecond().get(j) > 0.0,
                    "connection weight must be positive, got " + conn.getSecond().get(j));
            }
        }
    }

    @Test
    void setTopologyPadsUndersizedTopologyToIslandCount() {
        // pagmo 2.20: set_topology auto-syncs an undersized topology up to the island count.
        TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
        de algo = new de(10L);
        try (archipelago archi = new archipelago()) {
            for (int i = 0; i < 3; i++) archi.pushBackIsland(algo, prob, 16L, (long) i);
            try (ring topo = new ring()) {
                assertEquals(0L, topo.num_vertices());
                archi.set_topology_ring(topo);
            }
            assertEquals(3L, archi.get_topology_num_vertices());
        }
    }

    @Test
    void topologyVertexCountTracksPushedIslands() {
        TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
        de algo = new de(10L);
        try (ring topo = new ring(); archipelago archi = new archipelago()) {
            archi.set_topology_ring(topo);
            assertEquals(0L, archi.get_topology_num_vertices());
            for (int i = 0; i < 2; i++) archi.pushBackIsland(algo, prob, 16L, (long) i);
            assertEquals(2L, archi.get_topology_num_vertices());
        }
    }

    @Test
    void getTopologyReturnsAnIndependentGenericCopy() {
        TwoDimensionalSingleObjectiveProblem prob = new TwoDimensionalSingleObjectiveProblem();
        de algo = new de(10L);
        try (ring ringTopo = new ring(); archipelago archi = new archipelago()) {
            archi.set_topology_ring(ringTopo);
            for (int i = 0; i < 4; i++) archi.pushBackIsland(algo, prob, 16L, (long) i);

            topology copy = archi.get_topology();
            try {
                assertEquals("Ring", copy.get_name());
                assertEquals(4L, copy.num_vertices());
                assertEquals(2, copy.get_connections(0).getFirst().size());

                copy.push_back();
                assertEquals(5L, copy.num_vertices());
                assertEquals(4L, archi.get_topology_num_vertices(), "mutating the copy must not affect the archipelago");
            } finally {
                copy.delete();
            }
        }
    }
}
