@echo off
rem 双击运行 ElQT（PySide6）Demo：等价于在本目录执行 python -m elqt.demo
cd /d "%~dp0"
python -m elqt.demo
if errorlevel 1 pause
