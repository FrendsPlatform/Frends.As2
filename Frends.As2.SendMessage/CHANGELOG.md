# Changelog

## [2.1.0] - 2026-12-23

### Added

- Added `FileType` parameter to the Input tab. Setting it to `Binary` sends the file as raw bytes, so binary files are no longer corrupted. The default `PlainText` keeps the previous behavior.
- Added `EncryptionAlgorithm` parameter to the Connection tab. The default is `AesCbc256`.
- Update minor dependencies to latest versions to fix security vulnerabilities.

## [2.0.0] - 2026-12-03

### Added

- The Task now also targets net10.0.

### Fixed

- Fixed an issue where the Task could fail when a synchronous MDN was missing, empty or used plain line endings.
- Fixed an issue where signing a message without encryption required a receiver certificate.
- **[Breaking Change]** Fixed error handling so that the original error is preserved as the inner exception and no empty line is added to the error message.
- Update dependencies to latest versions to fix security vulnerabilities.

## [1.2.0] - 2026-09-23

### Added

- Added `AllowInvalidCertificate` option to skip HTTPS server certificate validation for the AS2 endpoint.
- Added `TrustedCertificateBase64` option to trust a specific server certificate, supplied as a base64-encoded string.

## [1.1.0] - 2026-07-21

### Changed

- Added missing documentation examples to Header properties (Name and Value).
- Updated copyright field in project file to match compliance requirements.

## [1.0.0] - 2025-09-11

### Changed

- Initial implementation
