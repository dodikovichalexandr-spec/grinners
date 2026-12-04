@echo off
chcp 65001 >nul
title GRINNERS - push to GitHub
cd /d "%~dp0"

echo ==========================================================
echo   Push GRINNERS to github.com/dodikovichalexandr-spec/grinners
echo ==========================================================
echo.
echo If a window appears asking to sign in to GitHub - sign in.
echo If it asks for Username/Password:
echo   Username = your GitHub login
echo   Password = Personal Access Token (NOT your account password)
echo              github.com - Settings - Developer settings -
echo              Personal access tokens - Tokens (classic) -
echo              Generate new token (classic) - scope: repo
echo.
pause

git push -u origin main

echo.
if errorlevel 1 (
  echo PUSH FAILED - see the red text above.
) else (
  echo PUSH OK. Now open Actions - Build Android APK - Run workflow.
)
echo.
pause
