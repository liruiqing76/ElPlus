add_executable(ElPlusQtDemo
    main.cpp
    DemoWindow.cpp
    DemoWindow.h
    DemoPages.cpp
    DemoPages.h
)
target_link_libraries(ElPlusQtDemo PRIVATE ElPlusQt)

# Windows 构建后自动部署 Qt / MinGW 运行时 DLL，避免双击 exe 时出现找不到 Qt6Svg.dll 等系统错误。
if(WIN32)
    get_filename_component(_elplus_qt_prefix "${Qt6_DIR}/../../.." ABSOLUTE)
    find_program(ELPLUS_WINDEPLOYQT NAMES windeployqt windeployqt.exe HINTS "${_elplus_qt_prefix}/bin")
    if(ELPLUS_WINDEPLOYQT)
        add_custom_command(TARGET ElPlusQtDemo POST_BUILD
            COMMAND "${ELPLUS_WINDEPLOYQT}" --release --compiler-runtime
                --no-translations --no-system-d3d-compiler --no-opengl-sw
                --include-plugins qoffscreen
                "$<TARGET_FILE:ElPlusQtDemo>"
            COMMENT "Deploying Qt runtime for ElPlusQtDemo"
            VERBATIM)
    endif()
endif()
