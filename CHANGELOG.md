# Changelog

All notable changes to this project will be documented in this file.

## [2.2.0](https://github.com/Paubox/paubox-csharp/compare/v2.1.0...v2.2.0) (2027-01-01)


### Features

* **errors:** PauboxApiException.ErrorCode reads a top-level code, such as captcha_required ([d0f3109](https://github.com/Paubox/paubox-csharp/commit/d0f310973553210bc6c850cfef118fb08ad5724b))
* **forms:** submit to forms that require hCaptcha with the API key ([#45](https://github.com/Paubox/paubox-csharp/issues/45)) ([d0f3109](https://github.com/Paubox/paubox-csharp/commit/d0f310973553210bc6c850cfef118fb08ad5724b))

## [2.1.0](https://github.com/Paubox/paubox-csharp/compare/v2.0.0...v2.1.0) (2026-12-15)


### Features

* add the Marketing API (contacts, segments, broadcasts, automations and more) to the Email API SDK ([#43](https://github.com/Paubox/paubox-csharp/issues/43)) ([e1cbd60](https://github.com/Paubox/paubox-csharp/commit/e1cbd60cb724b4933fd558790d32edba8da7e2de))

## [2.0.0](https://github.com/Paubox/paubox-csharp/compare/v1.3.1...v2.0.0) (2026-10-14)


### ⚠ BREAKING CHANGES

* manage webhook subscriptions on the Paubox webhooks service ([#40](https://github.com/Paubox/paubox-csharp/issues/40))

### Features

* manage webhook subscriptions on the Paubox webhooks service ([#40](https://github.com/Paubox/paubox-csharp/issues/40)) ([9ba2fa2](https://github.com/Paubox/paubox-csharp/commit/9ba2fa2e268944e2f59e56273f04c9ff323b25fe))

## [1.3.1](https://github.com/Paubox/paubox-csharp/compare/v1.3.0...v1.3.1) (2026-10-02)


### Bug Fixes

* **receiving:** match the Paubox-id receiving API and return attachment bytes ([#38](https://github.com/Paubox/paubox-csharp/issues/38)) ([9791f01](https://github.com/Paubox/paubox-csharp/commit/9791f0128013ba046972a790a80ff350b206f5c8))

## [1.3.0](https://github.com/Paubox/paubox-csharp/compare/v1.2.0...v1.3.0) (2026-09-17)


### Features

* webhook endpoint CRUD support ([#36](https://github.com/Paubox/paubox-csharp/issues/36)) ([8620d9a](https://github.com/Paubox/paubox-csharp/commit/8620d9a7f9183be45dee2da9d205a7c087a1bd23))

## [1.2.0](https://github.com/Paubox/paubox-csharp/compare/v1.1.1...v1.2.0) (2026-09-16)


### Features

* add receiving (inbound email) endpoints ([#34](https://github.com/Paubox/paubox-csharp/issues/34)) ([82abf49](https://github.com/Paubox/paubox-csharp/commit/82abf499552f1b37f6387809019ffe92f979b367))

## [1.1.1](https://github.com/Paubox/paubox-csharp/compare/v1.1.0...v1.1.1) (2026-09-10)


### Bug Fixes

* omit null fields from message JSON payload ([#32](https://github.com/Paubox/paubox-csharp/issues/32)) ([8d248e8](https://github.com/Paubox/paubox-csharp/commit/8d248e84ca6b13116a488c8486fddd2b76eb62c5))

## [1.1.0](https://github.com/Paubox/paubox-csharp/compare/v1.0.0...v1.1.0) (2026-09-09)


### Features

* add scheduled send support ([#30](https://github.com/Paubox/paubox-csharp/issues/30)) ([59c6826](https://github.com/Paubox/paubox-csharp/commit/59c6826b9bc6fa8ab7bd5f91bedf4a95b0b042f4))


### Bug Fixes

* target the documented /v1/email and /v1/forms base URLs ([#28](https://github.com/Paubox/paubox-csharp/issues/28)) ([a8bd23d](https://github.com/Paubox/paubox-csharp/commit/a8bd23d286b6de8719649d7a1f1bc84042c906d9))

## 1.0.0 (2026-08-21)

First tagged release. This SDK had never been published to NuGet and had never
carried a git tag, so the notes below describe the state of the source at
`1.0.0` rather than a diff against a previously shipped artifact — there isn't
one.

### 🚀 Features

- **Transactional Email** via `EmailLibrary`: `SendMessage`, `SendBulkMessages`, `SendTemplatedMessage`, and `GetEmailDisposition`
- **Dynamic templates**: `ListDynamicTemplates`, `GetDynamicTemplate`, `CreateDynamicTemplate`, `UpdateDynamicTemplate`, `DeleteDynamicTemplate`
- **Paubox Forms** via `FormsLibrary`
  - Public endpoints, no credential attached: `GetForm`, `SubmitForm`
  - Form management with a scoped API key (`forms` scope, sent as a Bearer token): `ListForms`, `CreateForm`, `GetFormById`, `UpdateForm`, `ArchiveForm`, `UnarchiveForm`, `CopyForm`, `GetFormStats`
  - Submissions: `ListFormSubmissions`, `ExportSubmissionsCsv`, `ExportSubmissionCsv`, `ExportSubmissionPdf`
- Authentication no longer requires a username — an API key alone authenticates, and base URLs point at `api.paubox.com`

### ⚠️ Notes for consumers

- The `Paubox.Email.API.dll` committed under `lib/` was last rebuilt in **July 2019** and is 36 source commits behind. It predates the Forms API, dynamic templates, and the authentication change. Releases from `1.0.0` onward attach a freshly built DLL to the GitHub release; prefer that over the committed file
- The SDK is not on NuGet. Publishing is deliberately out of scope for now
