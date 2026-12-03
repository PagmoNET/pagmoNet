# Version stamping shared by both native wrappers (native/ for C#, PagmoNet4j/pagmoWrapper for Java).
#
# There is no separate hand-maintained native version. Precedence:
#   1. -DPAGMONET_VERSION=<v>          explicit
#   2. environment PAGMONET_VERSION    how the release workflows pass the release tag, so that
#                                      every cmake invocation (scripts or direct) picks it up
#   3. the owning package's version file (Directory.Build.props / gradle.properties)
# <v> is MAJOR.MINOR.PATCH with an optional pre-release/build suffix (e.g. 1.2.0-rc.1) and an
# optional leading "v".
include_guard(GLOBAL)

set(_PAGMONET_VERSION_MODULE_DIR "${CMAKE_CURRENT_LIST_DIR}")

# pagmonet_resolve_version(<version-file> <regex-with-the-version-as-group-1>)
# Sets PAGMONET_VERSION_FULL, PAGMONET_VERSION_NUMERIC and PAGMONET_VERSION_{MAJOR,MINOR,PATCH}
# in the caller's scope.
function(pagmonet_resolve_version version_file version_regex)
    if(DEFINED PAGMONET_VERSION AND NOT "${PAGMONET_VERSION}" STREQUAL "")
        set(_version "${PAGMONET_VERSION}")
        set(_origin "-DPAGMONET_VERSION")
    elseif(NOT "$ENV{PAGMONET_VERSION}" STREQUAL "")
        set(_version "$ENV{PAGMONET_VERSION}")
        set(_origin "environment PAGMONET_VERSION")
    else()
        if(NOT EXISTS "${version_file}")
            message(FATAL_ERROR "PagmoNet version file not found: ${version_file}")
        endif()
        file(READ "${version_file}" _content)
        if(NOT "\n${_content}" MATCHES "${version_regex}")
            message(FATAL_ERROR "Could not read a version from ${version_file}")
        endif()
        set(_version "${CMAKE_MATCH_1}")
        set(_origin "${version_file}")
        # Re-run configure when the package version changes.
        set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${version_file}")
    endif()

    string(STRIP "${_version}" _version)
    string(REGEX REPLACE "^v" "" _version "${_version}")
    if(NOT _version MATCHES "^([0-9]+)\\.([0-9]+)\\.([0-9]+)([-+][0-9A-Za-z.+-]+)?$")
        message(FATAL_ERROR "Invalid PagmoNet version '${_version}' (from ${_origin}); expected MAJOR.MINOR.PATCH[-suffix]")
    endif()

    set(PAGMONET_VERSION_MAJOR "${CMAKE_MATCH_1}" PARENT_SCOPE)
    set(PAGMONET_VERSION_MINOR "${CMAKE_MATCH_2}" PARENT_SCOPE)
    set(PAGMONET_VERSION_PATCH "${CMAKE_MATCH_3}" PARENT_SCOPE)
    set(PAGMONET_VERSION_NUMERIC "${CMAKE_MATCH_1}.${CMAKE_MATCH_2}.${CMAKE_MATCH_3}" PARENT_SCOPE)
    set(PAGMONET_VERSION_FULL "${_version}" PARENT_SCOPE)
    message(STATUS "PagmoNet native version ${_version} (from ${_origin})")
endfunction()

# pagmonet_add_version_resource(<target> <file-description>)
# Windows only: embeds a VERSIONINFO resource so the DLL reports its release in file properties.
function(pagmonet_add_version_resource target description)
    if(NOT WIN32)
        return()
    endif()
    set(PAGMONET_RC_DESCRIPTION "${description}")
    set(PAGMONET_RC_FILENAME "${target}.dll")
    if(PAGMONET_VERSION_FULL MATCHES "-")
        set(PAGMONET_RC_FILEFLAGS "VS_FF_PRERELEASE")
    else()
        set(PAGMONET_RC_FILEFLAGS "0x0L")
    endif()
    set(_rc "${CMAKE_CURRENT_BINARY_DIR}/${target}_version.rc")
    configure_file("${_PAGMONET_VERSION_MODULE_DIR}/version.rc.in" "${_rc}" @ONLY)
    target_sources(${target} PRIVATE "${_rc}")
endfunction()
