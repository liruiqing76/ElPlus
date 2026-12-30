@echo off
rem 双击运行 ElPlus.QtCpp Demo；如尚未构建，请先按 README 执行 cmake -S . -B build 与 cmake --build build
setlocal
set "TARGET=%~dp0build\demo\ElPlusQtDemo.exe"
if not exist "%TARGET%" (
  echo 未找到 %TARGET%，请先按 README 构建 ElPlus.QtCpp。
  pause
  exit /b 1
)
start "" "%TARGET%"
