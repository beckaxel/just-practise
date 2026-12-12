cmake_minimum_required(VERSION 3.24)

# RtMidi als gemeinsame Bibliothek, nur für den Vergleich in Prüfpunkt 11.
#
#   cmake -S prototypes/MidiCheck/native -B prototypes/MidiCheck/native/build
#   cmake --build prototypes/MidiCheck/native/build --config Release
#
# Unter Linux braucht der Bau die Header von ALSA (Debian/Ubuntu: libasound2-dev). Liegen sie nicht im System,
# zeigen ALSA_INCLUDE_DIR und ALSA_LIBRARY auf eine andere Stelle. Die Bibliothek landet in build/out/.

project(midicheck LANGUAGES CXX)

if(NOT CMAKE_CONFIGURATION_TYPES AND NOT CMAKE_BUILD_TYPE)
    set(CMAKE_BUILD_TYPE Release CACHE STRING "" FORCE)
endif()

set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")

set(BUILD_SHARED_LIBS ON CACHE BOOL "" FORCE)
set(RTMIDI_API_JACK OFF CACHE BOOL "" FORCE)
set(RTMIDI_BUILD_TESTING OFF CACHE BOOL "" FORCE)
set(RTMIDI_BUILD_PYTHON OFF CACHE BOOL "" FORCE)

# Feste Version, angegeben als Commit. RtMidi steht unter einer MIT-artigen Lizenz.
include(FetchContent)
FetchContent_Declare(
    rtmidi
    GIT_REPOSITORY https://github.com/thestk/rtmidi.git
    GIT_TAG 6.0.0
)
FetchContent_MakeAvailable(rtmidi)

set(out ${CMAKE_BINARY_DIR}/out)
set_target_properties(rtmidi PROPERTIES
    LIBRARY_OUTPUT_DIRECTORY ${out}
    LIBRARY_OUTPUT_DIRECTORY_RELEASE ${out}
    RUNTIME_OUTPUT_DIRECTORY ${out}
    RUNTIME_OUTPUT_DIRECTORY_RELEASE ${out})
