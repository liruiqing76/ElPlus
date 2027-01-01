find_package(Qt6 REQUIRED COMPONENTS PrintSupport Sql)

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
