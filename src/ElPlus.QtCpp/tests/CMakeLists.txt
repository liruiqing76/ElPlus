find_package(Qt6 6.5 REQUIRED COMPONENTS Test)

function(elplus_qt_add_test name)
    add_executable(${name} ${name}.cpp)
    target_link_libraries(${name} PRIVATE ElPlusQt Qt6::Test)
    add_test(NAME ${name} COMMAND ${name})
    set_tests_properties(${name} PROPERTIES ENVIRONMENT "QT_QPA_PLATFORM=offscreen")
endfunction()

elplus_qt_add_test(test_core)
elplus_qt_add_test(test_widgets)
elplus_qt_add_test(test_behavior)
