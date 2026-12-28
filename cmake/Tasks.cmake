cmake_minimum_required(VERSION 3.20)

get_filename_component(ROOT "${CMAKE_CURRENT_LIST_DIR}/.." ABSOLUTE)
set(UNITY_DIR "${ROOT}/Unity")
set(SRC "${UNITY_DIR}/Assets/_Game")

if(NOT DEFINED TASK)
    set(TASK "check")
endif()

function(run_dotnet)
    find_program(DOTNET NAMES dotnet REQUIRED)
    execute_process(
        COMMAND "${DOTNET}" ${ARGN}
        WORKING_DIRECTORY "${ROOT}"
        RESULT_VARIABLE STATUS
        COMMAND_ECHO STDOUT
        COMMAND_ERROR_IS_FATAL ANY
    )

    if(NOT STATUS EQUAL 0)
        message(FATAL_ERROR "dotnet command failed: ${STATUS}")
    endif()
endfunction()

function(find_unity_solution OUTPUT)
    # IDE generation can include empty default assemblies and unrelated
    # package projects. Compile every authored module and the editor tools.
    file(GLOB PROJECTS
        "${UNITY_DIR}/Project.*.csproj"
        "${UNITY_DIR}/Assembly-CSharp-Editor.csproj"
    )
    if(NOT PROJECTS)
        set(${OUTPUT} "" PARENT_SCOPE)
        return()
    endif()

    set(SOLUTION "${UNITY_DIR}/Temp/quality/Tohannic.slnx")
    file(MAKE_DIRECTORY "${UNITY_DIR}/Temp/quality")
    set(CONTENT "<Solution>\n")
    foreach(PROJECT IN LISTS PROJECTS)
        get_filename_component(NAME "${PROJECT}" NAME)
        string(APPEND CONTENT "  <Project Path=\"../../${NAME}\" />\n")
    endforeach()
    string(APPEND CONTENT "</Solution>\n")
    file(WRITE "${SOLUTION}" "${CONTENT}")
    set(${OUTPUT} "${SOLUTION}" PARENT_SCOPE)
endfunction()

function(setup)
    run_dotnet(tool restore)
endfunction()

function(format_code)
    run_dotnet(csharpier format "${SRC}")
    run_dotnet(csharpier format "${CMAKE_CURRENT_LIST_DIR}/quality/LiteralCheck/Program.cs")
endfunction()

function(check_format)
    run_dotnet(csharpier check "${SRC}")
    run_dotnet(csharpier check "${CMAKE_CURRENT_LIST_DIR}/quality/LiteralCheck/Program.cs")
endfunction()

function(lint)
    run_dotnet(run --project "${CMAKE_CURRENT_LIST_DIR}/quality/LiteralCheck/LiteralCheck.csproj" -- "${SRC}")
    run_dotnet(build "${CMAKE_CURRENT_LIST_DIR}/quality/Project.CodeQuality.csproj" --nologo)

    find_unity_solution(SOLUTION)
    if(NOT SOLUTION)
        message(STATUS "No Unity-generated projects: only the engine-independent C# was checked.")
        return()
    endif()

    # Unity's generated projects already classify this package reference
    # conflict as an MSBuild message. Keep all C# diagnostics fatal.
    set(OPTIONS --nologo -t:Rebuild -warnaserror -warnnotaserror:MSB3277 -p:MSBuildWarningsAsMessages=MSB3277)

    if(VERBOSE)
        list(APPEND OPTIONS --verbosity diagnostic)
    endif()

    # Compile the generated solution with the repository's analyzers enabled.
    # Directory.Build.props and .editorconfig define the diagnostic severities.
    run_dotnet(build "${SOLUTION}" ${OPTIONS})
endfunction()

function(motion_setup)
    find_program(UV NAMES uv REQUIRED)

    execute_process(
        COMMAND "${UV}" sync --locked
            --project "${ROOT}/tools/motion"
        WORKING_DIRECTORY "${ROOT}"
        COMMAND_ERROR_IS_FATAL ANY
    )
endfunction()

function(motion_check)
    find_program(UV NAMES uv REQUIRED)

    execute_process(
        COMMAND "${UV}" run
            --locked
            --project "${ROOT}/tools/motion"
            poe -C "${ROOT}/tools/motion" check
        WORKING_DIRECTORY "${ROOT}"
        COMMAND_ERROR_IS_FATAL ANY
    )
endfunction()

function(python_lint)
    find_program(UV NAMES uv REQUIRED)

    execute_process(
        COMMAND "${UV}" run --locked --project "${ROOT}/tools/lint"
            poe -C "${ROOT}/tools/lint" check
        WORKING_DIRECTORY "${ROOT}"
        COMMAND_ERROR_IS_FATAL ANY
    )
endfunction()

if(TASK STREQUAL "setup")
    setup()

elseif(TASK STREQUAL "format")
    format_code()

elseif(TASK STREQUAL "check-format")
    check_format()

elseif(TASK STREQUAL "lint")
    lint()

elseif(TASK STREQUAL "check")
    check_format()
    lint()

elseif(TASK STREQUAL "motion-setup")
    motion_setup()

elseif(TASK STREQUAL "motion-check")
    motion_check()

elseif(TASK STREQUAL "python-lint")
    python_lint()

else()
    message(FATAL_ERROR "Unknown task: ${TASK}")
endif()


