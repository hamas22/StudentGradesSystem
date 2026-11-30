#!/bin/bash
set -e
cd "$(dirname "$0")"
dotnet run --project GUI.Web/StudentGradesSystem.GUI.Web.fsproj
