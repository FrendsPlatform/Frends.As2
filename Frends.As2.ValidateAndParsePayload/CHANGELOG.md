# Changelog

## [2.0.0] - 2026-12-23

### Added

- Added `PayloadType` option (`Text` or `Binary`) and `PayloadBytes` result property, so binary payloads (e.g. PDF, images, archives) can be received without corruption.
- update minor dependencies to latest versions to avoid vulnerabilities.

### Changed

- **[Breaking Change]** Only one of `Payload` and `PayloadBytes` is filled, depending on `Options.PayloadType`; the other one is empty. The default `Text` keeps `Payload` filled as before, but `Payload` is now an empty string instead of `null` when the message has no payload.

## [1.3.0] - 2026-12-03

### Added

- Task now also targets net10.0.

## [1.2.0] - 2026-10-09

### Fixed

- Own certificate is now loaded with automatic certificate store type detection, fixing Digital ID/cert store errors.

## [1.1.0] - 2026-07-18

### Fixed

- Updated copyright information in the package metadata.
- Added missing example documentation to the MDN content field.

## [1.0.0] - 2025-09-11

### Changed

- Initial implementation
