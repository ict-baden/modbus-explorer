#!/bin/bash

version=$(grep -oP -m 1 '\* \K[0-9]*\.[0-9]*\.[0-9]*' ReleaseNotes.md)
echo Version="$version"

dotnet publish  -c Release -f net10.0 -r linux-x64 --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion="$version" -p:Version="$version" -p:VersionPrefix="$version" -p:PublishSingleFile=true -p:UseAppHost=true -p:PublishReadyToRun=true
dotnet publish  -c Release -f net10.0 -r win-x64   --self-contained -p:IsWebConfigTransformDisabled=true -p:AssemblyVersion="$version" -p:Version="$version" -p:VersionPrefix="$version" -p:PublishSingleFile=true -p:UseAppHost=true -p:PublishReadyToRun=true

