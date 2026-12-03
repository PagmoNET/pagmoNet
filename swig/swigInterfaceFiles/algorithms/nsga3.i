%{
#include "pagmo/algorithm.hpp"
#include "pagmo/algorithms/nsga3.hpp"
%}

%typemap(csclassmodifiers) pagmo::nsga3 "public partial class"
%ignore pagmo::nsga3::get_log() const;

class pagmo::nsga3
{
public:
    typedef std::tuple<unsigned, unsigned long long, pagmo::vector_double> log_line_type;
    typedef std::vector<log_line_type> log_type;

    extern nsga3(unsigned gen = 1u, double cr = 1.0, double eta_c = 30., double mut = 0.10, double eta_mut = 20.,
        std::size_t divisions = 12u, std::size_t divisions_inner = 0u, bool random_mating = true,
        unsigned seed = pagmo::random_device::next(), bool use_memory = false);

    extern pagmo::population evolve(pagmo::population) const;
    extern void set_seed(unsigned);
    extern unsigned get_seed() const;
    extern void set_verbosity(unsigned level);
    extern unsigned get_verbosity() const;
    extern void set_bfe(const pagmo::bfe &b);
    extern std::string get_name() const;
    extern std::string get_extra_info() const;
    extern const log_type &get_log() const;
};

%extend pagmo::nsga3 {
    int get_log_entry_count() const { return (int)$self->get_log().size(); }
    ::pagmoWrap::MoVectorLogEntry get_log_entry(int idx) const {
        const auto& line = $self->get_log().at((std::size_t)idx);
        return {std::get<0>(line), std::get<1>(line), std::get<2>(line)};
    }

    pagmo::algorithm to_algorithm() const
    {
        return pagmo::algorithm(*self);
    }
}

