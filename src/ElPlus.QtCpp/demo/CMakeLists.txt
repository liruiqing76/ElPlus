add_executable(ElPlusQtDemo
    main.cpp
    DemoWindow.cpp
    DemoWindow.h
    DemoPages.cpp
    DemoPages.h
)
target_link_libraries(ElPlusQtDemo PRIVATE ElPlusQt)
