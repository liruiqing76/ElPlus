cmake_minimum_required(VERSION 3.21)
project(ElPlusQtCpp VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_AUTOMOC ON)
set(CMAKE_INCLUDE_CURRENT_DIR ON)

if(CMAKE_SOURCE_DIR STREQUAL CMAKE_CURRENT_SOURCE_DIR)
    set(_elplus_qt_top_level ON)
else()
    set(_elplus_qt_top_level OFF)
endif()
option(ELPLUS_QT_BUILD_TESTS "Build ElPlus.QtCpp tests" ${_elplus_qt_top_level})
option(ELPLUS_QT_BUILD_DEMO "Build ElPlus.QtCpp demo" ${_elplus_qt_top_level})
option(ELPLUS_QT_BUILD_DIARY "Build ElDiary (eDiary 1:1 clone)" ${_elplus_qt_top_level})

find_package(Qt6 6.5 REQUIRED COMPONENTS Core Gui Widgets Svg)

# 复用 ElQT Python 版由 tools/elqt_export.py 生成的同一套令牌 / 语言 / 图标数据，
# 直接编译进 Qt 资源，运行期不依赖源码目录。
set(ELQT_PY_DIR "${CMAKE_CURRENT_SOURCE_DIR}/../ElPlus.Qt/elqt")
set(ELQT_DATA_DIR "${ELQT_PY_DIR}/data")
set(ELQT_ICONS_DIR "${ELQT_PY_DIR}/assets/icons")

if(NOT EXISTS "${ELQT_DATA_DIR}/tokens.json")
    message(FATAL_ERROR "未找到 ElQT 共享数据：${ELQT_DATA_DIR}/tokens.json，请先运行 python tools/elqt_export.py")
endif()

file(GLOB ELPLUS_QT_HEADERS CONFIGURE_DEPENDS "${CMAKE_CURRENT_SOURCE_DIR}/include/ElPlus/*.h")
file(GLOB ELPLUS_QT_SOURCES CONFIGURE_DEPENDS "${CMAKE_CURRENT_SOURCE_DIR}/src/*.cpp" "${CMAKE_CURRENT_SOURCE_DIR}/src/core/*.cpp" "${CMAKE_CURRENT_SOURCE_DIR}/src/widgets/*.cpp")
file(GLOB ELQT_ICON_FILES CONFIGURE_DEPENDS "${ELQT_ICONS_DIR}/*.svg")

add_library(ElPlusQt STATIC ${ELPLUS_QT_HEADERS} ${ELPLUS_QT_SOURCES})
add_library(ElPlus::Qt ALIAS ElPlusQt)
target_include_directories(ElPlusQt PUBLIC "${CMAKE_CURRENT_SOURCE_DIR}/include")
target_link_libraries(ElPlusQt PUBLIC Qt6::Core Qt6::Gui Qt6::Widgets Qt6::Svg)
if(MSVC)
    target_compile_options(ElPlusQt PRIVATE /W4)
else()
    target_compile_options(ElPlusQt PRIVATE -Wall -Wextra)
endif()

qt_add_resources(ElPlusQt "elplus_tokens"
    PREFIX "/elplus/data"
    BASE "${ELQT_DATA_DIR}"
    FILES
        "${ELQT_DATA_DIR}/tokens.json"
        "${ELQT_DATA_DIR}/locales.json"
        "${ELQT_DATA_DIR}/icons.json"
)
qt_add_resources(ElPlusQt "elplus_icons"
    PREFIX "/elplus/icons"
    BASE "${ELQT_ICONS_DIR}"
    FILES ${ELQT_ICON_FILES}
)

if(ELPLUS_QT_BUILD_DIARY)
    add_subdirectory(diary)
endif()

if(ELPLUS_QT_BUILD_TESTS)
    enable_testing()
    add_subdirectory(tests)
endif()

if(ELPLUS_QT_BUILD_DEMO)
    add_subdirectory(demo)
endif()
