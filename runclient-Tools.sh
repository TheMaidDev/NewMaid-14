#!/usr/bin/env bash
MODULE=Maid/Content.Maid.Client
[ -f MaidPrivate/Content.MaidPrivate.Client/Content.MaidPrivate.Client.csproj ] && MODULE=MaidPrivate/Content.MaidPrivate.Client
dotnet build "$MODULE" --configuration Tools && dotnet run --project Content.Client --no-build --configuration Tools
read -p "Press enter to continue"
