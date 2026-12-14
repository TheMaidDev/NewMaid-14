@echo off
set MODULE=Maid\Content.Maid.Client
if exist MaidPrivate\Content.MaidPrivate.Client\Content.MaidPrivate.Client.csproj set MODULE=MaidPrivate\Content.MaidPrivate.Client
dotnet build %MODULE% --configuration Tools && dotnet run --project Content.Client --no-build --configuration Tools
pause
