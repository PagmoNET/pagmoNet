// swigInterfaceFiles/archipelago.i

%{
#include "pagmo/archipelago.hpp"
#include "pagmo/island.hpp"
#include "pagmo/algorithm.hpp"
#include "pagmo/problem.hpp"
#include "pagmo/population.hpp"
#include "pagmo/bfe.hpp"
#include "pagmo/r_policy.hpp"
#include "pagmo/s_policy.hpp"
#include "pagmo/topology.hpp"
#include "pagmo/topologies/unconnected.hpp"
#include "pagmo/topologies/fully_connected.hpp"
#include "pagmo/topologies/ring.hpp"
#include "pagmo/topologies/free_form.hpp"

#include "tuple_adapters.h"
#include "archipelago_swig.h"

#include <stdexcept>
#include <string>

namespace pagmoNetWrap {
// Guard against the pagmo archipelago invariant violation that otherwise surfaces, much later and
// cryptically, as "cannot access the migrants of the island" during evolve(). pagmo grows the
// migrants database one entry per island (via push_back) but grows the topology BOTH per push_back
// AND on set_topology. Since pagmo 2.20, set_topology pads an UNDERSIZED topology up to the island
// count, but it still never rejects an OVERSIZED one (see pagmo archipelago.cpp set_topology). So a
// pre-sized connected topology (e.g. ring(8)) set on an archipelago, followed by push_back, leaves
// the topology with more vertices than islands, and migration then indexes past the migrants db.
// Rejecting num_vertices > island-count up front turns that latent runtime crash into an immediate,
// clear error. (num_vertices <= island-count is safe: pagmo pads undersized topologies, so any
// islands beyond the original vertex count simply have no migration edges.)
inline void require_topology_fits(std::size_t num_vertices, std::size_t num_islands, const char *fn) {
    if (num_vertices > num_islands) {
        throw std::invalid_argument(
            std::string(fn) + ": the topology has " + std::to_string(num_vertices)
            + " vertices but the archipelago has " + std::to_string(num_islands)
            + " island(s); a connected topology's vertex count must not exceed the island count. "
              "Set an empty topology (e.g. new ring()) on an empty archipelago and push_back islands "
              "so the topology grows with them, or size the topology to match the existing islands.");
    }
}
}
%}

// Your pattern.
%typemap(csclassmodifiers) pagmo::archipelago "public partial class"
%typemap(csclassmodifiers) archipelago "public partial class"

// Override csdisposing to extend the delete logic with an OnManagedDispose() hook.
// csdispose (not overridden) generates ~archipelago() + public void Dispose() per SWIG default.
// cscode (below) only injects the partial method declaration.
%typemap(csdisposing, methodname="Dispose", methodmodifiers="protected", parameters="bool disposing") pagmo::archipelago {
    lock(this) {
      if (swigCPtr.Handle != global::System.IntPtr.Zero) {
        if (swigCMemOwn) {
          swigCMemOwn = false;
          $imcall;
        }
        swigCPtr = new global::System.Runtime.InteropServices.HandleRef(null, global::System.IntPtr.Zero);
      }
    }
    if (disposing) OnManagedDispose();
  }

%typemap(cscode) pagmo::archipelago %{
  partial void OnManagedDispose();
%}

// SWIG parses only the facade.
%include "archipelago_swig.h"

// We return std::vector<...> in extensions.
%include "std_vector.i"

// Adapter structs for IndividualsGroup and MigrationEntry.
%include "tuple_adapters.h"

// ------------------------------------------------------------
// IMPORTANT: We do NOT declare class pagmo::archipelago here.
// The facade lives in archipelago_swig.h (under #ifdef SWIG).
// ------------------------------------------------------------


// ------------------------------------------------------------
// Explicit ignores for things we are not wrapping directly.
// ------------------------------------------------------------

// SWIG can't wrap operator[] cleanly
%ignore pagmo::archipelago::operator[];

// Iterators are not worth it in v1.
%ignore pagmo::archipelago::begin;
%ignore pagmo::archipelago::end;


// ------------------------------------------------------------
// Extensions
// ------------------------------------------------------------
%extend pagmo::archipelago {

    // ----------------------------
    // Island snapshot access
    // ----------------------------
    pagmo::island get_island_copy(std::size_t idx) const {
        return ::pagmoWrap::Archipelago_GetIslandCopy(*self, idx);
    }

    // ----------------------------
    // push_back wrappers
    // These take pagmo::algorithm (so you can pass bee_colony.to_algorithm()).

    std::size_t push_back_island(const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 std::size_t pop_size,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_AlgoProbSizeSeed(*self, algo, prob, pop_size, seed);
    }

    std::size_t push_back_island(const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 std::size_t pop_size,
                                 const pagmo::fair_replace &r,
                                 const pagmo::select_best &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_AlgoProbSizeFairSelectSeed(*self, algo, prob, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 std::size_t pop_size,
                                 const ::pagmoWrap::managed_r_policy &r,
                                 const ::pagmoWrap::managed_s_policy &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_AlgoProbSizeManagedPoliciesSeed(*self, algo, prob, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 const pagmo::bfe &b,
                                 std::size_t pop_size,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_AlgoProbBfeSizeSeed(*self, algo, prob, b, pop_size, seed);
    }

    std::size_t push_back_island(const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 const pagmo::bfe &b,
                                 std::size_t pop_size,
                                 const pagmo::fair_replace &r,
                                 const pagmo::select_best &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_AlgoProbBfeSizeFairSelectSeed(*self, algo, prob, b, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 const pagmo::bfe &b,
                                 std::size_t pop_size,
                                 const ::pagmoWrap::managed_r_policy &r,
                                 const ::pagmoWrap::managed_s_policy &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_AlgoProbBfeSizeManagedPoliciesSeed(*self, algo, prob, b, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::thread_island &isl,
                                 const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 std::size_t pop_size,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_ThreadIslAlgoProbSizeSeed(*self, isl, algo, prob, pop_size, seed);
    }

    std::size_t push_back_island(const pagmo::thread_island &isl,
                                 const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 std::size_t pop_size,
                                 const pagmo::fair_replace &r,
                                 const pagmo::select_best &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_ThreadIslAlgoProbSizeFairSelectSeed(*self, isl, algo, prob, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::thread_island &isl,
                                 const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 std::size_t pop_size,
                                 const ::pagmoWrap::managed_r_policy &r,
                                 const ::pagmoWrap::managed_s_policy &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_ThreadIslAlgoProbSizeManagedPoliciesSeed(*self, isl, algo, prob, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::thread_island &isl,
                                 const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 const pagmo::bfe &b,
                                 std::size_t pop_size,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_ThreadIslAlgoProbBfeSizeSeed(*self, isl, algo, prob, b, pop_size, seed);
    }

    std::size_t push_back_island(const pagmo::thread_island &isl,
                                 const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 const pagmo::bfe &b,
                                 std::size_t pop_size,
                                 const pagmo::fair_replace &r,
                                 const pagmo::select_best &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_ThreadIslAlgoProbBfeSizeFairSelectSeed(*self, isl, algo, prob, b, pop_size, r, s, seed);
    }

    std::size_t push_back_island(const pagmo::thread_island &isl,
                                 const pagmo::algorithm &algo,
                                 const pagmo::problem &prob,
                                 const pagmo::bfe &b,
                                 std::size_t pop_size,
                                 const ::pagmoWrap::managed_r_policy &r,
                                 const ::pagmoWrap::managed_s_policy &s,
                                 unsigned seed) {
        return ::pagmoWrap::Archipelago_PushBack_ThreadIslAlgoProbBfeSizeManagedPoliciesSeed(*self, isl, algo, prob, b, pop_size, r, s, seed);
    }

    
    // ----------------------------
    // Migrants DB wrapper
    // Expose as vector<IndividualsGroup>
    // ----------------------------
    std::vector < ::pagmoWrap::IndividualsGroup> get_migrants_db() const {
        auto db = self->get_migrants_db();
        std::vector < ::pagmoWrap::IndividualsGroup> out;
        out.reserve(db.size());
        for (const auto &t : db) {
            out.push_back(::pagmoWrap::FromIndividualsGroupTuple(t));
        }
        return out;
    }

    void set_migrants_db_items(const std::vector < ::pagmoWrap::IndividualsGroup> &v) {
        pagmo::archipelago::migrants_db_t db;
        db.reserve(v.size());
        for (const auto &g : v) {
            db.push_back(::pagmoWrap::ToIndividualsGroupTuple(g));
        }
        self->set_migrants_db(std::move(db));
    }

    migration_type get_migration_type() const {
        return self->get_migration_type();
    }

    void set_migration_type(migration_type t) {
        self->set_migration_type(t);
    }

    migrant_handling get_migrant_handling() const {
        return self->get_migrant_handling();
    }

    void set_migrant_handling(migrant_handling m) {
        self->set_migrant_handling(m);
    }

    // A copy of the archipelago's current (type-erased) topology: name, vertex count and connections.
    // Mutating the returned object does not affect the archipelago.
    pagmo::topology get_topology() const {
        return self->get_topology();
    }

    std::string get_topology_name() const {
        return self->get_topology().get_name();
    }

    // Vertex count of the archipelago's current topology (pagmo >= 2.20 keeps this in sync with the island
    // count: set_topology pads an undersized topology and push_back grows it).
    std::size_t get_topology_num_vertices() const {
        return self->get_topology().num_vertices();
    }

    void set_topology_unconnected(const pagmo::unconnected &t) {
        self->set_topology(pagmo::topology(t));
    }

    void set_topology_fully_connected(const pagmo::fully_connected &t) {
        pagmoNetWrap::require_topology_fits(t.num_vertices(), self->size(), "set_topology_fully_connected");
        self->set_topology(pagmo::topology(t));
    }

    void set_topology_ring(const pagmo::ring &t) {
        pagmoNetWrap::require_topology_fits(t.num_vertices(), self->size(), "set_topology_ring");
        self->set_topology(pagmo::topology(t));
    }

    void set_topology_free_form(const pagmo::free_form &t) {
        pagmoNetWrap::require_topology_fits(t.num_vertices(), self->size(), "set_topology_free_form");
        self->set_topology(pagmo::topology(t));
    }

    // ----------------------------
    // Migration log wrapper
    // Expose as vector<MigrationEntry>
    // ----------------------------
    std::vector < ::pagmoWrap::MigrationEntry> get_migration_log_entries() const {
        auto log = self->get_migration_log();
        std::vector < ::pagmoWrap::MigrationEntry> out;
        out.reserve(log.size());
        for (const auto &t : log) {
            out.push_back(::pagmoWrap::FromMigrationEntryTuple(t));
        }
        return out;
    }

    // ----------------------------
    // Indexed access (avoids SWIGTYPE for vector returns in SWIG 4.2)
    // ----------------------------
    int get_migrants_db_count() const {
        return (int)self->get_migrants_db().size();
    }
    ::pagmoWrap::IndividualsGroup get_migrants_db_item(int idx) const {
        const auto& db = self->get_migrants_db();
        return ::pagmoWrap::FromIndividualsGroupTuple(db.at((std::size_t)idx));
    }
    int get_migration_log_entry_count() const {
        return (int)self->get_migration_log().size();
    }
    ::pagmoWrap::MigrationEntry get_migration_log_entry(int idx) const {
        const auto& log = self->get_migration_log();
        return ::pagmoWrap::FromMigrationEntryTuple(log.at((std::size_t)idx));
    }
}
