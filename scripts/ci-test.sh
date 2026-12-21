#!/usr/bin/env bash
# dotnet test for the CI (CI2, ADR 0036): a test silent for 5 min is ended and named, and so is one that takes the
# process down (Sequence_*.xml in the results; scripts/ci-resumo-erros.ps1 reads it). No memory dump: it is heavy, and
# the artifacts of a public repository are public.
#
# The output goes to a file first, never straight to a pipe: the stuck test process outlives "dotnet test" and would
# keep the pipe open, so "| tee" would wait for it until the job's own limit.
#
# Usage: scripts/ci-test.sh <arguments of dotnet test>
set -uo pipefail

output=$(mktemp)
dotnet test --blame-hang-timeout 5m --blame-hang-dump-type none "$@" > "$output" 2>&1 < /dev/null
status=$?
tee -a ci.log < "$output"
exit $status
