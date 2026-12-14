#!/usr/bin/env bash
MODULE=Maid/Content.Maid.Server
[ -f MaidPrivate/Content.MaidPrivate.Server/Content.MaidPrivate.Server.csproj ] && MODULE=MaidPrivate/Content.MaidPrivate.Server
dotnet build "$MODULE" && dotnet run --project Content.Server --no-build
read -p "Press enter to continue"
