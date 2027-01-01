cmake_minimum_required(VERSION 3.21)
project(ElDiary VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_AUTOMOC ON)
set(CMAKE_INCLUDE_CURRENT_DIR ON)

if(CMAKE_SOURCE_DIR STREQUAL CMAKE_CURRENT_SOURCE_DIR)
    set(_eldiary_top_level ON)
else()
    set(_eldiary_top_level OFF)
endif()
option(ELDIARY_BUILD_TESTS "Build ElDiary tests (test_diary / test_functional)" ${_eldiary_top_level})
set(_eldiary_default_qtcpp "${CMAKE_CURRENT_SOURCE_DIR}/../ElPlus.QtCpp")
if(NOT EXISTS "${_eldiary_default_qtcpp}/CMakeLists.txt")
    set(_eldiary_default_qtcpp "${CMAKE_CURRENT_SOURCE_DIR}/../ElPlus/src/ElPlus.QtCpp")
endif()
set(ELPLUS_QTCPP_DIR "${_eldiary_default_qtcpp}" CACHE PATH
    "ElPlus.QtCpp 组件库目录（独立构建时仅构建其静态库 ElPlusQt 作为依赖，不构建 Demo / 库测试；默认自动探测 ../ElPlus.QtCpp 或 ../ElPlus/src/ElPlus.QtCpp）")

find_package(Qt6 6.5 REQUIRED COMPONENTS Core Gui Widgets Svg PrintSupport Sql)

if(NOT TARGET ElPlusQt)
    set(ELPLUS_QT_BUILD_TESTS OFF CACHE BOOL "Build ElPlus.QtCpp tests" FORCE)
    set(ELPLUS_QT_BUILD_DEMO OFF CACHE BOOL "Build ElPlus.QtCpp demo" FORCE)
    add_subdirectory("${ELPLUS_QTCPP_DIR}" "${CMAKE_CURRENT_BINARY_DIR}/ElPlus.QtCpp" EXCLUDE_FROM_ALL)
endif()

add_library(ElDiaryCore STATIC
    DiaryModel.cpp
    DiaryModel.h
    DiarySkin.cpp
    DiarySkin.h
    DiaryLunar.cpp
    DiaryLunar.h
    DiaryChinese.cpp
    DiaryChinese.h
)
target_include_directories(ElDiaryCore PUBLIC "${CMAKE_CURRENT_SOURCE_DIR}")
target_link_libraries(ElDiaryCore PUBLIC ElPlusQt Qt6::Sql)

add_library(ElDiaryUi STATIC
    DiaryWidgets.cpp
    DiaryWidgets.h
    DiaryPages.cpp
    DiaryPages.h
    DiaryDialogs.cpp
    DiaryDialogs.h
    DiaryExtras.cpp
    DiaryExtras.h
    DiaryTools.cpp
    DiaryTools.h
    DiaryMemory.cpp
    DiaryMemory.h
    DiaryWindow.cpp
    DiaryWindow.h
)
target_include_directories(ElDiaryUi PUBLIC "${CMAKE_CURRENT_SOURCE_DIR}")
target_link_libraries(ElDiaryUi PUBLIC ElDiaryCore ElPlusQt Qt6::PrintSupport)
if(WIN32)
    target_link_libraries(ElDiaryUi PUBLIC psapi)
endif()

add_executable(ElDiary main.cpp)
target_link_libraries(ElDiary PRIVATE ElDiaryUi ElDiaryCore ElPlusQt)

add_executable(ElDiaryMcp DiaryMcp.cpp)
target_link_libraries(ElDiaryMcp PRIVATE ElDiaryCore ElPlusQt)

if(ELDIARY_BUILD_TESTS)
    find_package(Qt6 6.5 REQUIRED COMPONENTS Test)
    enable_testing()
    add_subdirectory(tests)
endif()

if(WIN32)
    get_filename_component(_eldiary_qt_prefix "${Qt6_DIR}/../../.." ABSOLUTE)
    find_program(ELDIARY_WINDEPLOYQT NAMES windeployqt windeployqt.exe HINTS "${_eldiary_qt_prefix}/bin")
    if(ELDIARY_WINDEPLOYQT)
        add_custom_command(TARGET ElDiary POST_BUILD
            COMMAND "${ELDIARY_WINDEPLOYQT}" --release --compiler-runtime
                --no-translations --no-system-d3d-compiler --no-opengl-sw
                --include-plugins qoffscreen,qsqlite
                "$<TARGET_FILE:ElDiary>"
            COMMENT "Deploying Qt runtime for ElDiary"
            VERBATIM)
    endif()
endif()
