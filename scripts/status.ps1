#Requires -Version 5.1
<#
.SYNOPSIS  Shows container state and recent log lines.
.PARAMETER Lines  Number of log lines to show (default 50).
#>
param([int]$Lines = 50)
docker ps --filter "name=epic-free-games" --format "table {{.Names}}\t{{.Status}}\t{{.Image}}"
docker logs --tail $Lines epic-free-games
