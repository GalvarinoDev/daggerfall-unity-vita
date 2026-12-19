cmake_minimum_required(VERSION 3.16)

if(NOT DEFINED CMAKE_TOOLCHAIN_FILE)
  if(DEFINED ENV{VITASDK})
    set(CMAKE_TOOLCHAIN_FILE "$ENV{VITASDK}/share/vita.toolchain.cmake" CACHE PATH "toolchain file")
  else()
    message(FATAL_ERROR "Set VITASDK to the vitasdk folder.")
  endif()
endif()

project(dfubootmusic C)
include("${VITASDK}/share/vita.cmake" REQUIRED)

# The song is played by DFU's synth in C (vita/midisynth); libm (static, newlib) for its pow/sin/log10, libgcc for helpers
include_directories(../midisynth)
add_executable(dfubootmusic main.c ../midisynth/dfsynth.c)
target_compile_options(dfubootmusic PRIVATE -O2 -Wall -DDFS_EXTERNAL_POOLS)
target_link_libraries(dfubootmusic
  SceLibKernel_stub
  SceIofilemgr_stub
  SceKernelThreadMgr_stub
  SceAudio_stub
  SceDisplay_stub
  SceSysmem_stub
  m
  gcc
)
set_target_properties(dfubootmusic PROPERTIES LINK_FLAGS "-nostdlib")

vita_create_self(dfubootmusic.suprx dfubootmusic CONFIG exports.yml UNSAFE)

# Same code, loaded by the game itself from app0:sce_module (no taiHEN)
add_executable(dfusplash main.c ../midisynth/dfsynth.c)
target_compile_options(dfusplash PRIVATE -O2 -Wall -DDFU_SPLASH -DDFS_EXTERNAL_POOLS)
target_link_libraries(dfusplash SceLibKernel_stub SceIofilemgr_stub SceKernelThreadMgr_stub SceAudio_stub SceDisplay_stub SceSysmem_stub m gcc)
set_target_properties(dfusplash PROPERTIES LINK_FLAGS "-nostdlib")
vita_create_self(dfusplash.suprx dfusplash CONFIG exports.yml UNSAFE)
