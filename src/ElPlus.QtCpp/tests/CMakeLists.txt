find_package(Qt6 6.5 REQUIRED COMPONENTS Test)

if(WIN32)
    file(TO_CMAKE_PATH "$ENV{WINDIR}/Fonts" _elplus_qpa_fontdir)
else()
    set(_elplus_qpa_fontdir "/usr/share/fonts")
endif()

function(elplus_qt_add_test name)
    add_executable(${name} ${name}.cpp)
    target_link_libraries(${name} PRIVATE ElPlusQt Qt6::Test)
    add_test(NAME ${name} COMMAND ${name})
    set_tests_properties(${name} PROPERTIES ENVIRONMENT
        "QT_QPA_PLATFORM=offscreen;QT_QPA_FONTDIR=${_elplus_qpa_fontdir}")
endfunction()

elplus_qt_add_test(test_core)
elplus_qt_add_test(test_widgets)
elplus_qt_add_test(test_behavior)

if(TARGET ElDiaryUi)
    add_executable(test_diary test_diary.cpp)
    target_link_libraries(test_diary PRIVATE ElDiaryUi ElDiaryCore ElPlusQt Qt6::Test)
    add_test(NAME test_diary COMMAND test_diary)
    set_tests_properties(test_diary PROPERTIES ENVIRONMENT
        "QT_QPA_PLATFORM=offscreen;QT_QPA_FONTDIR=${_elplus_qpa_fontdir}")

    add_executable(test_functional test_functional.cpp)
    target_link_libraries(test_functional PRIVATE ElDiaryUi ElDiaryCore ElPlusQt Qt6::Test)
    add_test(NAME test_functional COMMAND test_functional)
    set_tests_properties(test_functional PROPERTIES ENVIRONMENT
        "QT_QPA_PLATFORM=offscreen;QT_QPA_FONTDIR=${_elplus_qpa_fontdir}")
endif()
