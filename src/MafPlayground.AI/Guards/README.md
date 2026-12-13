# Guards

Guard profiles (`AI:Guards:Profiles:<name>`) apply deterministic content and
budget policy around agents and workflows. Each agent or workflow resolves its
profile from `AI:Entities:<id>:GuardProfile`, `AI:Defaults:GuardProfile`, or
`Default`.

## Content (PII) guard

`ContentGuard` asks an `IContentInspector` for findings and then allows, redacts,
or blocks the content according to the action configured for each boundary.

| Boundary | Option | Default | Applied by |
| --- | --- | --- | --- |
| User messages | `InputAction` | `Redact` | `ContentGuardChatClientDecorator`, `AgentGuardPipeline`, `WorkflowGuardCoordinator` |
| Model output (including buffered streaming) | `OutputAction` | `Redact` | `ContentGuardChatClientDecorator`, `AgentGuardPipeline`, `WorkflowGuardCoordinator` |
| Tool arguments | `ToolArgumentsAction` | `Redact` | `AgentGuardPipeline` |
| Tool results | `ToolResultsAction` | `Redact` | `AgentGuardPipeline` |
| Retrieved RAG context | `RetrievedContentAction` | `Redact` | `RagContextProvider` |

`Enabled` defaults to `false` in code; the CLI and ASP.NET Core hosts enable it in
`appsettings.json`. A host without an `AI:Guards` section runs unguarded.

Redaction replaces each value with a category placeholder such as `<EMAIL_1>`.
When findings overlap, the earliest and then the longest one wins. Telemetry
records the boundary, action, and finding count, never the values.

String tool arguments are redacted and the tool still runs. A typed (non-string)
argument cannot be rewritten without breaking its contract, so under `Redact` or
`Block` a typed argument that contains protected data is rejected and the tool is
not invoked; the model receives the failure as the tool result.

### Detected categories

`RegexPiiContentInspector` is the included inspector. Every candidate is confirmed
by a deterministic rule before it is reported:

| Category | Detects | Confirmation rule |
| --- | --- | --- |
| `EMAIL` | `local@domain.tld`, including non-ASCII letters | Pattern only. |
| `PHONE` | International and national phone numbers | A `+` country code (8–15 digits); or a phone keyword (`tel`, `teléfono`, `cel`, `celular`, `móvil`, `whatsapp`, `wsp`, `phone`, `mobile`, `fax`, `llam…`) up to 32 characters before (7–15 digits); or 10–11 digits in at least three groups of 2–4 digits ending in a four-digit group (`11 5555-1234`, `(011) 4321-5678`). |
| `PAYMENT_CARD` | Card numbers, contiguous or grouped | 13–19 digits, first digit 2–6, valid Luhn checksum. |
| `NATIONAL_ID` | Argentine DNI (`30.123.456` or `30123456`) | A keyword (`DNI`, `D.N.I`, `documento`, `doc`) up to 32 characters before. |
| `TAX_ID` | Argentine CUIT/CUIL (`20-30123456-3`) | Known prefix (20, 23, 24, 25, 26, 27, 30, 33, 34) and valid mod-11 verifier. |
| `BANK_ACCOUNT` | Argentine CBU/CVU (22 digits) | Both CBU check digits valid. |

Candidates must be complete digit runs, so a fragment of a longer number, a GUID
segment, or a number attached to letters is never inspected on its own.

### Known limitations

The included inspector is a bounded, deterministic sample and not a complete
data-protection control. Its behavior is pinned by
[ContentGuardTests](../../../tests/MafPlayground.Tests/AI/Guards/ContentGuardTests.cs).

Not detected (false negatives):

- Free-text entities: person names, postal addresses, dates of birth, and any
  other data that needs entity recognition rather than a pattern.
- Obfuscated or spelled-out values: `juan [at] empresa [dot] com`,
  `juan arroba empresa punto com`, digits written as words, or values split by
  unusual separators.
- A DNI without a nearby keyword: a bare 7–8 digit number is indistinguishable
  from a quantity, price, or population figure.
- A phone number without `+`, keyword, or the grouped national shape, such as a
  bare `1155551234`; also numbers whose keyword is more than 32 characters away.
- Identifiers from other jurisdictions (SSN, IBAN, passport numbers, foreign tax
  IDs) and credentials, which the Studio capture redactor handles separately.
- Non-text content (images, files, audio) and text outside user messages, such as
  system instructions and earlier assistant turns in the history.

Possible false positives:

- A 10–11 digit number written in three or more groups ending in four digits (for
  example an internal reference `011-4321-5678`) is reported as `PHONE`.
- About one in ten arbitrary 13–19 digit numbers that start with 2–6 pass the Luhn
  check and are reported as `PAYMENT_CARD`; about one in eleven 11-digit numbers
  with a CUIT prefix pass the CUIT verifier.
- Keywords are matched by proximity, not meaning: `doc 12345678` is reported as a
  DNI even when "doc" refers to a document number.

Scope:

- The guard protects model calls, tool calls, and retrieved context. RAG
  ingestion stores source documents unredacted in the knowledge store; retrieval
  redacts them before they reach the model.
- Placeholders are per message (`<EMAIL_1>` in one message and the next are not
  linked), so the model cannot correlate redacted values across turns.

To cover more categories, implement `IContentInspector` (for example with an
entity-recognition service) and register it in place of
`RegexPiiContentInspector`; the guard, actions, and boundaries stay unchanged.
