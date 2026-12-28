#!/bin/sh
# Builds (if needed) and starts the app. Your data is saved in the data folder here.
here="$(cd "$(dirname "$0")" && pwd)"
export PROGRESS_APP_DATA="$here/data"
exec dotnet run -c Release --project "$here/ProgressApp.Desktop"
