@echo off
setlocal
cd /d "%~dp0"
call "%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars32.bat" >nul 2>nul
if not exist bau mkdir bau
rc /nologo /fo bau\lader.res lader.rc || exit /b 1
cl /nologo /W4 /O1 /MT /GS /Brepro /LD lader.c /Fobau\ /Fe:bau\ddraw.dll /link /Brepro /DYNAMICBASE /NXCOMPAT /DEF:lader.def bau\lader.res kernel32.lib || exit /b 1
copy /y bau\ddraw.dll ddraw.dll >nul
echo Fertig: %~dp0ddraw.dll
