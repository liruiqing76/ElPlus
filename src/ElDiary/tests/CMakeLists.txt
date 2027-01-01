if(WIN32)
    file(TO_CMAKE_PATH "$ENV{WINDIR}/Fonts" _eldiary_qpa_fontdir)
else()
    set(_eldiary_qpa_fontdir "/usr/share/fonts")
endif()

function(eldiary_add_test name)
    add_executable(${name} ${name}.cpp)
    target_link_libraries(${name} PRIVATE ElDiaryUi ElDiaryCore ElPlusQt Qt6::Test)
    add_test(NAME ${name} COMMAND ${name})
    set_tests_properties(${name} PROPERTIES ENVIRONMENT
        "QT_QPA_PLATFORM=offscreen;QT_QPA_FONTDIR=${_eldiary_qpa_fontdir}")
endfunction()

eldiary_add_test(test_diary)
eldiary_add_test(test_functional)
add_dependencies(test_diary ElDiaryMcp)
