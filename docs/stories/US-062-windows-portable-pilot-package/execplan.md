# Exec Plan

## Goal

Package a Windows pilot handoff folder with fake data and Vietnamese instructions.

## Scope

In scope:

- Publish app and CLI for `win-x64`.
- Include generated fake pilot workbook.
- Add Vietnamese package README.
- Add manifest with artifacts, runtime, smoke commands, and privacy expectations.
- Verify package build and packaged artifact smoke.

Out of scope:

- Installer/MSI.
- Code signing.
- Full Windows VM execution.

## Risk Classification

Risk flags:

- Cross-platform.
- Existing behavior.
- Audit/security.
- Weak proof.

Hard gates:

- Sensitive data handling.

## Work Phases

1. Inspect current package script.
2. Update package output and documentation.
3. Build package.
4. Smoke packaged CLI/docs/artifacts.
5. Update Harness proof.

## Stop Conditions

Pause if packaging requires including the real official workbook or weakening privacy checks.
