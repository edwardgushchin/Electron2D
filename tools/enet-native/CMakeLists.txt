cmake_minimum_required(VERSION 3.16)
project(Electron2DENet C)
set(base "${CMAKE_CURRENT_SOURCE_DIR}/../../src/Vendor")
set(ENET_ROOT "${base}/ENet")
if(APPLE OR WIN32 OR ANDROID OR EMSCRIPTEN)
  include(FetchContent)
  if(NOT TARGET ZLIB::ZLIB AND (WIN32 OR ANDROID OR EMSCRIPTEN))
    include("${CMAKE_CURRENT_LIST_DIR}/../native/zlib.cmake")
    FetchContent_MakeAvailable(Zlib)
    add_library(ZLIB::ZLIB ALIAS zlibstatic)
  elseif(NOT TARGET ZLIB::ZLIB)
    find_package(ZLIB REQUIRED)
  endif()
  FetchContent_Declare(Zstd
    URL https://github.com/meta/zstd/releases/download/v1.6.0/zstd-1.6.0.tar.gz
    URL_HASH SHA256=2ba599ae2a257976278e7e71e998433a387bfd18aa7b78678229fd5d84f5e9b8
    SOURCE_SUBDIR build/cmake)
  set(ZSTD_BUILD_STATIC ON CACHE BOOL "" FORCE)
  set(ZSTD_BUILD_SHARED OFF CACHE BOOL "" FORCE)
  set(ZSTD_BUILD_PROGRAMS OFF CACHE BOOL "" FORCE)
  set(ZSTD_BUILD_TESTS OFF CACHE BOOL "" FORCE)
  # Keep the legacy frame support previously enabled by the upstream default.
  option(ZSTD_LEGACY_SUPPORT "Enable legacy Zstandard frame decoding" ON)
  set(ZSTD_MULTITHREAD_SUPPORT OFF CACHE BOOL "" FORCE)
  set(CMAKE_POSITION_INDEPENDENT_CODE ON)
  FetchContent_MakeAvailable(Zstd)
  set(ZSTD_LIBRARY libzstd_static)
else()
  find_package(ZLIB REQUIRED)
  find_library(ZSTD_LIBRARY NAMES zstd REQUIRED)
endif()
set(E2D_ENET_KIND SHARED)
if(ELECTRON2D_STATIC_NATIVE)
  set(E2D_ENET_KIND STATIC)
endif()
find_package(Threads REQUIRED)
add_library(Electron2DENet ${E2D_ENET_KIND} bridge.c memory.c
  "${base}/ENet/callbacks.c" "${base}/ENet/compress.c" "${base}/ENet/host.c"
  "${base}/ENet/list.c" "${base}/ENet/packet.c" "${base}/ENet/peer.c" "${base}/ENet/protocol.c"
  "${base}/FastLZ/fastlz.c")
target_include_directories(Electron2DENet PRIVATE "${base}/ENet/include" "${base}/FastLZ")
if(APPLE OR WIN32 OR ANDROID OR EMSCRIPTEN)
  target_include_directories(Electron2DENet PRIVATE "${zstd_SOURCE_DIR}/lib")
endif()
target_compile_features(Electron2DENet PRIVATE c_std_11)
target_link_libraries(Electron2DENet PRIVATE ZLIB::ZLIB "${ZSTD_LIBRARY}" Threads::Threads)
set_target_properties(Electron2DENet PROPERTIES C_VISIBILITY_PRESET hidden LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}"
  ARCHIVE_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}" RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}")
add_executable(Electron2DMemoryCheck EXCLUDE_FROM_ALL check_allocator.c memory.c)
target_compile_features(Electron2DMemoryCheck PRIVATE c_std_11)
target_link_libraries(Electron2DMemoryCheck PRIVATE Threads::Threads)

if(ELECTRON2D_STATIC_NATIVE)
  # The application linker resolves the platform-specific socket adapter.
elseif(APPLE)
  set_target_properties(Electron2DENet PROPERTIES INSTALL_NAME_DIR "@rpath" BUILD_WITH_INSTALL_NAME_DIR TRUE SKIP_BUILD_RPATH TRUE)
  target_link_options(Electron2DENet PRIVATE "-Wl,-exported_symbols_list,${CMAKE_CURRENT_SOURCE_DIR}/exports-macos.txt")
elseif(WIN32)
  file(READ "${CMAKE_CURRENT_SOURCE_DIR}/exports-macos.txt" E2D_EXPORTS)
  string(REGEX REPLACE "(^|\n)_" "\\1" E2D_EXPORTS "${E2D_EXPORTS}")
  file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/exports.def" "EXPORTS\n${E2D_EXPORTS}")
  target_sources(Electron2DENet PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/exports.def")
  target_link_libraries(Electron2DENet PRIVATE bcrypt ws2_32)
else()
  target_link_options(Electron2DENet PRIVATE "-Wl,--no-undefined" "-Wl,-soname,libElectron2DENet.so")
endif()

# Test-only stock socket backend: independent of the engine routing/DTLS adapter.
set(ENET_SOCKET_SOURCE unix.c)
if(WIN32)
  set(ENET_SOCKET_SOURCE win32.c)
endif()
add_executable(Electron2DENetOracle EXCLUDE_FROM_ALL oracle.c
  ${ENET_ROOT}/callbacks.c ${ENET_ROOT}/compress.c ${ENET_ROOT}/host.c
  ${ENET_ROOT}/list.c ${ENET_ROOT}/packet.c ${ENET_ROOT}/peer.c
  ${ENET_ROOT}/protocol.c ${ENET_ROOT}/${ENET_SOCKET_SOURCE})
target_include_directories(Electron2DENetOracle PRIVATE ${ENET_ROOT}/include)
if(WIN32)
  target_link_libraries(Electron2DENetOracle PRIVATE winmm ws2_32)
else()
  target_compile_definitions(Electron2DENetOracle PRIVATE HAS_SOCKLEN_T=1 HAS_FCNTL=1 HAS_POLL=1 HAS_INET_PTON=1 HAS_INET_NTOP=1 HAS_MSGHDR_FLAGS=1)
endif()

# Test-only allocator failure oracle compiles the exact production bridge callbacks.
add_executable(Electron2DENetMemory EXCLUDE_FROM_ALL check_memory.c
  "${base}/ENet/callbacks.c" "${base}/ENet/compress.c" "${base}/ENet/host.c"
  "${base}/ENet/list.c" "${base}/ENet/packet.c" "${base}/ENet/peer.c" "${base}/ENet/protocol.c"
  "${base}/FastLZ/fastlz.c")
target_compile_features(Electron2DENetMemory PRIVATE c_std_11)
target_include_directories(Electron2DENetMemory PRIVATE "${base}/ENet/include" "${base}/FastLZ")
if(APPLE OR WIN32 OR ANDROID OR EMSCRIPTEN)
  target_include_directories(Electron2DENetMemory PRIVATE "${zstd_SOURCE_DIR}/lib")
endif()
target_link_libraries(Electron2DENetMemory PRIVATE ZLIB::ZLIB "${ZSTD_LIBRARY}")
if(WIN32)
  target_link_libraries(Electron2DENetMemory PRIVATE bcrypt ws2_32)
endif()
