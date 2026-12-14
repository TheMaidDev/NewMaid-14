@echo off
set MODULE=Maid\Content.Maid.Server
if exist MaidPrivate\Content.MaidPrivate.Server\Content.MaidPrivate.Server.csproj set MODULE=MaidPrivate\Content.MaidPrivate.Server
dotnet build %MODULE% --configuration Tools && dotnet run --project Content.Server --no-build --configuration Tools
pause
