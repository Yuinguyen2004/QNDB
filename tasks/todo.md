# Todo

## Scan/PDF/Image Intake Removal Review

- Removed the remaining app-side scan/PDF/image intake branches and labels.
- Deleted the local sidecar tooling, calibration outputs, benchmark outputs, and related story packets.
- Deleted the C# sidecar service and its tests.
- Removed local Ollama vision models used for the failed experiment.
- Validation passed: repository scan found no remaining scan-text/model experiment keywords outside build artifacts.
- Validation passed: `ollama list` is empty after removing the local vision model.
- Validation passed: `dotnet build ReserveForce.sln` succeeded with 0 warnings and 0 errors.
- Validation passed: `dotnet test ReserveForce.sln --no-build` passed 137 tests.
- Validation passed: `timeout 10s dotnet run --project src/ReserveForce.App/ReserveForce.App.csproj --no-build` reached timeout with no stderr.

## Hugging Face Skills Install

- [x] Install OCR/local fine-tune skills: `huggingface-vision-trainer`, `huggingface-datasets`, `hf-mem`, `hf-cli`, `huggingface-community-evals`.
- [x] Install future LLM fine-tune skills: `huggingface-llm-trainer`, `trl-training`, `huggingface-trackio`.
- [x] Verify installed skill directories exist.
- [x] Document result and restart note.

Review:

- Installed 8 Hugging Face skills into `/home/nguyenthanhhuy/.codex/skills`.
- Verification passed: every installed skill has `SKILL.md`.
- Restart Codex before relying on the newly installed skills in a fresh task.
