# MafPlayground repository manual

## Purpose and scope

MafPlayground is a production-oriented C#/.NET playground for Microsoft Agent
Framework (MAF). It demonstrates provider-neutral agents, native workflows,
retrieval-augmented generation, observability, guards, local CLI execution, and
DevUI hosting.

This manual is the curated source for conceptual repository help. Exact CLI
commands and options are documented separately in `cli-reference.md`, which is
generated from the live `System.CommandLine` command tree.

For a guided introduction, follow [Your first agent](../start-here.md). Use the
[documentation catalog](../README.md) to browse solutions, architecture, and
testing references. Updating these Markdown files does not update the help
agent's indexed knowledge automatically: explicitly re-ingest the curated manual
and generated CLI reference using the [repository procedure](../../README.md#repository-help-agent).
The documentation catalog and learning path are not automatically indexed.

The repository help agent is informational. It can search this manual and refine
that search once, but it cannot execute shell commands, modify files, inspect
arbitrary source code, or write to the knowledge base.

## Quick answers

Run `tui` for an interactive terminal inspector. Select an agent or workflow
with ↑/↓ and Enter. Press `r` to run it. Esc returns to the catalog. Reopening
an entity restores its inspector during the same TUI session. The graph marks each executing node with ▶, including concurrent branches.
The catalog displays status and duration history for the selected entity. Press `2` in the catalog for running jobs or `3` for recent failures. Enter opens the selected run.
Press `2` for events, `3` for the final result, `g` for event-by-event graph replay
and `b` to compare runs. Inside an inspector, `4` opens the invocation timeline and `j` toggles the raw result. Use `t` to save test cases and `a` to compare two models or host profiles on that suite. CI can run the same local cases with `cases run --entity ID --cases-dir PATH --artifacts PATH`.
Press Ctrl+P or `:` to find actions and their shortcuts. Esc or Ctrl+P closes the palette. Ctrl+C quits the TUI, as does `q` with an empty search. Use `tui --host URL`
to connect to a Studio HTTP host using its bearer token in `MAF_STUDIO_TOKEN`.
Start the host with `serve --url http://127.0.0.1:5051` on the machine that
executes the agents. The host and TUI ship together in the .NET CLI. The
[CLI guide](../../src/MafPlayground.CLI/README.md) lists keys and connection examples.

### How do I run DevUI?

Run this exact command from the repository root:

```bash
dotnet run --project src/MafPlayground.CLI -- devui
```

Then open `http://localhost:5050/devui` in a browser. The `--model` option selects
the chat model and `--url` changes the loopback URL.

## Architecture

MAF is the orchestration layer. Model providers, persistence, hosts, and external
integrations remain replaceable adapters.

| Project | Responsibility |
| --- | --- |
| `MafPlayground.AI.Abstractions` | MAF-free entity, invocation, caller, and discovery contracts. |
| `MafPlayground.AI.Runtime` | Entity registry, model resolution, MAF factories/runners, guards, and session storage contracts. |
| `MafPlayground.AI.Samples` | Example agents, tools, context providers, and native workflows. |
| `MafPlayground.AI.AspNetCore` | Authorized JSON endpoints and request limits. |
| `MafPlayground.AspNetCore` | Development-only HTTP sample host. |
| `MafPlayground.CLI` | Development CLI, dependency composition, entity inspection, and DevUI hosting. |
| `MafPlayground.Retrieval` | Document extraction, chunking, embeddings, search, and storage contracts. |
| `MafPlayground.Retrieval.Postgres` | EF Core, PostgreSQL, and pgvector persistence adapter. |
| `MafPlayground.Providers.Google` | Google Gen AI adapter for Gemini chat, embeddings, and token counting. |
| `MafPlayground.Providers.Ollama` | Local Ollama adapter for chat, embeddings, and sample pricing. |
| `MafPlayground.Observability` | OpenTelemetry registration and provider-neutral model-cost estimates. |

Provider-specific SDK types stay in provider adapters or the CLI composition
root. Agents and workflows depend on MAF, Microsoft.Extensions.AI, or
repository-owned contracts.

`src/MafPlayground.AI` retains shared source linked into the Runtime and Samples
projects; it is not a separate project in the current solution. See the
[source layout](../../src/MafPlayground.AI/README.md).

## Main execution concepts

- Use deterministic C# code for validation, routing, extraction, persistence,
  and other fully specified behavior.
- Use an `AIAgent` for open-ended conversational or semantic behavior.
- Use an `AIContextProvider` to supply bounded trusted context or retrieved
  evidence to an agent.
- Use a narrow tool when an agent needs a deterministic capability.
- Use a native workflow when ordering, branching, fan-out, validation, retries,
  or state transitions must be explicit.
- Use an agent session only for conversation-scoped history. The durable source
  of truth for RAG remains the knowledge database.

## Local prerequisites

- The .NET SDK version pinned by `global.json`.
- Docker with Compose for PostgreSQL/pgvector and optionally Aspire Dashboard.
- Ollama when using local chat or embedding models.
- `GEMINI_API_KEY` when using Google Gen AI.

The application does not load `.env` automatically. Copy `.env.example` to
`.env`, then load it into the current shell before running the CLI.

```bash
cp .env.example .env
set -a; source .env; set +a
```

## Model selection

Chat models use the `provider:model` selector supplied through `--model` or
`AI_MODEL`.

Examples:

```text
google:gemini-3.6-flash
ollama:llama3.1:8b
```

Each knowledge base independently selects its embedding model under
`AI:KnowledgeBases:<name>:EmbeddingModel`.

Examples:

```text
google:gemini-embedding-2
ollama:nomic-embed-text
```

The chat and embedding providers do not need to match. Gemini chat can query a
knowledge base embedded with Ollama/Nomic, provided all document and query
vectors within that collection use the same embedding identity and dimension.
The default `RepositoryHelp` knowledge base uses the multilingual
`google:gemini-embedding-2` model at 768 dimensions. Its chat model remains an
independent CLI or host selection.

## Agents and workflows

### Basic agent

`basic-agent` is a conversational agent with trusted local time-zone context and
a narrow current-date/time tool. It is useful for testing tools, sessions,
guards, streaming, and provider switching.

### Basic RAG agent

`basic-rag-agent` answers from an explicitly configured document knowledge base.
It retrieves evidence automatically, can perform one bounded refined search,
returns structured claims, validates every citation deterministically, and falls
back to an insufficient-evidence response instead of using unsupported model
knowledge.

### Repository help agent

`repository-help-agent` is the CLI host's concrete configuration of the reusable
help agent entity. The host supplies its identity and scope, the dedicated
`RepositoryHelp` knowledge base, and a live capability catalog built from
`System.CommandLine`. Another UI or application domain can compose the same
agent with a different definition, knowledge base, and catalog. It is instructed
to answer in the user's language and preserves exact command and configuration
names from evidence. `HelpAgentFactory` owns the MAF construction graph; the
registered entity builds it with the chat model, guard profile, and timeout
resolved for `repository-help-agent`, so tests can construct the same agent
directly without a host.
The model decides whether a turn needs application context. Purely social turns,
such as greetings and introductions, produce a bounded conversational response
without retrieval. Before making application, repository, or CLI claims, the
agent is instructed to call at least one read-only context tool:
`search_knowledge_base`, `find_help_capabilities`, or `get_help_capability`.
The latter two query exact capabilities from the live `System.CommandLine` tree;
they cannot execute commands. C# still deterministically limits searches,
tracks invocation-scoped evidence, validates citations, requires selected live
invocations verbatim in inline code, and permits one bounded repair before a
safe fallback. An ambiguous request may produce one concise clarifying question;
a clear unsupported request returns the safe fallback. Conversation history
belongs to the host-owned `AgentSession`, not to durable application memory.

### Translation workflow

`translation-workflow` is a native MAF graph. It validates requested languages,
fans translations out concurrently, validates each branch, retries invalid
translations once with feedback, and returns partial failures without blocking
successful branches.

## RAG ingestion

Ingestion is an explicit deterministic maintenance operation. Its stages, in
execution order, are:

1. Receive a document file and validate its path and resource limits.
2. Select the format-specific extractor.
3. Produce a structured ingestion document with sections and metadata.
4. Split that structure with the configured Microsoft section, header, or
   semantic-similarity chunker using a local `cl100k_base` token budget.
5. Generate document embeddings with the knowledge base's provider adapter.
6. Persist plain chunk text, metadata, and vectors through EF Core into
   PostgreSQL with pgvector.

Supported document types are Markdown, PDF, DOCX, and PPTX. Markdown uses the
Microsoft data-ingestion reader. DOCX and PPTX use repository-owned Open XML SDK
extractors. PDF extraction uses PdfPig and works best for PDFs with a normal text
layer; scanned or image-only pages require a future OCR adapter.

The chunker uses `Microsoft.Extensions.DataIngestion` document structure and a
provider-independent local `cl100k_base` tokenizer. `RepositoryHelp` uses
`SemanticSimilarityChunker`, which compares adjacent document elements with the
selected knowledge-base embedding generator; `Help` uses `SectionChunker`. Chunking is
performed independently per original source section so page and section
citations survive. Chunk text is persisted as plain text together with that
metadata and its embedding vector.

Re-ingestion is idempotent. It skips unchanged documents when content hash,
provider-versioned embedding identity, chunking identity, and metadata match. A
document replacement and its chunks are committed atomically by the store
adapter.

## Repository help knowledge base setup

Start PostgreSQL and prepare the retrieval schema:

```bash
docker compose up -d postgres
dotnet run --project src/MafPlayground.CLI -- rag database migrate
```

Set `GEMINI_API_KEY` before ingestion and querying. The default
`RepositoryHelp` collection is `repository-help-multilingual-v1`; it is separate
from collections created with other embedding models because their vectors are
not compatible. Ingestion sends the manual and CLI-reference chunk text to
Google, and retrieval sends each user query to Google, so use this profile only
when those payloads are approved for the external service.

Regenerate the exact CLI reference after changing commands:

```bash
dotnet run --project src/MafPlayground.CLI -- \
  docs generate-cli-reference \
  --output docs/repository-help/cli-reference.md
```

Ingest the curated manual and generated reference as separate documents:

```bash
dotnet run --project src/MafPlayground.CLI -- \
  rag ingest --knowledge-base RepositoryHelp \
  --path docs/repository-help/manual.md \
  --source-root docs/repository-help \
  --metadata audience=developer --metadata source_kind=curated-manual

dotnet run --project src/MafPlayground.CLI -- \
  rag ingest --knowledge-base RepositoryHelp \
  --path docs/repository-help/cli-reference.md \
  --source-root docs/repository-help \
  --metadata audience=developer --metadata source_kind=generated-cli
```

Run one grounded question:

```bash
dotnet run --project src/MafPlayground.CLI -- \
  agent repository-help \
  --prompt "How do I run DevUI?"
```

Omit `--prompt` for an interactive conversation. Add `--watch` to display
sanitized lifecycle events.

## Retrieval configuration

`AI:KnowledgeBases:RepositoryHelp` owns:

- collection name;
- embedding provider and model;
- vector dimensions;
- chunking strategy, local token budget, and semantic boundary threshold;
- embedding batch size;
- document resource limits.

`AI:Agents:RepositoryHelp` owns:

- the knowledge-base reference;
- guard profile;
- `TopK`;
- minimum similarity;
- bounded additional-search count;
- maximum query length;
- deterministic metadata filters.

PostgreSQL connection configuration stays under
`AI:Retrieval:Postgres:ConnectionString`. The current database mapping uses
768-dimensional vectors, so another embedding dimension requires a compatible
schema migration or store.

## DevUI and inspection

`devui` hosts registered standalone agents and native workflows on a loopback
URL. It is a local development surface, not a production endpoint.

To run DevUI:

```bash
dotnet run --project src/MafPlayground.CLI -- devui
```

By default, open `http://localhost:5050/devui` after the host starts. Use
`--model` to select a chat model and `--url` to change the loopback URL.

`inspect list` lists registered entities. `inspect agent <id> --view-input`
prints an agent input schema and example. `inspect workflow <id> --diagram`
prints the native MAF graph as Mermaid.

DevUI tracing and external OTLP export are separate integrations. Sending spans
to Aspire Dashboard does not by itself populate DevUI's response trace panel.

## Observability and guards

The repository emits structured logs, traces, metrics, model usage, tool and
workflow events, and estimated model costs when pricing metadata is available.
Sensitive prompt, response, tool, and retrieved-document payloads are disabled
by default.

Reusable guard profiles enforce content handling and bounded budgets for model
calls, tool calls, tokens, and estimated cost. Retrieved RAG content is treated
as untrusted data rather than instructions.

## Build and tests

Run the repository verification script:

```bash
./scripts/verify.sh
```

The default suite contains deterministic unit and component tests. Tests that
call live Google, Ollama, or PostgreSQL infrastructure are opt-in integration
tests and are excluded from the fast default suite.

## Common failures

### A model selector is missing

Set `AI_MODEL` or pass `--model` using `provider:model` syntax.

### Google authentication fails

Set `GEMINI_API_KEY` or the equivalent .NET configuration value. Do not commit
the key to `appsettings.json` or the repository.

### Ollama is unavailable

Start the Ollama server and pull the configured model. Chunk sizing does not
depend on Ollama model metadata; unsupported embedding models are rejected by
the Ollama runtime or provider adapter.

### The repository help agent has no evidence

Confirm PostgreSQL is running, migrations were applied, and both repository-help
Markdown documents were ingested into `RepositoryHelp`. An empty or unrelated
knowledge base intentionally produces the fixed insufficient-evidence answer.

### A PDF produces little or no content

Check whether it has a selectable text layer. Image-only or scanned documents
need OCR, which is not currently provided by the PDF extractor.

### Documentation changed but answers remain old

Regenerate `cli-reference.md` when commands change, then re-ingest every changed
manual document. Content hashes make repeated ingestion safe.

## Trust and maintenance rules

- Do not ingest `.env`, secrets, credentials, `bin`, `obj`, or arbitrary working
  tree content into the repository-help knowledge base.
- Prefer this curated manual for conceptual behavior and the generated CLI
  reference for exact command syntax.
- Update the manual in the same change that modifies documented architecture or
  operational behavior.
- Regenerate the CLI reference whenever the command tree changes.
- If evidence is missing or contradictory, the agent must say so instead of
  inventing a command or implementation detail.
